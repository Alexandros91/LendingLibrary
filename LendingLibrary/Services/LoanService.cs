using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LendingLibrary.Services;

public class LoanService
{
    private readonly LibraryDbContext _db;
    private readonly LibrarySettings _settings;

    public LoanService(LibraryDbContext db, IOptions<LibrarySettings> options)
    {
        _db = db;
        _settings = options.Value;
    }

    public async Task<ServiceResult> RequestAsync(string userId, int bookId)
    {
        var approval = await _db.Users
            .Where(u => u.Id == userId)
            .Select(u => (ApprovalStatus?)u.ApprovalStatus)
            .FirstOrDefaultAsync();

        if (approval is null)
            return ServiceResult.Fail("Ο χρήστης δεν βρέθηκε.");
        if (approval != ApprovalStatus.Approved)
            return ServiceResult.Fail("Ο λογαριασμός σου δεν έχει εγκριθεί ακόμα από τη βιβλιοθήκη.");

        var isAdmin = await _db.UserRoles.AnyAsync(ur =>
            ur.UserId == userId &&
            _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin));

        if (isAdmin)
            return ServiceResult.Fail("Οι λογαριασμοί διαχειριστή δεν δανείζονται βιβλία.");

        var member = await _db.Members
            .Where(m => m.UserId == userId)
            .Select(m => new { m.Id, m.Address, Phone = m.User!.PhoneNumber })
            .FirstOrDefaultAsync();

        if (member is null)
            return ServiceResult.Fail("Συμπλήρωσε πρώτα το προφίλ μέλους σου.");

        if (string.IsNullOrWhiteSpace(member.Address) || string.IsNullOrWhiteSpace(member.Phone))
            return ServiceResult.Fail("Συμπλήρωσε διεύθυνση και τηλέφωνο στο προφίλ σου για να μπορείς να δανείζεσαι.");

        var book = await _db.Books
            .Where(b => b.Id == bookId && b.IsActive)
            .Select(b => new { Available = b.Copies.Count(c => c.Status == CopyStatus.Available) })
            .FirstOrDefaultAsync();

        if (book is null)
            return ServiceResult.Fail("Το βιβλίο δεν βρέθηκε.");
        if (book.Available == 0)
            return ServiceResult.Fail("Δεν υπάρχει διαθέσιμο αντίτυπο αυτή τη στιγμή.");

        var now = DateTime.UtcNow;
        var openLoans = await _db.Loans
            .Where(l => l.MemberId == member.Id
                     && (l.Status == LoanStatus.Pending || l.Status == LoanStatus.Active))
            .Select(l => new { l.BookId, l.Status, l.DueDate })
            .ToListAsync();

        if (openLoans.Any(l => l.Status == LoanStatus.Active && l.DueDate < now))
            return ServiceResult.Fail("Έχεις βιβλίο σε καθυστέρηση. Επέστρεψέ το πρώτα για να δανειστείς άλλο.");

        if (openLoans.Any(l => l.BookId == bookId))
            return ServiceResult.Fail("Έχεις ήδη αίτημα ή δανεισμό για αυτό το βιβλίο.");

        if (openLoans.Count >= _settings.MaxActiveLoans)
            return ServiceResult.Fail($"Μπορείς να έχεις έως {_settings.MaxActiveLoans} δανεισμούς και αιτήματα ταυτόχρονα.");

        _db.Loans.Add(new Loan { MemberId = member.Id, BookId = bookId });
        await _db.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(string userId, int loanId)
    {
        var loan = await _db.Loans
            .FirstOrDefaultAsync(l => l.Id == loanId && l.Member!.UserId == userId);

        if (loan is null)
            return ServiceResult.Fail("Το αίτημα δεν βρέθηκε.");

        if (loan.Status != LoanStatus.Pending)
            return ServiceResult.Fail("Μπορείς να ακυρώσεις μόνο αιτήματα που είναι σε εκκρεμότητα.");

        loan.Status = LoanStatus.Cancelled;

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail("Το αίτημα άλλαξε κατάσταση στο μεταξύ. Ανανέωσε τη σελίδα.");
    }

  
    public async Task<ServiceResult> ApproveAsync(int loanId)
    {
        var loan = await _db.Loans
            .Include(l => l.Member!)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan is null)
            return ServiceResult.Fail("Το αίτημα δεν βρέθηκε.");

        if (loan.Status != LoanStatus.Pending)
            return ServiceResult.Fail("Το αίτημα δεν είναι πλέον σε εκκρεμότητα.");

        if (loan.Member!.User!.ApprovalStatus != ApprovalStatus.Approved)
            return ServiceResult.Fail("Ο λογαριασμός του μέλους δεν είναι εγκεκριμένος.");

        var copy = await _db.BookCopies
            .Where(c => c.BookId == loan.BookId && c.Status == CopyStatus.Available)
            .OrderBy(c => c.InventoryCode)
            .FirstOrDefaultAsync();

        if (copy is null)
            return ServiceResult.Fail("Δεν υπάρχει διαθέσιμο αντίτυπο. Απόρριψε το αίτημα ή περίμενε να επιστραφεί κάποιο.");

        var now = DateTime.UtcNow;

        copy.Status = CopyStatus.OnLoan;

        loan.BookCopy = copy;
        loan.Status = LoanStatus.Active;
        loan.LoanedAt = now;
        loan.DueDate = now.AddDays(_settings.LoanDays);

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail("Το αντίτυπο ή το αίτημα άλλαξε μόλις από άλλη ενέργεια. Ανανέωσε τη σελίδα και δοκίμασε ξανά.");
    }

    public async Task<ServiceResult> RejectAsync(int loanId, string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
            return ServiceResult.Fail("Γράψε έναν λόγο απόρριψης, για να τον δει το μέλος.");

        var loan = await _db.Loans.FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan is null)
            return ServiceResult.Fail("Το αίτημα δεν βρέθηκε.");

        if (loan.Status != LoanStatus.Pending)
            return ServiceResult.Fail("Το αίτημα δεν είναι πλέον σε εκκρεμότητα.");

        loan.Status = LoanStatus.Rejected;
        loan.AdminNote = note.Trim().Length > 300 ? note.Trim()[..300] : note.Trim();

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail("Το αίτημα άλλαξε κατάσταση στο μεταξύ. Ανανέωσε τη σελίδα.");
    }

    public async Task<ServiceResult> ReturnAsync(int loanId)
    {
        var loan = await _db.Loans
            .Include(l => l.BookCopy)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan is null)
            return ServiceResult.Fail("Ο δανεισμός δεν βρέθηκε.");

        if (loan.Status != LoanStatus.Active)
            return ServiceResult.Fail("Ο δανεισμός δεν είναι ενεργός.");

        loan.Status = LoanStatus.Returned;
        loan.ReturnedAt = DateTime.UtcNow;

        if (loan.BookCopy is not null)
            loan.BookCopy.Status = CopyStatus.Available;

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail("Ο δανεισμός άλλαξε στο μεταξύ. Ανανέωσε τη σελίδα.");
    }

    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
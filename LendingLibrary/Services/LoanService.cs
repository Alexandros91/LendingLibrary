using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LendingLibrary.Services;

public class LoanService
{
    private readonly LibraryDbContext _db;
    private readonly LibrarySettings _settings;
    private readonly IStringLocalizer<SharedResource> _l;

    public LoanService(LibraryDbContext db, IOptions<LibrarySettings> options, IStringLocalizer<SharedResource> localizer)
    {
        _db = db;
        _l = localizer;
        _settings = options.Value;
    }

    public async Task<ServiceResult> RequestAsync(string userId, int bookId)
    {
        var approval = await _db.Users
            .Where(u => u.Id == userId)
            .Select(u => (ApprovalStatus?)u.ApprovalStatus)
            .FirstOrDefaultAsync();

        if (approval is null)
            return ServiceResult.Fail(_l["User not found."]);
        if (approval != ApprovalStatus.Approved)
            return ServiceResult.Fail(_l["Your account has not been approved by the library yet."]);

        var isAdmin = await _db.UserRoles.AnyAsync(ur =>
            ur.UserId == userId &&
            _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin));

        if (isAdmin)
            return ServiceResult.Fail(_l["Administrator accounts cannot borrow books."]);

        var member = await _db.Members
            .Where(m => m.UserId == userId)
            .Select(m => new { m.Id, m.Address, Phone = m.User!.PhoneNumber })
            .FirstOrDefaultAsync();

        if (member is null)
            return ServiceResult.Fail(_l["Complete your member profile first."]);

        if (string.IsNullOrWhiteSpace(member.Address) || string.IsNullOrWhiteSpace(member.Phone))
            return ServiceResult.Fail(_l["Add your address and phone number to your profile so you can borrow books."]);

        var book = await _db.Books
            .Where(b => b.Id == bookId && b.IsActive)
            .Select(b => new { Available = b.Copies.Count(c => c.Status == CopyStatus.Available) })
            .FirstOrDefaultAsync();

        if (book is null)
            return ServiceResult.Fail(_l["Book not found."]);
        if (book.Available == 0)
            return ServiceResult.Fail(_l["No copy is available right now."]);

        var now = DateTime.UtcNow;
        var openLoans = await _db.Loans
            .Where(l => l.MemberId == member.Id
                     && (l.Status == LoanStatus.Pending || l.Status == LoanStatus.Active))
            .Select(l => new { l.BookId, l.Status, l.DueDate })
            .ToListAsync();

        if (openLoans.Any(l => l.Status == LoanStatus.Active && l.DueDate < now))
            return ServiceResult.Fail(_l["You have an overdue book. Return it first to borrow another."]);

        if (openLoans.Any(l => l.BookId == bookId))
            return ServiceResult.Fail(_l["You already have a request or loan for this book."]);

        if (openLoans.Count >= _settings.MaxActiveLoans)
            return ServiceResult.Fail(_l["You can have up to {0} loans and requests at a time.", _settings.MaxActiveLoans]);

        _db.Loans.Add(new Loan { MemberId = member.Id, BookId = bookId });
        await _db.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(string userId, int loanId)
    {
        var loan = await _db.Loans
            .FirstOrDefaultAsync(l => l.Id == loanId && l.Member!.UserId == userId);

        if (loan is null)
            return ServiceResult.Fail(_l["Request not found."]);

        if (loan.Status != LoanStatus.Pending)
            return ServiceResult.Fail(_l["You can only cancel requests that are pending."]);

        loan.Status = LoanStatus.Cancelled;

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail(_l["The request changed in the meantime. Refresh the page."]);
    }

  
    public async Task<ServiceResult> ApproveAsync(int loanId)
    {
        var loan = await _db.Loans
            .Include(l => l.Member!)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan is null)
            return ServiceResult.Fail(_l["Request not found."]);

        if (loan.Status != LoanStatus.Pending)
            return ServiceResult.Fail(_l["The request is no longer pending."]);

        if (loan.Member!.User!.ApprovalStatus != ApprovalStatus.Approved)
            return ServiceResult.Fail(_l["The member's account is not approved."]);

        var copy = await _db.BookCopies
            .Where(c => c.BookId == loan.BookId && c.Status == CopyStatus.Available)
            .OrderBy(c => c.InventoryCode)
            .FirstOrDefaultAsync();

        if (copy is null)
            return ServiceResult.Fail(_l["No copy is available. Reject the request or wait for one to be returned."]);

        var now = DateTime.UtcNow;

        copy.Status = CopyStatus.OnLoan;

        loan.BookCopy = copy;
        loan.Status = LoanStatus.Active;
        loan.LoanedAt = now;
        loan.DueDate = now.AddDays(_settings.LoanDays);

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail(_l["The copy or the request was just changed by another action. Refresh the page and try again."]);
    }

    public async Task<ServiceResult> RejectAsync(int loanId, string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
            return ServiceResult.Fail(_l["Write a reason for the rejection so the member can see it."]);

        var loan = await _db.Loans.FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan is null)
            return ServiceResult.Fail(_l["Request not found."]);

        if (loan.Status != LoanStatus.Pending)
            return ServiceResult.Fail(_l["The request is no longer pending."]);

        loan.Status = LoanStatus.Rejected;
        loan.AdminNote = note.Trim().Length > 300 ? note.Trim()[..300] : note.Trim();

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail(_l["The request changed in the meantime. Refresh the page."]);
    }

    public async Task<ServiceResult> ReturnAsync(int loanId)
    {
        var loan = await _db.Loans
            .Include(l => l.BookCopy)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan is null)
            return ServiceResult.Fail(_l["Loan not found."]);

        if (loan.Status != LoanStatus.Active)
            return ServiceResult.Fail(_l["The loan is not active."]);

        loan.Status = LoanStatus.Returned;
        loan.ReturnedAt = DateTime.UtcNow;

        if (loan.BookCopy is not null)
            loan.BookCopy.Status = CopyStatus.Available;

        return await TrySaveAsync()
            ? ServiceResult.Ok()
            : ServiceResult.Fail(_l["The loan changed in the meantime. Refresh the page."]);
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
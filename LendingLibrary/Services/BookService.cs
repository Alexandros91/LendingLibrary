using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Services;

public record BookData(
    string Title, string Author, string Isbn, int? PublishedYear,
    Genre Genre, string? Description, string? CoverUrl);

public class BookService
{
    private const int MaxCopiesPerAction = 20;
    private readonly LibraryDbContext _db;

    public BookService(LibraryDbContext db) => _db = db;

    public async Task<ServiceResult> CreateAsync(BookData data, int initialCopies)
    {
        if (initialCopies < 1 || initialCopies > MaxCopiesPerAction)
            return ServiceResult.Fail($"Τα αρχικά αντίτυπα πρέπει να είναι από 1 έως {MaxCopiesPerAction}.");

        if (await _db.Books.AnyAsync(b => b.Isbn == data.Isbn))
            return ServiceResult.Fail("Υπάρχει ήδη βιβλίο με αυτό το ISBN.");

        var book = new Book();
        Apply(book, data);

        var nextNumber = await NextCopyNumberAsync();
        for (int i = 0; i < initialCopies; i++)
            book.Copies.Add(new BookCopy { InventoryCode = FormatCode(nextNumber + i) });

        _db.Books.Add(book);
        return await TrySaveAsync();
    }

    public async Task<ServiceResult> UpdateAsync(int bookId, BookData data)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        if (book is null)
            return ServiceResult.Fail("Το βιβλίο δεν βρέθηκε.");

        if (await _db.Books.AnyAsync(b => b.Isbn == data.Isbn && b.Id != bookId))
            return ServiceResult.Fail("Υπάρχει ήδη άλλο βιβλίο με αυτό το ISBN.");

        Apply(book, data);
        return await TrySaveAsync();
    }

    public async Task<ServiceResult> WithdrawAsync(int bookId)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        if (book is null)
            return ServiceResult.Fail("Το βιβλίο δεν βρέθηκε.");

        if (!book.IsActive)
            return ServiceResult.Fail("Το βιβλίο είναι ήδη αποσυρμένο.");

        if (await _db.Loans.AnyAsync(l => l.BookId == bookId && l.Status == LoanStatus.Active))
            return ServiceResult.Fail("Δεν μπορεί να αποσυρθεί όσο υπάρχουν δανεισμένα αντίτυπα. Περίμενε να επιστραφούν.");

        book.IsActive = false;

        var pendingLoans = await _db.Loans
            .Where(l => l.BookId == bookId && l.Status == LoanStatus.Pending)
            .ToListAsync();

        foreach (var loan in pendingLoans)
        {
            loan.Status = LoanStatus.Rejected;
            loan.AdminNote = "Το βιβλίο αποσύρθηκε από τη βιβλιοθήκη.";
        }

        return await TrySaveAsync();
    }

    public async Task<ServiceResult> RestoreAsync(int bookId)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        if (book is null)
            return ServiceResult.Fail("Το βιβλίο δεν βρέθηκε.");

        if (book.IsActive)
            return ServiceResult.Fail("Το βιβλίο είναι ήδη ενεργό.");

        book.IsActive = true;
        return await TrySaveAsync();
    }

    public async Task<ServiceResult> AddCopiesAsync(int bookId, int count)
    {
        if (count < 1 || count > MaxCopiesPerAction)
            return ServiceResult.Fail($"Μπορείς να προσθέσεις από 1 έως {MaxCopiesPerAction} αντίτυπα τη φορά.");

        if (!await _db.Books.AnyAsync(b => b.Id == bookId))
            return ServiceResult.Fail("Το βιβλίο δεν βρέθηκε.");

        var nextNumber = await NextCopyNumberAsync();
        for (int i = 0; i < count; i++)
            _db.BookCopies.Add(new BookCopy { BookId = bookId, InventoryCode = FormatCode(nextNumber + i) });

        return await TrySaveAsync();
    }

    public async Task<ServiceResult> MarkLostAsync(int copyId)
    {
        var copy = await _db.BookCopies.FirstOrDefaultAsync(c => c.Id == copyId);
        if (copy is null)
            return ServiceResult.Fail("Το αντίτυπο δεν βρέθηκε.");

        if (copy.Status == CopyStatus.OnLoan)
            return ServiceResult.Fail("Το αντίτυπο είναι δανεισμένο. Καταχώρισε πρώτα την επιστροφή του.");

        if (copy.Status == CopyStatus.Lost)
            return ServiceResult.Fail("Το αντίτυπο είναι ήδη καταχωρισμένο ως χαμένο.");

        copy.Status = CopyStatus.Lost;
        return await TrySaveAsync();
    }

    public async Task<ServiceResult> MarkFoundAsync(int copyId)
    {
        var copy = await _db.BookCopies.FirstOrDefaultAsync(c => c.Id == copyId);
        if (copy is null)
            return ServiceResult.Fail("Το αντίτυπο δεν βρέθηκε.");

        if (copy.Status != CopyStatus.Lost)
            return ServiceResult.Fail("Μόνο ένα χαμένο αντίτυπο μπορεί να καταχωριστεί ως «βρέθηκε».");

        copy.Status = CopyStatus.Available;
        return await TrySaveAsync();
    }

    private static void Apply(Book book, BookData data)
    {
        book.Title = data.Title.Trim();
        book.Author = data.Author.Trim();
        book.Isbn = data.Isbn.Trim();
        book.PublishedYear = data.PublishedYear;
        book.Genre = data.Genre;
        book.Description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim();
        book.CoverUrl = string.IsNullOrWhiteSpace(data.CoverUrl) ? null : data.CoverUrl.Trim();
    }

    private async Task<int> NextCopyNumberAsync()
    {
        var lastCode = await _db.BookCopies
            .OrderByDescending(c => c.InventoryCode)
            .Select(c => c.InventoryCode)
            .FirstOrDefaultAsync();

        return lastCode is not null && int.TryParse(lastCode.AsSpan(4), out var number)
            ? number + 1
            : 1;
    }

    private static string FormatCode(int number) => $"LIB-{number:D5}";

    private async Task<ServiceResult> TrySaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("Τα δεδομένα άλλαξαν στο μεταξύ από άλλη ενέργεια. Ανανέωσε τη σελίδα και δοκίμασε ξανά.");
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("Δεν ήταν δυνατή η αποθήκευση: το ISBN ή κάποιος κωδικός αντιτύπου υπάρχει ήδη. Δοκίμασε ξανά.");
        }
    }
}
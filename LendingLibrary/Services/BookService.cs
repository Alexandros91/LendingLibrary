using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Services;

public record BookTranslationData(string Culture, string Title, string Author, string? Description);

public record BookData(
    string Title, string Author, string Isbn, int? PublishedYear,
    Genre Genre, string? Description, string? CoverUrl,
    IReadOnlyList<BookTranslationData> Translations);

public class BookService
{
    private const int MaxCopiesPerAction = 20;
    private readonly LibraryDbContext _db;
    private readonly IStringLocalizer<SharedResource> _l;

    public BookService(LibraryDbContext db, IStringLocalizer<SharedResource> localizer)
    {
        _db = db;
        _l = localizer;
    }

    public async Task<ServiceResult> CreateAsync(BookData data, int initialCopies)
    {
        if (initialCopies < 1 || initialCopies > MaxCopiesPerAction)
            return ServiceResult.Fail(_l["The initial number of copies must be between 1 and {0}.", MaxCopiesPerAction]);

        if (await _db.Books.AnyAsync(b => b.Isbn == data.Isbn))
            return ServiceResult.Fail(_l["A book with this ISBN already exists."]);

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
        var book = await _db.Books.Include(b => b.Translations).FirstOrDefaultAsync(b => b.Id == bookId);
        if (book is null)
            return ServiceResult.Fail(_l["Book not found."]);

        if (await _db.Books.AnyAsync(b => b.Isbn == data.Isbn && b.Id != bookId))
            return ServiceResult.Fail(_l["Another book with this ISBN already exists."]);

        Apply(book, data);
        return await TrySaveAsync();
    }

    public async Task<ServiceResult> WithdrawAsync(int bookId)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        if (book is null)
            return ServiceResult.Fail(_l["Book not found."]);

        if (!book.IsActive)
            return ServiceResult.Fail(_l["The book is already withdrawn."]);

        if (await _db.Loans.AnyAsync(l => l.BookId == bookId && l.Status == LoanStatus.Active))
            return ServiceResult.Fail(_l["It cannot be withdrawn while copies are on loan. Wait for them to be returned."]);

        book.IsActive = false;

        var pendingLoans = await _db.Loans
            .Where(l => l.BookId == bookId && l.Status == LoanStatus.Pending)
            .ToListAsync();

        foreach (var loan in pendingLoans)
        {
            loan.Status = LoanStatus.Rejected;
            loan.AdminNote = "The book was withdrawn by the library.";
        }

        return await TrySaveAsync();
    }

    public async Task<ServiceResult> RestoreAsync(int bookId)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        if (book is null)
            return ServiceResult.Fail(_l["Book not found."]);

        if (book.IsActive)
            return ServiceResult.Fail(_l["The book is already active."]);

        book.IsActive = true;
        return await TrySaveAsync();
    }

    public async Task<ServiceResult> AddCopiesAsync(int bookId, int count)
    {
        if (count < 1 || count > MaxCopiesPerAction)
            return ServiceResult.Fail(_l["You can add between 1 and {0} copies at a time.", MaxCopiesPerAction]);

        if (!await _db.Books.AnyAsync(b => b.Id == bookId))
            return ServiceResult.Fail(_l["Book not found."]);

        var nextNumber = await NextCopyNumberAsync();
        for (int i = 0; i < count; i++)
            _db.BookCopies.Add(new BookCopy { BookId = bookId, InventoryCode = FormatCode(nextNumber + i) });

        return await TrySaveAsync();
    }

    public async Task<ServiceResult> MarkLostAsync(int copyId)
    {
        var copy = await _db.BookCopies.FirstOrDefaultAsync(c => c.Id == copyId);
        if (copy is null)
            return ServiceResult.Fail(_l["Copy not found."]);

        if (copy.Status == CopyStatus.OnLoan)
            return ServiceResult.Fail(_l["The copy is on loan. Record its return first."]);

        if (copy.Status == CopyStatus.Lost)
            return ServiceResult.Fail(_l["The copy is already marked as lost."]);

        copy.Status = CopyStatus.Lost;
        return await TrySaveAsync();
    }

    public async Task<ServiceResult> MarkFoundAsync(int copyId)
    {
        var copy = await _db.BookCopies.FirstOrDefaultAsync(c => c.Id == copyId);
        if (copy is null)
            return ServiceResult.Fail(_l["Copy not found."]);

        if (copy.Status != CopyStatus.Lost)
            return ServiceResult.Fail(_l["Only a lost copy can be marked as found."]);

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

        ApplyTranslations(book, data.Translations);
    }

    // Συγχρονίζει τις μεταφράσεις του βιβλίου με αυτές της φόρμας: προσθήκη, ενημέρωση ή διαγραφή.
    private static void ApplyTranslations(Book book, IReadOnlyList<BookTranslationData> wanted)
    {
        foreach (var culture in AppCultures.TranslationLanguages)
        {
            var data = wanted.FirstOrDefault(w => w.Culture == culture);
            var existing = book.Translations.FirstOrDefault(t => t.Culture == culture);

            if (data is null)
            {
                // Το πεδίο άδειασε: σβήνουμε τη μετάφραση (το Cascade στο DbContext το επιτρέπει)
                if (existing is not null)
                    book.Translations.Remove(existing);
                continue;
            }

            if (existing is null)
            {
                existing = new BookTranslation { Culture = culture };
                book.Translations.Add(existing);
            }

            existing.Title = data.Title.Trim();
            existing.Author = data.Author.Trim();
            existing.Description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim();
        }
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
            return ServiceResult.Fail(_l["The data was changed by another action in the meantime. Refresh the page and try again."]);
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail(_l["Could not save: the ISBN or a copy code already exists. Try again."]);
        }
    }
}
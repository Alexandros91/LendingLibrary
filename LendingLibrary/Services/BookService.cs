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
    private const int MaxInitialCopies = 20;
    private readonly LibraryDbContext _db;

    public BookService(LibraryDbContext db) => _db = db;

    public async Task<ServiceResult> CreateAsync(BookData data, int initialCopies)
    {
        if (initialCopies < 1 || initialCopies > MaxInitialCopies)
            return ServiceResult.Fail($"Τα αρχικά αντίτυπα πρέπει να είναι από 1 έως {MaxInitialCopies}.");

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

    internal async Task<int> NextCopyNumberAsync()
    {
        var lastCode = await _db.BookCopies
            .OrderByDescending(c => c.InventoryCode)
            .Select(c => c.InventoryCode)
            .FirstOrDefaultAsync();

        return lastCode is not null && int.TryParse(lastCode.AsSpan(4), out var number)
            ? number + 1
            : 1;
    }

    internal static string FormatCode(int number) => $"LIB-{number:D5}";

    private async Task<ServiceResult> TrySaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("Δεν ήταν δυνατή η αποθήκευση: το ISBN ή κάποιος κωδικός αντιτύπου υπάρχει ήδη. Δοκίμασε ξανά.");
        }
    }
}
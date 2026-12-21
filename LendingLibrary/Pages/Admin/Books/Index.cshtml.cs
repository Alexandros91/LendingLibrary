using LendingLibrary.Data;
using LendingLibrary.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using LendingLibrary.Services;

namespace LendingLibrary.Pages.Admin.Books;

public class IndexModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly BookService _books;

    public IndexModel(LibraryDbContext db, BookService books)
    {
        _db = db;
        _books = books;
    }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public List<BookRow> Books { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var query = _db.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(b => b.Title.Contains(term) || b.Author.Contains(term) || b.Isbn.Contains(term));
        }

        Books = await query
            .OrderBy(b => b.Title)
            .Select(b => new BookRow(
                b.Id, b.Title, b.Author, b.Isbn, b.Genre, b.IsActive,
                b.Copies.Count(c => c.Status == CopyStatus.Available),
                b.Copies.Count(c => c.Status == CopyStatus.OnLoan),
                b.Copies.Count(c => c.Status == CopyStatus.Lost)))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostWithdrawAsync(int bookId)
    {
        var result = await _books.WithdrawAsync(bookId);
        ShowResult(result, "Το βιβλίο αποσύρθηκε από τον κατάλογο.");
        return RedirectToPage(new { Search });
    }

    public async Task<IActionResult> OnPostRestoreAsync(int bookId)
    {
        var result = await _books.RestoreAsync(bookId);
        ShowResult(result, "Το βιβλίο επέστρεψε στον κατάλογο.");
        return RedirectToPage(new { Search });
    }

    private void ShowResult(ServiceResult result, string successMessage)
    {
        if (result.Success)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error;
    }

    public record BookRow(
        int Id, string Title, string Author, string Isbn, Genre Genre, bool IsActive,
        int Available, int OnLoan, int Lost);
}
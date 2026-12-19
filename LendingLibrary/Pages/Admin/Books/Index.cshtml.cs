using LendingLibrary.Data;
using LendingLibrary.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Admin.Books;

public class IndexModel : PageModel
{
    private readonly LibraryDbContext _db;

    public IndexModel(LibraryDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public List<BookRow> Books { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var query = _db.Books.AsNoTracking();   // ΚΑΙ τα αποσυρμένα: ο admin πρέπει να τα βλέπει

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

    public record BookRow(
        int Id, string Title, string Author, string Isbn, Genre Genre, bool IsActive,
        int Available, int OnLoan, int Lost);
}
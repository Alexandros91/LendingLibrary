using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Books;

public class IndexModel : PageModel
{
    private const int PageSize = 6;
    private readonly LibraryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;


    public IndexModel(LibraryDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public Genre? SelectedGenre { get; set; }

    [BindProperty(SupportsGet = true, Name = "p")]
    public int CurrentPage { get; set; } = 1;

    public List<BookListItem> Books { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }
    public HashSet<int> ReadBookIds { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var lang = AppCultures.Language;

        var query = _db.Books
            .AsNoTracking()
            .Where(b => b.IsActive);

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            // Αναζήτηση και στα δύο κείμενα: το προεπιλεγμένο και τις μεταφράσεις
            query = query.Where(b => b.Title.Contains(term) || b.Author.Contains(term)
                || b.Translations.Any(t => t.Title.Contains(term) || t.Author.Contains(term)));
        }

        if (SelectedGenre.HasValue)
            query = query.Where(b => b.Genre == SelectedGenre.Value);

        TotalCount = await query.CountAsync();
        TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        CurrentPage = Math.Clamp(CurrentPage, 1, TotalPages);

        Books = await query
            .OrderBy(b => b.Translations.Where(t => t.Culture == lang).Select(t => t.Title).FirstOrDefault() ?? b.Title)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(b => new BookListItem(
                b.Id,
                b.Translations.Where(t => t.Culture == lang).Select(t => t.Title).FirstOrDefault() ?? b.Title,
                b.Translations.Where(t => t.Culture == lang).Select(t => t.Author).FirstOrDefault() ?? b.Author,
                b.Genre,
                b.PublishedYear,
                b.Copies.Count(c => c.Status == CopyStatus.Available),
                b.Copies.Count(c => c.Status != CopyStatus.Lost)))
            .ToListAsync();

        var userId = _userManager.GetUserId(User);
        if (userId is not null && Books.Count > 0)
        {
            var bookIds = Books.Select(b => b.Id).ToList();

            var readIds = await _db.Loans
                .Where(l => l.Member!.UserId == userId
                         && l.Status == LoanStatus.Returned
                         && bookIds.Contains(l.BookId))
                .Select(l => l.BookId)
                .Distinct()
                .ToListAsync();

            ReadBookIds = readIds.ToHashSet();
        }
    }

    public record BookListItem(
        int Id, string Title, string Author, Genre Genre, int? Year,
        int AvailableCopies, int TotalCopies);
}
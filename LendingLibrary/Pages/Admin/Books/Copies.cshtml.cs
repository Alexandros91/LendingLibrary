using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Services;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Admin.Books;

public class CopiesModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly BookService _books;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public CopiesModel(LibraryDbContext db, BookService books, IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _db = db;
        _books = books;
    }

    public int BookId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public List<CopyRow> Copies { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var lang = AppCultures.Language;

        var book = await _db.Books
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new { b.Id, Title = b.Translations.Where(t => t.Culture == lang).Select(t => t.Title).FirstOrDefault() ?? b.Title, b.IsActive })
            .FirstOrDefaultAsync();

        if (book is null)
            return NotFound();

        BookId = book.Id;
        Title = book.Title;
        IsActive = book.IsActive;

        Copies = await _db.BookCopies
            .AsNoTracking()
            .Where(c => c.BookId == id)
            .OrderBy(c => c.InventoryCode)
            .Select(c => new CopyRow(
                c.Id,
                c.InventoryCode,
                c.Status,
                c.Loans.Where(l => l.Status == LoanStatus.Active).Select(l => l.Member!.FullName).FirstOrDefault(),
                c.Loans.Where(l => l.Status == LoanStatus.Active).Select(l => l.DueDate).FirstOrDefault(),
                c.Loans.Count()))
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(int id, int count)
    {
        var result = await _books.AddCopiesAsync(id, count);
        ShowResult(result, count == 1 ? _localizer["1 copy was added."] : _localizer["{0} copies were added.", count]);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostLostAsync(int id, int copyId)
    {
        var result = await _books.MarkLostAsync(copyId);
        ShowResult(result, _localizer["The copy was marked as lost."]);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostFoundAsync(int id, int copyId)
    {
        var result = await _books.MarkFoundAsync(copyId);
        ShowResult(result, _localizer["The copy is back on the shelf."]);
        return RedirectToPage(new { id });
    }

    private void ShowResult(ServiceResult result, string successMessage)
    {
        if (result.Success)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error;
    }

    public record CopyRow(
        int Id, string InventoryCode, CopyStatus Status,
        string? BorrowerName, DateTime? DueDate, int TimesLoaned);
}
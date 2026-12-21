using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Admin.Books;

public class CopiesModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly BookService _books;

    public CopiesModel(LibraryDbContext db, BookService books)
    {
        _db = db;
        _books = books;
    }

    public int BookId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public List<CopyRow> Copies { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var book = await _db.Books
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new { b.Id, b.Title, b.IsActive })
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
        ShowResult(result, count == 1 ? "Προστέθηκε 1 αντίτυπο." : $"Προστέθηκαν {count} αντίτυπα.");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostLostAsync(int id, int copyId)
    {
        var result = await _books.MarkLostAsync(copyId);
        ShowResult(result, "Το αντίτυπο καταχωρίστηκε ως χαμένο.");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostFoundAsync(int id, int copyId)
    {
        var result = await _books.MarkFoundAsync(copyId);
        ShowResult(result, "Το αντίτυπο επέστρεψε στο ράφι.");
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
using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Books;

public class DetailsModel : PageModel
{
    private readonly LibraryDbContext _db;

    public DetailsModel(LibraryDbContext db) => _db = db;

    public Book Book { get; private set; } = null!;
    public int AvailableCopies { get; private set; }
    public int TotalCopies { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var book = await _db.Books
            .AsNoTracking()
            .Include(b => b.Copies)
            .FirstOrDefaultAsync(b => b.Id == id && b.IsActive);

        if (book is null)
            return NotFound();

        Book = book;
        AvailableCopies = book.Copies.Count(c => c.Status == CopyStatus.Available);
        TotalCopies = book.Copies.Count(c => c.Status != CopyStatus.Lost);

        return Page();
    }
}
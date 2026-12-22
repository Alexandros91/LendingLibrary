using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Pages.Books;

public class DetailsModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly LoanService _loanService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public DetailsModel(LibraryDbContext db, LoanService loanService, UserManager<ApplicationUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _db = db;
        _loanService = loanService;
        _userManager = userManager;
    }

    public Book Book { get; private set; } = null!;

    // Τα κείμενα στη γλώσσα του χρήστη (αλλιώς τα προεπιλεγμένα)
    public string Title { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int AvailableCopies { get; private set; }
    public int TotalCopies { get; private set; }

    public bool IsSignedIn { get; private set; }
    public LoanStatus? MyLoanStatus { get; private set; }
    public DateTime? LastReturnedAt { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var lang = AppCultures.Language;

        var book = await _db.Books
            .AsNoTracking()
            .Include(b => b.Copies)
            .Include(b => b.Translations.Where(t => t.Culture == lang))
            .FirstOrDefaultAsync(b => b.Id == id && b.IsActive);

        if (book is null)
            return NotFound();

        Book = book;

        var translation = book.Translations.FirstOrDefault();
        Title = translation?.Title ?? book.Title;
        Author = translation?.Author ?? book.Author;
        Description = translation?.Description ?? book.Description;

        AvailableCopies = book.Copies.Count(c => c.Status == CopyStatus.Available);
        TotalCopies = book.Copies.Count(c => c.Status != CopyStatus.Lost);

        var userId = _userManager.GetUserId(User);
        IsSignedIn = userId is not null;

        if (userId is not null)
        {
            MyLoanStatus = await _db.Loans
                .Where(l => l.BookId == id
                         && l.Member!.UserId == userId
                         && (l.Status == LoanStatus.Pending || l.Status == LoanStatus.Active))
                .Select(l => (LoanStatus?)l.Status)
                .FirstOrDefaultAsync();
        }

        if (MyLoanStatus is null)
        {
            LastReturnedAt = await _db.Loans
                .Where(l => l.BookId == id
                         && l.Member!.UserId == userId
                         && l.Status == LoanStatus.Returned)
                .MaxAsync(l => l.ReturnedAt);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostBorrowAsync(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return RedirectToPage("/Account/Login", new { returnUrl = Url.Page("/Books/Details", new { id }) });

        var result = await _loanService.RequestAsync(userId, id);

        if (result.Success)
        {
            TempData["Success"] = _localizer["Your request has been submitted! You will see the approval under 'My Loans'."].Value;
            return RedirectToPage("/MyLoans");
        }

        TempData["Error"] = result.Error;
        return RedirectToPage(new { id });
    }
}
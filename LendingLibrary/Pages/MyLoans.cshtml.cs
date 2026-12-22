using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Pages;

[Authorize]
public class MyLoansModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly LoanService _loanService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public MyLoansModel(LibraryDbContext db, LoanService loanService, UserManager<ApplicationUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _db = db;
        _loanService = loanService;
        _userManager = userManager;
    }

    public List<MyLoanItem> Current { get; private set; } = new();
    public List<MyLoanItem> History { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = _userManager.GetUserId(User)!;

        if (!await _db.Members.AnyAsync(m => m.UserId == userId))
        {
            TempData["Info"] = _localizer["Complete your member profile first."].Value;
            return RedirectToPage("/Profile");
        }

        var lang = AppCultures.Language;

        var loans = await _db.Loans
            .AsNoTracking()
            .Where(l => l.Member!.UserId == userId)
            .OrderByDescending(l => l.RequestedAt)
            .Select(l => new MyLoanItem(
                l.Id,
                l.BookId,
                l.Book!.Translations.Where(t => t.Culture == lang).Select(t => t.Title).FirstOrDefault() ?? l.Book!.Title,
                l.Book!.Translations.Where(t => t.Culture == lang).Select(t => t.Author).FirstOrDefault() ?? l.Book!.Author,
                l.Status,
                l.RequestedAt,
                l.DueDate,
                l.ReturnedAt,
                l.AdminNote,
                l.Book!.IsActive))
            .ToListAsync();

        Current = loans.Where(l => l.Status is LoanStatus.Pending or LoanStatus.Active).ToList();
        History = loans.Where(l => l.Status is not (LoanStatus.Pending or LoanStatus.Active)).ToList();

        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(int loanId)
    {
        var userId = _userManager.GetUserId(User)!;
        var result = await _loanService.CancelAsync(userId, loanId);

        if (result.Success)
            TempData["Success"] = _localizer["The request has been cancelled."].Value;
        else
            TempData["Error"] = result.Error;

        return RedirectToPage();
    }

    public record MyLoanItem(
        int Id, int BookId, string Title, string Author, LoanStatus Status,
        DateTime RequestedAt, DateTime? DueDate, DateTime? ReturnedAt, string? AdminNote, bool BookIsActive)
    {
        public bool IsOverdue => Status == LoanStatus.Active && DueDate < DateTime.UtcNow;
    }
}
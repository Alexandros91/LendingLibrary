using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Pages.Admin;

public class RequestsModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly LoanService _loanService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public RequestsModel(LibraryDbContext db, LoanService loanService, IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _db = db;
        _loanService = loanService;
    }

    public List<RequestRow> Requests { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var now = DateTime.UtcNow;
        var lang = AppCultures.Language;

        Requests = await _db.Loans
            .AsNoTracking()
            .Where(l => l.Status == LoanStatus.Pending)
            .OrderBy(l => l.RequestedAt)
            .Select(l => new RequestRow(
                l.Id,
                l.RequestedAt,
                l.Member!.FullName,
                l.Member!.User!.Email!,
                l.Member!.User!.ApprovalStatus,
                l.BookId,
                l.Book!.Translations.Where(t => t.Culture == lang).Select(t => t.Title).FirstOrDefault() ?? l.Book!.Title,
                l.Book!.Copies.Count(c => c.Status == CopyStatus.Available),
                l.Member!.Loans.Count(x => x.Status == LoanStatus.Active),
                l.Member!.Loans.Any(x => x.Status == LoanStatus.Active && x.DueDate < now)))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostApproveAsync(int loanId)
    {
        var result = await _loanService.ApproveAsync(loanId);
        ShowResult(result, _localizer["The request was approved and a copy was reserved."]);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(int loanId, string? note)
    {
        var result = await _loanService.RejectAsync(loanId, note);
        ShowResult(result, _localizer["The request was rejected."]);
        return RedirectToPage();
    }

    private void ShowResult(ServiceResult result, string successMessage)
    {
        if (result.Success)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error;
    }

    public record RequestRow(
        int LoanId, DateTime RequestedAt,
        string MemberName, string Email, ApprovalStatus AccountStatus,
        int BookId, string Title, int AvailableCopies,
        int MemberActiveLoans, bool MemberHasOverdue);
}
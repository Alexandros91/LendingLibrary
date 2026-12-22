using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Pages.Admin;

public class MembersModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly MemberApprovalService _approval;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public MembersModel(LibraryDbContext db, MemberApprovalService approval, UserManager<ApplicationUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _db = db;
        _approval = approval;
        _userManager = userManager;
    }

    [BindProperty(SupportsGet = true)]
    public ApprovalStatus? Status { get; set; }

    public ApprovalStatus CurrentStatus => Status ?? ApprovalStatus.Pending;
    public Dictionary<ApprovalStatus, int> Counts { get; private set; } = new();
    public List<MemberRow> Members { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var adminRoleId = await _db.Roles
            .Where(r => r.Name == Roles.Admin)
            .Select(r => r.Id)
            .FirstAsync();

        var users = _db.Users
            .AsNoTracking()
            .Where(u => !_db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == adminRoleId));

        Counts = await users
            .GroupBy(u => u.ApprovalStatus)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        Members = await users
            .Where(u => u.ApprovalStatus == CurrentStatus)
            .OrderBy(u => u.CreatedAt)
            .Select(u => new MemberRow(
                u.Id,
                u.Email!,
                u.Member != null ? u.Member.FullName : null,
                u.Member != null ? u.Member.Address : null,
                u.PhoneNumber,
                u.CreatedAt,
                u.ApprovalStatus,
                u.ReviewedAt,
                u.ReviewedBy != null ? u.ReviewedBy.Email : null,
                u.Member != null ? u.Member.Loans.Count(l => l.Status == LoanStatus.Active) : 0))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostApproveAsync(string userId)
    {
        var result = await _approval.ApproveAsync(userId, _userManager.GetUserId(User)!);
        ShowResult(result, _localizer["The account was approved."]);
        return RedirectToPage(new { Status });
    }

    public async Task<IActionResult> OnPostRejectAsync(string userId)
    {
        var result = await _approval.RejectAsync(userId, _userManager.GetUserId(User)!);
        ShowResult(result, _localizer["The account was rejected."]);
        return RedirectToPage(new { Status });
    }

    private void ShowResult(ServiceResult result, string successMessage)
    {
        if (result.Success)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error;
    }

    public record MemberRow(
        string UserId, string Email, string? FullName, string? Address, string? Phone,
        DateTime CreatedAt, ApprovalStatus Status, DateTime? ReviewedAt, string? ReviewedByEmail,
        int ActiveLoans)
    {
        public bool IsProfileComplete =>
            !string.IsNullOrWhiteSpace(FullName)
            && !string.IsNullOrWhiteSpace(Address)
            && !string.IsNullOrWhiteSpace(Phone);
    }
}
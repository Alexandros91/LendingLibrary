using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Services;

public class MemberApprovalService
{
    private readonly LibraryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _l;

    public MemberApprovalService(LibraryDbContext db, UserManager<ApplicationUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _db = db;
        _l = localizer;
        _userManager = userManager;
    }

    public async Task<ServiceResult> ApproveAsync(string userId, string adminId)
    {
        var user = await _db.Users
            .Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            return ServiceResult.Fail(_l["User not found."]);

        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
            return ServiceResult.Fail(_l["Administrator accounts cannot be changed from here."]);

        if (user.ApprovalStatus == ApprovalStatus.Approved)
            return ServiceResult.Fail(_l["The account is already approved."]);

        if (user.Member is null
            || string.IsNullOrWhiteSpace(user.Member.Address)
            || string.IsNullOrWhiteSpace(user.PhoneNumber))
            return ServiceResult.Fail(_l["The profile is incomplete (full name, address, phone), so it cannot be approved."]);

        user.ApprovalStatus = ApprovalStatus.Approved;
        user.ReviewedAt = DateTime.UtcNow;
        user.ReviewedById = adminId;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(string userId, string adminId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            return ServiceResult.Fail(_l["User not found."]);

        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
            return ServiceResult.Fail(_l["Administrator accounts cannot be changed from here."]);

        if (user.ApprovalStatus == ApprovalStatus.Rejected)
            return ServiceResult.Fail(_l["The account is already rejected."]);

        user.ApprovalStatus = ApprovalStatus.Rejected;
        user.ReviewedAt = DateTime.UtcNow;
        user.ReviewedById = adminId;

        var pendingLoans = await _db.Loans
            .Where(l => l.Member!.UserId == userId && l.Status == LoanStatus.Pending)
            .ToListAsync();

        foreach (var loan in pendingLoans)
        {
            loan.Status = LoanStatus.Rejected;
            loan.AdminNote = "The account was deactivated.";
        }

        await _db.SaveChangesAsync();

        await _userManager.UpdateSecurityStampAsync(user);

        return ServiceResult.Ok();
    }
}
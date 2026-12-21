using LendingLibrary.Data;
using LendingLibrary.Enums;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Services;

public record AdminCounts(int PendingMembers, int PendingRequests, int ActiveLoans, int OverdueLoans);

public class AdminSummaryService
{
    private readonly LibraryDbContext _db;

    public AdminSummaryService(LibraryDbContext db) => _db = db;

    public async Task<AdminCounts> GetCountsAsync()
    {
        var now = DateTime.UtcNow;

        var pendingMembers = await _db.Users.CountAsync(u => u.ApprovalStatus == ApprovalStatus.Pending);
        var pendingRequests = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Pending);
        var activeLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Active);
        var overdueLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Active && l.DueDate < now);

        return new AdminCounts(pendingMembers, pendingRequests, activeLoans, overdueLoans);
    }
}
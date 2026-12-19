using LendingLibrary.Data;
using LendingLibrary.Enums;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Admin;

public class IndexModel : PageModel
{
    private readonly LibraryDbContext _db;

    public IndexModel(LibraryDbContext db) => _db = db;

    public int PendingMembers { get; private set; }
    public int PendingRequests { get; private set; }
    public int ActiveLoans { get; private set; }
    public int OverdueLoans { get; private set; }

    public async Task OnGetAsync()
    {
        var now = DateTime.UtcNow;

        PendingMembers = await _db.Users.CountAsync(u => u.ApprovalStatus == ApprovalStatus.Pending);
        PendingRequests = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Pending);
        ActiveLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Active);
        OverdueLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Active && l.DueDate < now);
    }
}
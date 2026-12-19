using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Admin;

public class LoansModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly LoanService _loanService;

    public LoansModel(LibraryDbContext db, LoanService loanService)
    {
        _db = db;
        _loanService = loanService;
    }

    [BindProperty(SupportsGet = true)]
    public bool OverdueOnly { get; set; }

    public List<LoanRow> Loans { get; private set; } = new();
    public int OverdueCount { get; private set; }

    public async Task OnGetAsync()
    {
        var now = DateTime.UtcNow;

        var active = _db.Loans
            .AsNoTracking()
            .Where(l => l.Status == LoanStatus.Active);

        OverdueCount = await active.CountAsync(l => l.DueDate < now);

        if (OverdueOnly)
            active = active.Where(l => l.DueDate < now);

        Loans = await active
            .OrderBy(l => l.DueDate)
            .Select(l => new LoanRow(
                l.Id,
                l.Member!.FullName,
                l.Member!.User!.Email!,
                l.Member!.User!.PhoneNumber,
                l.BookId,
                l.Book!.Title,
                l.BookCopy != null ? l.BookCopy.InventoryCode : "—",
                l.LoanedAt,
                l.DueDate))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostReturnAsync(int loanId)
    {
        var result = await _loanService.ReturnAsync(loanId);

        if (result.Success)
            TempData["Success"] = "Το βιβλίο καταχωρήθηκε ως επιστραμμένο.";
        else
            TempData["Error"] = result.Error;

        return RedirectToPage(new { OverdueOnly });
    }

    public record LoanRow(
        int LoanId, string MemberName, string Email, string? Phone,
        int BookId, string Title, string InventoryCode,
        DateTime? LoanedAt, DateTime? DueDate)
    {
        public int DaysLate => DueDate is DateTime due && due < DateTime.UtcNow
            ? (int)Math.Ceiling((DateTime.UtcNow - due).TotalDays)
            : 0;
    }
}
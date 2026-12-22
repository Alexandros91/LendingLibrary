using System.Linq.Expressions;
using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LendingLibrary.Pages;

public class IndexModel : PageModel
{
    private const int ListSize = 5;

    private readonly LibraryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public IndexModel(LibraryDbContext db, UserManager<ApplicationUser> userManager, IOptions<LibrarySettings> options)
    {
        _db = db;
        _userManager = userManager;
        Settings = options.Value;
    }

    public LibrarySettings Settings { get; }

    public int TitleCount { get; private set; }
    public int AvailableCopies { get; private set; }
    public List<HomeBook> NewArrivals { get; private set; } = new();
    public List<HomeBook> Popular { get; private set; } = new();

    public bool IsSignedIn { get; private set; }
    public bool NeedsProfile { get; private set; }
    public MemberSummary? Summary { get; private set; }

    // Η μετάφραση του τίτλου και του συγγραφέα στη γλώσσα του χρήστη, αλλιώς το προεπιλεγμένο κείμενο.
    // Η ?? γίνεται SQL (COALESCE) και τα δύο μπαίνουν στο ίδιο ερώτημα.
    private static Expression<Func<Book, HomeBook>> ToHomeBook(string lang) => b => new HomeBook(
        b.Id,
        b.Translations.Where(t => t.Culture == lang).Select(t => t.Title).FirstOrDefault() ?? b.Title,
        b.Translations.Where(t => t.Culture == lang).Select(t => t.Author).FirstOrDefault() ?? b.Author,
        b.Copies.Count(c => c.Status == CopyStatus.Available));

    public async Task<IActionResult> OnGetAsync()
    {
        if (User.IsInRole(Roles.Admin))
            return RedirectToPage("/Admin/Index");

        var lang = AppCultures.Language;
        var activeBooks = _db.Books.AsNoTracking().Where(b => b.IsActive);

        TitleCount = await activeBooks.CountAsync();
        AvailableCopies = await _db.BookCopies
            .CountAsync(c => c.Status == CopyStatus.Available && c.Book!.IsActive);

        NewArrivals = await activeBooks
            .OrderByDescending(b => b.Id)
            .Take(ListSize)
            .Select(ToHomeBook(lang))
            .ToListAsync();

        Popular = await activeBooks
            .Where(b => b.Loans.Any(l => l.Status == LoanStatus.Active || l.Status == LoanStatus.Returned))
            .OrderByDescending(b => b.Loans.Count(l => l.Status == LoanStatus.Active || l.Status == LoanStatus.Returned))
            .ThenBy(b => b.Title)
            .Take(ListSize)
            .Select(ToHomeBook(lang))
            .ToListAsync();

        var userId = _userManager.GetUserId(User);
        IsSignedIn = userId is not null;

        if (userId is not null)
        {
            var member = await _db.Members
                .AsNoTracking()
                .Where(m => m.UserId == userId)
                .Select(m => new { m.FullName, m.User!.ApprovalStatus })
                .FirstOrDefaultAsync();

            if (member is null)
            {
                NeedsProfile = true;
            }
            else
            {
                var now = DateTime.UtcNow;
                var openLoans = await _db.Loans
                    .AsNoTracking()
                    .Where(l => l.Member!.UserId == userId
                             && (l.Status == LoanStatus.Pending || l.Status == LoanStatus.Active))
                    .Select(l => new { l.Status, l.DueDate })
                    .ToListAsync();

                var active = openLoans.Where(l => l.Status == LoanStatus.Active).ToList();

                Summary = new MemberSummary(
                    member.FullName,
                    member.ApprovalStatus,
                    ActiveLoans: active.Count,
                    OverdueLoans: active.Count(l => l.DueDate < now),
                    PendingRequests: openLoans.Count(l => l.Status == LoanStatus.Pending),
                    NextDueDate: active.Min(l => l.DueDate));
            }
        }

        return Page();
    }

    public record HomeBook(int Id, string Title, string Author, int AvailableCopies);

    public record MemberSummary(
        string FullName, ApprovalStatus AccountStatus,
        int ActiveLoans, int OverdueLoans, int PendingRequests, DateTime? NextDueDate);
}
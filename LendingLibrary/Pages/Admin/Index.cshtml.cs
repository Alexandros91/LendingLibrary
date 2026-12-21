using LendingLibrary.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LendingLibrary.Pages.Admin;

public class IndexModel : PageModel
{
    private readonly AdminSummaryService _summary;

    public IndexModel(AdminSummaryService summary) => _summary = summary;

    public AdminCounts Counts { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        Counts = await _summary.GetCountsAsync();
    }
}
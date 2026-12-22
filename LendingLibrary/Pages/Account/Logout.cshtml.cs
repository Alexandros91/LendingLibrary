using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Pages.Account;

public class LogoutModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    private readonly IStringLocalizer<SharedResource> _localizer;

    public LogoutModel(SignInManager<ApplicationUser> signInManager, IStringLocalizer<SharedResource> localizer)
    {
        _signInManager = signInManager;
        _localizer = localizer;
    }

    // Αν κάποιος ανοίξει το /Account/Logout από τη γραμμή διευθύνσεων, ΔΕΝ τον αποσυνδέουμε
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        await _signInManager.SignOutAsync();
        TempData["Info"] = _localizer["You have been logged out."].Value;
        return RedirectToPage("/Index");
    }
}
using System.ComponentModel.DataAnnotations;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using LendingLibrary.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Pages.Account;

public class LoginModel : PageModel
{
    // Η σταθερά κρατά το ΚΛΕΙΔΙ (αγγλικό κείμενο). Η μετάφραση γίνεται τη στιγμή της χρήσης: _localizer[InvalidLogin]
    private const string InvalidLogin = "Incorrect email or password.";
    private readonly LibraryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public LoginModel(LibraryDbContext db, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
            return Page();

        var user = await _userManager.FindByEmailAsync(Input.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, _localizer[InvalidLogin]);
            return Page();
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, Input.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, _localizer["Too many failed attempts. Try again in a few minutes."]);
            return Page();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, _localizer[InvalidLogin]);
            return Page();
        }

        if (user.ApprovalStatus == ApprovalStatus.Rejected)
        {
            ModelState.AddModelError(string.Empty, _localizer["Your account was not approved. Please contact the library."]);
            return Page();
        }

        await _signInManager.SignInAsync(user, Input.RememberMe);

        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
        {
            if (Url.IsLocalUrl(returnUrl) && returnUrl!.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
                return LocalRedirect(returnUrl);

            return RedirectToPage("/Admin/Index");
        }

        var hasProfile = await _db.Members.AnyAsync(m => m.UserId == user.Id);
        if (!hasProfile)
        {
            TempData["Info"] = _localizer["Welcome! Complete your member profile so you can borrow books."].Value;
            return RedirectToPage("/Profile");
        }

        if (user.ApprovalStatus == ApprovalStatus.Pending)
            TempData["Info"] = _localizer["Your account is awaiting approval. Until then you can browse the catalogue, but not borrow."].Value;

        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl!);

        return RedirectToPage("/Books/Index");
    }
}
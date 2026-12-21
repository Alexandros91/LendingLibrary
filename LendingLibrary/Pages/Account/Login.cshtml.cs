using System.ComponentModel.DataAnnotations;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using LendingLibrary.Data;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Account;

public class LoginModel : PageModel
{
    private const string InvalidLogin = "Λάθος email ή κωδικός.";
    private readonly LibraryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public LoginModel(LibraryDbContext db, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Συμπλήρωσε το email.")]
        [EmailAddress(ErrorMessage = "Μη έγκυρη διεύθυνση email.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Συμπλήρωσε τον κωδικό.")]
        [DataType(DataType.Password)]
        [Display(Name = "Κωδικός")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Να με θυμάσαι")]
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
            ModelState.AddModelError(string.Empty, InvalidLogin);
            return Page();
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, Input.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Πολλές αποτυχημένες προσπάθειες. Δοκίμασε ξανά σε λίγα λεπτά.");
            return Page();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, InvalidLogin);
            return Page();
        }

        if (user.ApprovalStatus == ApprovalStatus.Rejected)
        {
            ModelState.AddModelError(string.Empty, "Ο λογαριασμός σου δεν εγκρίθηκε. Επικοινώνησε με τη βιβλιοθήκη.");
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
            TempData["Info"] = "Καλώς ήρθες! Συμπλήρωσε το προφίλ μέλους σου για να μπορείς να δανείζεσαι.";
            return RedirectToPage("/Profile");
        }

        if (user.ApprovalStatus == ApprovalStatus.Pending)
            TempData["Info"] = "Ο λογαριασμός σου περιμένει έγκριση. Μέχρι τότε μπορείς να δεις τον κατάλογο, αλλά όχι να δανειστείς.";

        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl!);

        return RedirectToPage("/Books/Index");
    }
}
using System.ComponentModel.DataAnnotations;
using LendingLibrary.Data;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LendingLibrary.Pages.Account;

public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public RegisterModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Συμπλήρωσε το email.")]
        [EmailAddress(ErrorMessage = "Μη έγκυρη διεύθυνση email.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Συμπλήρωσε τον κωδικό.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Ο κωδικός πρέπει να έχει τουλάχιστον {2} χαρακτήρες.")]
        [DataType(DataType.Password)]
        [Display(Name = "Κωδικός")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Οι κωδικοί δεν ταιριάζουν.")]
        [Display(Name = "Επιβεβαίωση κωδικού")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email
            // ApprovalStatus = Pending από προεπιλογή (δες το model)
        };

        var result = await _userManager.CreateAsync(user, Input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        await _userManager.AddToRoleAsync(user, Roles.User);
        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["Success"] = "Ο λογαριασμός σου δημιουργήθηκε! Θα μπορείς να δανείζεσαι μόλις τον εγκρίνει η βιβλιοθήκη.";
        return RedirectToPage("/Books/Index");
    }
}
using System.ComponentModel.DataAnnotations;
using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages;

[Authorize]
public class ProfileModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileModel(LibraryDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Συμπλήρωσε το ονοματεπώνυμό σου.")]
        [StringLength(100, ErrorMessage = "Το ονοματεπώνυμο μπορεί να έχει έως {1} χαρακτήρες.")]
        [Display(Name = "Ονοματεπώνυμο")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Συμπλήρωσε τη διεύθυνσή σου.")]
        [StringLength(200, ErrorMessage = "Η διεύθυνση μπορεί να έχει έως {1} χαρακτήρες.")]
        [Display(Name = "Διεύθυνση")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Συμπλήρωσε το τηλέφωνό σου.")]
        [Phone(ErrorMessage = "Μη έγκυρος αριθμός τηλεφώνου.")]
        [StringLength(20)]
        [Display(Name = "Τηλέφωνο")]
        public string? Phone { get; set; }
    }

    public string Email { get; private set; } = string.Empty;
    public ApprovalStatus ApprovalStatus { get; private set; }
    public DateTime? MemberSince { get; private set; }
    public bool HasProfile => MemberSince.HasValue;

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var member = await LoadAsync(user);

        if (member is not null)
        {
            Input.FullName = member.FullName;
            Input.Address = member.Address;
        }
        Input.Phone = user.PhoneNumber;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var member = await LoadAsync(user);

        if (!ModelState.IsValid)
            return Page();

        var isNew = member is null;
        if (member is null)
        {
            member = new Member { UserId = user.Id };
            _db.Members.Add(member);
        }

        member.FullName = Input.FullName.Trim();
        member.Address = string.IsNullOrWhiteSpace(Input.Address) ? null : Input.Address.Trim();
        await _db.SaveChangesAsync();

        var phone = string.IsNullOrWhiteSpace(Input.Phone) ? null : Input.Phone.Trim();
        if (phone != user.PhoneNumber)
        {
            var result = await _userManager.SetPhoneNumberAsync(user, phone);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }
        }

        TempData["Success"] = isNew ? "Το προφίλ σου δημιουργήθηκε!" : "Οι αλλαγές αποθηκεύτηκαν.";
        return RedirectToPage();
    }

    private async Task<Member?> LoadAsync(ApplicationUser user)
    {
        Email = user.Email ?? string.Empty;
        ApprovalStatus = user.ApprovalStatus;

        var member = await _db.Members.FirstOrDefaultAsync(m => m.UserId == user.Id);
        MemberSince = member?.MemberSince;
        return member;
    }
}
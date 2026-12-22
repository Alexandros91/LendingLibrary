using System.ComponentModel.DataAnnotations;
using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Pages;

[Authorize]
public class ProfileModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public ProfileModel(LibraryDbContext db, UserManager<ApplicationUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _db = db;
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, ErrorMessage = "The full name can be at most {1} characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your address.")]
        [StringLength(200, ErrorMessage = "The address can be at most {1} characters.")]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Enter your phone number.")]
        [Phone(ErrorMessage = "Invalid phone number.")]
        [StringLength(20)]
        [Display(Name = "Phone")]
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

        TempData["Success"] = isNew ? _localizer["Your profile has been created!"].Value : _localizer["Your changes have been saved."].Value;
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
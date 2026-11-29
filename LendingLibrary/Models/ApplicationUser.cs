using LendingLibrary.Enums;
using Microsoft.AspNetCore.Identity;

namespace LendingLibrary.Models;

public class ApplicationUser : IdentityUser
{
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Member? Member { get; set; }
}
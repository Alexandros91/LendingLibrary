using System.ComponentModel.DataAnnotations;

namespace LendingLibrary.Models;

public class Member
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Ονοματεπώνυμο")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Διεύθυνση")]
    public string? Address { get; set; }

    [Display(Name = "Μέλος από")]
    public DateTime MemberSince { get; set; } = DateTime.UtcNow;

    public List<Loan> Loans { get; set; } = new();
}
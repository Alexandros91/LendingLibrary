using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LendingLibrary.Enums;

namespace LendingLibrary.Models;

public class Loan
{
    public int Id { get; set; }

    public int MemberId { get; set; }
    public Member? Member { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    public int? BookCopyId { get; set; }          // null μέχρι την έγκριση
    public BookCopy? BookCopy { get; set; }

    [Display(Name = "Status")]
    public LoanStatus Status { get; set; } = LoanStatus.Pending;

    [Display(Name = "Requested on")]
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Loan date")]
    public DateTime? LoanedAt { get; set; }

    [Display(Name = "Due date")]
    public DateTime? DueDate { get; set; }

    [Display(Name = "Return date")]
    public DateTime? ReturnedAt { get; set; }

    [StringLength(300)]
    [Display(Name = "Admin note")]
    public string? AdminNote { get; set; }

    [NotMapped]
    public bool IsOverdue => Status == LoanStatus.Active && DueDate < DateTime.UtcNow;
}
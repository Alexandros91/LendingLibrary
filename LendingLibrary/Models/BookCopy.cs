using System.ComponentModel.DataAnnotations;
using LendingLibrary.Enums;

namespace LendingLibrary.Models;

public class BookCopy
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Copy code")]
    public string InventoryCode { get; set; } = string.Empty;   // π.χ. "LIB-00042"

    [Display(Name = "Status")]
    public CopyStatus Status { get; set; } = CopyStatus.Available;

    public List<Loan> Loans { get; set; } = new();
}
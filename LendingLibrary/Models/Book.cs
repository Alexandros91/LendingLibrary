using System.ComponentModel.DataAnnotations;
using LendingLibrary.Enums;

namespace LendingLibrary.Models;

public class Book
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    [Display(Name = "Τίτλος")]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Συγγραφέας")]
    public string Author { get; set; } = string.Empty;

    [Required, StringLength(13)]
    [RegularExpression(@"^\d{13}$", ErrorMessage = "Το ISBN πρέπει να έχει ακριβώς 13 ψηφία.")]
    [Display(Name = "ISBN")]
    public string Isbn { get; set; } = string.Empty;

    [Range(1450, 2100)]
    [Display(Name = "Έτος έκδοσης")]
    public int? PublishedYear { get; set; }

    [Display(Name = "Είδος")]
    public Genre Genre { get; set; } = Genre.Other;

    [StringLength(2000)]
    [Display(Name = "Περιγραφή")]
    public string? Description { get; set; }

    [Url, StringLength(500)]
    [Display(Name = "Εξώφυλλο (URL)")]
    public string? CoverUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public List<BookCopy> Copies { get; set; } = new();
    public List<Loan> Loans { get; set; } = new();
}
using System.ComponentModel.DataAnnotations;
using LendingLibrary.Enums;

namespace LendingLibrary.Models;

public class Book
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Author")]
    public string Author { get; set; } = string.Empty;

    [Required, StringLength(13)]
    [RegularExpression(@"^\d{13}$", ErrorMessage = "The ISBN must be exactly 13 digits.")]
    [Display(Name = "ISBN")]
    public string Isbn { get; set; } = string.Empty;

    [Range(1450, 2100)]
    [Display(Name = "Year published")]
    public int? PublishedYear { get; set; }

    [Display(Name = "Genre")]
    public Genre Genre { get; set; } = Genre.Other;

    [StringLength(2000)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Url, StringLength(500)]
    [Display(Name = "Cover (URL)")]
    public string? CoverUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public List<BookTranslation> Translations { get; set; } = new();
    public List<BookCopy> Copies { get; set; } = new();
    public List<Loan> Loans { get; set; } = new();
}
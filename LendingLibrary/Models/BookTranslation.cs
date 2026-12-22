using System.ComponentModel.DataAnnotations;

namespace LendingLibrary.Models;

/// <summary>
/// Η μετάφραση ενός βιβλίου σε μία γλώσσα (π.χ. "el"). Το Book κρατά το προεπιλεγμένο κείμενο (αγγλικά).
/// Αν δεν υπάρχει μετάφραση για τη γλώσσα του χρήστη, εμφανίζεται το προεπιλεγμένο.
/// </summary>
public class BookTranslation
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    [Required, StringLength(10)]
    public string Culture { get; set; } = string.Empty;     // "el"

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Author { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }
}

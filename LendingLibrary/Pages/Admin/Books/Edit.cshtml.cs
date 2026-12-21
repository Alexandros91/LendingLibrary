using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using LendingLibrary.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Admin.Books;

public class EditModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly BookService _books;
    private readonly OpenLibraryClient _openLibrary;

    public EditModel(LibraryDbContext db, BookService books, OpenLibraryClient openLibrary)
    {
        _db = db;
        _books = books;
        _openLibrary = openLibrary;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public int? BookId { get; private set; }
    public bool IsNew => BookId is null;

    public (string Text, string CssClass)? LookupMessage { get; private set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Συμπλήρωσε τον τίτλο.")]
        [StringLength(200)]
        [Display(Name = "Τίτλος")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Συμπλήρωσε τον συγγραφέα.")]
        [StringLength(150)]
        [Display(Name = "Συγγραφέας")]
        public string Author { get; set; } = string.Empty;

        [Required(ErrorMessage = "Συμπλήρωσε το ISBN.")]
        [RegularExpression(@"^\d{13}$", ErrorMessage = "Το ISBN πρέπει να έχει ακριβώς 13 ψηφία.")]
        [Display(Name = "ISBN")]
        public string Isbn { get; set; } = string.Empty;

        [Range(1450, 2100, ErrorMessage = "Μη έγκυρο έτος.")]
        [Display(Name = "Έτος έκδοσης")]
        public int? PublishedYear { get; set; }

        [Display(Name = "Είδος")]
        public Genre Genre { get; set; } = Genre.Other;

        [StringLength(2000)]
        [Display(Name = "Περιγραφή")]
        public string? Description { get; set; }

        [Url(ErrorMessage = "Μη έγκυρη διεύθυνση.")]
        [StringLength(500)]
        [Display(Name = "Εξώφυλλο (URL)")]
        public string? CoverUrl { get; set; }

        [Range(1, 20, ErrorMessage = "Από 1 έως 20 αντίτυπα.")]
        [Display(Name = "Αρχικά αντίτυπα")]
        public int InitialCopies { get; set; } = 1;

        public BookData ToBookData() =>
            new(Title, Author, Isbn, PublishedYear, Genre, Description, CoverUrl);
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        BookId = id;
        if (id is null)
            return Page();

        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        if (book is null)
            return NotFound();

        Input = new InputModel
        {
            Title = book.Title,
            Author = book.Author,
            Isbn = book.Isbn,
            PublishedYear = book.PublishedYear,
            Genre = book.Genre,
            Description = book.Description,
            CoverUrl = book.CoverUrl
        };
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int? id)
    {
        BookId = id;

        if (!ModelState.IsValid)
            return Page();

        var result = id is null
            ? await _books.CreateAsync(Input.ToBookData(), Input.InitialCopies)
            : await _books.UpdateAsync(id.Value, Input.ToBookData());

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return Page();
        }

        TempData["Success"] = id is null
            ? $"Το βιβλίο «{Input.Title}» προστέθηκε με {Input.InitialCopies} αντίτυπα."
            : $"Οι αλλαγές στο «{Input.Title}» αποθηκεύτηκαν.";

        return RedirectToPage("./Index");
    }

    public async Task<IActionResult> OnPostLookupAsync(int? id, CancellationToken cancellationToken)
    {
        BookId = id;

        ModelState.Clear();

        var isbn = Input.Isbn?.Trim() ?? string.Empty;
        if (!Regex.IsMatch(isbn, @"^\d{13}$"))
        {
            ModelState.AddModelError("Input.Isbn", "Γράψε ένα ISBN με 13 ψηφία για να γίνει αναζήτηση.");
            return Page();
        }

        var existingTitle = await _db.Books
            .Where(b => b.Isbn == isbn && b.Id != id)
            .Select(b => b.Title)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingTitle is not null)
        {
            LookupMessage = ($"Το ISBN υπάρχει ήδη στη βιβλιοθήκη: «{existingTitle}». Αν θέλεις περισσότερα αντίτυπα, πρόσθεσέ τα σε εκείνο το βιβλίο.", "alert-warning");
            return Page();
        }

        var result = await _openLibrary.LookupAsync(isbn, cancellationToken);

        switch (result.Status)
        {
            case LookupStatus.Found:
                Input.Isbn = isbn;
                Input.Title = result.Title!;
                Input.Author = result.Author ?? Input.Author;
                Input.PublishedYear = result.Year ?? Input.PublishedYear;
                Input.CoverUrl = result.CoverUrl ?? Input.CoverUrl;
                LookupMessage = ("Βρέθηκε στο Open Library. Έλεγξε τα στοιχεία και πάτα «Αποθήκευση».", "alert-success");
                break;

            case LookupStatus.NotFound:
                LookupMessage = ("Το ISBN δεν βρέθηκε στο Open Library. Συμπλήρωσε τα στοιχεία με το χέρι.", "alert-info");
                break;

            default:
                LookupMessage = ("Το Open Library δεν απάντησε. Δοκίμασε ξανά σε λίγο ή συμπλήρωσε τα στοιχεία με το χέρι.", "alert-warning");
                break;
        }

        return Page();
    }
}
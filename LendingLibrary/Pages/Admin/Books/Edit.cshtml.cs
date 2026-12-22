using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using LendingLibrary.Data;
using LendingLibrary.Enums;
using LendingLibrary.Models;
using LendingLibrary.Services;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Pages.Admin.Books;

public class EditModel : PageModel
{
    private readonly LibraryDbContext _db;
    private readonly BookService _books;
    private readonly OpenLibraryClient _openLibrary;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public EditModel(LibraryDbContext db, BookService books, OpenLibraryClient openLibrary,
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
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
        [Required(ErrorMessage = "Enter the title.")]
        [StringLength(200)]
        [Display(Name = "Title (English)")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the author.")]
        [StringLength(150)]
        [Display(Name = "Author (English)")]
        public string Author { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the ISBN.")]
        [RegularExpression(@"^\d{13}$", ErrorMessage = "The ISBN must be exactly 13 digits.")]
        [Display(Name = "ISBN")]
        public string Isbn { get; set; } = string.Empty;

        [Range(1450, 2100, ErrorMessage = "Invalid year.")]
        [Display(Name = "Year published")]
        public int? PublishedYear { get; set; }

        [Display(Name = "Genre")]
        public Genre Genre { get; set; } = Genre.Other;

        [StringLength(2000)]
        [Display(Name = "Description (English)")]
        public string? Description { get; set; }

        [Url(ErrorMessage = "Invalid URL.")]
        [StringLength(500)]
        [Display(Name = "Cover (URL)")]
        public string? CoverUrl { get; set; }

        [Range(1, 20, ErrorMessage = "Between 1 and 20 copies.")]
        [Display(Name = "Initial copies")]
        public int InitialCopies { get; set; } = 1;

        // Η ελληνική μετάφραση (προαιρετική)
        [StringLength(200)]
        [Display(Name = "Title")]
        public string? TitleEl { get; set; }

        [StringLength(150)]
        [Display(Name = "Author")]
        public string? AuthorEl { get; set; }

        [StringLength(2000)]
        [Display(Name = "Description")]
        public string? DescriptionEl { get; set; }

        public BookData ToBookData()
        {
            var translations = new List<BookTranslationData>();

            // Μετάφραση υπάρχει μόνο αν συμπληρώθηκαν ΚΑΙ ο τίτλος ΚΑΙ ο συγγραφέας
            if (!string.IsNullOrWhiteSpace(TitleEl) && !string.IsNullOrWhiteSpace(AuthorEl))
                translations.Add(new BookTranslationData(AppCultures.GreekLanguage, TitleEl, AuthorEl, DescriptionEl));

            return new(Title, Author, Isbn, PublishedYear, Genre, Description, CoverUrl, translations);
        }
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        BookId = id;
        if (id is null)
            return Page();

        var book = await _db.Books.AsNoTracking().Include(b => b.Translations).FirstOrDefaultAsync(b => b.Id == id);
        if (book is null)
            return NotFound();

        var greek = book.Translations.FirstOrDefault(t => t.Culture == AppCultures.GreekLanguage);

        Input = new InputModel
        {
            Title = book.Title,
            Author = book.Author,
            Isbn = book.Isbn,
            PublishedYear = book.PublishedYear,
            Genre = book.Genre,
            Description = book.Description,
            CoverUrl = book.CoverUrl,
            TitleEl = greek?.Title,
            AuthorEl = greek?.Author,
            DescriptionEl = greek?.Description
        };
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int? id)
    {
        BookId = id;

        // Ο τίτλος και ο συγγραφέας της μετάφρασης πάνε μαζί: ή και τα δύο ή κανένα
        if (string.IsNullOrWhiteSpace(Input.TitleEl) != string.IsNullOrWhiteSpace(Input.AuthorEl))
            ModelState.AddModelError("Input.TitleEl", _localizer["Fill in both the Greek title and author, or leave both empty."]);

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
            ? _localizer["The book “{0}” was added with {1} copies.", Input.Title, Input.InitialCopies].Value
            : _localizer["Your changes to “{0}” were saved.", Input.Title].Value;

        return RedirectToPage("./Index");
    }

    public async Task<IActionResult> OnPostLookupAsync(int? id, CancellationToken cancellationToken)
    {
        BookId = id;

        ModelState.Clear();

        var isbn = Input.Isbn?.Trim() ?? string.Empty;
        if (!Regex.IsMatch(isbn, @"^\d{13}$"))
        {
            ModelState.AddModelError("Input.Isbn", _localizer["Enter a 13-digit ISBN to look it up."]);
            return Page();
        }

        var existingTitle = await _db.Books
            .Where(b => b.Isbn == isbn && b.Id != id)
            .Select(b => b.Title)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingTitle is not null)
        {
            LookupMessage = (_localizer["This ISBN is already in the library: “{0}”. If you want more copies, use the Copies button on that book.", existingTitle].Value, "alert-warning");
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
                LookupMessage = (_localizer["Found on Open Library. Check the details and press “Save”."].Value, "alert-success");
                break;

            case LookupStatus.NotFound:
                LookupMessage = (_localizer["The ISBN was not found on Open Library. Fill in the details by hand."].Value, "alert-info");
                break;

            default:
                LookupMessage = (_localizer["Open Library did not respond. Try again shortly or fill in the details by hand."].Value, "alert-warning");
                break;
        }

        return Page();
    }
}
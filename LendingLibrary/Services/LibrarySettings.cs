namespace LendingLibrary.Services;

public class LibrarySettings
{
    public const string SectionName = "Library";

    public int LoanDays { get; set; } = 14;
    public int MaxActiveLoans { get; set; } = 3;

    // Η ζώνη ώρας στην οποία εμφανίζονται οι ημερομηνίες (IANA, π.χ. "Europe/London", "Europe/Athens")
    public string TimeZone { get; set; } = "Europe/London";
}

namespace LendingLibrary.Services;

public class LibrarySettings
{
    public const string SectionName = "Library";

    public int LoanDays { get; set; } = 14;
    public int MaxActiveLoans { get; set; } = 3;
}
namespace LendingLibrary.Helpers;

public static class DateTimeExtensions
{
    // Ορίζεται μία φορά στην εκκίνηση, από τη ρύθμιση Library:TimeZone (δες Program.cs)
    private static TimeZoneInfo _libraryTimeZone = TimeZoneInfo.Utc;

    public static void UseTimeZone(string timeZoneId) =>
        _libraryTimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

    public static string ToLibraryDate(this DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _libraryTimeZone)
            .ToString("dd/MM/yyyy");

    public static string ToLibraryDate(this DateTime? utc) =>
        utc.HasValue ? utc.Value.ToLibraryDate() : "—";
}

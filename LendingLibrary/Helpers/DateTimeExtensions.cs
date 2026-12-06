namespace LendingLibrary.Helpers;

public static class DateTimeExtensions
{
    private static readonly TimeZoneInfo LibraryTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Athens");

    public static string ToLibraryDate(this DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), LibraryTimeZone)
            .ToString("dd/MM/yyyy");

    public static string ToLibraryDate(this DateTime? utc) =>
        utc.HasValue ? utc.Value.ToLibraryDate() : "—";
}
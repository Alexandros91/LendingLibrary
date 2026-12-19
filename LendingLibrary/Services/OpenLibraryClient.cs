using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace LendingLibrary.Services;

public enum LookupStatus { Found, NotFound, Unavailable }

public record IsbnLookupResult(
    LookupStatus Status,
    string? Title = null,
    string? Author = null,
    int? Year = null,
    string? CoverUrl = null);

public class OpenLibraryClient
{
    private readonly HttpClient _http;
    private readonly ILogger<OpenLibraryClient> _logger;

    public OpenLibraryClient(HttpClient http, ILogger<OpenLibraryClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IsbnLookupResult> LookupAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var key = $"ISBN:{isbn}";

        try
        {
            var response = await _http.GetFromJsonAsync<Dictionary<string, OpenLibraryBook>>(
                $"api/books?bibkeys={key}&format=json&jscmd=data", cancellationToken);

            if (response is null
                || !response.TryGetValue(key, out var book)
                || string.IsNullOrWhiteSpace(book.Title))
            {
                return new IsbnLookupResult(LookupStatus.NotFound);
            }

            var authors = book.Authors is { Count: > 0 }
                ? string.Join(", ", book.Authors.Select(a => a.Name))
                : null;

            return new IsbnLookupResult(
                LookupStatus.Found,
                book.Title.Trim(),
                authors,
                ParseYear(book.PublishDate),
                book.Cover?.Medium);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Αποτυχία αναζήτησης ISBN {Isbn} στο Open Library", isbn);
            return new IsbnLookupResult(LookupStatus.Unavailable);
        }
    }

    private static int? ParseYear(string? publishDate)
    {
        if (string.IsNullOrWhiteSpace(publishDate))
            return null;

        var match = Regex.Match(publishDate, @"\b(1[4-9]\d{2}|20\d{2})\b");
        return match.Success ? int.Parse(match.Value) : null;
    }
}

internal class OpenLibraryBook
{
    [JsonPropertyName("title")] public string? Title { get; set; }
    [JsonPropertyName("authors")] public List<OpenLibraryAuthor>? Authors { get; set; }
    [JsonPropertyName("publish_date")] public string? PublishDate { get; set; }
    [JsonPropertyName("cover")] public OpenLibraryCover? Cover { get; set; }
}

internal class OpenLibraryAuthor
{
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
}

internal class OpenLibraryCover
{
    [JsonPropertyName("medium")] public string? Medium { get; set; }
}
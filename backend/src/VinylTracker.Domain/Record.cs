using System.Globalization;

namespace VinylTracker.Domain;

/// <summary>One physical vinyl record owned by the collector (data-model.md, Entity: Record).</summary>
public sealed class Record
{
    private Record(
        Guid id,
        string artist,
        string title,
        int? year,
        RecordFormat? format,
        string? country,
        string? catalogNumber,
        string? note,
        DateTimeOffset addedAt)
    {
        Id = id;
        Artist = artist;
        Title = title;
        Year = year;
        Format = format;
        Country = country;
        CatalogNumber = catalogNumber;
        Note = note;
        AddedAt = addedAt;
    }

    public Guid Id { get; private set; }

    public string Artist { get; private set; }

    public string Title { get; private set; }

    public int? Year { get; private set; }

    public RecordFormat? Format { get; private set; }

    public string? Country { get; private set; }

    public string? CatalogNumber { get; private set; }

    public string? Note { get; private set; }

    public DateTimeOffset AddedAt { get; private set; }

    /// <summary>Validates <paramref name="input"/> and creates a record stamped by <paramref name="clock"/>.</summary>
    public static ValidationResult Create(RecordInput input, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(clock);

        var now = clock.GetUtcNow();
        var errors = new Dictionary<string, string[]>();

        var artist = Required(input.Artist, "artist", "Artist", 200, errors);
        var title = Required(input.Title, "title", "Title", 200, errors);
        var country = Optional(input.Country, "country", "Country", 100, errors);
        var catalogNumber = Optional(input.CatalogNumber, "catalogNumber", "Catalog number", 50, errors);
        var note = Optional(input.Note, "note", "Note", 2000, errors);
        CheckYear(input.Year, now, errors);
        var format = ParseFormat(input.Format, errors);

        if (errors.Count > 0)
        {
            return ValidationResult.Invalid(errors);
        }

        var record = new Record(
            Guid.CreateVersion7(now),
            artist!,
            title!,
            input.Year,
            format,
            country,
            catalogNumber,
            note,
            now);

        return ValidationResult.Valid(record);
    }

    private static string? Required(
        string? text, string field, string label, int maxLength, Dictionary<string, string[]> errors)
    {
        var value = Clean(text);
        if (value is null)
        {
            errors[field] = [$"{label} is required."];
        }

        return CheckLength(value, field, label, maxLength, errors);
    }

    private static string? Optional(
        string? text, string field, string label, int maxLength, Dictionary<string, string[]> errors) =>
        CheckLength(Clean(text), field, label, maxLength, errors);

    private static string? CheckLength(
        string? value, string field, string label, int maxLength, Dictionary<string, string[]> errors)
    {
        if (value is not null && value.Length > maxLength)
        {
            errors[field] = [string.Create(CultureInfo.InvariantCulture, $"{label} must be {maxLength:N0} characters or fewer.")];
        }

        return value;
    }

    /// <summary>The LP format dates from 1948; one year ahead allows announced releases (FR-004).</summary>
    private const int FirstYear = 1948;

    /// <summary>The format error, also for callers whose format value is not text at all.</summary>
    public const string FormatMessage = "Format must be LP, EP or Single.";

    private static void CheckYear(int? year, DateTimeOffset now, Dictionary<string, string[]> errors)
    {
        var lastYear = now.UtcDateTime.Year + 1;
        if (year is { } y && (y < FirstYear || y > lastYear))
        {
            errors["year"] = [YearMessage(lastYear)];
        }
    }

    private static string YearMessage(int lastYear) =>
        string.Create(CultureInfo.InvariantCulture, $"Year must be between {FirstYear} and {lastYear}.");

    /// <summary>
    /// The year error for the current clock, for callers that receive a year that is not a whole
    /// number at all (e.g. "late 60s") and so never reach <see cref="Create"/>.
    /// </summary>
    public static string YearRangeMessage(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return YearMessage(clock.GetUtcNow().UtcDateTime.Year + 1);
    }

    /// <summary>Trims both ends; blank text becomes null. Inner line breaks are kept.</summary>
    private static string? Clean(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Exact, case-sensitive names only (contracts/records-api.md); null means no format.</summary>
    private static RecordFormat? ParseFormat(string? format, Dictionary<string, string[]> errors)
    {
        switch (format)
        {
            case null: return null;
            case "LP": return RecordFormat.LP;
            case "EP": return RecordFormat.EP;
            case "Single": return RecordFormat.Single;
            default:
                errors["format"] = [FormatMessage];
                return null;
        }
    }
}

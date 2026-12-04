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

        var addedAt = clock.GetUtcNow();
        var record = new Record(
            Guid.CreateVersion7(addedAt),
            Clean(input.Artist) ?? string.Empty,
            Clean(input.Title) ?? string.Empty,
            input.Year,
            ParseFormat(input.Format),
            Clean(input.Country),
            Clean(input.CatalogNumber),
            Clean(input.Note),
            addedAt);

        return ValidationResult.Valid(record);
    }

    /// <summary>Trims both ends; blank text becomes null. Inner line breaks are kept.</summary>
    private static string? Clean(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static RecordFormat? ParseFormat(string? format) => Clean(format) switch
    {
        "LP" => RecordFormat.LP,
        "EP" => RecordFormat.EP,
        "Single" => RecordFormat.Single,
        _ => null,
    };
}

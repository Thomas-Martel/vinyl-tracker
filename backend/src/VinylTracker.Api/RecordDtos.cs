using System.Text.Json;
using VinylTracker.Domain;

namespace VinylTracker.Api;

/// <summary>
/// Reads the body of <c>POST /api/records</c> (contracts/records-api.md). Property names match
/// case-insensitively; unknown properties are ignored; a missing property or <c>null</c> means no
/// value. A value of the wrong JSON type becomes a field error instead of failing the whole
/// request, so it is reported together with every other invalid field (FR-007).
/// </summary>
public static class CreateRecordRequest
{
    public static (RecordInput Input, Dictionary<string, string[]> Errors) Read(JsonElement body, TimeProvider clock)
    {
        var properties = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in body.EnumerateObject())
        {
            properties[property.Name] = property.Value;
        }

        var errors = new Dictionary<string, string[]>();
        var input = new RecordInput(
            Text("artist", "Artist"),
            Text("title", "Title"),
            Year(),
            Format(),
            Text("country", "Country"),
            Text("catalogNumber", "Catalog number"),
            Text("note", "Note"));
        return (input, errors);

        JsonElement? Value(string name) =>
            properties.TryGetValue(name, out var value) && value.ValueKind != JsonValueKind.Null
                ? value
                : null;

        string? Text(string name, string label)
        {
            if (Value(name) is not { } value)
            {
                return null;
            }

            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }

            errors[name] = [$"{label} must be text."];
            return null;
        }

        int? Year()
        {
            if (Value("year") is not { } value)
            {
                return null;
            }

            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var year))
            {
                return year;
            }

            // Not a whole number at all (e.g. "late 60s"): show the accepted range (spec edge cases).
            errors["year"] = [Record.YearRangeMessage(clock)];
            return null;
        }

        string? Format()
        {
            if (Value("format") is not { } value)
            {
                return null;
            }

            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }

            errors["format"] = [Record.FormatMessage];
            return null;
        }
    }
}

/// <summary>One record as returned by the API. Absent values are written as null, never omitted.</summary>
public sealed record RecordResponse(
    Guid Id,
    string Artist,
    string Title,
    int? Year,
    string? Format,
    string? Country,
    string? CatalogNumber,
    string? Note,
    DateTime AddedAt)
{
    public static RecordResponse From(Record record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new(
            record.Id,
            record.Artist,
            record.Title,
            record.Year,
            record.Format?.ToString(),
            record.Country,
            record.CatalogNumber,
            record.Note,
            record.AddedAt.UtcDateTime); // UTC DateTime serializes with a "Z" suffix, as in the contract
    }
}

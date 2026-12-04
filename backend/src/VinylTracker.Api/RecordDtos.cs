using VinylTracker.Domain;

namespace VinylTracker.Api;

/// <summary>Body of <c>POST /api/records</c> (contracts/records-api.md). Missing properties are null.</summary>
public sealed record CreateRecordRequest(
    string? Artist,
    string? Title,
    int? Year,
    string? Format,
    string? Country,
    string? CatalogNumber,
    string? Note)
{
    public RecordInput ToInput() => new(Artist, Title, Year, Format, Country, CatalogNumber, Note);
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

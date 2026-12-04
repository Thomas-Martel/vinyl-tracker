namespace VinylTracker.Domain;

/// <summary>Raw values a collector entered for a new record, before validation.</summary>
public sealed record RecordInput(
    string? Artist,
    string? Title,
    int? Year,
    string? Format,
    string? Country,
    string? CatalogNumber,
    string? Note);

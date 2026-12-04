using System.Diagnostics.CodeAnalysis;

namespace VinylTracker.Domain;

/// <summary>Physical format of a record. Serialized and stored by name.</summary>
public enum RecordFormat
{
    LP,
    EP,

    [SuppressMessage(
        "Naming",
        "CA1720:Identifier contains type name",
        Justification = "\"Single\" is the record format's name in the spec and the API contract.")]
    Single,
}

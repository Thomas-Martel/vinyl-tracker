namespace VinylTracker.Domain;

/// <summary>Either a valid record or every field error found, keyed by field name.</summary>
public sealed class ValidationResult
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors =
        new Dictionary<string, string[]>();

    private ValidationResult(Record? value, IReadOnlyDictionary<string, string[]> errors)
    {
        Value = value;
        Errors = errors;
    }

    public Record? Value { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsValid => Value is not null;

    public static ValidationResult Valid(Record value) => new(value, NoErrors);

    public static ValidationResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(null, errors);
}

using VinylTracker.Domain;

namespace VinylTracker.Application;

/// <summary>Adds one record to the collection, or reports every invalid field (FR-001 – FR-009).</summary>
public sealed class AddRecord(IRecordStore store, TimeProvider clock)
{
    /// <param name="input">The values that could be read.</param>
    /// <param name="inputErrors">
    /// Fields the caller could not read at all (e.g. a number where text belongs), keyed like
    /// <see cref="ValidationResult.Errors"/>. They replace the rule errors for the same fields, and
    /// any of them means nothing is saved, so every invalid field is reported together (FR-007).
    /// </param>
    /// <param name="cancellationToken">Cancels the save.</param>
    public async Task<ValidationResult> ExecuteAsync(
        RecordInput input,
        IReadOnlyDictionary<string, string[]> inputErrors,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(inputErrors);
        var result = Record.Create(input, clock);
        if (inputErrors.Count > 0)
        {
            var errors = new Dictionary<string, string[]>(inputErrors);
            foreach (var (field, messages) in result.Errors)
            {
                errors.TryAdd(field, messages);
            }

            return ValidationResult.Invalid(errors);
        }

        if (result.Value is { } record)
        {
            await store.AddAsync(record, cancellationToken);
        }

        return result;
    }
}

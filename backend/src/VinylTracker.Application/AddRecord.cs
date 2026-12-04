using VinylTracker.Domain;

namespace VinylTracker.Application;

/// <summary>Adds one record to the collection, or reports every invalid field (FR-001 – FR-009).</summary>
public sealed class AddRecord(IRecordStore store, TimeProvider clock)
{
    public async Task<ValidationResult> ExecuteAsync(RecordInput input, CancellationToken cancellationToken)
    {
        var result = Record.Create(input, clock);
        if (result.Value is { } record)
        {
            await store.AddAsync(record, cancellationToken);
        }

        return result;
    }
}

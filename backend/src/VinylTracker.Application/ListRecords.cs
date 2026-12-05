using VinylTracker.Domain;

namespace VinylTracker.Application;

/// <summary>The whole collection, most recently added first (FR-010, FR-011).</summary>
public sealed class ListRecords(IRecordStore store)
{
    public Task<IReadOnlyList<Record>> ExecuteAsync(CancellationToken cancellationToken) =>
        store.ListNewestFirstAsync(cancellationToken);
}

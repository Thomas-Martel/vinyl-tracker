using VinylTracker.Domain;

namespace VinylTracker.Application;

/// <summary>
/// Persistence port for records (data-model.md, "Application port"). The only boundary interface
/// in this feature: Application cannot reference Infrastructure (constitution, Principle I).
/// </summary>
public interface IRecordStore
{
    /// <summary>Persists one record.</summary>
    Task AddAsync(Record record, CancellationToken cancellationToken);

    /// <summary>All records, newest first: by AddedAt descending, then Id descending.</summary>
    Task<IReadOnlyList<Record>> ListNewestFirstAsync(CancellationToken cancellationToken);
}

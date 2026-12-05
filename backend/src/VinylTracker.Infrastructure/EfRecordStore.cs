using Microsoft.EntityFrameworkCore;
using VinylTracker.Application;
using VinylTracker.Domain;

namespace VinylTracker.Infrastructure;

/// <summary>Stores records in PostgreSQL through <see cref="VinylTrackerDbContext"/>.</summary>
internal sealed class EfRecordStore(VinylTrackerDbContext db) : IRecordStore
{
    public async Task AddAsync(Record record, CancellationToken cancellationToken)
    {
        db.Records.Add(record);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Record>> ListNewestFirstAsync(CancellationToken cancellationToken) =>
        await db.Records
            .AsNoTracking()
            .OrderByDescending(r => r.AddedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);
}

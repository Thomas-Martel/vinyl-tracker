using Microsoft.EntityFrameworkCore;
using VinylTracker.Domain;

namespace VinylTracker.Infrastructure;

public sealed class VinylTrackerDbContext(DbContextOptions<VinylTrackerDbContext> options)
    : DbContext(options)
{
    public DbSet<Record> Records => Set<Record>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new RecordConfiguration());
    }
}

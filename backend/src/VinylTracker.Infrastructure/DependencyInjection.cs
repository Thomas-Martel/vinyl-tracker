using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VinylTracker.Application;

namespace VinylTracker.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers PostgreSQL persistence for records.</summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<VinylTrackerDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IRecordStore, EfRecordStore>();

        return services;
    }
}

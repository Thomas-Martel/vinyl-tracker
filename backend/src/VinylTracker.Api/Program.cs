using Microsoft.EntityFrameworkCore;
using VinylTracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Records")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Records' is not set.");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// One API instance, so applying migrations at startup is safe (research.md R4).
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<VinylTrackerDbContext>().Database.MigrateAsync();
}

await app.RunAsync();

/// <summary>Entry point; public so integration tests can use <c>WebApplicationFactory&lt;Program&gt;</c>.</summary>
public partial class Program;

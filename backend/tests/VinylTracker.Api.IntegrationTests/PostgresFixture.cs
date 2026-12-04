using Npgsql;
using Testcontainers.PostgreSql;
using VinylTracker.Api.IntegrationTests;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

// Tests share one database and empty it before each test, so they must not run in parallel.
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace VinylTracker.Api.IntegrationTests;

/// <summary>
/// One throwaway PostgreSQL per test run (research.md R6), using the same image as
/// docker-compose.yml. Never touches the collector's data.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "postgres:18";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Empties the records table. Call after the API has started (it creates the table).</summary>
    public async Task ResetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("TRUNCATE records", connection);
        await command.ExecuteNonQueryAsync();
    }
}

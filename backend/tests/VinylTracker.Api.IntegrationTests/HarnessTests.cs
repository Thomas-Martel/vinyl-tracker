using Npgsql;

namespace VinylTracker.Api.IntegrationTests;

public class HarnessTests(PostgresFixture postgres)
{
    [Fact]
    public async Task StartingTheApiCreatesTheRecordsTable()
    {
        await using var factory = new ApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient(); // starts the host, which applies migrations

        await using var connection = new NpgsqlConnection(postgres.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT to_regclass('public.records') IS NOT NULL", connection);
        var exists = (bool?)await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);

        Assert.True(exists, "Expected the API to create the 'records' table at startup.");
    }
}

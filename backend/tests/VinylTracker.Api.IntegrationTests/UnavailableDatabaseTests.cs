using System.Net;
using System.Net.Http.Json;
using Testcontainers.PostgreSql;

namespace VinylTracker.Api.IntegrationTests;

/// <summary>
/// Contract cases 17–18: the database goes away after the API has started. Uses a dedicated
/// container, because the API applies migrations at startup and needs a database to start.
/// </summary>
public sealed class UnavailableDatabaseTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(PostgresFixture.Image).Build();
    private ApiFactory _factory = null!;
    private HttpClient _client = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(Ct);
        _factory = new ApiFactory(_container.GetConnectionString());
        _client = _factory.CreateClient(); // starts the host while the database is up
        await _container.StopAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _container.DisposeAsync();
    }

    // Case 17
    [Fact]
    public async Task PostReturns500ProblemDetailsWithoutExceptionDetails()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/records", new { artist = "Miles Davis", title = "Kind of Blue" }, Ct);

        await AssertInternalErrorAsync(response);
    }

    // Case 18
    [Fact]
    public async Task GetReturns500ProblemDetailsWithoutExceptionDetails()
    {
        var response = await _client.GetAsync(new Uri("/api/records", UriKind.Relative), Ct);

        await AssertInternalErrorAsync(response);
    }

    internal static async Task AssertInternalErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("\"status\":500", body, StringComparison.Ordinal);
        foreach (var leak in new[] { "Exception", "Npgsql", "   at ", "stackTrace", "detail" })
        {
            Assert.DoesNotContain(leak, body, StringComparison.OrdinalIgnoreCase);
        }
    }
}

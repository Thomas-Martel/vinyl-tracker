using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VinylTracker.Infrastructure;

namespace VinylTracker.Api.IntegrationTests;

/// <summary>
/// Base for endpoint tests: a fresh API per test on the shared test database (emptied first),
/// with the clock fixed at <see cref="Now"/> so the accepted year range is 1948–2027.
/// </summary>
public abstract class ApiTest(PostgresFixture postgres) : IAsyncLifetime
{
    protected static readonly DateTimeOffset Now = new(2026, 12, 3, 14, 5, 12, TimeSpan.Zero);

    protected PostgresFixture Postgres { get; } = postgres;

    protected FixedTimeProvider Clock { get; } = new(Now);

    protected ApiFactory Factory { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Factory = new ApiFactory(Postgres.ConnectionString, Clock);
        Client = Factory.CreateClient(); // starts the host, which applies migrations
        await Postgres.ResetAsync();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected Task<HttpResponseMessage> PostRecordAsync(object body) =>
        Client.PostAsJsonAsync("/api/records", body, Ct);

    protected Task<HttpResponseMessage> PostRawAsync(string body, string contentType = "application/json")
    {
        var content = new StringContent(body, Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return Client.PostAsync(new Uri("/api/records", UriKind.Relative), content, Ct);
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Ct);

    protected async Task<int> CountRecordsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VinylTrackerDbContext>().Records.CountAsync(Ct);
    }

    /// <summary>Asserts a problem-details response with exactly the given error keys.</summary>
    protected static async Task<JsonElement> AssertValidationProblemAsync(
        HttpResponseMessage response, params string[] fields)
    {
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await ReadJsonAsync(response);
        var errors = body.GetProperty("errors");
        Assert.Equal(fields.Order(), errors.EnumerateObject().Select(e => e.Name).Order());
        return errors;
    }
}

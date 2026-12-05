using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using VinylTracker.Application;
using VinylTracker.Domain;
using Record = VinylTracker.Domain.Record;

namespace VinylTracker.Api.IntegrationTests;

/// <summary>GET /api/records: contract cases 1–3 (contracts/records-api.md); case 18 is in UnavailableDatabaseTests.</summary>
public class GetRecordsTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private static Record NewRecord(RecordInput input, DateTimeOffset addedAt) =>
        Record.Create(input, new FixedTimeProvider(addedAt)).Value
        ?? throw new InvalidOperationException("Seed record is invalid.");

    private async Task SeedAsync(params Record[] records)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IRecordStore>();
        foreach (var record in records)
        {
            await store.AddAsync(record, Ct);
        }
    }

    private Task<HttpResponseMessage> GetRecordsAsync(HttpClient? client = null) =>
        (client ?? Client).GetAsync(new Uri("/api/records", UriKind.Relative), Ct);

    private static async Task<JsonElement[]> AssertListAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var body = await ReadJsonAsync(response);
        Assert.Equal(JsonValueKind.Array, body.ValueKind);
        return [.. body.EnumerateArray()];
    }

    // Case 1
    [Fact]
    public async Task EmptyCollectionReturnsAnEmptyArray()
    {
        var records = await AssertListAsync(await GetRecordsAsync());

        Assert.Empty(records);
    }

    // Case 2
    [Fact]
    public async Task RecordsAreListedNewestFirstWithEveryField()
    {
        var oldest = NewRecord(
            new RecordInput("Miles Davis", "Kind of Blue", 1959, "LP", "US", "CL 1355", "Original mono pressing"),
            Now.AddHours(-2));
        var newest = NewRecord(
            new RecordInput("Björk", "Debut", null, null, null, null, null),
            Now);
        var middle = NewRecord(
            new RecordInput("坂本龍一", "Ongaku", 1980, "Single", "Japan", "YMO-1", "Line one\nLine two"),
            Now.AddMinutes(-5));
        await SeedAsync(oldest, newest, middle);

        var records = await AssertListAsync(await GetRecordsAsync());

        Assert.Equal(
            [newest.Id, middle.Id, oldest.Id],
            records.Select(r => r.GetProperty("id").GetGuid()));

        var kindOfBlue = records[2];
        Assert.Equal("Miles Davis", kindOfBlue.GetProperty("artist").GetString());
        Assert.Equal("Kind of Blue", kindOfBlue.GetProperty("title").GetString());
        Assert.Equal(1959, kindOfBlue.GetProperty("year").GetInt32());
        Assert.Equal("LP", kindOfBlue.GetProperty("format").GetString());
        Assert.Equal("US", kindOfBlue.GetProperty("country").GetString());
        Assert.Equal("CL 1355", kindOfBlue.GetProperty("catalogNumber").GetString());
        Assert.Equal("Original mono pressing", kindOfBlue.GetProperty("note").GetString());
        Assert.Equal(Now.AddHours(-2), kindOfBlue.GetProperty("addedAt").GetDateTimeOffset());
        Assert.EndsWith("Z", kindOfBlue.GetProperty("addedAt").GetString(), StringComparison.Ordinal);

        Assert.Equal("Line one\nLine two", records[1].GetProperty("note").GetString());
        Assert.Equal("Single", records[1].GetProperty("format").GetString());

        foreach (var field in new[] { "year", "format", "country", "catalogNumber", "note" })
        {
            Assert.True(records[0].TryGetProperty(field, out var value), $"'{field}' is missing.");
            Assert.Equal(JsonValueKind.Null, value.ValueKind);
        }
    }

    [Fact]
    public async Task RecordsAddedAtTheSameMomentAreOrderedByIdDescending()
    {
        var first = NewRecord(new RecordInput("A", "First", null, null, null, null, null), Now);
        var second = NewRecord(new RecordInput("A", "Second", null, null, null, null, null), Now);
        await SeedAsync(first, second);

        var records = await AssertListAsync(await GetRecordsAsync());

        var expected = new[] { first.Id, second.Id }.OrderDescending();
        Assert.Equal(expected, records.Select(r => r.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task ARecordAddedThroughThePostIsListedFirst()
    {
        await SeedAsync(NewRecord(new RecordInput("A", "Older", null, null, null, null, null), Now.AddDays(-1)));
        var created = await PostRecordAsync(new { artist = "Miles Davis", title = "Kind of Blue" });
        var createdId = (await ReadJsonAsync(created)).GetProperty("id").GetGuid();

        var records = await AssertListAsync(await GetRecordsAsync());

        Assert.Equal(2, records.Length);
        Assert.Equal(createdId, records[0].GetProperty("id").GetGuid());
    }

    // Case 3
    [Fact]
    public async Task RecordsSurviveAnAppRestart()
    {
        var record = NewRecord(
            new RecordInput("Miles Davis", "Kind of Blue", 1959, "LP", "US", "CL 1355", "Mono"), Now);
        await SeedAsync(record);
        var before = (await ReadJsonAsync(await GetRecordsAsync())).GetRawText();

        await using var restarted = new ApiFactory(Postgres.ConnectionString, Clock);
        using var client = restarted.CreateClient();
        var after = await AssertListAsync(await GetRecordsAsync(client));

        Assert.Equal(record.Id, Assert.Single(after).GetProperty("id").GetGuid());
        Assert.Equal(before, (await ReadJsonAsync(await GetRecordsAsync(client))).GetRawText());
    }
}

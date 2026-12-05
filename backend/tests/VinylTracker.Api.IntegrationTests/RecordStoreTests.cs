using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VinylTracker.Application;
using VinylTracker.Domain;
using VinylTracker.Infrastructure;
using Record = VinylTracker.Domain.Record;

namespace VinylTracker.Api.IntegrationTests;

public class RecordStoreTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<ApiFactory> StartApiAsync()
    {
        var factory = new ApiFactory(postgres.ConnectionString);
        factory.CreateClient().Dispose(); // start the host so migrations run
        await postgres.ResetAsync();
        return factory;
    }

    private static Record NewRecord(string title, DateTimeOffset addedAt) =>
        Record.Create(
            new RecordInput("Artist", title, null, null, null, null, null),
            new FixedTimeProvider(addedAt)).Value!;

    private static async Task AddAsync(ApiFactory factory, params Record[] records)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IRecordStore>();
        foreach (var record in records)
        {
            await store.AddAsync(record, Ct);
        }
    }

    private static async Task<IReadOnlyList<Record>> ListAsync(ApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IRecordStore>().ListNewestFirstAsync(Ct);
    }

    [Fact]
    public async Task AddAsyncPersistsEveryField()
    {
        await using var factory = await StartApiAsync();
        var record = Record.Create(
            new RecordInput("Björk", "Debut", 1993, "LP", "UK", "TPLP 31", "Line one\nLine two"),
            new FixedTimeProvider(Noon)).Value!;

        await AddAsync(factory, record);

        await using var scope = factory.Services.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<VinylTrackerDbContext>()
            .Records.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(record.Id, stored.Id);
        Assert.Equal("Björk", stored.Artist);
        Assert.Equal("Debut", stored.Title);
        Assert.Equal(1993, stored.Year);
        Assert.Equal(RecordFormat.LP, stored.Format);
        Assert.Equal("UK", stored.Country);
        Assert.Equal("TPLP 31", stored.CatalogNumber);
        Assert.Equal("Line one\nLine two", stored.Note);
        Assert.Equal(Noon, stored.AddedAt);
    }

    [Fact]
    public async Task ListNewestFirstOrdersByAddedAtDescending()
    {
        await using var factory = await StartApiAsync();
        var oldest = NewRecord("Oldest", Noon);
        var newest = NewRecord("Newest", Noon.AddMinutes(2));
        var middle = NewRecord("Middle", Noon.AddMinutes(1));

        await AddAsync(factory, oldest, newest, middle);

        var titles = (await ListAsync(factory)).Select(r => r.Title);
        Assert.Equal(["Newest", "Middle", "Oldest"], titles);
    }

    [Fact]
    public async Task ListNewestFirstBreaksTimestampTiesByIdDescending()
    {
        await using var factory = await StartApiAsync();
        var records = Enumerable.Range(1, 5).Select(i => NewRecord($"Copy {i}", Noon)).ToArray();

        await AddAsync(factory, records);

        var expected = records.Select(r => r.Id).OrderDescending();
        Assert.Equal(expected, (await ListAsync(factory)).Select(r => r.Id));
    }

    [Fact]
    public async Task ListNewestFirstReturnsEmptyListForEmptyCollection()
    {
        await using var factory = await StartApiAsync();

        Assert.Empty(await ListAsync(factory));
    }
}

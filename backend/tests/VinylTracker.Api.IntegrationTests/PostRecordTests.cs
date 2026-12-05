using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VinylTracker.Domain;
using VinylTracker.Infrastructure;
using Record = VinylTracker.Domain.Record;

namespace VinylTracker.Api.IntegrationTests;

/// <summary>POST /api/records: contract cases 4–17 (contracts/records-api.md).</summary>
public class PostRecordTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private static readonly object KindOfBlue = new
    {
        artist = "Miles Davis",
        title = "Kind of Blue",
        year = 1959,
        format = "LP",
        country = "US",
        catalogNumber = "CL 1355",
        note = "Original mono pressing",
    };

    private async Task<List<Record>> StoredRecordsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VinylTrackerDbContext>()
            .Records.AsNoTracking().OrderBy(r => r.AddedAt).ThenBy(r => r.Id).ToListAsync(Ct);
    }

    private static async Task<JsonElement> AssertCreatedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        return await ReadJsonAsync(response);
    }

    // Case 4
    [Fact]
    public async Task AllFieldsValidReturns201AndSavesTheRecord()
    {
        var response = await PostRecordAsync(KindOfBlue);

        var body = await AssertCreatedAsync(response);
        Assert.Equal("Miles Davis", body.GetProperty("artist").GetString());
        Assert.Equal("Kind of Blue", body.GetProperty("title").GetString());
        Assert.Equal(1959, body.GetProperty("year").GetInt32());
        Assert.Equal("LP", body.GetProperty("format").GetString());
        Assert.Equal("US", body.GetProperty("country").GetString());
        Assert.Equal("CL 1355", body.GetProperty("catalogNumber").GetString());
        Assert.Equal("Original mono pressing", body.GetProperty("note").GetString());
        Assert.Equal(Now, body.GetProperty("addedAt").GetDateTimeOffset());
        var id = body.GetProperty("id").GetGuid();

        var stored = Assert.Single(await StoredRecordsAsync());
        Assert.Equal(id, stored.Id);
        Assert.Equal("Miles Davis", stored.Artist);
        Assert.Equal("Kind of Blue", stored.Title);
        Assert.Equal(1959, stored.Year);
        Assert.Equal(RecordFormat.LP, stored.Format);
        Assert.Equal("US", stored.Country);
        Assert.Equal("CL 1355", stored.CatalogNumber);
        Assert.Equal("Original mono pressing", stored.Note);
        Assert.Equal(Now, stored.AddedAt);
    }

    // Case 5
    [Fact]
    public async Task OnlyArtistAndTitleReturns201WithNullOptionalFields()
    {
        var response = await PostRecordAsync(new { artist = "Björk", title = "Debut" });

        var body = await AssertCreatedAsync(response);
        foreach (var field in new[] { "year", "format", "country", "catalogNumber", "note" })
        {
            Assert.True(body.TryGetProperty(field, out var value), $"'{field}' is missing from the body.");
            Assert.Equal(JsonValueKind.Null, value.ValueKind);
        }

        var stored = Assert.Single(await StoredRecordsAsync());
        Assert.Null(stored.Year);
        Assert.Null(stored.Format);
        Assert.Null(stored.Country);
        Assert.Null(stored.CatalogNumber);
        Assert.Null(stored.Note);
    }

    // Case 12
    [Fact]
    public async Task TextIsTrimmedAndBlankOptionalFieldsBecomeNull()
    {
        var response = await PostRecordAsync(new
        {
            artist = "  Miles Davis ",
            title = "\tKind of Blue  ",
            country = "   ",
            catalogNumber = "",
            note = " \n ",
        });

        var body = await AssertCreatedAsync(response);
        Assert.Equal("Miles Davis", body.GetProperty("artist").GetString());
        Assert.Equal("Kind of Blue", body.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("country").ValueKind);

        var stored = Assert.Single(await StoredRecordsAsync());
        Assert.Equal("Miles Davis", stored.Artist);
        Assert.Equal("Kind of Blue", stored.Title);
        Assert.Null(stored.Country);
        Assert.Null(stored.CatalogNumber);
        Assert.Null(stored.Note);
    }

    // Case 13
    [Fact]
    public async Task SameArtistAndTitleTwiceKeepsBothRecords()
    {
        var first = await PostRecordAsync(KindOfBlue);
        var second = await PostRecordAsync(KindOfBlue);

        var firstId = (await AssertCreatedAsync(first)).GetProperty("id").GetGuid();
        var secondId = (await AssertCreatedAsync(second)).GetProperty("id").GetGuid();
        Assert.NotEqual(firstId, secondId);

        var stored = await StoredRecordsAsync();
        Assert.Equal(2, stored.Count);
        Assert.All(stored, r => Assert.Equal(("Miles Davis", "Kind of Blue"), (r.Artist, r.Title)));
    }

    // Case 14
    [Fact]
    public async Task NonAsciiTextAndLineBreaksRoundTripExactly()
    {
        const string note = "First line\nSecond line\r\nThird — “quoted”";
        var response = await PostRecordAsync(new { artist = "坂本龍一", title = "Björk’s Début", note });

        var body = await AssertCreatedAsync(response);
        Assert.Equal("坂本龍一", body.GetProperty("artist").GetString());
        Assert.Equal("Björk’s Début", body.GetProperty("title").GetString());
        Assert.Equal(note, body.GetProperty("note").GetString());

        var stored = Assert.Single(await StoredRecordsAsync());
        Assert.Equal("坂本龍一", stored.Artist);
        Assert.Equal("Björk’s Début", stored.Title);
        Assert.Equal(note, stored.Note);
    }

    private async Task AssertNothingSavedAsync() => Assert.Equal(0, await CountRecordsAsync());

    // Case 6
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MissingOrBlankArtistReturns400(string? artist)
    {
        var response = await PostRecordAsync(new { artist, title = "Kind of Blue" });

        var errors = await AssertValidationProblemAsync(response, "artist");
        Assert.Equal(["Artist is required."], Messages(errors, "artist"));
        await AssertNothingSavedAsync();
    }

    // Case 7
    [Fact]
    public async Task MissingTitleReturns400()
    {
        var response = await PostRecordAsync(new { artist = "Miles Davis" });

        var errors = await AssertValidationProblemAsync(response, "title");
        Assert.Equal(["Title is required."], Messages(errors, "title"));
        await AssertNothingSavedAsync();
    }

    // Case 8
    [Fact]
    public async Task EveryInvalidFieldIsReportedTogether()
    {
        var response = await PostRecordAsync(new { year = 1820 });

        var errors = await AssertValidationProblemAsync(response, "artist", "title", "year");
        Assert.Equal(["Year must be between 1948 and 2027."], Messages(errors, "year"));
        await AssertNothingSavedAsync();
    }

    // Case 9: the fake clock is in 2026, so the accepted range is 1948–2027.
    [Theory]
    [InlineData(1948)]
    [InlineData(2027)]
    public async Task YearInRangeReturns201(int year)
    {
        var response = await PostRecordAsync(new { artist = "A", title = "T", year });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(year, Assert.Single(await StoredRecordsAsync()).Year);
    }

    [Theory]
    [InlineData(1947)]
    [InlineData(2028)]
    public async Task YearOutOfRangeReturns400(int year)
    {
        var response = await PostRecordAsync(new { artist = "A", title = "T", year });

        var errors = await AssertValidationProblemAsync(response, "year");
        Assert.Equal(["Year must be between 1948 and 2027."], Messages(errors, "year"));
        await AssertNothingSavedAsync();
    }

    // Case 10
    [Theory]
    [InlineData("LP", RecordFormat.LP)]
    [InlineData("EP", RecordFormat.EP)]
    [InlineData("Single", RecordFormat.Single)]
    public async Task KnownFormatReturns201(string format, RecordFormat expected)
    {
        var response = await PostRecordAsync(new { artist = "A", title = "T", format });

        var body = await AssertCreatedAsync(response);
        Assert.Equal(format, body.GetProperty("format").GetString());
        Assert.Equal(expected, Assert.Single(await StoredRecordsAsync()).Format);
    }

    [Theory]
    [InlineData("CD")]
    [InlineData("lp")]
    public async Task UnknownFormatReturns400(string format)
    {
        var response = await PostRecordAsync(new { artist = "A", title = "T", format });

        var errors = await AssertValidationProblemAsync(response, "format");
        Assert.Equal(["Format must be LP, EP or Single."], Messages(errors, "format"));
        await AssertNothingSavedAsync();
    }

    // Case 11
    public static TheoryData<string, int, string> TextLimits => new()
    {
        { "artist", 200, "Artist must be 200 characters or fewer." },
        { "title", 200, "Title must be 200 characters or fewer." },
        { "country", 100, "Country must be 100 characters or fewer." },
        { "catalogNumber", 50, "Catalog number must be 50 characters or fewer." },
        { "note", 2000, "Note must be 2,000 characters or fewer." },
    };

    [Theory]
    [MemberData(nameof(TextLimits))]
    public async Task TextAtItsLimitReturns201(string field, int limit, string message)
    {
        _ = message;
        var response = await PostRecordAsync(WithField(field, new string('x', limit)));

        var body = await AssertCreatedAsync(response);
        Assert.Equal(limit, body.GetProperty(field).GetString()!.Length);
        Assert.Single(await StoredRecordsAsync());
    }

    [Theory]
    [MemberData(nameof(TextLimits))]
    public async Task TextOverItsLimitReturns400(string field, int limit, string message)
    {
        var response = await PostRecordAsync(WithField(field, new string('x', limit + 1)));

        var errors = await AssertValidationProblemAsync(response, field);
        Assert.Equal([message], Messages(errors, field));
        await AssertNothingSavedAsync();
    }

    private static Dictionary<string, object?> WithField(string field, string value) =>
        new() { ["artist"] = "A", ["title"] = "T", [field] = value };

    private static string?[] Messages(JsonElement errors, string field) =>
        [.. errors.GetProperty(field).EnumerateArray().Select(m => m.GetString())];

    // Case 15
    [Fact]
    public async Task NonIntegerYearReturns400NamingYear()
    {
        var response = await PostRawAsync("""{"artist":"A","title":"T","year":"late 60s"}""");

        var errors = await AssertValidationProblemAsync(response, "year");
        Assert.Equal(["Year must be between 1948 and 2027."], Messages(errors, "year"));
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task InvalidJsonReturns400ProblemDetails()
    {
        var response = await PostRawAsync("""{"artist":"A","title":""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await ReadJsonAsync(response);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.False(body.TryGetProperty("errors", out _), "A syntax error names no field.");
        await AssertNothingSavedAsync();
    }

    // Case 16
    [Fact]
    public async Task PlainTextBodyReturns415ProblemDetails()
    {
        var response = await PostRawAsync("artist=A&title=T", "text/plain");

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(415, (await ReadJsonAsync(response)).GetProperty("status").GetInt32());
        await AssertNothingSavedAsync();
    }

    // Contract: "Unknown properties are ignored."
    [Fact]
    public async Task UnknownPropertiesAreIgnored()
    {
        var response = await PostRawAsync(
            """{"artist":"Miles Davis","title":"Kind of Blue","label":"Columbia","id":"x","addedAt":"1900-01-01"}""");

        var body = await AssertCreatedAsync(response);
        Assert.False(body.TryGetProperty("label", out _));
        Assert.Equal(Now, body.GetProperty("addedAt").GetDateTimeOffset());
        Assert.Equal("Kind of Blue", Assert.Single(await StoredRecordsAsync()).Title);
    }

    [Fact]
    public async Task ExplicitNullOptionalFieldsAreAccepted()
    {
        var response = await PostRawAsync(
            """{"artist":"A","title":"T","year":null,"format":null,"country":null,"catalogNumber":null,"note":null}""");

        await AssertCreatedAsync(response);
        Assert.Single(await StoredRecordsAsync());
    }

    // Wrong JSON types (contract case 15, data-model.md messages)
    [Theory]
    [InlineData("""{"artist":5,"title":"T"}""", "artist", "Artist must be text.")]
    [InlineData("""{"artist":"A","title":true}""", "title", "Title must be text.")]
    [InlineData("""{"artist":"A","title":"T","country":["US"]}""", "country", "Country must be text.")]
    [InlineData("""{"artist":"A","title":"T","catalogNumber":1355}""", "catalogNumber", "Catalog number must be text.")]
    [InlineData("""{"artist":"A","title":"T","note":{"text":"x"}}""", "note", "Note must be text.")]
    [InlineData("""{"artist":"A","title":"T","format":1}""", "format", "Format must be LP, EP or Single.")]
    [InlineData("""{"artist":"A","title":"T","year":"1959"}""", "year", "Year must be between 1948 and 2027.")]
    [InlineData("""{"artist":"A","title":"T","year":1959.5}""", "year", "Year must be between 1948 and 2027.")]
    [InlineData("""{"artist":"A","title":"T","year":99999999999}""", "year", "Year must be between 1948 and 2027.")]
    public async Task WrongTypedValueReturns400NamingTheField(string json, string field, string message)
    {
        var response = await PostRawAsync(json);

        var errors = await AssertValidationProblemAsync(response, field);
        Assert.Equal([message], Messages(errors, field));
        await AssertNothingSavedAsync();
    }

    // FR-007: a wrong-typed value must not hide the other invalid fields.
    [Fact]
    public async Task NonIntegerYearIsReportedTogetherWithOtherInvalidFields()
    {
        var response = await PostRawAsync("""{"artist":"   ","title":"T","year":"late 60s"}""");

        var errors = await AssertValidationProblemAsync(response, "artist", "year");
        Assert.Equal(["Artist is required."], Messages(errors, "artist"));
        Assert.Equal(["Year must be between 1948 and 2027."], Messages(errors, "year"));
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task WrongTypesAndRuleViolationsAreAllReportedTogether()
    {
        var response = await PostRawAsync(
            """{"artist":5,"title":"","year":1820,"format":7,"note":"ok"}""");

        var errors = await AssertValidationProblemAsync(response, "artist", "title", "year", "format");
        Assert.Equal(["Artist must be text."], Messages(errors, "artist"));
        Assert.Equal(["Title is required."], Messages(errors, "title"));
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task WrongTypedOptionalFieldOnAnOtherwiseValidRecordSavesNothing()
    {
        var response = await PostRawAsync("""{"artist":"Miles Davis","title":"Kind of Blue","note":5}""");

        await AssertValidationProblemAsync(response, "note");
        await AssertNothingSavedAsync();
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"Kind of Blue\"")]
    [InlineData("null")]
    public async Task BodyThatIsNotAnObjectReturns400ProblemDetails(string json)
    {
        var response = await PostRawAsync(json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(400, (await ReadJsonAsync(response)).GetProperty("status").GetInt32());
        await AssertNothingSavedAsync();
    }

    // Property names (contracts/records-api.md): matched case-insensitively; a repeated property keeps its last value.
    [Fact]
    public async Task PropertyNamesMatchCaseInsensitively()
    {
        var response = await PostRawAsync("""{"Artist":"Miles Davis","TITLE":"Kind of Blue","catalognumber":"CL 1355"}""");

        var body = await AssertCreatedAsync(response);
        Assert.Equal("Miles Davis", body.GetProperty("artist").GetString());
        Assert.Equal("Kind of Blue", body.GetProperty("title").GetString());
        Assert.Equal("CL 1355", Assert.Single(await StoredRecordsAsync()).CatalogNumber);
    }

    [Fact]
    public async Task ARepeatedPropertyKeepsItsLastValue()
    {
        var response = await PostRawAsync("""{"artist":"First","title":"T","Artist":"Last"}""");

        var body = await AssertCreatedAsync(response);
        Assert.Equal("Last", body.GetProperty("artist").GetString());
    }
}

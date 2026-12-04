namespace VinylTracker.Domain.Tests;

public class RecordValidationTests
{
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));

    private static RecordInput Valid() => new("Miles Davis", "Kind of Blue", null, null, null, null, null);

    private static ValidationResult Create(RecordInput input) => Record.Create(input, Clock);

    private static void AssertSingleError(ValidationResult result, string field, string message)
    {
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        var error = Assert.Single(result.Errors);
        Assert.Equal(field, error.Key);
        Assert.Equal([message], error.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ArtistIsRequired(string? artist)
    {
        AssertSingleError(Create(Valid() with { Artist = artist }), "artist", "Artist is required.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\t \n")]
    public void TitleIsRequired(string? title)
    {
        AssertSingleError(Create(Valid() with { Title = title }), "title", "Title is required.");
    }

    private static RecordInput WithField(string field, string value) => field switch
    {
        "artist" => Valid() with { Artist = value },
        "title" => Valid() with { Title = value },
        "country" => Valid() with { Country = value },
        "catalogNumber" => Valid() with { CatalogNumber = value },
        "note" => Valid() with { Note = value },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
    };

    [Theory]
    [InlineData("artist", 200)]
    [InlineData("title", 200)]
    [InlineData("country", 100)]
    [InlineData("catalogNumber", 50)]
    [InlineData("note", 2000)]
    public void TextAtItsLimitIsAccepted(string field, int limit)
    {
        Assert.True(Create(WithField(field, new string('x', limit))).IsValid);
    }

    [Theory]
    [InlineData("artist", 200, "Artist must be 200 characters or fewer.")]
    [InlineData("title", 200, "Title must be 200 characters or fewer.")]
    [InlineData("country", 100, "Country must be 100 characters or fewer.")]
    [InlineData("catalogNumber", 50, "Catalog number must be 50 characters or fewer.")]
    [InlineData("note", 2000, "Note must be 2,000 characters or fewer.")]
    public void TextOverItsLimitIsRejected(string field, int limit, string message)
    {
        AssertSingleError(Create(WithField(field, new string('x', limit + 1))), field, message);
    }

    [Fact]
    public void LimitIsCheckedAfterTrimming()
    {
        Assert.True(Create(Valid() with { Artist = $"  {new string('x', 200)}  " }).IsValid);
    }

    // The clock is in 2026, so the accepted range is 1948 through 2027.
    [Theory]
    [InlineData(1948)]
    [InlineData(1959)]
    [InlineData(2026)]
    [InlineData(2027)]
    public void YearInRangeIsAccepted(int year)
    {
        var result = Create(Valid() with { Year = year });

        Assert.True(result.IsValid);
        Assert.Equal(year, result.Value!.Year);
    }

    [Theory]
    [InlineData(1947)]
    [InlineData(1820)]
    [InlineData(2028)]
    [InlineData(0)]
    [InlineData(-1)]
    public void YearOutOfRangeIsRejected(int year)
    {
        AssertSingleError(Create(Valid() with { Year = year }), "year", "Year must be between 1948 and 2027.");
    }

    [Fact]
    public void YearUpperBoundFollowsTheClock()
    {
        var in2030 = new FixedTimeProvider(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero));

        Assert.True(Record.Create(Valid() with { Year = 2031 }, in2030).IsValid);
        Assert.False(Record.Create(Valid() with { Year = 2032 }, in2030).IsValid);
    }

    [Theory]
    [InlineData("LP", RecordFormat.LP)]
    [InlineData("EP", RecordFormat.EP)]
    [InlineData("Single", RecordFormat.Single)]
    public void KnownFormatIsAccepted(string format, RecordFormat expected)
    {
        var result = Create(Valid() with { Format = format });

        Assert.True(result.IsValid);
        Assert.Equal(expected, result.Value!.Format);
    }

    [Theory]
    [InlineData("CD")]
    [InlineData("lp")]
    [InlineData("single")]
    [InlineData("0")]
    [InlineData("LP ")]
    public void UnknownFormatIsRejected(string format)
    {
        AssertSingleError(Create(Valid() with { Format = format }), "format", "Format must be LP, EP or Single.");
    }

    [Fact]
    public void ReportsEveryInvalidFieldTogether()
    {
        var result = Create(new RecordInput(
            Artist: "  ",
            Title: null,
            Year: 1820,
            Format: "CD",
            Country: new string('x', 101),
            CatalogNumber: new string('x', 51),
            Note: new string('x', 2001)));

        Assert.False(result.IsValid);
        Assert.Equal(
            ["artist", "catalogNumber", "country", "format", "note", "title", "year"],
            result.Errors.Keys.Order());
    }

    [Fact]
    public void YearRangeMessageIsAvailableForInputThatIsNotAWholeNumber() =>
        Assert.Equal("Year must be between 1948 and 2027.", Record.YearRangeMessage(Clock));
}

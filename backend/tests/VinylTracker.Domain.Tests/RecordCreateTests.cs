namespace VinylTracker.Domain.Tests;

public class RecordCreateTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 14, 5, 12, TimeSpan.Zero);
    private static readonly FixedTimeProvider Clock = new(Now);

    private static RecordInput FullInput() => new(
        Artist: "Miles Davis",
        Title: "Kind of Blue",
        Year: 1959,
        Format: "LP",
        Country: "US",
        CatalogNumber: "CL 1355",
        Note: "Original mono pressing");

    private static Record CreateValid(RecordInput input)
    {
        var result = Record.Create(input, Clock);
        Assert.True(result.IsValid, string.Join("; ", result.Errors.SelectMany(e => e.Value)));
        return result.Value!;
    }

    [Fact]
    public void KeepsEveryFieldGiven()
    {
        var record = CreateValid(FullInput());

        Assert.Equal("Miles Davis", record.Artist);
        Assert.Equal("Kind of Blue", record.Title);
        Assert.Equal(1959, record.Year);
        Assert.Equal(RecordFormat.LP, record.Format);
        Assert.Equal("US", record.Country);
        Assert.Equal("CL 1355", record.CatalogNumber);
        Assert.Equal("Original mono pressing", record.Note);
    }

    [Fact]
    public void TrimsTextFields()
    {
        var record = CreateValid(new RecordInput(
            Artist: "  Miles Davis ",
            Title: "\tKind of Blue  ",
            Year: null,
            Format: null,
            Country: " US ",
            CatalogNumber: " CL 1355 ",
            Note: "  First line\nSecond line \n"));

        Assert.Equal("Miles Davis", record.Artist);
        Assert.Equal("Kind of Blue", record.Title);
        Assert.Equal("US", record.Country);
        Assert.Equal("CL 1355", record.CatalogNumber);
        Assert.Equal("First line\nSecond line", record.Note);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TurnsBlankOptionalTextIntoNull(string? blank)
    {
        var record = CreateValid(new RecordInput("Björk", "Debut", null, null, blank, blank, blank));

        Assert.Null(record.Year);
        Assert.Null(record.Format);
        Assert.Null(record.Country);
        Assert.Null(record.CatalogNumber);
        Assert.Null(record.Note);
    }

    [Fact]
    public void StampsAddedAtFromTheClock()
    {
        var record = CreateValid(FullInput());

        Assert.Equal(Now, record.AddedAt);
    }

    [Fact]
    public void GeneratesAVersion7Id()
    {
        var first = CreateValid(FullInput());
        var second = CreateValid(FullInput());

        Assert.Equal(7, first.Id.Version);
        Assert.NotEqual(first.Id, second.Id);
    }
}

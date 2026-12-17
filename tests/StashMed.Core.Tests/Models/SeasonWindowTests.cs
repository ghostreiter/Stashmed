using StashMed.Core.Models;

namespace StashMed.Core.Tests.Models;

public sealed class SeasonWindowTests
{
    private static readonly SeasonWindow Spring = new(3, 1, 5, 31);
    private static readonly SeasonWindow Winter = new(10, 1, 3, 31);

    [Theory]
    [InlineData(2026, 3, 1, true)]
    [InlineData(2026, 4, 15, true)]
    [InlineData(2026, 5, 31, true)]
    [InlineData(2026, 2, 28, false)]
    [InlineData(2026, 6, 1, false)]
    public void Contains_WindowWithinOneYear_IncludesBothEnds(int year, int month, int day, bool expected)
    {
        Assert.Equal(expected, Spring.Contains(new DateOnly(year, month, day)));
    }

    [Theory]
    [InlineData(2026, 10, 1, true)]
    [InlineData(2026, 12, 31, true)]
    [InlineData(2027, 1, 1, true)]
    [InlineData(2027, 3, 31, true)]
    [InlineData(2027, 4, 1, false)]
    [InlineData(2026, 9, 30, false)]
    [InlineData(2026, 7, 4, false)]
    public void Contains_WindowWrappingNewYear_SpansTheTurnOfTheYear(int year, int month, int day, bool expected)
    {
        Assert.True(Winter.WrapsNewYear);
        Assert.Equal(expected, Winter.Contains(new DateOnly(year, month, day)));
    }

    [Fact]
    public void Contains_SingleDayWindow_MatchesOnlyThatDay()
    {
        SeasonWindow window = new(7, 4, 7, 4);

        Assert.True(window.Contains(new DateOnly(2026, 7, 4)));
        Assert.False(window.Contains(new DateOnly(2026, 7, 5)));
    }

    [Fact]
    public void Constructor_February29_IsAccepted()
    {
        SeasonWindow window = new(2, 29, 3, 1);

        Assert.True(window.Contains(new DateOnly(2028, 2, 29)));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(13, 1)]
    [InlineData(4, 31)]
    [InlineData(2, 30)]
    public void Constructor_DayThatDoesNotExist_Throws(int month, int day)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeasonWindow(month, day, 12, 31));
    }

    [Fact]
    public void FromColumns_AnyColumnMissing_ReturnsNoWindow()
    {
        Assert.Null(SeasonWindow.FromColumns(3, 1, null, 31));
        Assert.Null(SeasonWindow.FromColumns(3, 40, 5, 31));
        Assert.Equal(Spring, SeasonWindow.FromColumns(3, 1, 5, 31));
    }
}

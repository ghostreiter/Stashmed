using StashMed.Core.Models;
using StashMed.Core.Tests.Support;

namespace StashMed.Core.Tests.Models;

public sealed class CheckIntervalTests
{
    [Fact]
    public void AddTo_EachUnit_AdvancesByCalendarAmount()
    {
        DateTime start = Dates.Day(2026, 1, 31);

        Assert.Equal(Dates.Day(2026, 2, 10), new CheckInterval(10, IntervalUnit.Days).AddTo(start));
        Assert.Equal(Dates.Day(2026, 2, 14), new CheckInterval(2, IntervalUnit.Weeks).AddTo(start));
        Assert.Equal(Dates.Day(2026, 4, 30), new CheckInterval(3, IntervalUnit.Months).AddTo(start));
    }

    [Fact]
    public void Constructor_ZeroCount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckInterval(0, IntervalUnit.Days));
    }

    [Fact]
    public void FromColumns_HalfSetPair_ReturnsNoInterval()
    {
        Assert.Null(CheckInterval.FromColumns(3, null));
        Assert.Null(CheckInterval.FromColumns(null, IntervalUnit.Months));
        Assert.Null(CheckInterval.FromColumns(0, IntervalUnit.Months));
        Assert.Equal(new CheckInterval(3, IntervalUnit.Months), CheckInterval.FromColumns(3, IntervalUnit.Months));
    }

    [Fact]
    public void Property_SetToNull_ClearsBothColumns()
    {
        Stash stash = new() { CheckInterval = new CheckInterval(1, IntervalUnit.Weeks) };

        stash.CheckInterval = null;

        Assert.Null(stash.CheckIntervalCount);
        Assert.Null(stash.CheckIntervalUnit);
    }
}

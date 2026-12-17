using StashMed.Core.Models;
using StashMed.Core.Services;
using StashMed.Core.Tests.Support;

namespace StashMed.Core.Tests.Services;

public sealed class CheckScheduleTests
{
    [Fact]
    public void EffectiveInterval_RowWithOverride_UsesTheOverride()
    {
        Stash stash = new() { CheckInterval = new CheckInterval(3, IntervalUnit.Months) };
        Stock stock = new() { CheckIntervalOverride = new CheckInterval(2, IntervalUnit.Weeks) };

        Assert.Equal(new CheckInterval(2, IntervalUnit.Weeks), CheckSchedule.EffectiveInterval(stock, stash));
    }

    [Fact]
    public void EffectiveInterval_RowWithoutOverride_FollowsTheStash()
    {
        Stash stash = new() { CheckInterval = new CheckInterval(3, IntervalUnit.Months) };
        Stock stock = new();

        Assert.Equal(new CheckInterval(3, IntervalUnit.Months), CheckSchedule.EffectiveInterval(stock, stash));
    }

    [Fact]
    public void EffectiveInterval_StashDefaultChanged_ReachesRowsWithoutOverride()
    {
        Item item = new();
        Stash stash = new() { CheckInterval = new CheckInterval(3, IntervalUnit.Months) };
        Stock stock = Stock.CreateFrom(item, stash);

        stash.CheckInterval = new CheckInterval(1, IntervalUnit.Months);

        Assert.Equal(new CheckInterval(1, IntervalUnit.Months), CheckSchedule.EffectiveInterval(stock, stash));
    }

    [Fact]
    public void EffectiveInterval_ItemDefault_WinsOverStashThroughTheCopiedOverride()
    {
        Item item = new() { DefaultCheckInterval = new CheckInterval(1, IntervalUnit.Weeks) };
        Stash stash = new() { CheckInterval = new CheckInterval(3, IntervalUnit.Months) };
        Stock stock = Stock.CreateFrom(item, stash);

        Assert.Equal(new CheckInterval(1, IntervalUnit.Weeks), CheckSchedule.EffectiveInterval(stock, stash));
    }

    [Fact]
    public void NextDueUtc_NeverChecked_CountsFromCreation()
    {
        Stash stash = new()
        {
            CreatedUtc = Dates.Day(2026, 1, 1),
            CheckInterval = new CheckInterval(3, IntervalUnit.Months),
        };

        Assert.Equal(Dates.Day(2026, 4, 1), CheckSchedule.NextDueUtc(stash));

        stash.LastCheckedUtc = Dates.Day(2026, 2, 1);
        Assert.Equal(Dates.Day(2026, 5, 1), CheckSchedule.NextDueUtc(stash));
    }

    [Fact]
    public void NextOwnDueUtc_RowFollowingStash_IsNull()
    {
        Assert.Null(CheckSchedule.NextOwnDueUtc(new Stock { CreatedUtc = Dates.Day(2026, 1, 1) }));
    }
}

using StashMed.Core.Models;
using StashMed.Core.Tests.Support;

namespace StashMed.Core.Tests.Models;

public sealed class StockTests
{
    [Fact]
    public void EffectiveExpiration_SealedRow_IsThePrintedDate()
    {
        Stock stock = new()
        {
            ExpirationDate = Dates.Day(2027, 6, 30),
            OpenedDate = Dates.Day(2026, 1, 1),
            DaysValidAfterOpening = 30,
        };

        Assert.Equal(new DateOnly(2027, 6, 30), stock.EffectiveExpiration);
    }

    [Fact]
    public void EffectiveExpiration_OpenedWindowEndsFirst_IsOpenedPlusWindow()
    {
        Stock stock = new()
        {
            SealState = SealState.Opened,
            ExpirationDate = Dates.Day(2027, 6, 30),
            OpenedDate = Dates.Day(2026, 3, 1),
            DaysValidAfterOpening = 28,
        };

        Assert.Equal(new DateOnly(2026, 3, 29), stock.EffectiveExpiration);
    }

    [Fact]
    public void EffectiveExpiration_PrintedDateEndsFirst_IsPrintedDate()
    {
        Stock stock = new()
        {
            SealState = SealState.Opened,
            ExpirationDate = Dates.Day(2026, 3, 10),
            OpenedDate = Dates.Day(2026, 3, 1),
            DaysValidAfterOpening = 28,
        };

        Assert.Equal(new DateOnly(2026, 3, 10), stock.EffectiveExpiration);
    }

    [Fact]
    public void EffectiveExpiration_OpenedWithoutPrintedDate_IsOpenedPlusWindow()
    {
        Stock stock = new()
        {
            SealState = SealState.Opened,
            OpenedDate = Dates.Day(2026, 3, 1),
            DaysValidAfterOpening = 10,
        };

        Assert.Equal(new DateOnly(2026, 3, 11), stock.EffectiveExpiration);
    }

    [Fact]
    public void EffectiveExpiration_OpenedWithUnknownWindow_IsPrintedDate()
    {
        Stock stock = new()
        {
            SealState = SealState.Opened,
            ExpirationDate = Dates.Day(2027, 1, 1),
            OpenedDate = Dates.Day(2026, 3, 1),
        };

        Assert.Equal(new DateOnly(2027, 1, 1), stock.EffectiveExpiration);
    }

    [Fact]
    public void EffectiveExpiration_NoDates_IsNull()
    {
        Assert.Null(new Stock().EffectiveExpiration);
    }

    [Fact]
    public void MarkOpened_SealedRow_StampsToday()
    {
        Stock stock = new();

        stock.MarkOpened(new DateOnly(2026, 12, 17));

        Assert.Equal(SealState.Opened, stock.SealState);
        Assert.Equal(Dates.Day(2026, 12, 17).Date, stock.OpenedDate);
    }

    [Fact]
    public void MarkOpened_AlreadyOpened_KeepsTheOriginalDate()
    {
        Stock stock = new() { SealState = SealState.Opened, OpenedDate = Dates.Day(2026, 1, 5) };

        stock.MarkOpened(new DateOnly(2026, 12, 17));

        Assert.Equal(Dates.Day(2026, 1, 5), stock.OpenedDate);
    }

    [Fact]
    public void CreateFrom_ItemWithDefaults_CopiesThemIntoTheNewRow()
    {
        Item item = new()
        {
            Id = 7,
            DefaultUnit = @"tablets",
            DefaultLowStockThreshold = 10,
            DefaultDaysValidAfterOpening = 90,
            DefaultCheckInterval = new CheckInterval(2, IntervalUnit.Weeks),
        };
        Stash stash = new() { Id = 3, CheckInterval = new CheckInterval(3, IntervalUnit.Months) };

        Stock stock = Stock.CreateFrom(item, stash);

        Assert.Equal(7, stock.ItemId);
        Assert.Equal(3, stock.StashId);
        Assert.Equal(@"tablets", stock.Unit);
        Assert.Equal(10, stock.LowStockThreshold);
        Assert.Equal(90, stock.DaysValidAfterOpening);
        Assert.Equal(new CheckInterval(2, IntervalUnit.Weeks), stock.CheckIntervalOverride);
    }

    [Fact]
    public void CreateFrom_ItemWithoutInterval_LeavesTheRowFollowingTheStash()
    {
        Item item = new() { Id = 7 };
        Stash stash = new() { Id = 3, CheckInterval = new CheckInterval(3, IntervalUnit.Months) };

        Stock stock = Stock.CreateFrom(item, stash);

        Assert.Null(stock.CheckIntervalOverride);
        Assert.Null(stock.CheckIntervalCount);
    }
}

using StashMed.Core.Models;
using StashMed.Core.Services;
using StashMed.Core.Tests.Support;

namespace StashMed.Core.Tests.Services;

public sealed class AlertBuilderTests
{
    private static readonly DateOnly Today = new(2026, 7, 1);
    private static readonly DateTime NowUtc = Dates.Day(2026, 7, 1).AddHours(12);

    private static int s_nextStockId = 100;

    private readonly Stash _car = new() { Id = 1, Name = @"Car", CreatedUtc = NowUtc };
    private readonly Item _ibuprofen = new() { Id = 10, Name = @"Ibuprofen" };

    [Fact]
    public void Build_PastEffectiveExpiration_IsOverdueExpired()
    {
        Stock stock = StockIn(_car, expires: Today.AddDays(-1));

        Alert alert = Assert.Single(Build(stock).All);

        Assert.Equal(AlertUrgency.Overdue, alert.Urgency);
        Assert.Equal(AlertKind.Expired, alert.Kind);
        Assert.Equal(stock.Id, alert.StockId);
        Assert.Equal(@"Car", alert.StashName);
    }

    [Fact]
    public void Build_ExpiringToday_IsDueSoonNotExpired()
    {
        Alert alert = Assert.Single(Build(StockIn(_car, expires: Today)).All);

        Assert.Equal(AlertKind.ExpiringSoon, alert.Kind);
    }

    [Fact]
    public void Build_ExpiringInsideAndOutsideWindow_OnlyInsideAlerts()
    {
        AlertSettings settings = new(IsExpiringSoonEnabled: true, ExpiringSoonDays: 14);

        Assert.Single(Build(settings, StockIn(_car, expires: Today.AddDays(14))).All);
        Assert.Empty(Build(settings, StockIn(_car, expires: Today.AddDays(15))).All);
    }

    [Fact]
    public void Build_ExpiringSoonDisabled_StillReportsExpired()
    {
        AlertSettings off = new(IsExpiringSoonEnabled: false, ExpiringSoonDays: 30);

        Assert.Empty(Build(off, StockIn(_car, expires: Today.AddDays(3))).All);
        Assert.Single(Build(off, StockIn(_car, expires: Today.AddDays(-3))).All);
    }

    [Fact]
    public void Build_HiddenOrDormantStash_RaisesNothing()
    {
        Stash hidden = new() { Id = 2, Name = @"Old bag", Status = StashStatus.Hidden, CreatedUtc = NowUtc };
        Stash dormant = new() { Id = 3, Name = @"Ski bag", Window = new SeasonWindow(11, 1, 3, 31), CreatedUtc = NowUtc };
        hidden.CheckInterval = new CheckInterval(1, IntervalUnit.Days);
        dormant.CheckInterval = new CheckInterval(1, IntervalUnit.Days);

        AlertList alerts = Build(
            [hidden, dormant],
            [_ibuprofen],
            [StockIn(hidden, expires: Today.AddDays(-5)), StockIn(dormant, expires: Today.AddDays(-5))]);

        Assert.Empty(alerts.All);
    }

    [Fact]
    public void Build_HiddenOrOutOfSeasonItem_RaisesNothing()
    {
        Item hidden = new() { Id = 11, Name = @"Old cream", IsHidden = true };
        Item allergy = new() { Id = 12, Name = @"Antihistamine", Season = new SeasonWindow(3, 1, 5, 31) };

        AlertList alerts = Build(
            [_car],
            [hidden, allergy],
            [StockIn(_car, hidden, expires: Today.AddDays(-5)), StockIn(_car, allergy, expires: Today.AddDays(-5))]);

        Assert.Empty(alerts.All);
    }

    [Fact]
    public void Build_TwoBottlesTogetherAboveThreshold_IsNotLow()
    {
        Stock nearlyEmpty = StockIn(_car, quantity: 2, threshold: 10);
        Stock full = StockIn(_car, quantity: 100, threshold: 10);

        Assert.Empty(Build(nearlyEmpty, full).All);
    }

    [Fact]
    public void Build_TotalAtThreshold_IsLowStockWithTheTotal()
    {
        Stock first = StockIn(_car, quantity: 4, threshold: 10);
        Stock second = StockIn(_car, quantity: 6, threshold: null);

        Alert alert = Assert.Single(Build(first, second).All);

        Assert.Equal(AlertUrgency.LowStock, alert.Urgency);
        Assert.Equal(10, alert.Quantity);
        Assert.Equal(_ibuprofen.Id, alert.ItemId);
    }

    [Fact]
    public void Build_DifferentUnits_AreJudgedSeparately()
    {
        Stock tablets = StockIn(_car, quantity: 3, threshold: 5, unit: @"tablets");
        Stock boxes = StockIn(_car, quantity: 3, threshold: 2, unit: @"boxes");

        Alert alert = Assert.Single(Build(tablets, boxes).All);

        Assert.Equal(3, alert.Quantity);
    }

    [Fact]
    public void Build_StashCheckPastDue_IsOverdue()
    {
        _car.CheckInterval = new CheckInterval(3, IntervalUnit.Months);
        _car.LastCheckedUtc = NowUtc.AddMonths(-4);

        Alert alert = Assert.Single(Build().All);

        Assert.Equal(AlertKind.StashCheckDue, alert.Kind);
        Assert.Equal(AlertUrgency.Overdue, alert.Urgency);
        Assert.Null(alert.ItemId);
    }

    [Fact]
    public void Build_StashCheckWithinAWeek_IsDueSoon()
    {
        _car.CheckInterval = new CheckInterval(30, IntervalUnit.Days);
        _car.LastCheckedUtc = NowUtc.AddDays(-25);

        Alert alert = Assert.Single(Build().All);

        Assert.Equal(AlertUrgency.DueSoon, alert.Urgency);
    }

    [Fact]
    public void Build_RowsFollowingTheStashInterval_DoNotRepeatTheStashCheck()
    {
        _car.CheckInterval = new CheckInterval(1, IntervalUnit.Days);
        _car.LastCheckedUtc = NowUtc.AddDays(-2);

        AlertList alerts = Build(StockIn(_car), StockIn(_car));

        Alert alert = Assert.Single(alerts.All);
        Assert.Equal(AlertKind.StashCheckDue, alert.Kind);
    }

    [Fact]
    public void Build_RowWithOwnIntervalPastDue_RaisesItsOwnCheck()
    {
        Stock stock = StockIn(_car);
        stock.CheckIntervalOverride = new CheckInterval(1, IntervalUnit.Weeks);
        stock.LastCheckedUtc = NowUtc.AddDays(-8);

        Alert alert = Assert.Single(Build(stock).All);

        Assert.Equal(AlertKind.StockCheckDue, alert.Kind);
        Assert.Equal(AlertUrgency.Overdue, alert.Urgency);
    }

    [Fact]
    public void CountForStash_MatchesTheAlertsOfThatStash()
    {
        Stash office = new() { Id = 5, Name = @"Office", CreatedUtc = NowUtc };

        AlertList alerts = Build(
            [_car, office],
            [_ibuprofen],
            [StockIn(_car, expires: Today.AddDays(-1)), StockIn(_car, expires: Today), StockIn(office, expires: Today)]);

        Assert.Equal(3, alerts.Count);
        Assert.Equal(2, alerts.CountForStash(_car.Id));
        Assert.Equal(1, alerts.CountForStash(office.Id));
        Assert.Equal(AlertUrgency.Overdue, alerts.All[0].Urgency);
    }

    private AlertList Build(params Stock[] stocks) => Build(AlertSettings.Default, stocks);

    private AlertList Build(AlertSettings settings, params Stock[] stocks) =>
        AlertBuilder.Build(new AlertSnapshot([_car], [_ibuprofen], stocks), settings, NowUtc, Today);

    private static AlertList Build(Stash[] stashes, Item[] items, Stock[] stocks) =>
        AlertBuilder.Build(new AlertSnapshot(stashes, items, stocks), AlertSettings.Default, NowUtc, Today);

    private Stock StockIn(
        Stash stash,
        Item? item = null,
        DateOnly? expires = null,
        int quantity = 50,
        int? threshold = null,
        string unit = @"tablets") =>
        new()
        {
            Id = Interlocked.Increment(ref s_nextStockId),
            StashId = stash.Id,
            ItemId = (item ?? _ibuprofen).Id,
            Quantity = quantity,
            Unit = unit,
            LowStockThreshold = threshold,
            ExpirationDate = expires?.ToDateTime(TimeOnly.MinValue),
            CreatedUtc = NowUtc,
        };
}

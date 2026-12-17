using StashMed.Core.Models;

namespace StashMed.Core.Services;

/// <summary>
/// The alert rules. Pure: given the data, the settings and the clock it returns the same list every time.
/// Hidden and dormant stashes and items produce nothing.
/// </summary>
public static class AlertBuilder
{
    /// <summary>Builds the current alert list.</summary>
    /// <param name="snapshot">Stashes, items and stock.</param>
    /// <param name="settings">The user's alert preferences.</param>
    /// <param name="nowUtc">The current time, for check intervals.</param>
    /// <param name="today">The user's local date, for expirations and seasons.</param>
    public static AlertList Build(AlertSnapshot snapshot, AlertSettings settings, DateTime nowUtc, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(settings);

        Dictionary<int, Stash> liveStashes = snapshot.Stashes
            .Where(stash => stash.VisibilityOn(today) == StashVisibility.Live)
            .ToDictionary(stash => stash.Id);
        Dictionary<int, Item> liveItems = snapshot.Items
            .Where(item => item.IsLiveOn(today))
            .ToDictionary(item => item.Id);
        List<LiveStock> liveStocks = [.. snapshot.Stocks
            .Where(stock => liveStashes.ContainsKey(stock.StashId) && liveItems.ContainsKey(stock.ItemId))
            .Select(stock => new LiveStock(stock, liveStashes[stock.StashId], liveItems[stock.ItemId]))];

        List<Alert> alerts = [];
        alerts.AddRange(liveStocks.Select(live => ExpirationAlert(live, settings, today)).OfType<Alert>());
        alerts.AddRange(liveStashes.Values.Select(stash => StashCheckAlert(stash, nowUtc)).OfType<Alert>());
        alerts.AddRange(liveStocks.Select(live => StockCheckAlert(live, nowUtc)).OfType<Alert>());
        alerts.AddRange(LowStockAlerts(liveStocks));
        return new AlertList(alerts);
    }

    private static Alert? ExpirationAlert(LiveStock live, AlertSettings settings, DateOnly today)
    {
        if (live.Stock.EffectiveExpiration is not { } expires)
        {
            return null;
        }

        if (expires < today)
        {
            return ForStock(live, AlertUrgency.Overdue, AlertKind.Expired, expires);
        }

        bool isExpiringSoon = settings.IsExpiringSoonEnabled && expires <= today.AddDays(settings.ExpiringSoonDays);
        return isExpiringSoon ? ForStock(live, AlertUrgency.DueSoon, AlertKind.ExpiringSoon, expires) : null;
    }

    private static Alert? StashCheckAlert(Stash stash, DateTime nowUtc)
    {
        DateTime? dueUtc = CheckSchedule.NextDueUtc(stash);

        if (CheckUrgency(dueUtc, nowUtc) is not { } urgency)
        {
            return null;
        }

        return new Alert(
            urgency,
            AlertKind.StashCheckDue,
            stash.Id,
            stash.Name,
            ItemId: null,
            ItemName: null,
            StockId: null,
            DateOnly.FromDateTime(dueUtc!.Value),
            Quantity: null);
    }

    private static Alert? StockCheckAlert(LiveStock live, DateTime nowUtc)
    {
        DateTime? dueUtc = CheckSchedule.NextOwnDueUtc(live.Stock);

        if (CheckUrgency(dueUtc, nowUtc) is not { } urgency)
        {
            return null;
        }

        return ForStock(live, urgency, AlertKind.StockCheckDue, DateOnly.FromDateTime(dueUtc!.Value));
    }

    // Low stock is judged per item per stash and unit, not per bottle: a nearly empty bottle next to a full
    // one is not low. The highest threshold set on any of the rows applies.
    private static IEnumerable<Alert> LowStockAlerts(IEnumerable<LiveStock> liveStocks)
    {
        IEnumerable<IGrouping<(int, int, string), LiveStock>> groups =
            liveStocks.GroupBy(live => (live.Stock.StashId, live.Stock.ItemId, live.Stock.Unit ?? string.Empty));

        foreach (IGrouping<(int, int, string), LiveStock> group in groups)
        {
            int? threshold = group.Max(live => live.Stock.LowStockThreshold);
            int total = group.Sum(live => live.Stock.Quantity);

            if (threshold is null || total > threshold)
            {
                continue;
            }

            LiveStock first = group.First();
            yield return new Alert(
                AlertUrgency.LowStock,
                AlertKind.LowStock,
                first.Stash.Id,
                first.Stash.Name,
                first.Item.Id,
                first.Item.Name,
                StockId: null,
                DueDate: null,
                total);
        }
    }

    private static AlertUrgency? CheckUrgency(DateTime? dueUtc, DateTime nowUtc)
    {
        if (dueUtc is not { } due)
        {
            return null;
        }

        if (due <= nowUtc)
        {
            return AlertUrgency.Overdue;
        }

        return due <= nowUtc.AddDays(AlertSettings.CheckDueSoonDays) ? AlertUrgency.DueSoon : null;
    }

    private static Alert ForStock(LiveStock live, AlertUrgency urgency, AlertKind kind, DateOnly due) =>
        new(urgency, kind, live.Stash.Id, live.Stash.Name, live.Item.Id, live.Item.Name, live.Stock.Id, due, Quantity: null);

    private sealed record LiveStock(Stock Stock, Stash Stash, Item Item);
}

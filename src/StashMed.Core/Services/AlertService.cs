using StashMed.Core.Data;
using StashMed.Core.Models;

namespace StashMed.Core.Services;

/// <summary>Loads the data and settings and builds the current <see cref="AlertList"/>.</summary>
public sealed class AlertService
{
    private readonly StashRepository _stashes;
    private readonly ItemRepository _items;
    private readonly StockRepository _stocks;
    private readonly IAlertSettingsStore _settingsStore;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    public AlertService(
        StashRepository stashes,
        ItemRepository items,
        StockRepository stocks,
        IAlertSettingsStore settingsStore,
        TimeProvider timeProvider)
    {
        _stashes = stashes;
        _items = items;
        _stocks = stocks;
        _settingsStore = settingsStore;
        _timeProvider = timeProvider;
    }

    /// <summary>The alerts as of now.</summary>
    public async Task<AlertList> GetAlertsAsync(CancellationToken cancellationToken)
    {
        // One connection serializes these reads anyway; they are awaited in turn for clarity.
        List<Stash> stashes = await _stashes.ListAsync(cancellationToken);
        List<Item> items = await _items.ListAsync(cancellationToken);
        List<Stock> stocks = await _stocks.ListAsync(cancellationToken);

        DateTimeOffset now = _timeProvider.GetLocalNow();
        return AlertBuilder.Build(
            new AlertSnapshot(stashes, items, stocks),
            _settingsStore.Load(),
            now.UtcDateTime,
            DateOnly.FromDateTime(now.DateTime));
    }
}

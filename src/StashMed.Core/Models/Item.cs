using SQLite;

namespace StashMed.Core.Models;

/// <summary>
/// Something the user has, independent of where it is kept. Its defaults pre-fill the next stock row added
/// for it.
/// </summary>
[Table("Item")]
public class Item : EntityBase
{
    /// <summary>Display name.</summary>
    [NotNull]
    public string Name { get; set; } = string.Empty;

    /// <summary>Medication, supply or other.</summary>
    public ItemCategory Category { get; set; }

    /// <summary>Product NDC of the catalog entry this item was picked from, if any.</summary>
    [Indexed]
    public string? CatalogProductNdc { get; set; }

    /// <summary>Scanned UPC/GTIN, if any.</summary>
    [Indexed]
    public string? Barcode { get; set; }

    /// <summary>Free-text notes.</summary>
    public string? Notes { get; set; }

    /// <summary>Unit copied into new stock rows, such as "tablets".</summary>
    public string? DefaultUnit { get; set; }

    /// <summary>Low-stock threshold copied into new stock rows.</summary>
    public int? DefaultLowStockThreshold { get; set; }

    /// <summary>Stored half of <see cref="DefaultCheckInterval"/>.</summary>
    public int? DefaultCheckIntervalCount { get; set; }

    /// <summary>Stored half of <see cref="DefaultCheckInterval"/>.</summary>
    public IntervalUnit? DefaultCheckIntervalUnit { get; set; }

    /// <summary>Days usable after opening, copied into new stock rows. Entered once by the user.</summary>
    public int? DefaultDaysValidAfterOpening { get; set; }

    /// <summary>Stored part of <see cref="Season"/>.</summary>
    public int? SeasonStartMonth { get; set; }

    /// <summary>Stored part of <see cref="Season"/>.</summary>
    public int? SeasonStartDay { get; set; }

    /// <summary>Stored part of <see cref="Season"/>.</summary>
    public int? SeasonEndMonth { get; set; }

    /// <summary>Stored part of <see cref="Season"/>.</summary>
    public int? SeasonEndDay { get; set; }

    /// <summary>Turned off by hand. Stock is kept.</summary>
    public bool IsHidden { get; set; }

    /// <summary>
    /// An item-level check interval. When set it is copied into new stock rows as their own override; when
    /// empty, new rows follow their stash's default.
    /// </summary>
    [Ignore]
    public CheckInterval? DefaultCheckInterval
    {
        get => CheckInterval.FromColumns(DefaultCheckIntervalCount, DefaultCheckIntervalUnit);
        set
        {
            DefaultCheckIntervalCount = value?.Count;
            DefaultCheckIntervalUnit = value?.Unit;
        }
    }

    /// <summary>Optional yearly season, such as allergy medication. Outside it the item is dormant.</summary>
    [Ignore]
    public SeasonWindow? Season
    {
        get => SeasonWindow.FromColumns(SeasonStartMonth, SeasonStartDay, SeasonEndMonth, SeasonEndDay);
        set
        {
            SeasonStartMonth = value?.StartMonth;
            SeasonStartDay = value?.StartDay;
            SeasonEndMonth = value?.EndMonth;
            SeasonEndDay = value?.EndDay;
        }
    }

    /// <summary>True when the item has no season or <paramref name="today"/> is inside it.</summary>
    public bool IsInSeasonOn(DateOnly today) => Season is not { } season || season.Contains(today);

    /// <summary>True when the item should appear in lists and raise alerts on <paramref name="today"/>.</summary>
    public bool IsLiveOn(DateOnly today) => !IsHidden && IsInSeasonOn(today);
}

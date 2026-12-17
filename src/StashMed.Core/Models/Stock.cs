using SQLite;

namespace StashMed.Core.Models;

/// <summary>One bottle or box of an item in one stash.</summary>
[Table("Stock")]
public class Stock : EntityBase
{
    /// <summary>The item this is a unit of.</summary>
    [Indexed]
    public int ItemId { get; set; }

    /// <summary>The stash it is kept in.</summary>
    [Indexed]
    public int StashId { get; set; }

    /// <summary>How many <see cref="Unit"/> are left. Never negative.</summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Unit of <see cref="Quantity"/>, such as tablets or boxes. Lives here, not on the item, so the same
    /// medication can be counted differently in different stashes.
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>Units per package from the catalog, such as 100 per bottle.</summary>
    public int? PackageSize { get; set; }

    /// <summary>Sealed or opened.</summary>
    public SealState SealState { get; set; } = SealState.Sealed;

    /// <summary>Printed expiration date. Only the date part is used.</summary>
    public DateTime? ExpirationDate { get; set; }

    /// <summary>The day the package was opened. Only the date part is used.</summary>
    public DateTime? OpenedDate { get; set; }

    /// <summary>Days usable after opening, if limited.</summary>
    public int? DaysValidAfterOpening { get; set; }

    /// <summary>At or under this quantity the row counts toward a low-stock alert.</summary>
    public int? LowStockThreshold { get; set; }

    /// <summary>Stored half of <see cref="CheckIntervalOverride"/>.</summary>
    public int? CheckIntervalCount { get; set; }

    /// <summary>Stored half of <see cref="CheckIntervalOverride"/>.</summary>
    public IntervalUnit? CheckIntervalUnit { get; set; }

    /// <summary>When this row was last checked (UTC). Its own check interval counts from here.</summary>
    public DateTime? LastCheckedUtc { get; set; }

    /// <summary>
    /// This row's own check interval. Null means "follow the stash", so a change to the stash default reaches
    /// every row without an override.
    /// </summary>
    [Ignore]
    public CheckInterval? CheckIntervalOverride
    {
        get => CheckInterval.FromColumns(CheckIntervalCount, CheckIntervalUnit);
        set
        {
            CheckIntervalCount = value?.Count;
            CheckIntervalUnit = value?.Unit;
        }
    }

    /// <summary>
    /// The day the contents stop being usable: the earlier of the printed date and the opened date plus the
    /// after-opening window. Null when neither is known.
    /// </summary>
    [Ignore]
    public DateOnly? EffectiveExpiration
    {
        get
        {
            DateOnly? printed = ToDate(ExpirationDate);
            DateOnly? afterOpening = SealState == SealState.Opened
                && ToDate(OpenedDate) is { } opened
                && DaysValidAfterOpening is { } days
                    ? opened.AddDays(days)
                    : null;

            if (printed is { } p && afterOpening is { } a)
            {
                return p < a ? p : a;
            }

            return printed ?? afterOpening;
        }
    }

    /// <summary>
    /// Creates a new row for <paramref name="item"/> in <paramref name="stash"/> with the item's remembered
    /// defaults filled in. The stash's check interval is deliberately not copied: rows without an override
    /// read it live, so changing the stash default keeps propagating.
    /// </summary>
    public static Stock CreateFrom(Item item, Stash stash)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(stash);

        return new Stock
        {
            ItemId = item.Id,
            StashId = stash.Id,
            Unit = item.DefaultUnit,
            LowStockThreshold = item.DefaultLowStockThreshold,
            DaysValidAfterOpening = item.DefaultDaysValidAfterOpening,
            CheckIntervalOverride = item.DefaultCheckInterval,
        };
    }

    /// <summary>Marks the package opened on <paramref name="today"/>. Already-opened rows keep their date.</summary>
    public void MarkOpened(DateOnly today)
    {
        if (SealState == SealState.Opened && OpenedDate is not null)
        {
            return;
        }

        SealState = SealState.Opened;
        OpenedDate = today.ToDateTime(TimeOnly.MinValue);
    }

    private static DateOnly? ToDate(DateTime? value) => value is { } v ? DateOnly.FromDateTime(v) : null;
}

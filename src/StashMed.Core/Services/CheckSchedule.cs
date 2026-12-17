using StashMed.Core.Models;

namespace StashMed.Core.Services;

/// <summary>Works out which check interval applies and when the next check is due.</summary>
public static class CheckSchedule
{
    /// <summary>
    /// The interval that applies to a stock row: its own override when set, otherwise its stash's default.
    /// Item defaults reach a row only by being copied into its override when the row is created.
    /// </summary>
    public static CheckInterval? EffectiveInterval(Stock stock, Stash stash)
    {
        ArgumentNullException.ThrowIfNull(stock);
        ArgumentNullException.ThrowIfNull(stash);
        return stock.CheckIntervalOverride ?? stash.CheckInterval;
    }

    /// <summary>When the stash is next due for a review (UTC), or null when it has no interval.</summary>
    public static DateTime? NextDueUtc(Stash stash)
    {
        ArgumentNullException.ThrowIfNull(stash);
        return stash.CheckInterval?.AddTo(stash.LastCheckedUtc ?? stash.CreatedUtc);
    }

    /// <summary>
    /// When a stock row with its own interval is next due (UTC). Null for rows that follow their stash: those
    /// are covered by the stash's own check, so they do not raise a second reminder.
    /// </summary>
    public static DateTime? NextOwnDueUtc(Stock stock)
    {
        ArgumentNullException.ThrowIfNull(stock);
        return stock.CheckIntervalOverride?.AddTo(stock.LastCheckedUtc ?? stock.CreatedUtc);
    }
}

using SQLite;

namespace StashMed.Core.Models;

/// <summary>A place where items are kept: the office, a backpack, the car.</summary>
[Table("Stash")]
public class Stash : EntityBase
{
    /// <summary>Display name.</summary>
    [NotNull]
    public string Name { get; set; } = string.Empty;

    /// <summary>Name of the icon shown on the stash card.</summary>
    public string? Icon { get; set; }

    /// <summary>Stored half of <see cref="CheckInterval"/>.</summary>
    public int? CheckIntervalCount { get; set; }

    /// <summary>Stored half of <see cref="CheckInterval"/>.</summary>
    public IntervalUnit? CheckIntervalUnit { get; set; }

    /// <summary>When the whole stash was last reviewed (UTC). Check intervals count from here.</summary>
    public DateTime? LastCheckedUtc { get; set; }

    /// <summary>The manual on/off switch.</summary>
    public StashStatus Status { get; set; } = StashStatus.Active;

    /// <summary>Stored part of <see cref="Window"/>.</summary>
    public int? WindowStartMonth { get; set; }

    /// <summary>Stored part of <see cref="Window"/>.</summary>
    public int? WindowStartDay { get; set; }

    /// <summary>Stored part of <see cref="Window"/>.</summary>
    public int? WindowEndMonth { get; set; }

    /// <summary>Stored part of <see cref="Window"/>.</summary>
    public int? WindowEndDay { get; set; }

    /// <summary>
    /// Default check interval for every stock row here that has no interval of its own. Changing it updates
    /// all of those rows, because they read it rather than copy it.
    /// </summary>
    [Ignore]
    public CheckInterval? CheckInterval
    {
        get => Models.CheckInterval.FromColumns(CheckIntervalCount, CheckIntervalUnit);
        set
        {
            CheckIntervalCount = value?.Count;
            CheckIntervalUnit = value?.Unit;
        }
    }

    /// <summary>Optional yearly window the stash is in use, such as a ski bag from November to March.</summary>
    [Ignore]
    public SeasonWindow? Window
    {
        get => SeasonWindow.FromColumns(WindowStartMonth, WindowStartDay, WindowEndMonth, WindowEndDay);
        set
        {
            WindowStartMonth = value?.StartMonth;
            WindowStartDay = value?.StartDay;
            WindowEndMonth = value?.EndMonth;
            WindowEndDay = value?.EndDay;
        }
    }

    /// <summary>Whether the stash is live, dormant (outside its window) or hidden on <paramref name="today"/>.</summary>
    public StashVisibility VisibilityOn(DateOnly today)
    {
        if (Status == StashStatus.Hidden)
        {
            return StashVisibility.Hidden;
        }

        return Window is { } window && !window.Contains(today) ? StashVisibility.Dormant : StashVisibility.Live;
    }
}

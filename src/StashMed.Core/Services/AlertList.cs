namespace StashMed.Core.Services;

/// <summary>
/// The full set of current alerts. The Alerts tab, its badge and the Home stash badges all read this one list
/// so their counts can never disagree.
/// </summary>
public sealed class AlertList
{
    /// <summary>Wraps <paramref name="alerts"/>, sorted by urgency then due date.</summary>
    public AlertList(IEnumerable<Alert> alerts)
    {
        ArgumentNullException.ThrowIfNull(alerts);
        All = [.. alerts
            .OrderBy(alert => alert.Urgency)
            .ThenBy(alert => alert.DueDate ?? DateOnly.MaxValue)
            .ThenBy(alert => alert.StashName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(alert => alert.ItemName, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>An empty list.</summary>
    public static AlertList Empty { get; } = new([]);

    /// <summary>Every alert, most urgent first.</summary>
    public IReadOnlyList<Alert> All { get; }

    /// <summary>Total number of alerts, for the tab badge.</summary>
    public int Count => All.Count;

    /// <summary>The alerts in one urgency group.</summary>
    public IEnumerable<Alert> InGroup(AlertUrgency urgency) => All.Where(alert => alert.Urgency == urgency);

    /// <summary>How many alerts concern the stash, for its Home card badge.</summary>
    public int CountForStash(int stashId) => All.Count(alert => alert.StashId == stashId);
}

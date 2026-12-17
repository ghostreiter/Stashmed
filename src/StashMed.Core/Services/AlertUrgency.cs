namespace StashMed.Core.Services;

/// <summary>The groups of the Alerts list, most urgent first.</summary>
public enum AlertUrgency
{
    /// <summary>Expired, or a check is past due.</summary>
    Overdue = 0,

    /// <summary>Expiring within the window, or a check is coming up this week.</summary>
    DueSoon = 1,

    /// <summary>At or under the low-stock threshold.</summary>
    LowStock = 2,
}

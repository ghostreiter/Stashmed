namespace StashMed.Core.Models;

/// <summary>Who a user-data row is visible to. Only <see cref="Private"/> exists in the first build.</summary>
public enum RecordScope
{
    /// <summary>Never leaves this device.</summary>
    Private = 0,

    /// <summary>Reserved for household sharing, which is designed but not built.</summary>
    Household = 1,
}

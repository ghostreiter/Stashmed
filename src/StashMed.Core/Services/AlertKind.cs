namespace StashMed.Core.Services;

/// <summary>What an alert is about. Decides the row's wording and its one-tap fix.</summary>
public enum AlertKind
{
    /// <summary>A stock row is past its effective expiration.</summary>
    Expired = 0,

    /// <summary>A stock row expires within the expiring-soon window.</summary>
    ExpiringSoon = 1,

    /// <summary>A whole stash is due (or overdue) for review.</summary>
    StashCheckDue = 2,

    /// <summary>A stock row with its own interval is due (or overdue) for a check.</summary>
    StockCheckDue = 3,

    /// <summary>An item in a stash is at or under its threshold.</summary>
    LowStock = 4,
}

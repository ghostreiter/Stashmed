namespace StashMed.Core.Services;

/// <summary>One row of the Alerts list.</summary>
/// <param name="Urgency">Which group the row belongs to.</param>
/// <param name="Kind">What is wrong.</param>
/// <param name="StashId">The stash the alert concerns.</param>
/// <param name="StashName">Name of that stash, for display.</param>
/// <param name="ItemId">The item, unless this is a whole-stash check.</param>
/// <param name="ItemName">Name of that item, for display.</param>
/// <param name="StockId">The stock row, for expiry and own-interval checks; null for stash checks and low stock.</param>
/// <param name="DueDate">The expiration or check date the alert is about; null for low stock.</param>
/// <param name="Quantity">Quantity left, for low stock.</param>
public sealed record Alert(
    AlertUrgency Urgency,
    AlertKind Kind,
    int StashId,
    string StashName,
    int? ItemId,
    string? ItemName,
    int? StockId,
    DateOnly? DueDate,
    int? Quantity);

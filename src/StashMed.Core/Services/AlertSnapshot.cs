using StashMed.Core.Models;

namespace StashMed.Core.Services;

/// <summary>Everything the alert rules read, loaded once so the rules stay pure and testable.</summary>
/// <param name="Stashes">All stashes, live or not.</param>
/// <param name="Items">All items, live or not.</param>
/// <param name="Stocks">All stock rows.</param>
public sealed record AlertSnapshot(
    IReadOnlyList<Stash> Stashes,
    IReadOnlyList<Item> Items,
    IReadOnlyList<Stock> Stocks);

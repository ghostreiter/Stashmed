namespace StashMed.Core.Models;

/// <summary>How often something should be checked, such as every three months.</summary>
public readonly record struct CheckInterval
{
    /// <summary>Creates an interval.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The count is not positive or the unit is unknown.</exception>
    public CheckInterval(int count, IntervalUnit unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        if (!Enum.IsDefined(unit))
        {
            throw new ArgumentOutOfRangeException(nameof(unit), unit, @"Unknown interval unit.");
        }

        Count = count;
        Unit = unit;
    }

    /// <summary>How many units.</summary>
    public int Count { get; }

    /// <summary>The unit of <see cref="Count"/>.</summary>
    public IntervalUnit Unit { get; }

    /// <summary>The moment one interval after <paramref name="start"/>.</summary>
    public DateTime AddTo(DateTime start) => Unit switch
    {
        IntervalUnit.Days => start.AddDays(Count),
        IntervalUnit.Weeks => start.AddDays(Count * 7),
        IntervalUnit.Months => start.AddMonths(Count),
        _ => throw new InvalidOperationException($@"Unknown interval unit {Unit}."),
    };

    /// <summary>
    /// Rebuilds an interval from its two stored columns. Returns null unless both are set and valid, so a
    /// half-written pair reads as "no interval" rather than failing.
    /// </summary>
    public static CheckInterval? FromColumns(int? count, IntervalUnit? unit) =>
        count is > 0 && unit is { } knownUnit && Enum.IsDefined(knownUnit)
            ? new CheckInterval(count.Value, knownUnit)
            : null;
}

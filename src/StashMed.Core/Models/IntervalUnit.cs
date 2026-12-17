namespace StashMed.Core.Models;

/// <summary>The unit of a <see cref="CheckInterval"/>.</summary>
public enum IntervalUnit
{
    /// <summary>Calendar days.</summary>
    Days = 0,

    /// <summary>Weeks of seven days.</summary>
    Weeks = 1,

    /// <summary>Calendar months; the day of month is kept where it exists.</summary>
    Months = 2,
}

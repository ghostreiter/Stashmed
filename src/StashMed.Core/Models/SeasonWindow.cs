namespace StashMed.Core.Models;

/// <summary>
/// A yearly range of calendar days, such as allergy season, that repeats every year. The range may wrap New
/// Year (October to March). Both ends are inclusive.
/// </summary>
public readonly record struct SeasonWindow
{
    // A leap year, so February 29 is accepted as an end point.
    private const int ValidationYear = 2024;

    /// <summary>Creates a window.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A month or day does not exist.</exception>
    public SeasonWindow(int startMonth, int startDay, int endMonth, int endDay)
    {
        ValidateMonthDay(startMonth, startDay, nameof(startDay));
        ValidateMonthDay(endMonth, endDay, nameof(endDay));
        StartMonth = startMonth;
        StartDay = startDay;
        EndMonth = endMonth;
        EndDay = endDay;
    }

    /// <summary>Month the window opens (1–12).</summary>
    public int StartMonth { get; }

    /// <summary>Day of <see cref="StartMonth"/> the window opens.</summary>
    public int StartDay { get; }

    /// <summary>Month the window closes (1–12).</summary>
    public int EndMonth { get; }

    /// <summary>Last day of <see cref="EndMonth"/> inside the window.</summary>
    public int EndDay { get; }

    /// <summary>True when the window crosses New Year, such as October to March.</summary>
    public bool WrapsNewYear => Key(EndMonth, EndDay) < Key(StartMonth, StartDay);

    /// <summary>Whether <paramref name="date"/> falls inside the window in its year.</summary>
    public bool Contains(DateOnly date)
    {
        int day = Key(date.Month, date.Day);
        int start = Key(StartMonth, StartDay);
        int end = Key(EndMonth, EndDay);

        return WrapsNewYear
            ? day >= start || day <= end
            : day >= start && day <= end;
    }

    /// <summary>
    /// Rebuilds a window from its four stored columns. Returns null unless all four are set and valid, so a
    /// half-written window reads as "no window" (always in season) rather than failing.
    /// </summary>
    public static SeasonWindow? FromColumns(int? startMonth, int? startDay, int? endMonth, int? endDay)
    {
        if (startMonth is not { } sm || startDay is not { } sd || endMonth is not { } em || endDay is not { } ed)
        {
            return null;
        }

        return IsValidMonthDay(sm, sd) && IsValidMonthDay(em, ed) ? new SeasonWindow(sm, sd, em, ed) : null;
    }

    // Month and day packed into one sortable number: March 5 is 305.
    private static int Key(int month, int day) => (month * 100) + day;

    private static bool IsValidMonthDay(int month, int day) =>
        month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(ValidationYear, month);

    private static void ValidateMonthDay(int month, int day, string parameterName)
    {
        if (!IsValidMonthDay(month, day))
        {
            throw new ArgumentOutOfRangeException(parameterName, $@"{month}/{day} is not a calendar day.");
        }
    }
}

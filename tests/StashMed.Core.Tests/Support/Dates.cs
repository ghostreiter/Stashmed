namespace StashMed.Core.Tests.Support;

internal static class Dates
{
    public static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
}

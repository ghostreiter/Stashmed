namespace StashMed.Core.Services;

/// <summary>The user's alert preferences.</summary>
/// <param name="IsExpiringSoonEnabled">Whether expiring-soon alerts are raised at all.</param>
/// <param name="ExpiringSoonDays">How many days ahead counts as expiring soon.</param>
public sealed record AlertSettings(bool IsExpiringSoonEnabled, int ExpiringSoonDays)
{
    /// <summary>Choices offered for <see cref="ExpiringSoonDays"/>.</summary>
    public static IReadOnlyList<int> ExpiringSoonChoices { get; } = [14, 30, 60];

    /// <summary>Expiring-soon on, 30 days.</summary>
    public static AlertSettings Default { get; } = new(IsExpiringSoonEnabled: true, ExpiringSoonDays: 30);

    /// <summary>How far ahead an upcoming check counts as due soon: this week.</summary>
    public static int CheckDueSoonDays => 7;
}

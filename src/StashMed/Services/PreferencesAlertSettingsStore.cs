using StashMed.Core.Services;

namespace StashMed.Services;

/// <summary>Keeps <see cref="AlertSettings"/> in app preferences.</summary>
public sealed class PreferencesAlertSettingsStore : IAlertSettingsStore
{
    private const string EnabledKey = @"stashmed.alerts.expiring-soon-enabled";
    private const string DaysKey = @"stashmed.alerts.expiring-soon-days";

    /// <inheritdoc/>
    public AlertSettings Load()
    {
        AlertSettings defaults = AlertSettings.Default;
        int days = Preferences.Default.Get(DaysKey, defaults.ExpiringSoonDays);

        return new AlertSettings(
            Preferences.Default.Get(EnabledKey, defaults.IsExpiringSoonEnabled),
            AlertSettings.ExpiringSoonChoices.Contains(days) ? days : defaults.ExpiringSoonDays);
    }

    /// <inheritdoc/>
    public void Save(AlertSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Preferences.Default.Set(EnabledKey, settings.IsExpiringSoonEnabled);
        Preferences.Default.Set(DaysKey, settings.ExpiringSoonDays);
    }
}

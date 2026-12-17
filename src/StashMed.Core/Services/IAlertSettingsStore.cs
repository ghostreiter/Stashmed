namespace StashMed.Core.Services;

/// <summary>Loads and saves <see cref="AlertSettings"/>.</summary>
public interface IAlertSettingsStore
{
    /// <summary>The saved settings, or <see cref="AlertSettings.Default"/> when none are saved.</summary>
    AlertSettings Load();

    /// <summary>Saves <paramref name="settings"/>.</summary>
    void Save(AlertSettings settings);
}

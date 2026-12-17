using StashMed.Core.Data;

namespace StashMed.Services;

/// <summary>Creates the local user's id on first use and keeps it in app preferences.</summary>
public sealed class PreferencesOwnerProvider : IOwnerProvider
{
    private const string PreferenceKey = @"stashmed.owner-id";

    /// <inheritdoc/>
    public Task<Guid> GetOwnerIdAsync(CancellationToken cancellationToken)
    {
        if (Guid.TryParse(Preferences.Default.Get<string?>(PreferenceKey, null), out Guid existing))
        {
            return Task.FromResult(existing);
        }

        Guid created = Guid.NewGuid();
        Preferences.Default.Set(PreferenceKey, created.ToString());
        return Task.FromResult(created);
    }
}

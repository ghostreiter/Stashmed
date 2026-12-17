namespace StashMed.Core.Models;

/// <summary>Where a stash stands on a given day. Only <see cref="Live"/> stashes show on Home or raise alerts.</summary>
public enum StashVisibility
{
    /// <summary>Active and inside its date window, or it has no window.</summary>
    Live = 0,

    /// <summary>Active but outside its yearly date window.</summary>
    Dormant = 1,

    /// <summary>Turned off by hand.</summary>
    Hidden = 2,
}

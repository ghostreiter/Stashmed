namespace StashMed.Core.Models;

/// <summary>The manual on/off switch of a stash.</summary>
public enum StashStatus
{
    /// <summary>Shown and alerting, while inside its date window.</summary>
    Active = 0,

    /// <summary>Turned off by hand. Contents are kept.</summary>
    Hidden = 1,
}

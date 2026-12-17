namespace StashMed.Core.Models;

/// <summary>Whether a bottle or box has been opened.</summary>
public enum SealState
{
    /// <summary>Unopened; only the printed expiration date applies.</summary>
    Sealed = 0,

    /// <summary>Opened; the after-opening window may expire it earlier.</summary>
    Opened = 1,
}

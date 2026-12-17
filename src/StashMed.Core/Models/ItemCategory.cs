namespace StashMed.Core.Models;

/// <summary>What kind of thing an item is.</summary>
public enum ItemCategory
{
    /// <summary>A drug, prescription or over the counter.</summary>
    Medication = 0,

    /// <summary>A medical supply such as bandages or test strips.</summary>
    Supply = 1,

    /// <summary>Any other vital item.</summary>
    Other = 2,
}

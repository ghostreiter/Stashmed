using SQLite;

namespace StashMed.Core.Models;

/// <summary>
/// Columns every user-data row carries. GlobalId, OwnerId, Scope and the timestamps exist now so household
/// sharing and sync can be added later without a schema rewrite.
/// </summary>
public abstract class EntityBase
{
    /// <summary>Local row id.</summary>
    [PrimaryKey]
    [AutoIncrement]
    public int Id { get; set; }

    /// <summary>Stable id across devices, for future sharing.</summary>
    [Indexed(Unique = true)]
    public Guid GlobalId { get; set; }

    /// <summary>The user who owns the row.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Private rows never leave the device.</summary>
    public RecordScope Scope { get; set; } = RecordScope.Private;

    /// <summary>When the row was created (UTC).</summary>
    public DateTime CreatedUtc { get; set; }

    /// <summary>When the row last changed (UTC).</summary>
    public DateTime UpdatedUtc { get; set; }
}

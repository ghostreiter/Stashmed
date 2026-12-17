using SQLite;

namespace StashMed.Core.Models;

/// <summary>The single row describing a catalog file: which release it is.</summary>
[Table("CatalogInfo")]
public class CatalogInfo
{
    /// <summary>Always 1; the table holds one row.</summary>
    [PrimaryKey]
    public int Id { get; set; } = 1;

    /// <summary>Release number. Higher is newer.</summary>
    public int Release { get; set; }

    /// <summary>When the release was published (UTC).</summary>
    public DateTime PublishedUtc { get; set; }
}

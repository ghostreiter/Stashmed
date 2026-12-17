using SQLite;

namespace StashMed.Core.Models;

/// <summary>
/// One package from the downloaded, read-only product catalog (seeded from the openFDA NDC directory). Public
/// data; never holds user inventory.
/// </summary>
[Table("CatalogEntry")]
public class CatalogEntry
{
    /// <summary>
    /// Package NDC, the key. One product NDC can have several packages, each with its own barcode and size
    /// (DECISIONS.md, 2026-12-17).
    /// </summary>
    [PrimaryKey]
    public string PackageNdc { get; set; } = string.Empty;

    /// <summary>Product NDC shared by every package of the same drug, strength and form.</summary>
    [Indexed]
    [NotNull]
    public string ProductNdc { get; set; } = string.Empty;

    /// <summary>UPC/GTIN printed on the package, when known.</summary>
    [Indexed]
    public string? Barcode { get; set; }

    /// <summary>Brand or proprietary name.</summary>
    [NotNull]
    public string Name { get; set; } = string.Empty;

    /// <summary>Generic (nonproprietary) name.</summary>
    public string? GenericName { get; set; }

    /// <summary>Strength, such as "200 mg".</summary>
    public string? Strength { get; set; }

    /// <summary>Dosage form, such as "TABLET, FILM COATED".</summary>
    public string? DosageForm { get; set; }

    /// <summary>Labeler name.</summary>
    public string? Manufacturer { get; set; }

    /// <summary>Units per package, when the description states one.</summary>
    public int? PackageSize { get; set; }

    /// <summary>Medication, supply or other.</summary>
    public ItemCategory Category { get; set; }

    /// <summary>The catalog release this entry was published in.</summary>
    public int CatalogRelease { get; set; }
}

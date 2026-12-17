namespace StashMed.Core.Models;

/// <summary>Puts scanned and catalog barcodes in one comparable form.</summary>
public static class Barcodes
{
    private const int GtinLength = 14;

    /// <summary>
    /// The barcode as a 14-digit GTIN: separators dropped and left-padded with zeros. Scanners report the
    /// same package as UPC-A (12 digits), EAN-13 or GTIN-14 depending on the symbology, and padding makes all
    /// three equal. Returns null when the input has no digits or more than 14.
    /// </summary>
    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string digits = new([.. raw.Where(char.IsAsciiDigit)]);

        if (digits.Length is 0 or > GtinLength)
        {
            return null;
        }

        return digits.PadLeft(GtinLength, '0');
    }
}

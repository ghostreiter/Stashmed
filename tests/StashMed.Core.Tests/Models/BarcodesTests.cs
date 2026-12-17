using StashMed.Core.Models;

namespace StashMed.Core.Tests.Models;

public sealed class BarcodesTests
{
    [Theory]
    [InlineData(@"312345678906", @"00312345678906")]
    [InlineData(@"0312345678906", @"00312345678906")]
    [InlineData(@"00312345678906", @"00312345678906")]
    [InlineData(@" 3-12345-67890-6 ", @"00312345678906")]
    public void Normalize_UpcEanAndGtinOfOnePackage_AreEqual(string raw, string expected)
    {
        Assert.Equal(expected, Barcodes.Normalize(raw));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(@"")]
    [InlineData(@"abc")]
    [InlineData(@"123456789012345")]
    public void Normalize_NotABarcode_ReturnsNull(string? raw)
    {
        Assert.Null(Barcodes.Normalize(raw));
    }
}

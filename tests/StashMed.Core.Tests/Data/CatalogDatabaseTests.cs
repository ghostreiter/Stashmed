using SQLite;
using StashMed.Core.Data;
using StashMed.Core.Models;
using StashMed.Core.Tests.Support;

namespace StashMed.Core.Tests.Data;

public sealed class CatalogDatabaseTests : IAsyncLifetime
{
    private readonly TempFolder _folder = new();
    private CatalogDatabase _catalog = null!;

    private string CatalogPath => _folder.File(@"catalog.db3");

    public ValueTask InitializeAsync()
    {
        _catalog = new CatalogDatabase(CatalogPath);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _catalog.DisposeAsync();
        _folder.Dispose();
    }

    [Fact]
    public async Task NoCatalogInstalled_ReportsReleaseZeroAndFindsNothing()
    {
        Assert.Equal(0, await _catalog.GetReleaseAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await _catalog.SearchAsync(@"advil", TestContext.Current.CancellationToken));
        Assert.Null(await _catalog.FindByBarcodeAsync(@"312345678906", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FindByBarcodeAsync_UpcForAStoredGtin_FindsThePackage()
    {
        await InstallAsync(release: 1);

        CatalogEntry? entry = await _catalog.FindByBarcodeAsync(@"312345678906", TestContext.Current.CancellationToken);

        Assert.Equal(@"0573-0164-30", entry?.PackageNdc);
    }

    [Theory]
    [InlineData(@"advil")]
    [InlineData(@"IBUPROFEN")]
    [InlineData(@"0573-0164")]
    [InlineData(@"05730164")]
    public async Task SearchAsync_NameGenericOrNdc_FindsTheProduct(string text)
    {
        await InstallAsync(release: 1);

        List<CatalogEntry> results = await _catalog.SearchAsync(text, TestContext.Current.CancellationToken);

        Assert.Contains(results, entry => entry.ProductNdc == @"0573-0164");
        Assert.DoesNotContain(results, entry => entry.ProductNdc == @"9999-0001");
    }

    [Fact]
    public async Task SearchAsync_LikeWildcards_AreMatchedLiterally()
    {
        await InstallAsync(release: 1);

        Assert.Empty(await _catalog.SearchAsync(@"%", TestContext.Current.CancellationToken));
        Assert.Empty(await _catalog.SearchAsync(@"_", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InstallReleaseAsync_NewerRelease_ReplacesTheCatalog()
    {
        await InstallAsync(release: 1);
        string download = CreateCatalogFile(@"download.db3", release: 2, extraName: @"Tylenol");

        int installed = await _catalog.InstallReleaseAsync(download, TestContext.Current.CancellationToken);

        Assert.Equal(2, installed);
        Assert.Equal(2, await _catalog.GetReleaseAsync(TestContext.Current.CancellationToken));
        Assert.Single(await _catalog.SearchAsync(@"Tylenol", TestContext.Current.CancellationToken));
        Assert.False(File.Exists(download));
    }

    [Fact]
    public async Task InstallReleaseAsync_SameOrOlderRelease_IsRefusedAndCatalogKept()
    {
        await InstallAsync(release: 3);
        string download = CreateCatalogFile(@"download.db3", release: 2);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _catalog.InstallReleaseAsync(download, TestContext.Current.CancellationToken));

        Assert.Equal(3, await _catalog.GetReleaseAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InstallReleaseAsync_CorruptDownload_IsRefusedAndCatalogKept()
    {
        await InstallAsync(release: 1);
        string download = _folder.File(@"broken.db3");
        await File.WriteAllTextAsync(download, @"not a database", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _catalog.InstallReleaseAsync(download, TestContext.Current.CancellationToken));

        Assert.Equal(1, await _catalog.GetReleaseAsync(TestContext.Current.CancellationToken));
        Assert.Single(await _catalog.SearchAsync(@"Advil", TestContext.Current.CancellationToken));
    }

    private async Task InstallAsync(int release)
    {
        string download = CreateCatalogFile($@"release-{release}.db3", release);
        await _catalog.InstallReleaseAsync(download, TestContext.Current.CancellationToken);
    }

    private string CreateCatalogFile(string name, int release, string? extraName = null)
    {
        string path = _folder.File(name);
        using SQLiteConnection connection = new(path);
        connection.CreateTable<CatalogInfo>();
        connection.CreateTable<CatalogEntry>();
        connection.Insert(new CatalogInfo { Release = release, PublishedUtc = Dates.Day(2026, 12, 1) });
        connection.Insert(Entry(@"0573-0164-30", @"0573-0164", @"Advil", @"Ibuprofen", @"00312345678906", release));
        connection.Insert(Entry(@"9999-0001-01", @"9999-0001", @"Zyrtec", @"Cetirizine", null, release));

        if (extraName is not null)
        {
            connection.Insert(Entry(@"5058-0001-01", @"5058-0001", extraName, @"Acetaminophen", null, release));
        }

        return path;
    }

    private static CatalogEntry Entry(
        string packageNdc,
        string productNdc,
        string name,
        string generic,
        string? barcode,
        int release) =>
        new()
        {
            PackageNdc = packageNdc,
            ProductNdc = productNdc,
            Name = name,
            GenericName = generic,
            Barcode = barcode,
            Strength = @"200 mg",
            DosageForm = @"TABLET",
            Category = ItemCategory.Medication,
            CatalogRelease = release,
        };
}

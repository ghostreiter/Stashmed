using System.Text;
using SQLite;
using StashMed.Core.Data;
using StashMed.Core.Models;
using StashMed.Core.Tests.Support;

namespace StashMed.Core.Tests.Data;

public sealed class StashDatabaseTests : IAsyncLifetime
{
    private static readonly Guid OwnerId = Guid.Parse(@"11111111-2222-3333-4444-555555555555");

    private readonly TempFolder _folder = new();
    private readonly byte[] _key = DatabaseKeys.Generate();
    private readonly Microsoft.Extensions.Time.Testing.FakeTimeProvider _clock =
        new(new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero));

    private StashDatabase _database = null!;
    private StashRepository _stashes = null!;
    private ItemRepository _items = null!;
    private StockRepository _stocks = null!;

    public ValueTask InitializeAsync()
    {
        _database = new StashDatabase(_folder.File(@"stashmed.db3"), new FixedKeyProvider(_key));
        FixedOwnerProvider owner = new(OwnerId);
        _stashes = new StashRepository(_database, owner, _clock);
        _items = new ItemRepository(_database, owner, _clock);
        _stocks = new StockRepository(_database, owner, _clock);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _database.DisposeAsync();
        _folder.Dispose();
    }

    [Fact]
    public async Task DatabaseFile_OnDisk_IsNotReadableAsPlainSqlite()
    {
        await _stashes.InsertAsync(new Stash { Name = @"Medicine cabinet" }, TestContext.Current.CancellationToken);
        await _database.CloseAsync(TestContext.Current.CancellationToken);

        byte[] bytes = await File.ReadAllBytesAsync(_database.Path, TestContext.Current.CancellationToken);

        Assert.False(Encoding.ASCII.GetString(bytes, 0, 15) == @"SQLite format 3");
        Assert.DoesNotContain(@"Medicine cabinet", Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task DatabaseFile_OpenedWithAnotherKey_Fails()
    {
        await _stashes.InsertAsync(new Stash { Name = @"Car" }, TestContext.Current.CancellationToken);
        await _database.CloseAsync(TestContext.Current.CancellationToken);

        await using StashDatabase wrongKey = new(_database.Path, new FixedKeyProvider(DatabaseKeys.Generate()));

        await Assert.ThrowsAsync<SQLiteException>(
            () => wrongKey.GetConnectionAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task KeyOfWrongLength_IsRefused()
    {
        await using StashDatabase shortKey = new(_folder.File(@"other.db3"), new FixedKeyProvider(new byte[16]));

        await Assert.ThrowsAsync<ArgumentException>(
            () => shortKey.GetConnectionAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InsertAsync_NewRow_StampsIdentityOwnerAndTimestamps()
    {
        Stash stash = new() { Name = @"Backpack", CheckInterval = new CheckInterval(3, IntervalUnit.Months) };

        await _stashes.InsertAsync(stash, TestContext.Current.CancellationToken);
        Stash? loaded = await _stashes.GetAsync(stash.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(loaded);
        Assert.NotEqual(Guid.Empty, loaded.GlobalId);
        Assert.Equal(OwnerId, loaded.OwnerId);
        Assert.Equal(RecordScope.Private, loaded.Scope);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, loaded.CreatedUtc);
        Assert.Equal(new CheckInterval(3, IntervalUnit.Months), loaded.CheckInterval);
    }

    [Fact]
    public async Task UpdateAsync_ChangedRow_RefreshesUpdatedUtcOnly()
    {
        Item item = new() { Name = @"Bandages", Category = ItemCategory.Supply };
        await _items.InsertAsync(item, TestContext.Current.CancellationToken);
        DateTime created = item.CreatedUtc;

        _clock.Advance(TimeSpan.FromHours(1));
        item.Notes = @"Large size";
        await _items.UpdateAsync(item, TestContext.Current.CancellationToken);
        Item? loaded = await _items.GetAsync(item.Id, TestContext.Current.CancellationToken);

        Assert.Equal(created, loaded!.CreatedUtc);
        Assert.Equal(created.AddHours(1), loaded.UpdatedUtc);
        Assert.Equal(@"Large size", loaded.Notes);
    }

    [Fact]
    public async Task AdjustQuantityAsync_BelowZero_StopsAtZero()
    {
        Stock stock = await AddStockAsync(quantity: 3);

        int afterAdd = await _stocks.AdjustQuantityAsync(stock.Id, 2, TestContext.Current.CancellationToken);
        int afterRemove = await _stocks.AdjustQuantityAsync(stock.Id, -10, TestContext.Current.CancellationToken);

        Assert.Equal(5, afterAdd);
        Assert.Equal(0, afterRemove);
    }

    [Fact]
    public async Task AdjustQuantityAsync_UnknownRow_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _stocks.AdjustQuantityAsync(999, 1, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MarkCheckedAsync_Stash_StampsTheStashAndItsStock()
    {
        Stock stock = await AddStockAsync(quantity: 1);
        _clock.Advance(TimeSpan.FromDays(2));
        DateTime now = _clock.GetUtcNow().UtcDateTime;

        await _stashes.MarkCheckedAsync(stock.StashId, TestContext.Current.CancellationToken);

        Assert.Equal(now, (await _stashes.GetAsync(stock.StashId, TestContext.Current.CancellationToken))!.LastCheckedUtc);
        Assert.Equal(now, (await _stocks.GetAsync(stock.Id, TestContext.Current.CancellationToken))!.LastCheckedUtc);
    }

    [Fact]
    public async Task DeleteWithStockAsync_Stash_RemovesItsStockButKeepsTheItem()
    {
        Stock stock = await AddStockAsync(quantity: 1);

        await _stashes.DeleteWithStockAsync(stock.StashId, TestContext.Current.CancellationToken);

        Assert.Empty(await _stocks.ListAsync(TestContext.Current.CancellationToken));
        Assert.Single(await _items.ListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ItemLookups_ByBarcodeAndCatalogProduct_FindTheItem()
    {
        Item item = new() { Name = @"Ibuprofen", Barcode = @"00312345678906", CatalogProductNdc = @"0573-0164" };
        await _items.InsertAsync(item, TestContext.Current.CancellationToken);

        Item? byBarcode = await _items.FindByBarcodeAsync(@"00312345678906", TestContext.Current.CancellationToken);
        Item? byNdc = await _items.FindByCatalogProductAsync(@"0573-0164", TestContext.Current.CancellationToken);

        Assert.Equal(item.Id, byBarcode?.Id);
        Assert.Equal(item.Id, byNdc?.Id);
    }

    [Fact]
    public async Task StockDates_RoundTrip_KeepTheirCalendarDay()
    {
        Stock stock = await AddStockAsync(quantity: 1);
        stock.ExpirationDate = Dates.Day(2027, 3, 31);
        stock.MarkOpened(new DateOnly(2026, 7, 1));
        stock.DaysValidAfterOpening = 30;
        await _stocks.UpdateAsync(stock, TestContext.Current.CancellationToken);

        Stock? loaded = await _stocks.GetAsync(stock.Id, TestContext.Current.CancellationToken);

        Assert.Equal(new DateOnly(2026, 7, 31), loaded!.EffectiveExpiration);
        Assert.Equal(SealState.Opened, loaded.SealState);
    }

    private async Task<Stock> AddStockAsync(int quantity)
    {
        Stash stash = new() { Name = @"Car" };
        Item item = new() { Name = @"Ibuprofen", DefaultUnit = @"tablets" };
        await _stashes.InsertAsync(stash, TestContext.Current.CancellationToken);
        await _items.InsertAsync(item, TestContext.Current.CancellationToken);

        Stock stock = Stock.CreateFrom(item, stash);
        stock.Quantity = quantity;
        await _stocks.InsertAsync(stock, TestContext.Current.CancellationToken);
        return stock;
    }
}

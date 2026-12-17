using SQLite;
using StashMed.Core.Models;

namespace StashMed.Core.Data;

/// <summary>Items, independent of where they are kept.</summary>
public sealed class ItemRepository : Repository<Item>
{
    /// <summary>Creates the repository.</summary>
    public ItemRepository(StashDatabase database, IOwnerProvider ownerProvider, TimeProvider timeProvider)
        : base(database, ownerProvider, timeProvider)
    {
    }

    /// <summary>The item with this scanned barcode, or null.</summary>
    public async Task<Item?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(barcode);
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        return await connection.Table<Item>().Where(item => item.Barcode == barcode).FirstOrDefaultAsync();
    }

    /// <summary>The item picked from this catalog product, or null.</summary>
    public async Task<Item?> FindByCatalogProductAsync(string productNdc, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productNdc);
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        return await connection.Table<Item>()
            .Where(item => item.CatalogProductNdc == productNdc)
            .FirstOrDefaultAsync();
    }

    /// <summary>Deletes the item and every stock row of it, in one transaction.</summary>
    public async Task DeleteWithStockAsync(int itemId, CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);

        await connection.RunInTransactionAsync(transaction =>
        {
            transaction.Execute(@"DELETE FROM Stock WHERE ItemId = ?", itemId);
            transaction.Execute(@"DELETE FROM Item WHERE Id = ?", itemId);
        });
    }
}

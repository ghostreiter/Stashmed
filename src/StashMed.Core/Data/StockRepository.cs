using SQLite;
using StashMed.Core.Models;

namespace StashMed.Core.Data;

/// <summary>Stock rows: one bottle or box of an item in a stash.</summary>
public sealed class StockRepository : Repository<Stock>
{
    /// <summary>Creates the repository.</summary>
    public StockRepository(StashDatabase database, IOwnerProvider ownerProvider, TimeProvider timeProvider)
        : base(database, ownerProvider, timeProvider)
    {
    }

    /// <summary>Every stock row kept in the stash.</summary>
    public async Task<List<Stock>> ListForStashAsync(int stashId, CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        return await connection.Table<Stock>().Where(stock => stock.StashId == stashId).ToListAsync();
    }

    /// <summary>Every stock row of the item, in any stash.</summary>
    public async Task<List<Stock>> ListForItemAsync(int itemId, CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        return await connection.Table<Stock>().Where(stock => stock.ItemId == itemId).ToListAsync();
    }

    /// <summary>
    /// Adds <paramref name="delta"/> to the quantity (negative to use some up), never going below zero, and
    /// returns the new quantity. Done in SQL so two quick taps cannot overwrite each other.
    /// </summary>
    /// <exception cref="KeyNotFoundException">No stock row has <paramref name="stockId"/>.</exception>
    public async Task<int> AdjustQuantityAsync(int stockId, int delta, CancellationToken cancellationToken)
    {
        DateTime now = UtcNow;
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        int changed = await connection.ExecuteAsync(
            @"UPDATE Stock SET Quantity = MAX(0, Quantity + ?), UpdatedUtc = ? WHERE Id = ?",
            delta,
            now,
            stockId);

        if (changed == 0)
        {
            throw new KeyNotFoundException($@"No stock row with id {stockId}.");
        }

        return await connection.ExecuteScalarAsync<int>(@"SELECT Quantity FROM Stock WHERE Id = ?", stockId);
    }

    /// <summary>Records that this one row was checked now.</summary>
    public async Task MarkCheckedAsync(int stockId, CancellationToken cancellationToken)
    {
        DateTime now = UtcNow;
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(
            @"UPDATE Stock SET LastCheckedUtc = ?, UpdatedUtc = ? WHERE Id = ?",
            now,
            now,
            stockId);
    }

    /// <summary>Deletes one stock row.</summary>
    public async Task DeleteAsync(int stockId, CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(@"DELETE FROM Stock WHERE Id = ?", stockId);
    }
}

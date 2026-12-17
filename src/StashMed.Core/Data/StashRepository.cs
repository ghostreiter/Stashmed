using SQLite;
using StashMed.Core.Models;

namespace StashMed.Core.Data;

/// <summary>Stashes, and the operations that touch a stash and all of its stock together.</summary>
public sealed class StashRepository : Repository<Stash>
{
    /// <summary>Creates the repository.</summary>
    public StashRepository(StashDatabase database, IOwnerProvider ownerProvider, TimeProvider timeProvider)
        : base(database, ownerProvider, timeProvider)
    {
    }

    /// <summary>
    /// Records that the whole stash was reviewed now: the stash and every stock row in it are stamped
    /// checked, in one transaction.
    /// </summary>
    public async Task MarkCheckedAsync(int stashId, CancellationToken cancellationToken)
    {
        DateTime now = UtcNow;
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);

        await connection.RunInTransactionAsync(transaction =>
        {
            transaction.Execute(
                @"UPDATE Stash SET LastCheckedUtc = ?, UpdatedUtc = ? WHERE Id = ?",
                now,
                now,
                stashId);
            transaction.Execute(
                @"UPDATE Stock SET LastCheckedUtc = ?, UpdatedUtc = ? WHERE StashId = ?",
                now,
                now,
                stashId);
        });
    }

    /// <summary>Deletes the stash and all stock kept in it, in one transaction.</summary>
    public async Task DeleteWithStockAsync(int stashId, CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);

        await connection.RunInTransactionAsync(transaction =>
        {
            transaction.Execute(@"DELETE FROM Stock WHERE StashId = ?", stashId);
            transaction.Execute(@"DELETE FROM Stash WHERE Id = ?", stashId);
        });
    }
}

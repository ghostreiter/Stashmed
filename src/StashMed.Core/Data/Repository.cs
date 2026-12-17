using SQLite;
using StashMed.Core.Models;

namespace StashMed.Core.Data;

/// <summary>
/// Shared create, read, update and delete for user-data rows. Stamps ids, owner and timestamps so no caller
/// has to remember to.
/// </summary>
/// <typeparam name="T">The row type.</typeparam>
public abstract class Repository<T>
    where T : EntityBase, new()
{
    /// <summary>Creates a repository over <paramref name="database"/>.</summary>
    protected Repository(StashDatabase database, IOwnerProvider ownerProvider, TimeProvider timeProvider)
    {
        Database = database;
        OwnerProvider = ownerProvider;
        TimeProvider = timeProvider;
    }

    /// <summary>The encrypted user database.</summary>
    protected StashDatabase Database { get; }

    /// <summary>Owner of new rows.</summary>
    protected IOwnerProvider OwnerProvider { get; }

    /// <summary>Clock for timestamps.</summary>
    protected TimeProvider TimeProvider { get; }

    /// <summary>The row with <paramref name="id"/>, or null.</summary>
    public async Task<T?> GetAsync(int id, CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        return await connection.FindAsync<T>(id);
    }

    /// <summary>Every row.</summary>
    public async Task<List<T>> ListAsync(CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        return await connection.Table<T>().ToListAsync();
    }

    /// <summary>Inserts <paramref name="row"/>, filling GlobalId, OwnerId and timestamps when unset.</summary>
    public async Task InsertAsync(T row, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        await StampNewAsync(row, cancellationToken);
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        await connection.InsertAsync(row);
    }

    /// <summary>Saves changes to <paramref name="row"/> and refreshes its UpdatedUtc.</summary>
    public async Task UpdateAsync(T row, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        row.UpdatedUtc = UtcNow;
        SQLiteAsyncConnection connection = await Database.GetConnectionAsync(cancellationToken);
        await connection.UpdateAsync(row);
    }

    /// <summary>The current time in UTC.</summary>
    protected DateTime UtcNow => TimeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Fills the identity and timestamp columns of a row about to be inserted.</summary>
    protected async Task StampNewAsync(EntityBase row, CancellationToken cancellationToken)
    {
        DateTime now = UtcNow;

        if (row.GlobalId == Guid.Empty)
        {
            row.GlobalId = Guid.NewGuid();
        }

        if (row.OwnerId == Guid.Empty)
        {
            row.OwnerId = await OwnerProvider.GetOwnerIdAsync(cancellationToken);
        }

        row.CreatedUtc = now;
        row.UpdatedUtc = now;
    }
}

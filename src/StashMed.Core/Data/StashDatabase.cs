using SQLite;
using StashMed.Core.Models;

namespace StashMed.Core.Data;

/// <summary>
/// The encrypted user database (SQLCipher, AES-256, whole file): stashes, items and stock. Opens lazily on
/// first use and is shared for the app's lifetime.
/// </summary>
public sealed class StashDatabase : IAsyncDisposable
{
    private readonly string _path;
    private readonly IDatabaseKeyProvider _keyProvider;
    private readonly SemaphoreSlim _openLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    /// <summary>Creates the database wrapper. Nothing is opened until first use.</summary>
    public StashDatabase(string path, IDatabaseKeyProvider keyProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(keyProvider);
        _path = path;
        _keyProvider = keyProvider;
    }

    /// <summary>Full path of the database file.</summary>
    public string Path => _path;

    /// <summary>The open connection, opening and creating tables on first call.</summary>
    /// <exception cref="InvalidOperationException">SQLCipher is not the SQLite library in use.</exception>
    public async Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is { } open)
        {
            return open;
        }

        await _openLock.WaitAsync(cancellationToken);
        try
        {
            _connection ??= await OpenAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _openLock.Release();
        }
    }

    /// <summary>
    /// Closes the connection, for example before the file is copied for a backup. The next call to
    /// <see cref="GetConnectionAsync"/> opens it again.
    /// </summary>
    public async Task CloseAsync(CancellationToken cancellationToken)
    {
        await _openLock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is not null)
            {
                await _connection.CloseAsync();
                _connection = null;
            }
        }
        finally
        {
            _openLock.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await CloseAsync(CancellationToken.None);
        _openLock.Dispose();
    }

    private async Task<SQLiteAsyncConnection> OpenAsync(CancellationToken cancellationToken)
    {
        byte[] key = await _keyProvider.GetOrCreateKeyAsync(cancellationToken);
        DatabaseKeys.Validate(key);

        // A byte[] key is passed to SQLCipher as a raw key (x'...'), skipping the passphrase KDF: the key is
        // already 256 random bits.
        SQLiteConnectionString options = new(
            _path,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex,
            storeDateTimeAsTicks: true,
            key: key);
        SQLiteAsyncConnection connection = new(options);

        try
        {
            await EnsureSqlCipherAsync(connection);
            await connection.CreateTablesAsync(CreateFlags.None, typeof(Stash), typeof(Item), typeof(Stock));
            return connection;
        }
        catch
        {
            await connection.CloseAsync();
            throw;
        }
    }

    // If a plain SQLite library is loaded instead of SQLCipher (for example because sqlite-net-pcl was added
    // alongside sqlite-net-sqlcipher), the key is silently ignored and the file is written unencrypted.
    // cipher_version only returns a value under SQLCipher, so refuse to open without it.
    private static async Task EnsureSqlCipherAsync(SQLiteAsyncConnection connection)
    {
        string? cipherVersion = await connection.ExecuteScalarAsync<string?>(@"PRAGMA cipher_version");

        if (string.IsNullOrEmpty(cipherVersion))
        {
            throw new InvalidOperationException(
                @"SQLCipher is not loaded; refusing to open the user database without encryption.");
        }
    }
}

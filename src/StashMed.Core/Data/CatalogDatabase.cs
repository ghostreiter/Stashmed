using SQLite;
using StashMed.Core.Models;

namespace StashMed.Core.Data;

/// <summary>
/// The downloaded product catalog: public data, read-only, unencrypted. A new release is installed by
/// swapping in a whole file, so a failed download never damages the catalog in use.
/// </summary>
public sealed class CatalogDatabase : IAsyncDisposable
{
    private const int MaxSearchResults = 50;

    private readonly string _path;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    /// <summary>Creates the catalog wrapper. The file may not exist yet.</summary>
    public CatalogDatabase(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    /// <summary>The installed release number, or 0 when no catalog is installed.</summary>
    public async Task<int> GetReleaseAsync(CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection? connection = await GetConnectionAsync(cancellationToken);

        if (connection is null)
        {
            return 0;
        }

        CatalogInfo? info = await connection.FindAsync<CatalogInfo>(1);
        return info?.Release ?? 0;
    }

    /// <summary>The catalog package with this barcode, or null.</summary>
    public async Task<CatalogEntry?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken)
    {
        string? normalized = Barcodes.Normalize(barcode);
        SQLiteAsyncConnection? connection = await GetConnectionAsync(cancellationToken);

        if (normalized is null || connection is null)
        {
            return null;
        }

        return await connection.Table<CatalogEntry>().Where(entry => entry.Barcode == normalized).FirstOrDefaultAsync();
    }

    /// <summary>
    /// Packages whose brand or generic name contains <paramref name="text"/>, or whose NDC starts with it
    /// (hyphens ignored). At most 50, by name.
    /// </summary>
    public async Task<List<CatalogEntry>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        SQLiteAsyncConnection? connection = await GetConnectionAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(text) || connection is null)
        {
            return [];
        }

        string trimmed = text.Trim();
        string namePattern = $@"%{EscapeLike(trimmed)}%";
        string ndcDigits = new([.. trimmed.Where(char.IsAsciiDigit)]);

        return await connection.QueryAsync<CatalogEntry>(
            """
            SELECT * FROM CatalogEntry
            WHERE Name LIKE ? ESCAPE '\'
               OR GenericName LIKE ? ESCAPE '\'
               OR (? <> '' AND (REPLACE(PackageNdc, '-', '') LIKE ? || '%'
                             OR REPLACE(ProductNdc, '-', '') LIKE ? || '%'))
            ORDER BY Name, Strength
            LIMIT ?
            """,
            namePattern,
            namePattern,
            ndcDigits,
            ndcDigits,
            ndcDigits,
            MaxSearchResults);
    }

    /// <summary>
    /// Replaces the installed catalog with the downloaded file at <paramref name="downloadedPath"/>, which
    /// must be a valid catalog with a newer release. The file is moved, not copied. Returns the new release.
    /// On any failure the installed catalog is left untouched.
    /// </summary>
    /// <exception cref="InvalidDataException">The download is not a usable, newer catalog.</exception>
    public async Task<int> InstallReleaseAsync(string downloadedPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(downloadedPath);

        int newRelease = await ReadValidReleaseAsync(downloadedPath);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            int currentRelease = await ReadInstalledReleaseLockedAsync();

            if (newRelease <= currentRelease)
            {
                throw new InvalidDataException(
                    $@"Catalog release {newRelease} is not newer than installed release {currentRelease}.");
            }

            await CloseLockedAsync();

            // A rename within one folder replaces the old file in a single step, so readers see either the
            // whole old catalog or the whole new one. The download must be in the same folder (or volume) as
            // the catalog for this to hold.
            File.Move(downloadedPath, _path, overwrite: true);
            return newRelease;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _lock.WaitAsync();
        try
        {
            await CloseLockedAsync();
        }
        finally
        {
            _lock.Release();
            _lock.Dispose();
        }
    }

    private async Task<SQLiteAsyncConnection?> GetConnectionAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is null && File.Exists(_path))
            {
                _connection = OpenReadOnly(_path);
            }

            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<int> ReadInstalledReleaseLockedAsync()
    {
        if (!File.Exists(_path))
        {
            return 0;
        }

        _connection ??= OpenReadOnly(_path);
        CatalogInfo? info = await _connection.FindAsync<CatalogInfo>(1);
        return info?.Release ?? 0;
    }

    private async Task CloseLockedAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync();
            _connection = null;
        }
    }

    private static async Task<int> ReadValidReleaseAsync(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidDataException($@"Downloaded catalog not found at {path}.");
        }

        SQLiteAsyncConnection candidate = OpenReadOnly(path);
        try
        {
            CatalogInfo? info = await candidate.FindAsync<CatalogInfo>(1);
            int entries = await candidate.Table<CatalogEntry>().CountAsync();

            if (info is null || info.Release <= 0 || entries == 0)
            {
                throw new InvalidDataException(@"Downloaded catalog has no release number or no entries.");
            }

            return info.Release;
        }
        catch (SQLiteException ex)
        {
            throw new InvalidDataException(@"Downloaded catalog is not a readable catalog database.", ex);
        }
        finally
        {
            await candidate.CloseAsync();
        }
    }

    // No key: the catalog is public data and is shipped unencrypted.
    private static SQLiteAsyncConnection OpenReadOnly(string path) =>
        new(path, SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.FullMutex, storeDateTimeAsTicks: true);

    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace(@"%", @"\%").Replace(@"_", @"\_");
}

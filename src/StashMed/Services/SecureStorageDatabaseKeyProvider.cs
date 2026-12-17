using StashMed.Core.Data;

namespace StashMed.Services;

/// <summary>Keeps the database master key in SecureStorage (iOS Keychain, Android Keystore).</summary>
public sealed class SecureStorageDatabaseKeyProvider : IDatabaseKeyProvider
{
    private const string StorageKey = @"stashmed.database.master-key";

    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <inheritdoc/>
    /// <remarks>
    /// If the stored key is ever lost while the database file remains (app data restored without the
    /// Keychain, for example), the new key cannot open the old file and opening fails. That is by design:
    /// recovery is from the passphrase backup, never from a second copy of this key.
    /// </remarks>
    public async Task<byte[]> GetOrCreateKeyAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            string? stored = await SecureStorage.Default.GetAsync(StorageKey);

            if (stored is not null)
            {
                return Convert.FromBase64String(stored);
            }

            byte[] key = DatabaseKeys.Generate();
            await SecureStorage.Default.SetAsync(StorageKey, Convert.ToBase64String(key));
            return key;
        }
        finally
        {
            _lock.Release();
        }
    }
}

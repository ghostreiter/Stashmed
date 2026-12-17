namespace StashMed.Core.Data;

/// <summary>Supplies the master key that encrypts the user database.</summary>
public interface IDatabaseKeyProvider
{
    /// <summary>
    /// Returns the 32-byte master key, creating and storing a new random one on first use. The key is never
    /// derived from the backup passphrase, so the two secrets never overlap.
    /// </summary>
    Task<byte[]> GetOrCreateKeyAsync(CancellationToken cancellationToken);
}

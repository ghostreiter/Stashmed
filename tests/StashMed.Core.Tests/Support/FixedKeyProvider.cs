using StashMed.Core.Data;

namespace StashMed.Core.Tests.Support;

internal sealed class FixedKeyProvider(byte[] key) : IDatabaseKeyProvider
{
    public Task<byte[]> GetOrCreateKeyAsync(CancellationToken cancellationToken) => Task.FromResult(key);
}

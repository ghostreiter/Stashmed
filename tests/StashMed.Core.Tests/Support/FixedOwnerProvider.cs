using StashMed.Core.Data;

namespace StashMed.Core.Tests.Support;

internal sealed class FixedOwnerProvider(Guid ownerId) : IOwnerProvider
{
    public Task<Guid> GetOwnerIdAsync(CancellationToken cancellationToken) => Task.FromResult(ownerId);
}

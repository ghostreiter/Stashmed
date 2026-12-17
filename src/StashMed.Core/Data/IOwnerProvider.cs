namespace StashMed.Core.Data;

/// <summary>Supplies the id of the user who owns new rows.</summary>
public interface IOwnerProvider
{
    /// <summary>The local user's id, created once per install and stable afterwards.</summary>
    Task<Guid> GetOwnerIdAsync(CancellationToken cancellationToken);
}

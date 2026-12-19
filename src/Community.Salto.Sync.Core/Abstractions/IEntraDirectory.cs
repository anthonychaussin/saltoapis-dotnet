using Community.Salto.Sync.Core.Directory;

namespace Community.Salto.Sync.Core.Abstractions;

public interface IEntraDirectory
{
    Task<EntraUserSnapshot?> GetUserAsync(Guid objectId, CancellationToken ct);

    IAsyncEnumerable<EntraUserSnapshot> QueryUsersAsync(SyncUserFilter filter, CancellationToken ct);

    Task<EntraDeltaPage> GetUserChangesAsync(string? deltaLink, CancellationToken ct);

    Task<Stream?> GetUserPhotoAsync(Guid objectId, CancellationToken ct);

    Task<IReadOnlyList<Guid>> GetUserGroupIdsAsync(Guid objectId, CancellationToken ct);
}
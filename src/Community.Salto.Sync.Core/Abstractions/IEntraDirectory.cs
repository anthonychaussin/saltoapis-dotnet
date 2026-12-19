using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Abstractions;

public interface IEntraDirectory
{
    Task<EntraUserSnapshot?> GetUserAsync(Guid objectId, CancellationToken ct);

    /// <summary>Patches mapped profile fields on the Entra user (requires User.ReadWrite.All).</summary>
    Task UpdateUserProfileAsync(Guid objectId, UserProfile profile, CancellationToken ct);

    /// <summary>Enables or disables the Entra account (requires User.ReadWrite.All).</summary>
    Task SetAccountEnabledAsync(Guid objectId, bool enabled, CancellationToken ct);

    /// <summary>Deletes the Entra user (requires User.ReadWrite.All).</summary>
    Task DeleteUserAsync(Guid objectId, CancellationToken ct);

    /// <summary>Creates an Entra user from a Salto orphan (requires User.ReadWrite.All).</summary>
    Task<Guid> ImportUserAsync(UserProfile profile, string userPrincipalName, CancellationToken ct);

    IAsyncEnumerable<EntraUserSnapshot> QueryUsersAsync(SyncUserFilter filter, CancellationToken ct);

    Task<EntraDeltaPage> GetUserChangesAsync(string? deltaLink, CancellationToken ct);

    Task<Stream?> GetUserPhotoAsync(Guid objectId, CancellationToken ct);

    Task<IReadOnlyList<Guid>> GetUserGroupIdsAsync(Guid objectId, CancellationToken ct);
}
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Abstractions;

public sealed class SaltoUpsertOptions
{
    public bool IsCreate { get; init; }
}

public sealed class SaltoWriteResult
{
    public required string SaltoKey { get; init; }

    public bool Created { get; init; }

    public bool Updated { get; init; }
}

public interface ISaltoDirectory
{
    SaltoProduct Product { get; }

    IAsyncEnumerable<CanonicalUser> ListUsersAsync(SyncUserFilter filter, CancellationToken ct);

    Task<CanonicalUser?> GetUserAsync(string saltoKey, CancellationToken ct);

    Task<SaltoWriteResult> UpsertUserAsync(
        CanonicalUser desired,
        SaltoUpsertOptions options,
        CancellationToken ct);

    Task ApplyAccessAsync(string saltoKey, IReadOnlyList<AccessGrant> grants, CancellationToken ct);

    Task SetUserBlockedAsync(string saltoKey, bool blocked, CancellationToken ct);

    Task DeleteUserAsync(string saltoKey, CancellationToken ct);

    Task UploadPhotoAsync(string saltoKey, PhotoPayload photo, CancellationToken ct);

    Task ClearPhotoAsync(string saltoKey, CancellationToken ct);
}
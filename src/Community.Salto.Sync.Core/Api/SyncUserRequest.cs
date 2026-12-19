using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Engine;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Api;

public sealed class SyncUserRequest
{
    public Guid? EntraObjectId { get; init; }

    public string? SaltoKey { get; init; }

    public EntraUserSnapshot? EntraUserSnapshot { get; init; }

    public bool DryRun { get; init; }

    public SyncDirection? Direction { get; init; }

    /// <summary>
    /// When set (e.g. by <c>SyncAllAsync</c>), duplicate mutations for the same Entra user are skipped within the run.
    /// </summary>
    public SyncRunLedger? RunLedger { get; init; }
}
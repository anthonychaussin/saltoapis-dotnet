using Community.Salto.Sync.Core.Reports;

namespace Community.Salto.Sync.Core.Api;

/// <summary>Public SDK surface — no HTTP listeners in this package.</summary>
public interface IEntraSaltoSyncService
{
    Task<SyncReport> SyncUserAsync(SyncUserRequest request, CancellationToken ct);

    Task<SyncReport> SyncAllAsync(SyncAllRequest request, CancellationToken ct);
}
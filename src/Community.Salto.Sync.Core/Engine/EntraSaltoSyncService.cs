using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Conflicts;
using Community.Salto.Sync.Core.Persistence;
using Community.Salto.Sync.Core.Reports;
using Microsoft.Extensions.Options;

namespace Community.Salto.Sync.Core.Engine;

public sealed class EntraSaltoSyncService : IEntraSaltoSyncService
{
    private readonly EntraSaltoSyncOptions _options;
    private readonly IEntraDirectory _entra;
    private readonly ISaltoDirectory _salto;
    private readonly ICorrelationProvider _correlation;
    private readonly ISyncCheckpointProvider? _checkpoint;
    private readonly IConflictStore? _conflicts;

    public EntraSaltoSyncService(
        IOptions<EntraSaltoSyncOptions> options,
        IEntraDirectory entra,
        ISaltoDirectory salto,
        ICorrelationProvider? correlation = null,
        ISyncCheckpointProvider? checkpoint = null,
        IConflictStore? conflicts = null)
    {
        _options = options.Value;
        _entra = entra;
        _salto = salto;
        _correlation = correlation ?? NullCorrelationProvider.Instance;
        _checkpoint = checkpoint;
        _conflicts = conflicts;
    }

    public Task<SyncReport> SyncUserAsync(SyncUserRequest request, CancellationToken ct) =>
        CreateEngine().SyncUserAsync(request, ct);

    public Task<SyncReport> SyncAllAsync(SyncAllRequest request, CancellationToken ct) =>
        CreateEngine().SyncAllAsync(request, ct);

    private SyncEngine CreateEngine() =>
        new(_options, _entra, _salto, _correlation, _checkpoint, _conflicts);
}
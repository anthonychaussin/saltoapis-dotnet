namespace Community.Salto.Sync.Core.Engine;

/// <summary>
/// Idempotency guard for a single <see cref="Reports.SyncReport.RunId"/> —
/// at most one successful mutation per (EntraObjectId, <see cref="SyncMutationAction"/>).
/// </summary>
public sealed class SyncRunLedger(Guid runId)
{
    private readonly HashSet<(Guid EntraObjectId, SyncMutationAction Action)> _applied = new();
    private readonly HashSet<(string SaltoKey, SyncMutationAction Action)> _saltoApplied = new();

    public Guid RunId { get; } = runId;

    public bool TryAcquire(Guid entraObjectId, SyncMutationAction action) =>
        _applied.Add((entraObjectId, action));

    public bool TryAcquireSalto(string saltoKey, SyncMutationAction action) =>
        _saltoApplied.Add((saltoKey, action));
}
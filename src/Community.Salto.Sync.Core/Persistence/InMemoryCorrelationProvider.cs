namespace Community.Salto.Sync.Core.Persistence;

/// <summary>For unit tests only — not intended as production storage.</summary>
public sealed class InMemoryCorrelationProvider : ICorrelationProvider
{
    private readonly Dictionary<Guid, CorrelationRecord> _byEntra = new();
    private readonly Dictionary<string, Guid> _bySalto = new(StringComparer.Ordinal);

    public Task<string?> TryGetSaltoKeyAsync(Guid entraObjectId, CancellationToken ct) =>
        Task.FromResult(_byEntra.TryGetValue(entraObjectId, out var r) ? r.SaltoKey : null);

    public Task<Guid?> TryGetEntraObjectIdAsync(string saltoKey, CancellationToken ct) =>
        Task.FromResult(_bySalto.TryGetValue(saltoKey, out var id) ? id : (Guid?)null);

    public Task SaveAsync(CorrelationRecord record, CancellationToken ct)
    {
        _byEntra[record.EntraObjectId] = record;
        _bySalto[record.SaltoKey] = record.EntraObjectId;
        return Task.CompletedTask;
    }
}
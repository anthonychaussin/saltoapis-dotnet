namespace Community.Salto.Sync.Core.Persistence;

/// <summary>No-op correlation store when the host does not register persistence.</summary>
public sealed class NullCorrelationProvider : ICorrelationProvider
{
    public static NullCorrelationProvider Instance { get; } = new();

    public Task<string?> TryGetSaltoKeyAsync(Guid entraObjectId, CancellationToken ct) =>
        Task.FromResult<string?>(null);

    public Task<Guid?> TryGetEntraObjectIdAsync(string saltoKey, CancellationToken ct) =>
        Task.FromResult<Guid?>(null);

    public Task SaveAsync(CorrelationRecord record, CancellationToken ct) => Task.CompletedTask;
}
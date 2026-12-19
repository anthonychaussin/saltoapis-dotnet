namespace Community.Salto.Sync.Core.Persistence;

public sealed class InMemorySyncCheckpointProvider : ISyncCheckpointProvider
{
    private readonly Dictionary<string, SyncCheckpoint> _store = new(StringComparer.Ordinal);

    public Task<SyncCheckpoint?> LoadAsync(string scopeKey, CancellationToken ct) =>
        Task.FromResult(_store.TryGetValue(scopeKey, out var cp) ? cp : null);

    public Task SaveAsync(string scopeKey, SyncCheckpoint checkpoint, CancellationToken ct)
    {
        _store[scopeKey] = checkpoint;
        return Task.CompletedTask;
    }
}
namespace Community.Salto.Sync.Core.Persistence;

public sealed class SyncCheckpoint
{
    public string? EntraDeltaLink { get; init; }

    public string? SaltoSnapshotHash { get; init; }

    public DateTimeOffset SavedAt { get; init; } = DateTimeOffset.UtcNow;
}

public interface ISyncCheckpointProvider
{
    Task<SyncCheckpoint?> LoadAsync(string scopeKey, CancellationToken ct);

    Task SaveAsync(string scopeKey, SyncCheckpoint checkpoint, CancellationToken ct);
}
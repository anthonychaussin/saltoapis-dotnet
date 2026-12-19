using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Conflicts;

public sealed class SyncConflict
{
    public required Guid RunId { get; init; }

    public Guid? EntraObjectId { get; init; }

    public string? SaltoKey { get; init; }

    public required string FieldPath { get; init; }

    public string? EntraValue { get; init; }

    public string? SaltoValue { get; init; }

    public DateTimeOffset DetectedAt { get; init; } = DateTimeOffset.UtcNow;
}

public interface IConflictStore
{
    Task RecordAsync(SyncConflict conflict, CancellationToken ct);

    IAsyncEnumerable<SyncConflict> ListAsync(CancellationToken ct);
}
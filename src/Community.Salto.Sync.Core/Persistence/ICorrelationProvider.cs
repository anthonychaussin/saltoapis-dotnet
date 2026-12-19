using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Persistence;

public sealed class CorrelationRecord
{
    public required Guid EntraObjectId { get; init; }

    public required string SaltoKey { get; init; }

    public SaltoProduct SaltoProduct { get; init; }

    public DateTimeOffset LastSyncAt { get; init; }

    public string? LastEntraDeltaLink { get; init; }

    public string? LastKnownEntraEtag { get; init; }

    public string? LastKnownSaltoRowVersion { get; init; }
}

public interface ICorrelationProvider
{
    Task<string?> TryGetSaltoKeyAsync(Guid entraObjectId, CancellationToken ct);

    Task<Guid?> TryGetEntraObjectIdAsync(string saltoKey, CancellationToken ct);

    Task SaveAsync(CorrelationRecord record, CancellationToken ct);
}
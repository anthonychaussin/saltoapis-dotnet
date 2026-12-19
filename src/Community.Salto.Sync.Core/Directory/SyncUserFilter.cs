namespace Community.Salto.Sync.Core.Directory;

public sealed class SyncUserFilter
{
    public IReadOnlySet<Guid>? IncludeEntraGroupIds { get; init; }

    public IReadOnlySet<Guid>? ExcludeEntraGroupIds { get; init; }

    public string? GraphODataFilter { get; init; }
}
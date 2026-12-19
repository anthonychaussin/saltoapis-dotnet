using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Api;

public sealed class SyncAllRequest
{
    public bool DryRun { get; init; }

    public SyncDirection? Direction { get; init; }

    public bool UseEntraDelta { get; init; } = true;
}
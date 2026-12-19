namespace Community.Salto.Sync.Core.Directory;

public sealed class EntraDeltaPage
{
    public required IReadOnlyList<EntraUserSnapshot> Changes { get; init; }

    public string? DeltaLink { get; init; }

    public string? NextLink { get; init; }
}
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Configuration;

public sealed class AccessTarget
{
    public string? SpaceExtGroupId { get; init; }

    public string? NebulaAccessRight { get; init; }
}

public sealed class AccessMappingRules
{
    public Dictionary<Guid, AccessTarget> EntraGroupToSalto { get; init; } = new();

    public bool UseTransitiveGroups { get; init; }
}
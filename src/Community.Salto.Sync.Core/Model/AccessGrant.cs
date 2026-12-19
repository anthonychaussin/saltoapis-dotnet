namespace Community.Salto.Sync.Core.Model;

public sealed class AccessGrant
{
    public required string GrantId { get; init; }

    public DateTimeOffset? EffectiveFrom { get; init; }

    public DateTimeOffset? EffectiveTo { get; init; }
}
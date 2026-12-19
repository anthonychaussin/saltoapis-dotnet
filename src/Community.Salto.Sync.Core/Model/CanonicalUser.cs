namespace Community.Salto.Sync.Core.Model;

public sealed class CanonicalUser
{
    public Guid CorrelationId { get; set; } = Guid.NewGuid();

    public Guid? EntraObjectId { get; set; }

    public string? SaltoKey { get; set; }

    public UserProfile Profile { get; set; } = new();

    public LifecycleState Lifecycle { get; set; } = LifecycleState.Active;

    public DateTimeOffset? EffectiveFrom { get; set; }

    public DateTimeOffset? EffectiveTo { get; set; }

    public PhotoMetadata? Photo { get; set; }

    public IList<AccessGrant> Access { get; } = new List<AccessGrant>();

    public IDictionary<string, FieldRevision> FieldRevisions { get; } =
        new Dictionary<string, FieldRevision>(StringComparer.Ordinal);
}

public sealed class PhotoMetadata
{
    public string? ContentHash { get; init; }

    public string? ContentType { get; init; }

    public long? SizeBytes { get; init; }

    public string? SourceRevision { get; init; }
}
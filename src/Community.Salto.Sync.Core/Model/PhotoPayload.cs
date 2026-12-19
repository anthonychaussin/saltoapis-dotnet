namespace Community.Salto.Sync.Core.Model;

public sealed class PhotoPayload
{
    public required Stream Content { get; init; }

    public required string ContentType { get; init; }

    public string? ContentHash { get; init; }

    public long? SizeBytes { get; init; }
}
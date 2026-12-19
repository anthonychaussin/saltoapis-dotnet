using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Directory;

public sealed class EntraUserSnapshot
{
    public required Guid ObjectId { get; init; }

    public bool AccountEnabled { get; init; } = true;

    public bool Deleted { get; init; }

    public string? EmployeeId { get; init; }

    public UserProfile Profile { get; init; } = new();

    public string? Etag { get; init; }

    public DateTimeOffset? LastModified { get; init; }

    public PhotoMetadata? Photo { get; init; }
}
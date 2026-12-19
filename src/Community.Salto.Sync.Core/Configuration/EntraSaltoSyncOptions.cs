using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Configuration;

public sealed class EntraSaltoSyncOptions
{
    public const string SectionName = "EntraSaltoSync";

    public SaltoProduct Product { get; set; } = SaltoProduct.Space;

    public SyncDirection DefaultDirection { get; set; } = SyncDirection.EntraToSalto;

    public ConflictPolicy ConflictPolicy { get; set; } = ConflictPolicy.LastWriteWins;

    public OrphanPolicy OrphanPolicy { get; set; } = OrphanPolicy.ReportOnly;

    public PhotoMissingPolicy PhotoMissingPolicy { get; set; } = PhotoMissingPolicy.Skip;

    public bool SyncPhotos { get; set; }

    public bool SyncAccess { get; set; }

    public LifecyclePolicy Lifecycle { get; set; } = new();

    public IReadOnlyList<FieldMappingEntry> FieldMappings { get; set; } = DefaultFieldMappings();

    public AccessMappingRules AccessMapping { get; set; } = new();

    /// <summary>When true, <c>extUserId</c> / Salto key is <c>entra:{objectId}</c>.</summary>
    public bool CorrelateByEntraObjectIdAsSaltoKey { get; set; } = true;

    public Func<Guid, string>? SaltoKeyFactory { get; set; }

    public IReadOnlySet<Guid>? IncludeEntraGroupIds { get; set; }

    public string CheckpointScopeKey { get; set; } = "default";

    /// <summary>Builds UPN for <see cref="OrphanPolicy.ImportToEntra"/> when email is missing.</summary>
    public Func<CanonicalUser, string>? OrphanImportUserPrincipalNameFactory { get; set; }

    public static IReadOnlyList<FieldMappingEntry> DefaultFieldMappings() =>
    [
        new FieldMappingEntry { FieldPath = "Profile.GivenName", Direction = FieldSyncDirection.EntraToSalto },
        new FieldMappingEntry { FieldPath = "Profile.FamilyName", Direction = FieldSyncDirection.EntraToSalto },
        new FieldMappingEntry { FieldPath = "Profile.DisplayName", Direction = FieldSyncDirection.EntraToSalto },
        new FieldMappingEntry { FieldPath = "Profile.Title", Direction = FieldSyncDirection.EntraToSalto },
        new FieldMappingEntry { FieldPath = "Profile.Email", Direction = FieldSyncDirection.EntraToSalto },
        new FieldMappingEntry { FieldPath = "Profile.MobilePhone", Direction = FieldSyncDirection.EntraToSalto },
    ];
}
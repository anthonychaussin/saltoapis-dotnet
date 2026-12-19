namespace Community.Salto.Sync.Core.Configuration;

public sealed class FieldMappingEntry
{
    public required string FieldPath { get; init; }

    public FieldSyncDirection Direction { get; set; } = FieldSyncDirection.None;

    public FieldSourcePreference? ConflictSourcePreference { get; set; }
}

public enum FieldSourcePreference
{
    Entra = 0,
    Salto = 1,
}
namespace Community.Salto.Sync.Core.Configuration;

public sealed class FieldMappingEntry
{
    public required string FieldPath { get; init; }

    public FieldSyncDirection Direction { get; init; } = FieldSyncDirection.None;

    public FieldSourcePreference? ConflictSourcePreference { get; init; }
}

public enum FieldSourcePreference
{
    Entra = 0,
    Salto = 1,
}
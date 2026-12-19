namespace Community.Salto.Sync.Core.Model;

public enum FieldSource
{
    Entra = 0,
    Salto = 1,
}

public sealed class FieldRevision
{
    public FieldSource Source { get; init; }

    public string? EntraVersion { get; init; }

    public string? SaltoVersion { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}
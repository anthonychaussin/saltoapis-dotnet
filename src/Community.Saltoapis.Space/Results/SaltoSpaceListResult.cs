namespace Community.Saltoapis.Space.Results;

/// <summary>
/// Simplified list response with items and SHIP envelope metadata.
/// </summary>
public sealed class SaltoSpaceListResult<T>
{
    public static SaltoSpaceListResult<T> Empty { get; } = new() { Items = Array.Empty<T>() };

    public required IReadOnlyList<T> Items { get; init; }

    public bool? Success { get; init; }

    public string? Message { get; init; }
}
namespace Community.Saltoapis.Space.Results;

/// <summary>
/// Simplified single-item response with SHIP envelope metadata.
/// </summary>
public sealed class SaltoSpaceResult<T>
{
    public T? Value { get; init; }

    public bool? Success { get; init; }

    public string? Message { get; init; }
}
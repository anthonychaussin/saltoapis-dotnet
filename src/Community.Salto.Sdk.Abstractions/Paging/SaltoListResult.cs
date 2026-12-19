namespace Community.Salto.Sdk.Abstractions.Paging;

/// <summary>Simplified list response with items and optional envelope metadata.</summary>
public sealed class SaltoListResult<T>
{
    public static SaltoListResult<T> Empty { get; } = new() { Items = Array.Empty<T>() };

    public required IReadOnlyList<T> Items { get; init; }

  /// <summary>Opaque continuation token for the next page, if any.</summary>
    public string? NextPageToken { get; init; }

    public bool? Success { get; init; }

    public string? Message { get; init; }
}
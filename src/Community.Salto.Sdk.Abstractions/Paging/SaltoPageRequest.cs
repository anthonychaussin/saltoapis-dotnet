namespace Community.Salto.Sdk.Abstractions.Paging;

/// <summary>Token-based page request shared by gRPC Nebula-style list APIs.</summary>
public sealed class SaltoPageRequest
{
    public int? PageSize { get; init; }

    public string? PageToken { get; init; }

    public string? Filter { get; init; }
}
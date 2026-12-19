using Community.Salto.Sdk.Abstractions.Paging;

namespace Community.Salto.Nebula.Resources;

/// <summary>Nebula-specific page request (re-exports shared token paging).</summary>
public sealed class SaltoNebulaPageRequest
{
    public int? PageSize { get; init; }

    public string? PageToken { get; init; }

    public string? Filter { get; init; }

    public SaltoPageRequest ToShared() => new()
    {
        PageSize = PageSize,
        PageToken = PageToken,
        Filter = Filter,
    };

    public static SaltoNebulaPageRequest? FromShared(SaltoPageRequest? page) =>
        page is null ? null : new SaltoNebulaPageRequest
        {
            PageSize = page.PageSize,
            PageToken = page.PageToken,
            Filter = page.Filter,
        };
}
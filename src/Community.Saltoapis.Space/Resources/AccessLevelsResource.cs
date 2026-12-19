using Community.Saltoapis.Space.Generated.Api.V1.AccessLevels;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>Helpers for <c>/api/v1/AccessLevels</c>.</summary>
public sealed class AccessLevelsResource
{
    private readonly AccessLevelsRequestBuilder _accessLevels;

    internal AccessLevelsResource(AccessLevelsRequestBuilder accessLevels) =>
        _accessLevels = accessLevels;

    public async Task<SaltoSpaceListResult<SaltoAccessLevel>> ListPageAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        var raw = await ListPageRawAsync(page, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoAccessLevel?> ListPageRawAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default) =>
        _accessLevels.Filtered.GetAsync(config =>
        {
            if (page is null)
            {
                return;
            }

            config.QueryParameters.MaxCount = page.MaxCount;
            config.QueryParameters.StartingFromExtGroupId = page.StartingAfterId;
        }, cancellationToken);

    public async Task<SaltoSpaceListResult<SaltoAccessLevel>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        var raw = await ListAllRawAsync(cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoAccessLevel?> ListAllRawAsync(CancellationToken cancellationToken = default) =>
        _accessLevels.GetAsync(cancellationToken: cancellationToken);

    public IAsyncEnumerable<SaltoAccessLevel> EnumerateAsync(
        SaltoSpacePageRequest? initialPage = null,
        CancellationToken cancellationToken = default) =>
        SaltoSpacePaging.EnumerateFilteredAsync(
            ListPageAsync,
            a => a.ExtGroupId,
            initialPage,
            cancellationToken);

    public async Task<SaltoSpaceResult<SaltoAccessLevel>> GetAsync(
        string extGroupId,
        CancellationToken cancellationToken = default)
    {
        var raw = await GetRawAsync(extGroupId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfSaltoAccessLevel?> GetRawAsync(string extGroupId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extGroupId);
        return _accessLevels[extGroupId].GetAsync(cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceResult<string>> CreateAsync(
        SaltoAccessLevel accessLevel,
        CancellationToken cancellationToken = default)
    {
        var raw = await CreateRawAsync(accessLevel, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfstring?> CreateRawAsync(
        SaltoAccessLevel accessLevel,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(accessLevel);
        return _accessLevels.PostAsync(accessLevel, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> UpdateAsync(
        string extGroupId,
        SaltoAccessLevel accessLevel,
        CancellationToken cancellationToken = default)
    {
        var raw = await UpdateRawAsync(extGroupId, accessLevel, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> UpdateRawAsync(
        string extGroupId,
        SaltoAccessLevel accessLevel,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extGroupId);
        ArgumentNullException.ThrowIfNull(accessLevel);
        return _accessLevels[extGroupId].PutAsync(accessLevel, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> DeleteAsync(
        string extGroupId,
        CancellationToken cancellationToken = default)
    {
        var raw = await DeleteRawAsync(extGroupId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> DeleteRawAsync(string extGroupId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extGroupId);
        return _accessLevels[extGroupId].DeleteAsync(cancellationToken: cancellationToken);
    }
}
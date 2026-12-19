using Community.Saltoapis.Space.Generated.Api.V1.Zones;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>Helpers for <c>/api/v1/Zones</c>.</summary>
public sealed class ZonesResource
{
    private readonly ZonesRequestBuilder _zones;

    internal ZonesResource(ZonesRequestBuilder zones) => _zones = zones;

    public async Task<SaltoSpaceListResult<SaltoZone>> ListPageAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        var raw = await ListPageRawAsync(page, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoZone?> ListPageRawAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default) =>
        _zones.Filtered.GetAsync(config =>
        {
            if (page is null)
            {
                return;
            }

            config.QueryParameters.MaxCount = page.MaxCount;
            config.QueryParameters.StartingFromExtZoneId = page.StartingAfterId;
        }, cancellationToken);

    public async Task<SaltoSpaceListResult<SaltoZone>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        var raw = await ListAllRawAsync(cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoZone?> ListAllRawAsync(CancellationToken cancellationToken = default) =>
        _zones.GetAsync(cancellationToken: cancellationToken);

    public IAsyncEnumerable<SaltoZone> EnumerateAsync(
        SaltoSpacePageRequest? initialPage = null,
        CancellationToken cancellationToken = default) =>
        SaltoSpacePaging.EnumerateFilteredAsync(ListPageAsync, z => z.ExtZoneId, initialPage, cancellationToken);

    public async Task<SaltoSpaceResult<SaltoZone>> GetAsync(string extZoneId, CancellationToken cancellationToken = default)
    {
        var raw = await GetRawAsync(extZoneId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfSaltoZone?> GetRawAsync(string extZoneId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extZoneId);
        return _zones[extZoneId].GetAsync(cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceResult<string>> CreateAsync(SaltoZone zone, CancellationToken cancellationToken = default)
    {
        var raw = await CreateRawAsync(zone, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfstring?> CreateRawAsync(SaltoZone zone, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return _zones.PostAsync(zone, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> UpdateAsync(
        string extZoneId,
        SaltoZone zone,
        CancellationToken cancellationToken = default)
    {
        var raw = await UpdateRawAsync(extZoneId, zone, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> UpdateRawAsync(
        string extZoneId,
        SaltoZone zone,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extZoneId);
        ArgumentNullException.ThrowIfNull(zone);
        return _zones[extZoneId].PutAsync(zone, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> DeleteAsync(string extZoneId, CancellationToken cancellationToken = default)
    {
        var raw = await DeleteRawAsync(extZoneId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> DeleteRawAsync(string extZoneId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extZoneId);
        return _zones[extZoneId].DeleteAsync(cancellationToken: cancellationToken);
    }
}
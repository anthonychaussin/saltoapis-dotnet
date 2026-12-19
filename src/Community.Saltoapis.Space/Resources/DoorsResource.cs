using Community.Saltoapis.Space.Generated.Api.V1.Doors;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>Helpers for <c>/api/v1/Doors</c>.</summary>
public sealed class DoorsResource
{
    private readonly DoorsRequestBuilder _doors;

    internal DoorsResource(DoorsRequestBuilder doors) => _doors = doors;

    public async Task<SaltoSpaceListResult<SaltoDoor>> ListPageAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        var raw = await ListPageRawAsync(page, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public async Task<ResponseOfIEnumerableOfSaltoDoor?> ListPageRawAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default) =>
        await _doors.Filtered.GetAsync(config =>
        {
            if (page is null)
            {
                return;
            }

            config.QueryParameters.MaxCount = page.MaxCount;
            config.QueryParameters.StartingFromExtDoorId = page.StartingAfterId;
        }, cancellationToken).ConfigureAwait(false);

    public async Task<SaltoSpaceListResult<SaltoDoor>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        var raw = await ListAllRawAsync(cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoDoor?> ListAllRawAsync(CancellationToken cancellationToken = default) =>
        _doors.GetAsync(cancellationToken: cancellationToken);

    public IAsyncEnumerable<SaltoDoor> EnumerateAsync(
        SaltoSpacePageRequest? initialPage = null,
        CancellationToken cancellationToken = default) =>
        SaltoSpacePaging.EnumerateFilteredAsync(ListPageAsync, d => d.ExtDoorId, initialPage, cancellationToken);

    public async Task<SaltoSpaceResult<SaltoDoor>> GetAsync(
        string extDoorId,
        CancellationToken cancellationToken = default)
    {
        var raw = await GetRawAsync(extDoorId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfSaltoDoor?> GetRawAsync(string extDoorId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extDoorId);
        return _doors[extDoorId].GetAsync(cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceResult<string>> CreateAsync(
        SaltoDoor door,
        CancellationToken cancellationToken = default)
    {
        var raw = await CreateRawAsync(door, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfstring?> CreateRawAsync(SaltoDoor door, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(door);
        return _doors.PostAsync(door, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> UpdateAsync(
        string extDoorId,
        SaltoDoor door,
        CancellationToken cancellationToken = default)
    {
        var raw = await UpdateRawAsync(extDoorId, door, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> UpdateRawAsync(
        string extDoorId,
        SaltoDoor door,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extDoorId);
        ArgumentNullException.ThrowIfNull(door);
        return _doors[extDoorId].PutAsync(door, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> DeleteAsync(
        string extDoorId,
        CancellationToken cancellationToken = default)
    {
        var raw = await DeleteRawAsync(extDoorId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> DeleteRawAsync(string extDoorId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extDoorId);
        return _doors[extDoorId].DeleteAsync(cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceListResult<DoorOpenStatus>> OpenOnlineAsync(
        string extDoorId,
        CancellationToken cancellationToken = default)
    {
        var raw = await OpenOnlineRawAsync(extDoorId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfDoorOpenStatus?> OpenOnlineRawAsync(
        string extDoorId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extDoorId);
        return _doors.OnlineDoorOpen[extDoorId].GetAsync(cancellationToken: cancellationToken);
    }
}
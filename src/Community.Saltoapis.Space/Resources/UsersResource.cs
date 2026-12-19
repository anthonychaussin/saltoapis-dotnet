using Community.Saltoapis.Space.Generated.Api.V1.Users;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>Helpers for <c>/api/v1/Users</c>.</summary>
public sealed class UsersResource
{
    private readonly UsersRequestBuilder _users;

    internal UsersResource(UsersRequestBuilder users) => _users = users;

    public async Task<SaltoSpaceListResult<SaltoUser>> ListPageAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        var raw = await ListPageRawAsync(page, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoUser?> ListPageRawAsync(
        SaltoSpacePageRequest? page = null,
        CancellationToken cancellationToken = default) =>
        _users.Filtered.GetAsync(config =>
        {
            if (page is null)
            {
                return;
            }

            config.QueryParameters.MaxCount = page.MaxCount;
            config.QueryParameters.StartingFromExtUserId = page.StartingAfterId;
        }, cancellationToken);

    public async Task<SaltoSpaceListResult<SaltoUser>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        var raw = await ListAllRawAsync(cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoUser?> ListAllRawAsync(CancellationToken cancellationToken = default) =>
        _users.GetAsync(cancellationToken: cancellationToken);

    public IAsyncEnumerable<SaltoUser> EnumerateAsync(
        SaltoSpacePageRequest? initialPage = null,
        CancellationToken cancellationToken = default) =>
        SaltoSpacePaging.EnumerateFilteredAsync(ListPageAsync, u => u.ExtUserId, initialPage, cancellationToken);

    public async Task<SaltoSpaceResult<SaltoUser>> GetAsync(string extUserId, CancellationToken cancellationToken = default)
    {
        var raw = await GetRawAsync(extUserId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfSaltoUser?> GetRawAsync(string extUserId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        return _users[extUserId].GetAsync(cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceResult<string>> CreateAsync(SaltoUser user, CancellationToken cancellationToken = default)
    {
        var raw = await CreateRawAsync(user, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfstring?> CreateRawAsync(SaltoUser user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        return _users.PostAsync(user, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> UpdateAsync(
        string extUserId,
        SaltoUser user,
        CancellationToken cancellationToken = default)
    {
        var raw = await UpdateRawAsync(extUserId, user, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> UpdateRawAsync(
        string extUserId,
        SaltoUser user,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        ArgumentNullException.ThrowIfNull(user);
        return _users[extUserId].PutAsync(user, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> DeleteAsync(string extUserId, CancellationToken cancellationToken = default)
    {
        var raw = await DeleteRawAsync(extUserId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> DeleteRawAsync(string extUserId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        return _users[extUserId].DeleteAsync(cancellationToken: cancellationToken);
    }
}
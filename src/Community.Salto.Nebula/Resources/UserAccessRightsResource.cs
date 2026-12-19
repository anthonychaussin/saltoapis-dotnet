using Community.Salto.Nebula.Exceptions;
using Community.Salto.Sdk.Abstractions.Paging;
using Grpc.Core;
using Saltoapis.Nebula.User.V1;

namespace Community.Salto.Nebula.Resources;

public sealed class UserAccessRightsResource
{
    private readonly UserService.UserServiceClient _users;
    private readonly string _parent;

    internal UserAccessRightsResource(UserService.UserServiceClient users, string parent)
    {
        _users = users;
        _parent = parent;
    }

    public async Task<SaltoListResult<UserAccessRight>> ListPageAsync(
        string userName,
        SaltoNebulaPageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        var request = new ListUserAccessRightsRequest
        {
            Parent = userName,
            PageSize = page?.PageSize ?? 0,
            PageToken = page?.PageToken ?? string.Empty,
        };

        try
        {
            var response = await _users.ListUserAccessRightsAsync(request, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            return new SaltoListResult<UserAccessRight>
            {
                Items = response.UserAccessRights,
                NextPageToken = string.IsNullOrEmpty(response.NextPageToken) ? null : response.NextPageToken,
                Success = true,
            };
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public IAsyncEnumerable<UserAccessRight> EnumerateAsync(
        string userName,
        SaltoNebulaPageRequest? initialPage = null,
        CancellationToken cancellationToken = default)
    {
        return SaltoNebulaPaging.EnumerateAsync(
            (page, ct) => ListPageAsync(userName, page, ct),
            initialPage,
            cancellationToken);
    }

    public async Task<UserAccessRight> CreateAsync(
        string userName,
        UserAccessRight accessRight,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentNullException.ThrowIfNull(accessRight);
        try
        {
            return await _users
                .CreateUserAccessRightAsync(new CreateUserAccessRightRequest
                {
                    Parent = userName,
                    UserAccessRight = accessRight,
                }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public async Task DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        try
        {
            await _users.DeleteUserAccessRightAsync(new DeleteUserAccessRightRequest { Name = name },
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }
}
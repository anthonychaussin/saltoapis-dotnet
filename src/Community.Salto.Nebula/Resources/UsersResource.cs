using Community.Salto.Nebula.Exceptions;
using Community.Salto.Sdk.Abstractions.Paging;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using NebulaUser = Saltoapis.Nebula.User.V1.User;
using Saltoapis.Nebula.User.V1;

namespace Community.Salto.Nebula.Resources;

public sealed class UsersResource
{
    private readonly UserService.UserServiceClient _users;
    private readonly string _parent;

    internal UsersResource(UserService.UserServiceClient users, string parent)
    {
        _users = users;
        _parent = parent;
    }

    public async Task<SaltoListResult<NebulaUser>> ListPageAsync(
        SaltoNebulaPageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ListUsersRequest
        {
            Parent = _parent,
            PageSize = page?.PageSize ?? 0,
            PageToken = page?.PageToken ?? string.Empty,
            Filter = page?.Filter ?? string.Empty,
        };

        try
        {
            var response = await _users.ListUsersAsync(request, cancellationToken: cancellationToken).ConfigureAwait(false);
            return new SaltoListResult<NebulaUser>
            {
                Items = response.Users,
                NextPageToken = string.IsNullOrEmpty(response.NextPageToken) ? null : response.NextPageToken,
                Success = true,
            };
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public IAsyncEnumerable<NebulaUser> EnumerateAsync(
        SaltoNebulaPageRequest? initialPage = null,
        CancellationToken cancellationToken = default) =>
        SaltoNebulaPaging.EnumerateAsync(ListPageAsync, initialPage, cancellationToken);

    public async Task<NebulaUser> GetAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        try
        {
            return await _users.GetUserAsync(new GetUserRequest { Name = name }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public async Task<NebulaUser> CreateAsync(NebulaUser user, string? userId = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        var request = new CreateUserRequest
        {
            Parent = _parent,
            User = user,
            UserId = userId ?? string.Empty,
        };

        try
        {
            return await _users.CreateUserAsync(request, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public async Task<NebulaUser> UpdateAsync(
        NebulaUser user,
        IEnumerable<string> fieldMaskPaths,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        var mask = new FieldMask();
        mask.Paths.AddRange(fieldMaskPaths);

        var request = new UpdateUserRequest
        {
            User = user,
            UpdateMask = mask,
        };

        try
        {
            return await _users.UpdateUserAsync(request, cancellationToken: cancellationToken).ConfigureAwait(false);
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
            await _users.DeleteUserAsync(new DeleteUserRequest { Name = name }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public async Task BlockAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        try
        {
            await _users.BlockUserAsync(new BlockUserRequest { Name = name }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public async Task UnblockAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        try
        {
            await _users.UnblockUserAsync(new UnblockUserRequest { Name = name }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }
}
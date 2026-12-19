using Community.Salto.Nebula.Exceptions;
using Community.Salto.Sdk.Abstractions.Paging;
using Grpc.Core;
using Saltoapis.Nebula.AccessRight.V1;

namespace Community.Salto.Nebula.Resources;

public sealed class AccessRightsResource
{
    private readonly AccessRightService.AccessRightServiceClient _accessRights;
    private readonly string _parent;

    internal AccessRightsResource(AccessRightService.AccessRightServiceClient accessRights, string parent)
    {
        _accessRights = accessRights;
        _parent = parent;
    }

    public async Task<SaltoListResult<AccessRight>> ListPageAsync(
        SaltoNebulaPageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ListAccessRightsRequest
        {
            Parent = _parent,
            PageSize = page?.PageSize ?? 0,
            PageToken = page?.PageToken ?? string.Empty,
            Filter = page?.Filter ?? string.Empty,
        };

        try
        {
            var response = await _accessRights.ListAccessRightsAsync(request, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            return new SaltoListResult<AccessRight>
            {
                Items = response.AccessRights,
                NextPageToken = string.IsNullOrEmpty(response.NextPageToken) ? null : response.NextPageToken,
                Success = true,
            };
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }
    }

    public IAsyncEnumerable<AccessRight> EnumerateAsync(
        SaltoNebulaPageRequest? initialPage = null,
        CancellationToken cancellationToken = default) =>
        SaltoNebulaPaging.EnumerateAsync(ListPageAsync, initialPage, cancellationToken);
}
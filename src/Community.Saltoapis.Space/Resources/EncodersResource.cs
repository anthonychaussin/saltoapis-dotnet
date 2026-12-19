using Community.Saltoapis.Space.Generated.Api.V1.Encoders;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>
/// Helpers for <c>/api/v1/Encoders</c>. The OpenAPI surface is read-only (list); no item CRUD endpoints are defined.
/// </summary>
public sealed class EncodersResource
{
    private readonly EncodersRequestBuilder _encoders;

    internal EncodersResource(EncodersRequestBuilder encoders) => _encoders = encoders;

    public async Task<SaltoSpaceListResult<SaltoEncoder>> ListAsync(
        SaltoSpaceEncoderListRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var raw = await ListRawAsync(request, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromList(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfIEnumerableOfSaltoEncoder?> ListRawAsync(
        SaltoSpaceEncoderListRequest? request = null,
        CancellationToken cancellationToken = default) =>
        _encoders.GetAsync(config =>
        {
            if (request is null)
            {
                return;
            }

            config.QueryParameters.MaxRows = request.MaxRows;
        }, cancellationToken);

    public Task<SaltoSpaceListResult<SaltoEncoder>> ListAllAsync(CancellationToken cancellationToken = default) =>
        ListAsync(cancellationToken: cancellationToken);

    public IAsyncEnumerable<SaltoEncoder> EnumerateAsync(CancellationToken cancellationToken = default) =>
        SaltoSpacePaging.EnumerateOnceAsync(ListAllAsync, cancellationToken);
}
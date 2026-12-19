using Community.Saltoapis.Space.Generated.Api.V1.Keys;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>Helpers for physical key operations at encoders.</summary>
public sealed class KeysResource
{
    private readonly KeysRequestBuilder _keys;

    internal KeysResource(KeysRequestBuilder keys) => _keys = keys;

    public async Task<SaltoSpaceResult<SaltoKeyResult>> AssignNewKeyAsync(
        string extUserId,
        string encoderId,
        bool returnRomCode = false,
        int? timeoutSeconds = null,
        bool skipKeyRemoval = false,
        CancellationToken cancellationToken = default)
    {
        var raw = await AssignNewKeyRawAsync(
            extUserId,
            encoderId,
            returnRomCode,
            timeoutSeconds,
            skipKeyRemoval,
            cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfSaltoKeyResult?> AssignNewKeyRawAsync(
        string extUserId,
        string encoderId,
        bool returnRomCode = false,
        int? timeoutSeconds = null,
        bool skipKeyRemoval = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(encoderId);

        var body = new SaltoKeyRequest
        {
            ExtUserId = extUserId,
            EncoderId = encoderId,
            ReturnRomCode = returnRomCode,
            TimeoutSeconds = timeoutSeconds,
            SkipKeyRemoval = skipKeyRemoval,
        };

        return _keys.AssignNewKey.PostAsync(body, cancellationToken: cancellationToken);
    }

    public async Task<SaltoSpaceOperationResult> CancelKeyAsync(
        string extUserId,
        CancellationToken cancellationToken = default)
    {
        var raw = await CancelKeyRawAsync(extUserId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromBase(raw?.Success, raw?.Message);
    }

    public Task<ResponseBase?> CancelKeyRawAsync(string extUserId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        return _keys.CancelKey.PostAsync(config =>
        {
            config.QueryParameters.ExtUserId = extUserId;
        }, cancellationToken);
    }

    public async Task<SaltoSpaceResult<SaltoKeyResult>> UpdateCurrentKeyAsync(
        SaltoKeyRequest request,
        CancellationToken cancellationToken = default)
    {
        var raw = await UpdateCurrentKeyRawAsync(request, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfSaltoKeyResult?> UpdateCurrentKeyRawAsync(
        SaltoKeyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _keys.UpdateCurrentKey.PostAsync(request, cancellationToken: cancellationToken);
    }
}
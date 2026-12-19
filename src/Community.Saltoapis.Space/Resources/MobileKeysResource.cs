using Community.Saltoapis.Space.Generated.Api.V1.MobileKeys;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>
/// JustIN mobile key command endpoints. The OpenAPI spec exposes action URLs only (no entity list/CRUD).
/// </summary>
public sealed class MobileKeysResource
{
    private readonly MobileKeysRequestBuilder _mobileKeys;

    internal MobileKeysResource(MobileKeysRequestBuilder mobileKeys) => _mobileKeys = mobileKeys;

    public async Task<SaltoSpaceResult<string>> AssignUserMobileKeyAsync(
        string extUserId,
        CancellationToken cancellationToken = default)
    {
        var raw = await AssignUserMobileKeyRawAsync(extUserId, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfstring?> AssignUserMobileKeyRawAsync(
        string extUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        return _mobileKeys.AssignUserMobileKey.PutAsync(config =>
        {
            config.QueryParameters.ExtUserId = extUserId;
        }, cancellationToken);
    }

    public async Task<SaltoSpaceResult<MobileKey>> AssignUserMobileKeySdkAsync(
        string extUserId,
        string mobilePhoneId,
        int? dataType = null,
        CancellationToken cancellationToken = default)
    {
        var raw = await AssignUserMobileKeySdkRawAsync(extUserId, mobilePhoneId, dataType, cancellationToken)
            .ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfMobileKey?> AssignUserMobileKeySdkRawAsync(
        string extUserId,
        string mobilePhoneId,
        int? dataType = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobilePhoneId);
        return _mobileKeys.AssignUserMobileKeySdk.PutAsync(config =>
        {
            config.QueryParameters.ExtUserId = extUserId;
            config.QueryParameters.MobilePhonedId = mobilePhoneId;
            config.QueryParameters.DataType = dataType;
        }, cancellationToken);
    }

    public async Task<SaltoSpaceResult<string>> AssignNonUserMobileKeyAsync(
        SaltoKeyData keyData,
        string phoneNumber,
        string? keyId = null,
        bool returnKeyId = false,
        CancellationToken cancellationToken = default)
    {
        var raw = await AssignNonUserMobileKeyRawAsync(keyData, phoneNumber, keyId, returnKeyId, cancellationToken)
            .ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfstring?> AssignNonUserMobileKeyRawAsync(
        SaltoKeyData keyData,
        string phoneNumber,
        string? keyId = null,
        bool returnKeyId = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(keyData);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);
        return _mobileKeys.AssignNonUserMobileKey.PostAsync(keyData, config =>
        {
            config.QueryParameters.PhoneNumber = phoneNumber;
            config.QueryParameters.KeyId = keyId;
            config.QueryParameters.ReturnKeyId = returnKeyId ? "true" : null;
        }, cancellationToken);
    }

    public Task<Stream?> CancelUserKeyRawAsync(
        string extUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extUserId);
        return _mobileKeys.CancelUserKey.PutAsync(config =>
        {
            config.QueryParameters.ExtUserId = extUserId;
        }, cancellationToken);
    }

    public Task<Stream?> CancelMobileKeyRawAsync(
        string keyId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        return _mobileKeys.CancelMobileKey.PutAsync(config =>
        {
            config.QueryParameters.KeyId = keyId;
        }, cancellationToken);
    }

    public async Task<SaltoSpaceResult<SaltoJustInAuditEvent>> DecipherJustInAuditTrailAsync(
        SaltoJustInAuditTrailRequest request,
        CancellationToken cancellationToken = default)
    {
        var raw = await DecipherJustInAuditTrailRawAsync(request, cancellationToken).ConfigureAwait(false);
        return SaltoSpaceResponseMapper.FromItem(raw?.Success, raw?.Message, raw?.Data);
    }

    public Task<ResponseOfSaltoJustInAuditEvent?> DecipherJustInAuditTrailRawAsync(
        SaltoJustInAuditTrailRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _mobileKeys.DecipherJustInMobileSdkAuditTrail.PostAsync(request, cancellationToken: cancellationToken);
    }
}
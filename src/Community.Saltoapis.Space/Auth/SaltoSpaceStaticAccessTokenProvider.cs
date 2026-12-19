using Microsoft.Kiota.Abstractions.Authentication;

namespace Community.Saltoapis.Space.Auth;

/// <summary>
/// Returns a fixed bearer token for Kiota requests.
/// </summary>
public sealed class SaltoSpaceStaticAccessTokenProvider : IAccessTokenProvider
{
    private readonly string _accessToken;

    public SaltoSpaceStaticAccessTokenProvider(string accessToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        _accessToken = accessToken;
        AllowedHostsValidator = new AllowedHostsValidator();
    }

    public AllowedHostsValidator AllowedHostsValidator { get; }

    public Task<string> GetAuthorizationTokenAsync(
        Uri uri,
        Dictionary<string, object>? additionalAuthenticationContext = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_accessToken);
}
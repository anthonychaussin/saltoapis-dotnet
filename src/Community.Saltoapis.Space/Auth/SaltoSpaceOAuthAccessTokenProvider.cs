using Microsoft.Kiota.Abstractions.Authentication;
using Community.Saltoapis.Space.Configuration;

namespace Community.Saltoapis.Space.Auth;

/// <summary>
/// Kiota <see cref="IAccessTokenProvider"/> backed by <see cref="SaltoSpaceTokenService"/>.
/// </summary>
public sealed class SaltoSpaceOAuthAccessTokenProvider : IAccessTokenProvider
{
    private readonly SaltoSpaceTokenService _tokenService;

    public SaltoSpaceOAuthAccessTokenProvider(SaltoSpaceTokenService tokenService, SaltoSpaceClientOptions options)
    {
        _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
        ArgumentNullException.ThrowIfNull(options);
        AllowedHostsValidator = new AllowedHostsValidator([
            new Uri(options.ApiBaseUrl).Host,
            new Uri(options.TokenEndpoint).Host,
        ]);
    }

    public AllowedHostsValidator AllowedHostsValidator { get; }

    public Task<string> GetAuthorizationTokenAsync(
        Uri uri,
        Dictionary<string, object>? additionalAuthenticationContext = null,
        CancellationToken cancellationToken = default) =>
        _tokenService.GetAccessTokenAsync(cancellationToken);
}
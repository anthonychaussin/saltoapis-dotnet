using System.Net.Http.Headers;
using System.Text.Json;
using Community.Saltoapis.Space.Configuration;
using Community.Saltoapis.Space.Exceptions;

namespace Community.Saltoapis.Space.Auth;

/// <summary>
/// Acquires and caches OAuth 2.0 client-credentials tokens for Salto Space.
/// </summary>
public sealed class SaltoSpaceTokenService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient _httpClient;
    private readonly SaltoSpaceClientOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private string? _accessToken;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public SaltoSpaceTokenService(HttpClient httpClient, SaltoSpaceClientOptions options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _options.Validate();
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (HasValidCachedToken())
        {
            return _accessToken!;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (HasValidCachedToken())
            {
                return _accessToken!;
            }

            var token = await AcquireClientCredentialsTokenAsync(cancellationToken).ConfigureAwait(false);
            _accessToken = token.AccessToken;
            _expiresAt = token.ExpiresAt;
            return _accessToken;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task InvalidateAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _accessToken = null;
            _expiresAt = DateTimeOffset.MinValue;
        }
        finally
        {
            _gate.Release();
        }
    }

    private bool HasValidCachedToken() =>
        _accessToken is not null
        && _expiresAt > DateTimeOffset.UtcNow.Add(_options.AccessTokenRefreshSkew);

    private async Task<SaltoSpaceTokenResponse> AcquireClientCredentialsTokenAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.TokenEndpoint);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var body = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId!,
            ["client_secret"] = _options.ClientSecret!,
            ["scope"] = _options.Scope,
        };
        request.Content = new FormUrlEncodedContent(body);

        using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new SaltoSpaceApiException(
                "Salto identity token request failed.",
                (int)response.StatusCode,
                responseBody);
        }

        var payload = JsonSerializer.Deserialize<SaltoSpaceTokenResponse>(responseBody, JsonOptions)
            ?? throw new SaltoSpaceApiException("Token response was empty.", (int)response.StatusCode, responseBody);

        if (string.IsNullOrWhiteSpace(payload.AccessToken))
        {
            throw new SaltoSpaceApiException("Token response did not include access_token.", (int)response.StatusCode, responseBody);
        }

        return SaltoSpaceTokenResponse.FromOAuthPayload(payload.AccessToken, payload.ExpiresIn, payload.Scope);
    }
}
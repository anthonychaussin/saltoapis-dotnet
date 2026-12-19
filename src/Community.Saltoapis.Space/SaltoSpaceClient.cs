using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Community.Saltoapis.Space.Auth;
using Community.Saltoapis.Space.Configuration;
using Community.Saltoapis.Space.Navigation;
using GeneratedClient = Community.Saltoapis.Space.Generated.SaltoSpaceApiClient;

namespace Community.Saltoapis.Space;

/// <summary>
/// Facade over the Kiota-generated Salto Space REST API client.
/// </summary>
public sealed class SaltoSpaceClient : IDisposable, IAsyncDisposable
{
    private readonly HttpClient? _ownedHttpClient;
    private readonly bool _disposeHttpClient;
    private SaltoSpaceV1Api? _v1;

    private SaltoSpaceClient(
        GeneratedClient api,
        SaltoSpaceTokenService? tokenService,
        HttpClient? ownedHttpClient,
        bool disposeHttpClient)
    {
        Api = api;
        TokenService = tokenService;
        _ownedHttpClient = ownedHttpClient;
        _disposeHttpClient = disposeHttpClient;
    }

    /// <summary>Generated Salto Space API client.</summary>
    public GeneratedClient Api { get; }

    /// <summary>Short navigation to API v1 (<c>client.V1.Doors</c> instead of <c>client.Api.Api.V1.Doors</c>).</summary>
    public SaltoSpaceV1Api V1 => _v1 ??= new SaltoSpaceV1Api(Api.Api.V1);

    /// <summary>Alias for <see cref="V1"/>.</summary>
    public SaltoSpaceV1Api Space => V1;

    /// <summary>Token service when using OAuth client credentials.</summary>
    public SaltoSpaceTokenService? TokenService { get; }

    /// <summary>Creates a client using a pre-issued bearer access token.</summary>
    public static SaltoSpaceClient CreateWithAccessToken(
        string accessToken,
        string? apiBaseUrl = null,
        HttpClient? httpClient = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        var options = new SaltoSpaceClientOptions
        {
            AccessToken = accessToken,
            ApiBaseUrl = apiBaseUrl ?? SaltoSpaceDefaults.ApiBaseUrl,
        };
        options.Validate();

        return Create(options, httpClient);
    }

    /// <summary>Creates a client using OAuth 2.0 client credentials.</summary>
    public static SaltoSpaceClient CreateWithClientCredentials(
        string clientId,
        string clientSecret,
        string? apiBaseUrl = null,
        string? scope = null,
        HttpClient? httpClient = null)
    {
        var options = new SaltoSpaceClientOptions
        {
            ClientId = clientId,
            ClientSecret = clientSecret,
            ApiBaseUrl = apiBaseUrl ?? SaltoSpaceDefaults.ApiBaseUrl,
            Scope = scope ?? SaltoSpaceDefaults.ApiScope,
        };

        return Create(options, httpClient);
    }

    /// <summary>Creates a client from <see cref="SaltoSpaceClientOptions"/>.</summary>
    public static SaltoSpaceClient Create(
        SaltoSpaceClientOptions options,
        HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        var ownsHttpClient = httpClient is null;
        httpClient ??= CreateDefaultHttpClient(options.Timeout);

        if (options.Timeout is { } timeout)
        {
            httpClient.Timeout = timeout;
        }

        SaltoSpaceTokenService? tokenService = null;
        IAuthenticationProvider auth;

        if (!string.IsNullOrWhiteSpace(options.AccessToken))
        {
            auth = new BaseBearerTokenAuthenticationProvider(
                new SaltoSpaceStaticAccessTokenProvider(options.AccessToken));
        }
        else
        {
            tokenService = new SaltoSpaceTokenService(httpClient, options);
            auth = new BaseBearerTokenAuthenticationProvider(
                new SaltoSpaceOAuthAccessTokenProvider(tokenService, options));
        }

        var adapter = new HttpClientRequestAdapter(auth, httpClient: httpClient)
        {
            BaseUrl = NormalizeApiBaseUrl(options.ApiBaseUrl),
        };

        return new SaltoSpaceClient(
            new GeneratedClient(adapter),
            tokenService,
            ownsHttpClient ? httpClient : null,
            ownsHttpClient);
    }

    public void Dispose()
    {
        if (_disposeHttpClient)
        {
            _ownedHttpClient?.Dispose();
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    private static HttpClient CreateDefaultHttpClient(TimeSpan? timeout)
    {
        var client = new HttpClient();
        if (timeout is { } t)
        {
            client.Timeout = t;
        }

        return client;
    }

    private static string NormalizeApiBaseUrl(string apiBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(apiBaseUrl))
        {
            return SaltoSpaceDefaults.ApiBaseUrl;
        }

        return apiBaseUrl.EndsWith("/", StringComparison.Ordinal) ? apiBaseUrl : apiBaseUrl + "/";
    }
}
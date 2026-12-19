namespace Community.Saltoapis.Space.Configuration;

/// <summary>
/// Configuration for <see cref="SaltoSpaceClient"/>.
/// </summary>
public sealed class SaltoSpaceClientOptions
{
    public const string SectionName = "SaltoSpace";

    /// <summary>Salto Space API root URL.</summary>
    public string ApiBaseUrl { get; set; } = SaltoSpaceDefaults.ApiBaseUrl;

    /// <summary>OAuth 2.0 token endpoint (client credentials).</summary>
    public string TokenEndpoint { get; set; } = SaltoSpaceDefaults.TokenEndpoint;

    /// <summary>OAuth scope for API access.</summary>
    public string Scope { get; set; } = SaltoSpaceDefaults.ApiScope;

    /// <summary>Optional static bearer token (skips client-credentials flow).</summary>
    public string? AccessToken { get; set; }

    /// <summary>OAuth client id for client credentials.</summary>
    public string? ClientId { get; set; }

    /// <summary>OAuth client secret for client credentials.</summary>
    public string? ClientSecret { get; set; }

    /// <summary>Optional HTTP timeout for API and token requests.</summary>
    public TimeSpan? Timeout { get; set; }

    /// <summary>Skew applied before access-token expiry when deciding to refresh.</summary>
    public TimeSpan AccessTokenRefreshSkew { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Validates that authentication is configured.
    /// </summary>
    public void Validate()
    {
        if (!string.IsNullOrWhiteSpace(AccessToken))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException(
                "Configure either AccessToken or ClientId and ClientSecret for authentication.");
        }

        if (string.IsNullOrWhiteSpace(ApiBaseUrl))
        {
            throw new InvalidOperationException("ApiBaseUrl is required.");
        }

        if (string.IsNullOrWhiteSpace(TokenEndpoint))
        {
            throw new InvalidOperationException("TokenEndpoint is required when using client credentials.");
        }
    }
}
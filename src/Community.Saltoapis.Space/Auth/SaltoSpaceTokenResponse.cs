using System.Text.Json.Serialization;

namespace Community.Saltoapis.Space.Auth;

/// <summary>
/// OAuth token response from <c>identity.saltoidm.app</c>.
/// </summary>
public sealed class SaltoSpaceTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; init; } = string.Empty;

    [JsonPropertyName("token_type")]
    public string TokenType { get; init; } = "Bearer";

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; init; }

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    /// <summary>UTC time when the access token is considered expired.</summary>
    public DateTimeOffset ExpiresAt { get; init; }

    public static SaltoSpaceTokenResponse FromOAuthPayload(string accessToken, int expiresIn, string? scope = null) =>
        new()
        {
            AccessToken = accessToken,
            ExpiresIn = expiresIn,
            Scope = scope,
            ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(expiresIn, 1)),
        };
}
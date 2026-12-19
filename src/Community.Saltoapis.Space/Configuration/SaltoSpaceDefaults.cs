namespace Community.Saltoapis.Space.Configuration;

/// <summary>
/// Default endpoints from the Salto Space OpenAPI specification.
/// </summary>
public static class SaltoSpaceDefaults
{
    public const string ApiBaseUrl = "https://space.api.saltoidm.app/";

    public const string TokenEndpoint = "https://identity.saltoidm.app/connect/token";

    /// <summary>OAuth scope required for the Space REST API.</summary>
    public const string ApiScope = "Bluefield.Apis.SaltoSpace.Api";
}
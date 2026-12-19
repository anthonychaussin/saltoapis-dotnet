namespace Community.Salto.Sync.Entra.Configuration;

public sealed class EntraDirectoryOptions
{
    public const string SectionName = "EntraDirectory";

    public string? TenantId { get; set; }

    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public string[] SelectFields { get; set; } =
    [
        "id", "accountEnabled", "givenName", "surname", "displayName", "jobTitle",
        "mail", "userPrincipalName", "mobilePhone", "businessPhones", "employeeId",
    ];

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(TenantId) ||
            string.IsNullOrWhiteSpace(ClientId) ||
            string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException("EntraDirectory TenantId, ClientId, and ClientSecret are required.");
        }
    }
}
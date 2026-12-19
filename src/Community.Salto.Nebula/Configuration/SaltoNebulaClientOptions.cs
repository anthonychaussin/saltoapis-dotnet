namespace Community.Salto.Nebula.Configuration;

public sealed class SaltoNebulaClientOptions
{
    public const string SectionName = "SaltoNebula";

    /// <summary>Installation resource parent, e.g. <c>installations/{id}</c>.</summary>
    public string? Parent { get; set; }

    public string ApiHost { get; set; } = SaltoNebulaDefaults.ApiHost;

    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public string Scope { get; set; } = SaltoNebulaDefaults.AuthScope;

    public int DefaultPageSize { get; set; } = 50;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Parent))
        {
            throw new InvalidOperationException("SaltoNebula Parent (installation resource name) is required.");
        }

        if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException("Configure SaltoNebula ClientId and ClientSecret.");
        }
    }
}
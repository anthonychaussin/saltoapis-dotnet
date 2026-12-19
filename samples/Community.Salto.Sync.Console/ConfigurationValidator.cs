using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.Entra.Configuration;
using Community.Salto.Nebula.Configuration;
using Community.Salto.Space.Configuration;
using Microsoft.Extensions.Configuration;

namespace Community.Salto.Sync.ConsoleSample;

internal static class ConfigurationValidator
{
    public static string? Validate(IConfiguration configuration)
    {
        var sync = new EntraSaltoSyncOptions();
        configuration.GetSection(EntraSaltoSyncOptions.SectionName).Bind(sync);

        var missing = new List<string>();

        var entra = new EntraDirectoryOptions();
        configuration.GetSection(EntraDirectoryOptions.SectionName).Bind(entra);
        if (string.IsNullOrWhiteSpace(entra.TenantId))
        {
            missing.Add("EntraDirectory:TenantId");
        }

        if (string.IsNullOrWhiteSpace(entra.ClientId))
        {
            missing.Add("EntraDirectory:ClientId");
        }

        if (string.IsNullOrWhiteSpace(entra.ClientSecret))
        {
            missing.Add("EntraDirectory:ClientSecret");
        }

        if (sync.Product == SaltoProduct.Nebula)
        {
            var nebula = new SaltoNebulaClientOptions();
            configuration.GetSection(SaltoNebulaClientOptions.SectionName).Bind(nebula);
            if (string.IsNullOrWhiteSpace(nebula.Parent))
            {
                missing.Add("SaltoNebula:Parent");
            }

            if (string.IsNullOrWhiteSpace(nebula.ClientId))
            {
                missing.Add("SaltoNebula:ClientId");
            }

            if (string.IsNullOrWhiteSpace(nebula.ClientSecret))
            {
                missing.Add("SaltoNebula:ClientSecret");
            }
        }
        else
        {
            var space = new SaltoSpaceClientOptions();
            configuration.GetSection(SaltoSpaceClientOptions.SectionName).Bind(space);
            if (string.IsNullOrWhiteSpace(space.AccessToken))
            {
                if (string.IsNullOrWhiteSpace(space.ClientId))
                {
                    missing.Add("SaltoSpace:ClientId");
                }

                if (string.IsNullOrWhiteSpace(space.ClientSecret))
                {
                    missing.Add("SaltoSpace:ClientSecret");
                }
            }
        }

        if (missing.Count == 0)
        {
            return null;
        }

        return "Missing or empty configuration:\n  - " + string.Join("\n  - ", missing);
    }
}
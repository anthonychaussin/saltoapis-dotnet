using Community.Salto.Nebula.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Community.Salto.Nebula.DependencyInjection;

public static class SaltoNebulaServiceCollectionExtensions
{
    public const string HttpClientName = "Community.Salto.Nebula.Files";

    public static IServiceCollection AddSaltoNebula(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = SaltoNebulaClientOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return services.AddSaltoNebula(o => configuration.GetSection(sectionName).Bind(o));
    }

    public static IServiceCollection AddSaltoNebula(
        this IServiceCollection services,
        Action<SaltoNebulaClientOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<SaltoNebulaClientOptions>()
            .Configure(configure)
            .Validate(
                o =>
                {
                    try
                    {
                        o.Validate();
                        return true;
                    }
                    catch (InvalidOperationException)
                    {
                        return false;
                    }
                },
                "Configure SaltoNebula Parent, ClientId, and ClientSecret.")
            .ValidateOnStart();

        services.AddHttpClient(HttpClientName);

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<SaltoNebulaClientOptions>>().Value;
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            return SaltoNebulaClient.Create(options, factory);
        });

        return services;
    }
}
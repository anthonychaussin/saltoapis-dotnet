using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Community.Saltoapis.Space.Configuration;

namespace Community.Saltoapis.Space.DependencyInjection;

/// <summary>
/// DI helpers for registering <see cref="SaltoSpaceClient"/>.
/// </summary>
public static class SaltoSpaceServiceCollectionExtensions
{
    public const string HttpClientName = "Community.Saltoapis.Space";

    /// <summary>
    /// Registers Salto Space options from configuration (default section <c>SaltoSpace</c>), HTTP client, and client.
    /// </summary>
    public static IServiceCollection AddSaltoSpace(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = SaltoSpaceClientOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return services.AddSaltoSpace(o =>
        {
            configuration.GetSection(sectionName).Bind(o);
        });
    }

    /// <summary>
    /// Registers Salto Space options, HTTP client, and <see cref="SaltoSpaceClient"/>.
    /// </summary>
    public static IServiceCollection AddSaltoSpace(
        this IServiceCollection services,
        Action<SaltoSpaceClientOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<SaltoSpaceClientOptions>()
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
                "Configure either AccessToken or ClientId and ClientSecret.")
            .ValidateOnStart();

        services.AddHttpClient(HttpClientName);

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<SaltoSpaceClientOptions>>().Value;
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            var httpClient = factory.CreateClient(HttpClientName);
            return SaltoSpaceClient.Create(options, httpClient);
        });

        return services;
    }
}
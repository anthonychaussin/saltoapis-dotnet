using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Entra.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Community.Salto.Sync.Entra.DependencyInjection;

public static class EntraSyncServiceCollectionExtensions
{
    public static IServiceCollection AddEntraGraphDirectory(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = EntraDirectoryOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<EntraDirectoryOptions>()
            .Configure(o => configuration.GetSection(sectionName).Bind(o));
        services.AddSingleton<IEntraDirectory, GraphEntraDirectory>();
        return services;
    }

    public static IServiceCollection AddEntraGraphDirectory(
        this IServiceCollection services,
        Action<EntraDirectoryOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);
        services.AddSingleton<IEntraDirectory, GraphEntraDirectory>();
        return services;
    }
}
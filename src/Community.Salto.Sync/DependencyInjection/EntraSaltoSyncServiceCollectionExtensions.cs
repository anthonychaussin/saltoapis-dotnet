using Community.Salto.Nebula.DependencyInjection;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.DependencyInjection;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.Entra.DependencyInjection;
using Community.Salto.Sync.Nebula;
using Community.Salto.Sync.Space;
using Community.Saltoapis.Space.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Community.Salto.Sync.DependencyInjection;

public static class EntraSaltoSyncServiceCollectionExtensions
{
    /// <summary>
    /// Registers Entra Graph directory, Salto directory (Space or Nebula from options), and sync engine.
    /// Does not register IHostedService — host calls <see cref="IEntraSaltoSyncService"/> explicitly.
    /// </summary>
    public static IServiceCollection AddEntraSaltoSync(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = EntraSaltoSyncOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = new EntraSaltoSyncOptions();
        configuration.GetSection(sectionName).Bind(options);

        services.AddEntraSaltoSyncCore(o => configuration.GetSection(sectionName).Bind(o));
        services.AddEntraGraphDirectory(configuration);

        if (options.Product == SaltoProduct.Nebula)
        {
            services.AddSaltoNebula(configuration);
            services.AddNebulaSaltoDirectory();
        }
        else
        {
            services.AddSaltoSpace(configuration);
            services.AddSpaceSaltoDirectory();
        }

        return services;
    }
}
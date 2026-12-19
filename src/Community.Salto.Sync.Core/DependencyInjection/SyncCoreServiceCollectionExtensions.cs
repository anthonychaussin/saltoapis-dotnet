using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Engine;
using Microsoft.Extensions.DependencyInjection;

namespace Community.Salto.Sync.Core.DependencyInjection;

public static class SyncCoreServiceCollectionExtensions
{
    public static IServiceCollection AddEntraSaltoSyncCore(
        this IServiceCollection services,
        Action<EntraSaltoSyncOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<EntraSaltoSyncOptions>().Configure(configure);
        services.AddSingleton<IEntraSaltoSyncService, EntraSaltoSyncService>();
        return services;
    }
}
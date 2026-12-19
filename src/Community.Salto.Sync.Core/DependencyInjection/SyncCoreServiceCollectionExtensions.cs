using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Conflicts;
using Community.Salto.Sync.Core.Engine;
using Community.Salto.Sync.Core.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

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
        services.TryAddSingleton<IEntraSaltoSyncService>(sp => new EntraSaltoSyncService(
            sp.GetRequiredService<IOptions<EntraSaltoSyncOptions>>(),
            sp.GetRequiredService<IEntraDirectory>(),
            sp.GetRequiredService<ISaltoDirectory>(),
            sp.GetService<ICorrelationProvider>(),
            sp.GetService<ISyncCheckpointProvider>(),
            sp.GetService<IConflictStore>()));
        return services;
    }
}
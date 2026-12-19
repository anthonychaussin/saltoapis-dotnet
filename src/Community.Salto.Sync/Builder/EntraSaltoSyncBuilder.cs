using Community.Salto.Nebula;
using Community.Salto.Nebula.Configuration;
using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Engine;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.Core.Persistence;
using Community.Salto.Sync.Entra;
using Community.Salto.Sync.Entra.Configuration;
using Community.Salto.Sync.Nebula;
using Community.Salto.Sync.Space;
using Community.Saltoapis.Space;
using Community.Saltoapis.Space.Configuration;
using Microsoft.Extensions.Options;

namespace Community.Salto.Sync.Builder;

/// <summary>Code-first configuration surface (plan §8).</summary>
public sealed class EntraSaltoSyncBuilder
{
    private readonly EntraSaltoSyncOptions _syncOptions = new();
    private Action<EntraDirectoryOptions>? _configureEntra;
    private Action<SaltoSpaceClientOptions>? _configureSpace;
    private Action<SaltoNebulaClientOptions>? _configureNebula;
    private ICorrelationProvider? _correlation;
    private ISyncCheckpointProvider? _checkpoint;

    public static EntraSaltoSyncBuilder Create() => new();

    public EntraSaltoSyncBuilder Configure(Action<EntraSaltoSyncOptions> configure)
    {
        configure(_syncOptions);
        return this;
    }

    public EntraSaltoSyncBuilder UseEntra(Action<EntraDirectoryOptions> configure)
    {
        _configureEntra = configure;
        return this;
    }

    public EntraSaltoSyncBuilder UseSaltoSpace(Action<SaltoSpaceClientOptions> configure)
    {
        _syncOptions.Product = SaltoProduct.Space;
        _configureSpace = configure;
        return this;
    }

    public EntraSaltoSyncBuilder UseSaltoNebula(Action<SaltoNebulaClientOptions> configure)
    {
        _syncOptions.Product = SaltoProduct.Nebula;
        _configureNebula = configure;
        return this;
    }

    public EntraSaltoSyncBuilder MapUsers(Action<UserMappingBuilder> configure)
    {
        var builder = new UserMappingBuilder(_syncOptions);
        configure(builder);
        builder.Apply();
        return this;
    }

    public EntraSaltoSyncBuilder WithCorrelation(ICorrelationProvider provider)
    {
        _correlation = provider;
        return this;
    }

    public EntraSaltoSyncBuilder WithCheckpoint(ISyncCheckpointProvider provider)
    {
        _checkpoint = provider;
        return this;
    }

    public IEntraSaltoSyncService Build()
    {
        var entraOptions = new EntraDirectoryOptions();
        _configureEntra?.Invoke(entraOptions);
        entraOptions.Validate();

        var entra = new GraphEntraDirectory(Options.Create(entraOptions));
        ISaltoDirectory salto = _syncOptions.Product switch
        {
            SaltoProduct.Nebula => BuildNebulaSalto(),
            _ => BuildSpaceSalto(),
        };

        return new EntraSaltoSyncService(Options.Create(_syncOptions), entra, salto, _correlation, _checkpoint);
    }

    private ISaltoDirectory BuildSpaceSalto()
    {
        var spaceOptions = new SaltoSpaceClientOptions();
        _configureSpace?.Invoke(spaceOptions);
        spaceOptions.Validate();
        var client = SaltoSpaceClient.Create(spaceOptions);
        return new SpaceSaltoDirectory(client);
    }

    private ISaltoDirectory BuildNebulaSalto()
    {
        var nebulaOptions = new SaltoNebulaClientOptions();
        _configureNebula?.Invoke(nebulaOptions);
        nebulaOptions.Validate();
        var client = SaltoNebulaClient.Create(nebulaOptions);
        return new NebulaSaltoDirectory(client);
    }
}
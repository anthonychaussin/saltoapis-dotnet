using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.IntegrationTests;

/// <summary>
/// Opt-in sandbox tests — set <c>SALTO_RUN_INTEGRATION_TESTS=1</c> and configure Entra/Salto secrets locally.
/// See <c>docs/entra-salto-sync-integration.md</c>.
/// </summary>
public sealed class SyncSandboxTests
{
    [Fact]
    public async Task Sync_all_dry_run_space_when_credentials_configured()
    {
        if (!SyncIntegrationEnvironment.ShouldRunSpace)
        {
            return;
        }

        IEntraSaltoSyncService sync = SyncIntegrationEnvironment.BuildSpaceSync();

        var report = await sync.SyncAllAsync(new SyncAllRequest
        {
            DryRun = true,
            UseEntraDelta = true,
            Direction = SyncDirection.EntraToSalto,
        }, CancellationToken.None);

        Assert.NotNull(report);
        Assert.True(report.DryRun);
    }

    [Fact]
    public async Task Sync_user_dry_run_space_when_test_object_id_configured()
    {
        if (!SyncIntegrationEnvironment.ShouldRunSpace)
        {
            return;
        }

        var objectId = SyncIntegrationEnvironment.TestEntraUserObjectId;
        if (objectId is null)
        {
            return;
        }

        IEntraSaltoSyncService sync = SyncIntegrationEnvironment.BuildSpaceSync();

        var report = await sync.SyncUserAsync(new SyncUserRequest
        {
            EntraObjectId = objectId.Value,
            DryRun = true,
            Direction = SyncDirection.EntraToSalto,
        }, CancellationToken.None);

        Assert.NotNull(report);
        Assert.True(report.DryRun);
    }

    [Fact]
    public async Task Sync_all_dry_run_nebula_when_credentials_configured()
    {
        if (!SyncIntegrationEnvironment.ShouldRunNebula)
        {
            return;
        }

        IEntraSaltoSyncService sync = SyncIntegrationEnvironment.BuildNebulaSync();

        var report = await sync.SyncAllAsync(new SyncAllRequest
        {
            DryRun = true,
            UseEntraDelta = true,
            Direction = SyncDirection.EntraToSalto,
        }, CancellationToken.None);

        Assert.NotNull(report);
        Assert.True(report.DryRun);
    }
}
using Community.Salto.Sync.Builder;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.IntegrationTests;

internal static class SyncIntegrationEnvironment
{
    public static bool IntegrationOptIn =>
        string.Equals(
            Environment.GetEnvironmentVariable("SALTO_RUN_INTEGRATION_TESTS"),
            "1",
            StringComparison.Ordinal);

    public static bool HasEntraCredentials =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ENTRA_TENANT_ID"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ENTRA_CLIENT_ID"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ENTRA_CLIENT_SECRET"));

    public static bool HasSpaceCredentials =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SALTO_CLIENT_ID"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SALTO_CLIENT_SECRET"));

    public static bool HasNebulaCredentials =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SALTO_NEBULA_CLIENT_ID"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SALTO_NEBULA_CLIENT_SECRET"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SALTO_NEBULA_PARENT"));

    public static bool ShouldRunSpace => IntegrationOptIn && HasEntraCredentials && HasSpaceCredentials;

    public static bool ShouldRunNebula => IntegrationOptIn && HasEntraCredentials && HasNebulaCredentials;

    public static Guid? TestEntraUserObjectId
    {
        get
        {
            var raw = Environment.GetEnvironmentVariable("SYNC_TEST_ENTRA_USER_OBJECT_ID");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public static IEntraSaltoSyncService BuildSpaceSync()
    {
        return EntraSaltoSyncBuilder.Create()
            .Configure(o =>
            {
                o.Product = SaltoProduct.Space;
                o.SyncPhotos = false;
            })
            .UseEntra(o =>
            {
                o.TenantId = Environment.GetEnvironmentVariable("ENTRA_TENANT_ID")!;
                o.ClientId = Environment.GetEnvironmentVariable("ENTRA_CLIENT_ID")!;
                o.ClientSecret = Environment.GetEnvironmentVariable("ENTRA_CLIENT_SECRET")!;
            })
            .UseSaltoSpace(o =>
            {
                o.ClientId = Environment.GetEnvironmentVariable("SALTO_CLIENT_ID")!;
                o.ClientSecret = Environment.GetEnvironmentVariable("SALTO_CLIENT_SECRET")!;
            })
            .Build();
    }

    public static IEntraSaltoSyncService BuildNebulaSync()
    {
        return EntraSaltoSyncBuilder.Create()
            .Configure(o =>
            {
                o.Product = SaltoProduct.Nebula;
                o.SyncPhotos = true;
            })
            .UseEntra(o =>
            {
                o.TenantId = Environment.GetEnvironmentVariable("ENTRA_TENANT_ID")!;
                o.ClientId = Environment.GetEnvironmentVariable("ENTRA_CLIENT_ID")!;
                o.ClientSecret = Environment.GetEnvironmentVariable("ENTRA_CLIENT_SECRET")!;
            })
            .UseSaltoNebula(o =>
            {
                o.Parent = Environment.GetEnvironmentVariable("SALTO_NEBULA_PARENT")!;
                o.ClientId = Environment.GetEnvironmentVariable("SALTO_NEBULA_CLIENT_ID")!;
                o.ClientSecret = Environment.GetEnvironmentVariable("SALTO_NEBULA_CLIENT_SECRET")!;
            })
            .Build();
    }
}
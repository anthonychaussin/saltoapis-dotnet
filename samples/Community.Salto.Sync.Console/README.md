# Community.Salto.Sync console sample

Minimal host that calls `IEntraSaltoSyncService` with configuration from `appsettings.json`, environment variables, and [.NET user secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets).

Integrator documentation: [`docs/entra-salto-sync-integration.md`](../../docs/entra-salto-sync-integration.md).

## Setup secrets (local)

From this directory:

```bash
dotnet user-secrets set "EntraDirectory:TenantId" "<tenant-guid>"
dotnet user-secrets set "EntraDirectory:ClientId" "<app-id>"
dotnet user-secrets set "EntraDirectory:ClientSecret" "<secret>"
dotnet user-secrets set "SaltoSpace:ClientId" "<space-client-id>"
dotnet user-secrets set "SaltoSpace:ClientSecret" "<space-client-secret>"
```

For Nebula, set `EntraSaltoSync:Product` to `Nebula` in `appsettings.json` (or user secrets) and populate `SaltoNebula:*`.

## Commands

```bash
# Full scan (delta when supported)
dotnet run -- sync all
dotnet run -- sync all --dry-run

# Single Entra user
dotnet run -- sync user 00000000-0000-0000-0000-000000000001
dotnet run -- sync user 00000000-0000-0000-0000-000000000001 --dry-run
```

Without credentials, the sample prints which configuration keys are missing and exits with code `1` (no stack trace for empty secrets).

## Build from repository root

```bash
dotnet run --project samples/Community.Salto.Sync.Console -- sync all --dry-run
```
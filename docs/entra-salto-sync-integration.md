# Entra ↔ Salto sync — integrator guide

This guide is for teams wiring **Microsoft Entra ID** (Microsoft Graph) to **Salto Space** or **Salto Nebula** using the [`Community.Salto.Sync`](https://www.nuget.org/packages?q=Community.Salto.Sync) libraries in this repository.

## Positioning

| What you get | What is **not** in the SDK |
|--------------|----------------------------|
| A **.NET library** you host in your own app, job, or Azure Function | A hosted sync service, SCIM endpoint, or HTTP listener |
| Explicit **`SyncUserAsync`** and **`SyncAllAsync`** entry points | `BackgroundService`, timers, or webhook receivers |
| Graph + Salto **adapters**, mapping, lifecycle, dry-run, reports | Mandatory SQLite/SQL correlation or checkpoint stores |
| Injectable **`ICorrelationProvider`** / **`ISyncCheckpointProvider`** | SCIM provisioning protocol support |

After an Entra change notification, a custom SCIM handler, or an admin action, **your host** calls the sync API. The library does not open ports or poll Entra by itself.

Package overview and quick snippets also live in [`src/Community.Salto.Sync/README.md`](../src/Community.Salto.Sync/README.md).

## Two sync modes

### `SyncUserAsync`

Use when you already know the Entra **object ID** (typical: Entra change notification / Event Grid, post-SCIM hook, support tool).

```csharp
var report = await sync.SyncUserAsync(new SyncUserRequest
{
    EntraObjectId = objectId,
    DryRun = false,
    Direction = SyncDirection.EntraToSalto,
    // EntraUserSnapshot = optional pre-loaded Graph snapshot,
}, cancellationToken);
```

### `SyncAllAsync`

Use for reconciliation, scheduled full scans, or delta-based incremental runs.

```csharp
var report = await sync.SyncAllAsync(new SyncAllRequest
{
    DryRun = true,
    UseEntraDelta = true,
    Direction = SyncDirection.EntraToSalto,
});
```

Both methods return a **`SyncReport`** (counts, per-user outcomes, dry-run flag). Use **`DryRun = true`** to validate mapping and lifecycle decisions without writing to Salto.

## Configuration

### Entra app registration (Graph)

1. Register an app in Entra ID (single-tenant is typical).
2. Create a **client secret** (or use a certificate in your own code; the stock adapter uses client secret).
3. Grant **application permissions** (not delegated) and admin-consent:

| Scenario | Application permissions |
|----------|-------------------------|
| Read users, groups, delta | `User.Read.All`, `Group.Read.All` |
| Salto → Entra field writes, orphan import | `User.ReadWrite.All` |

Missing permissions surface as Graph errors at runtime with explicit failure entries in the sync report.

Configuration section **`EntraDirectory`**:

```json
{
  "EntraDirectory": {
    "TenantId": "<tenant-guid>",
    "ClientId": "<app-client-id>",
    "ClientSecret": "<secret>"
  }
}
```

### Salto Space (REST)

Section **`SaltoSpace`** — OAuth 2.0 client credentials (see [`Community.Salto.Space`](../src/Community.Salto.Space)):

```json
{
  "SaltoSpace": {
    "ClientId": "<ship-client-id>",
    "ClientSecret": "<ship-client-secret>"
  }
}
```

Set sync product to Space:

```json
{
  "EntraSaltoSync": {
    "Product": "Space",
    "SyncPhotos": false
  }
}
```

### Salto Nebula (gRPC)

Section **`SaltoNebula`**:

```json
{
  "SaltoNebula": {
    "Parent": "installations/<installation-id>",
    "ClientId": "<nebula-client-id>",
    "ClientSecret": "<nebula-client-secret>"
  },
  "EntraSaltoSync": {
    "Product": "Nebula",
    "SyncPhotos": true
  }
}
```

Requires package [`Community.Salto.Nebula`](../src/Community.Salto.Nebula) (pulled in by `Community.Salto.Sync`).

### Sync behavior (`EntraSaltoSync`)

| Option | Purpose |
|--------|---------|
| `DefaultDirection` | `EntraToSalto`, `SaltoToEntra`, or `Bidirectional` |
| `ConflictPolicy` | `LastWriteWins`, `SourceWinsPerField`, `ManualQueue` |
| `OrphanPolicy` | Salto-only users: `Ignore`, `ReportOnly`, `DisableInSalto`, `ImportToEntra` |
| `Lifecycle` | `WhenEntraDisabled` / `WhenEntraDeleted` → block, disable, delete, etc. |
| `SyncAccess` | Map Entra groups to Salto access (see `AccessMapping`) |
| `SyncPhotos` | **Nebula only** (see below) |
| `CheckpointScopeKey` | Isolate delta checkpoints per site/tenant profile |
| `CorrelateByEntraObjectIdAsSaltoKey` | Default `true` → Salto key `entra:{objectId}` |

### Dependency injection

```csharp
services.AddEntraSaltoSync(configuration);
// Reads EntraSaltoSync, EntraDirectory, and SaltoSpace or SaltoNebula from IConfiguration.
```

No `IHostedService` is registered — invoke `IEntraSaltoSyncService` yourself.

## Correlation and checkpoints

Production hosts should supply durable implementations:

```csharp
services.AddSingleton<ICorrelationProvider, YourCorrelationStore>();
services.AddSingleton<ISyncCheckpointProvider, YourCheckpointStore>();
```

- **Correlation** links Entra object IDs to Salto user keys across runs.
- **Checkpoints** store Entra delta tokens per `CheckpointScopeKey` for `SyncAllAsync` with `UseEntraDelta = true`.

`InMemoryCorrelationProvider` and `InMemorySyncCheckpointProvider` ship for **tests only**.

For multiple sites or tenants in one process, use one builder/DI profile per profile, distinct correlation + checkpoint providers, and distinct `CheckpointScopeKey` values. One correlation store must not mix Space and Nebula products.

## Lifecycle policies

Configure under `EntraSaltoSync:Lifecycle` or via the fluent builder:

- **Disabled in Entra** → e.g. block Salto access or disable the Salto user.
- **Deleted in Entra** → e.g. delete or disable in Salto.

Exact actions are `LifecycleAction` values on `LifecyclePolicy`; they are evaluated from the Entra account state on each sync.

## Photos

| Product | Behavior |
|---------|----------|
| **Space** | Photos are **out of scope**. `SyncPhotos` does not call Space photo APIs. |
| **Nebula** | When `SyncPhotos` is true, photos are read/written via Nebula `FileService` (`Community.Salto.Nebula`). |

## SCIM

The SDK **does not** implement a SCIM endpoint or Entra SCIM provisioning. If you operate SCIM elsewhere, call **`SyncUserAsync`** after Entra reflects the change so Salto stays aligned.

## Console sample

[`samples/Community.Salto.Sync.Console`](../samples/Community.Salto.Sync.Console/README.md) demonstrates configuration (`appsettings.json` + user secrets), single-user sync, full scan, and `--dry-run`.

```bash
dotnet run --project samples/Community.Salto.Sync.Console -- sync all --dry-run
dotnet run --project samples/Community.Salto.Sync.Console -- sync user <entra-object-id> --dry-run
```

Without secrets, the sample exits with a short checklist of missing settings (no secrets committed to the repo).

## Sandbox integration tests (opt-in)

Project: `src/Community.Salto.Sync.IntegrationTests`  
Excluded from `make test` (filter `FullyQualifiedName!~IntegrationTests`).

| Variable | Required | Description |
|----------|----------|-------------|
| `SALTO_RUN_INTEGRATION_TESTS` | Yes (`1`) | Opt-in gate (same as Salto Space integration tests) |
| `ENTRA_TENANT_ID` | For live sync tests | Entra tenant |
| `ENTRA_CLIENT_ID` | For live sync tests | Graph app client ID |
| `ENTRA_CLIENT_SECRET` | For live sync tests | Graph app secret |
| `SALTO_CLIENT_ID` | Space tests | Space OAuth client ID |
| `SALTO_CLIENT_SECRET` | Space tests | Space OAuth client secret |
| `SYNC_TEST_ENTRA_USER_OBJECT_ID` | Optional | Enables single-user dry-run test |
| `SALTO_NEBULA_CLIENT_ID` | Nebula tests | Nebula OAuth client ID |
| `SALTO_NEBULA_CLIENT_SECRET` | Nebula tests | Nebula OAuth client secret |
| `SALTO_NEBULA_PARENT` | Nebula tests | e.g. `installations/{id}` |

```bash
export SALTO_RUN_INTEGRATION_TESTS=1
export ENTRA_TENANT_ID=...
export ENTRA_CLIENT_ID=...
export ENTRA_CLIENT_SECRET=...
export SALTO_CLIENT_ID=...
export SALTO_CLIENT_SECRET=...

dotnet test src/Community.Salto.Sync.IntegrationTests/Community.Salto.Sync.IntegrationTests.csproj -c Release
```

If `SALTO_RUN_INTEGRATION_TESTS` is unset, or secrets are missing, tests **skip** without failure — safe for default CI.

## Multi-configuration pattern

```csharp
var siteA = EntraSaltoSyncBuilder.Create()
    .WithCorrelation(siteACorrelation)
    .WithCheckpoint(siteACheckpoints)
    .UseEntra(o => { /* tenant A */ })
    .UseSaltoSpace(o => { /* site A */ })
    .Configure(o => o.CheckpointScopeKey = "site-a")
    .Build();
```

Same pattern with `.UseSaltoNebula` for cloud installations.

## Related packages (NuGet)

`Community.Salto.Sync`, `Community.Salto.Sync.Core`, `Community.Salto.Sync.Entra`, `Community.Salto.Sync.Space`, `Community.Salto.Sync.Nebula`, `Community.Salto.Nebula`, `Community.Salto.Sdk.Abstractions`.
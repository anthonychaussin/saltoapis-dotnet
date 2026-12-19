# Community.Salto.Sync

Bibliothèque .NET **on-demand** pour synchroniser **Microsoft Entra ID** (Graph) avec **Salto Space** ou **Salto Nebula**.

**Integrator guide (English):** [`docs/entra-salto-sync-integration.md`](../../docs/entra-salto-sync-integration.md) — configuration, env vars, console sample, sandbox tests.  
**Console sample:** [`samples/Community.Salto.Sync.Console`](../../samples/Community.Salto.Sync.Console/README.md).

## Positionnement

| Inclus | Exclu à vie |
|--------|-------------|
| `SyncUserAsync` / `SyncAllAsync`, dry-run, rapports | Endpoint SCIM, service hébergé |
| Adaptateurs Graph + Space/Nebula | Listeners HTTP, `BackgroundService` |
| Corrélation / checkpoint **injectables** | SQLite ou store imposé |

Après un webhook Entra, un POST SCIM custom ou une action admin, **l’hôte** appelle explicitement la sync.

## Packages

| Package | Rôle |
|---------|------|
| `Community.Salto.Sync` | Méta + `AddEntraSaltoSync` + builder fluent |
| `Community.Salto.Sync.Core` | Moteur, modèle canonique, conflits, orphelins |
| `Community.Salto.Sync.Entra` | `IEntraDirectory` (Graph) |
| `Community.Salto.Sync.Space` | `ISaltoDirectory` REST (sans photos) |
| `Community.Salto.Sync.Nebula` | `ISaltoDirectory` gRPC + photos |
| `Community.Salto.Nebula` | Façade Salto Nebula (prérequis adaptateur) |

Packages publiés sur [nuget.org](https://www.nuget.org/packages?q=Community.Salto.Sync) (préfixe `Community.Salto.Sync*`).

## Injection de dépendances

```csharp
services.AddEntraSaltoSync(configuration.GetSection("EntraSaltoSync"));
// + sections EntraDirectory, SaltoSpace ou SaltoNebula selon Product
```

Sections typiques :

```json
{
  "EntraSaltoSync": {
    "Product": "Space",
    "DefaultDirection": "EntraToSalto",
    "ConflictPolicy": "LastWriteWins",
    "OrphanPolicy": "ReportOnly",
    "SyncAccess": true,
    "SyncPhotos": false,
    "Lifecycle": {
      "WhenEntraDisabled": "Block",
      "WhenEntraDeleted": "Delete"
    }
  },
  "EntraDirectory": {
    "TenantId": "...",
    "ClientId": "...",
    "ClientSecret": "..."
  },
  "SaltoSpace": {
    "ClientId": "...",
    "ClientSecret": "..."
  }
}
```

### Persistance optionnelle

```csharp
services.AddSingleton<ICorrelationProvider, YourCorrelationStore>();
services.AddSingleton<ISyncCheckpointProvider, YourCheckpointStore>();
```

`InMemoryCorrelationProvider` est fourni pour les **tests** uniquement.

## API publique

```csharp
var report = await sync.SyncUserAsync(new SyncUserRequest
{
    EntraObjectId = objectIdFromWebhook,
    // EntraUserSnapshot = preloaded, // optionnel
    DryRun = false,
    Direction = SyncDirection.EntraToSalto,
});

var full = await sync.SyncAllAsync(new SyncAllRequest
{
    DryRun = true,
    UseEntraDelta = true,
    Direction = SyncDirection.EntraToSalto,
});
```

## Builder fluent (code-first)

```csharp
using Community.Salto.Sync.Builder;

var sync = EntraSaltoSyncBuilder.Create()
    .UseEntra(o =>
    {
        o.TenantId = "...";
        o.ClientId = "...";
        o.ClientSecret = "...";
    })
    .UseSaltoSpace(o =>
    {
        o.ClientId = "...";
        o.ClientSecret = "...";
    })
    .MapUsers(m => m
        .FromEntraToSalto()
        .CorrelateByEntraObjectId()
        .Field("Profile.GivenName")
        .Field("Profile.FamilyName")
        .Lifecycle(l => l
            .WhenEntraDisabled(LifecycleAction.Block)
            .WhenEntraDeleted(LifecycleAction.Delete)))
    .Build();
```

## Directions, conflits, orphelins

- **Directions** : `EntraToSalto`, `SaltoToEntra`, `Bidirectional` (par champ via `FieldMappingEntry.Direction`).
- **Conflits** : `LastWriteWins` (révisions / horodatage Entra), `SourceWinsPerField` (`ConflictSourcePreference`), `ManualQueue` (`IConflictStore`).
- **Orphelins Salto** : `Ignore`, `ReportOnly`, `DisableInSalto`, `ImportToEntra` (Graph `ImportUserAsync` — UPN via email ou `OrphanImportUserPrincipalNameFactory`).

## Photos

| Produit | Comportement |
|---------|----------------|
| **Space** | Hors périmètre — aucun appel photo |
| **Nebula** | `SyncPhotos` + `FileService` via `Community.Salto.Nebula` |

## Permissions Graph

| Scénario | Permissions applicatives |
|----------|-------------------------|
| Lecture + delta | `User.Read.All`, `Group.Read.All` |
| Salto → Entra / import orphelin | `User.ReadWrite.All` |

Les scopes manquants se traduisent par des erreurs Graph explicites au runtime.

## Multi-configuration (plusieurs sites / tenants)

Une même application peut exécuter **plusieurs profils isolés** en parallèle :

- un `EntraSaltoSyncBuilder` (ou `AddEntraSaltoSync`) par profil ;
- un `ICorrelationProvider` et un `ISyncCheckpointProvider` dédiés ;
- un `CheckpointScopeKey` distinct dans `EntraSaltoSyncOptions` ;
- **un seul produit Salto** par store de corrélation (`Space` *ou* `Nebula`).

```csharp
var siteA = EntraSaltoSyncBuilder.Create()
    .WithCorrelation(siteACorrelation)
    .WithCheckpoint(siteACheckpoints)
    .UseEntra(/* tenant A */)
    .UseSaltoSpace(/* site A */)
    .Configure(o => o.CheckpointScopeKey = "site-a")
    .Build();

var siteB = EntraSaltoSyncBuilder.Create()
    .WithCorrelation(siteBCorrelation)
    .WithCheckpoint(siteBCheckpoints)
    .UseEntra(/* tenant B */)
    .UseSaltoNebula(/* site B */)
    .Configure(o => o.CheckpointScopeKey = "site-b")
    .Build();
```

## Webhook Entra → sync (hors package)

```csharp
[HttpPost("/webhooks/entra")]
public async Task<IActionResult> OnEntraNotification(
    [FromBody] JsonElement payload,
    [FromServices] IEntraSaltoSyncService sync,
    CancellationToken ct)
{
  // Valider la subscription Microsoft, extraire l'objectId utilisateur concerné.
  var objectId = Guid.Parse(payload.GetProperty("resourceData").GetProperty("id").GetString()!);

  var report = await sync.SyncUserAsync(new SyncUserRequest
  {
      EntraObjectId = objectId,
      DryRun = false,
      Direction = SyncDirection.EntraToSalto,
  }, ct);

  return Ok(new { report.RunId, report.Summary });
}
```

## SCIM custom → sync (hors package)

Après avoir appliqué votre logique SCIM dans Entra (création / PATCH utilisateur), déclenchez la sync Salto :

```csharp
await sync.SyncUserAsync(new SyncUserRequest
{
    EntraObjectId = entraObjectIdFromScim,
    Direction = SyncDirection.EntraToSalto,
});
```

La bibliothèque **ne** fournit pas d'endpoint SCIM ; elle synchronise uniquement Entra ↔ Salto sur appel explicite.

## Idempotence

`SyncAllAsync` utilise un `SyncRunLedger` partagé : une mutation par `(RunId, EntraObjectId, SyncMutationAction)` (orphans Salto : clé `SaltoKey`). Les doublons dans le même run sont signalés en `Skipped` sans réécrire.

## Tests d'intégration sandbox (opt-in)

Projet `Community.Salto.Sync.IntegrationTests` — exclu de `make test` par défaut. Variables et scénarios : [`docs/entra-salto-sync-integration.md`](../../docs/entra-salto-sync-integration.md#sandbox-integration-tests-opt-in).

```bash
export SALTO_RUN_INTEGRATION_TESTS=1
# ENTRA_TENANT_ID, ENTRA_CLIENT_ID, ENTRA_CLIENT_SECRET, SALTO_CLIENT_ID, SALTO_CLIENT_SECRET, …
dotnet test src/Community.Salto.Sync.IntegrationTests/Community.Salto.Sync.IntegrationTests.csproj -c Release
```
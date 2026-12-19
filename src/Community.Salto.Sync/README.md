# Community.Salto.Sync

Bibliothèque .NET **on-demand** pour synchroniser **Microsoft Entra ID** (Graph) avec **Salto Space** ou **Salto Nebula**.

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

Publication NuGet : **gated** (`scripts/nuget-publish-blocklist.txt`) jusqu’à validation release complète.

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
# Community.Salto.Sync

Bibliothèque .NET **on-demand** pour synchroniser Microsoft Entra ID et Salto Space / Nebula.

- **Pas** de service hébergé, **pas** d’endpoint SCIM, **pas** de listener HTTP.
- Modes publics : `SyncUserAsync` (ciblé) et `SyncAllAsync` (scan).
- Photos : **Nebula uniquement** ; Space exclu.
- Persistance : `ICorrelationProvider` / `ISyncCheckpointProvider` optionnels (pas de store imposé).

## Configuration

```csharp
services.AddEntraSaltoSync(configuration.GetSection("EntraSaltoSync"));
```

```json
{
  "EntraSaltoSync": {
    "Product": "Space",
    "DefaultDirection": "EntraToSalto",
    "SyncAccess": true,
    "SyncPhotos": false
  },
  "EntraDirectory": {
    "TenantId": "...",
    "ClientId": "...",
    "ClientSecret": "..."
  },
  "SaltoSpace": { }
}
```

## Exemple (webhook → sync ciblée)

```csharp
var report = await sync.SyncUserAsync(new SyncUserRequest
{
    EntraObjectId = objectIdFromWebhook,
    DryRun = false,
    Direction = SyncDirection.EntraToSalto,
});
```

Publication NuGet : gated jusqu'à validation release complète.
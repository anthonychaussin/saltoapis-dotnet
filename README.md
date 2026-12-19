# saltoapis-dotnet

This repository contains the source code for the C# SALTO APIs SDK.

> Some of these APIs are using gRPC. Refer to the [official gRPC documentation](https://docs.microsoft.com/en-us/aspnet/core/grpc/client?view=aspnetcore-5.0) to learn more about gRPC.

## Status (Unofficial)

These packages are **not official** SALTO packages.

- Packages under `src` are rebuilds of the SALTO code.
- Packages under `src-extended` are rebuilds of the original code with refactoring to reduce size and improve performance.


## Authentication Example

The SDK provides a simple mechanism to automatically get and refresh valid access tokens and include them in all gRPC requests:

### Create SaltoCredential

#### Using a key file (available in .NET 5.0+)

```csharp
// Create from a service account key file path
var credential = SaltoCredential
  .FromBytes(File.ReadAllBytes("<your-key-file-path>.json"))
  .CreateScoped("https://saltoapis.com/auth/nebula");
```

`SaltoCredential.FromBytes` accepts an optional `HttpClient`.

#### Using a client ID and client secret

Alternatively, you can use a client ID and client secret.

```csharp
// Create from a client ID and client secret
var credential = SaltoCredential
  .FromClientSecret(clientId, clientSecret)
  .CreateScoped("https://saltoapis.com/auth/nebula");
```

`SaltoCredential.FromClientSecret` accepts an optional custom OpenID Connect discovery URI and `HttpClient`.

### Use the credentials to create the gRPC invoker

```csharp
// Use the credentials when creating the gRPC Channel
var callCredentials = SaltoapisCallCredentials.FromTokenProvider(credential);

var channel = GrpcChannel.ForAddress(
  "https://nebula.saltoapis.com",
  new GrpcChannelOptions
  {
    Credentials = ChannelCredentials.Create(new SslCredentials(), callCredentials)
  });

var invoker = channel.CreateCallInvoker();

// Now you can use the resulting invoker to instantiate gRPC services
var service = new UserService.UserServiceClient(invoker);
```

You can find more information about authentication at https://developer.saltosystems.com/nebula/api/authentication/.

## Setup

Les packages NuGet sont publiés directement sur https://www.nuget.org.  
Vous pouvez installer un package avec `dotnet` :

```bash
dotnet add package Community.Saltoapis.Nebula.User.V1
```

Remplacez le nom du package par celui dont vous avez besoin (préfixe `Community.Saltoapis.*` ou `Community.Saltoapis.Extended.*`).

## Salto Space REST API

Package [`Community.Salto.Space`](src/Community.Salto.Space) — client REST typé pour **Salto Space** (SHIP), généré avec [Kiota](https://learn.microsoft.com/openapi/kiota/) à partir de l’OpenAPI `v1.json`.

```bash
dotnet add package Community.Salto.Space
```

### Authentification (OAuth 2.0 client credentials)

Point d’accès token : `https://identity.saltoidm.app/connect/token`. Le SDK gère l’obtention et le renouvellement du jeton pour chaque requête HTTP.

```csharp
await using var client = SaltoSpaceClient.CreateWithClientCredentials(clientId, clientSecret);

// Helpers avec pagination (SaltoSpacePageRequest, IAsyncEnumerable)
var doors = await client.V1.Doors.ListPageAsync(new SaltoSpacePageRequest { MaxCount = 50 });
await foreach (var door in client.V1.Doors.EnumerateAsync()) { /* ... */ }

// Surface Kiota brute
var raw = await client.V1.Doors.ListRawAsync(new SaltoSpacePageRequest { MaxCount = 50 });
```

### Injection de dépendances

```csharp
services.AddSaltoSpace(configuration.GetSection("SaltoSpace"));
```

### Régénérer le client Kiota

```powershell
./scripts/Generate-SpaceClient.ps1
```

Le spec est versionné dans `src/Community.Salto.Space/openapi/v1.json`. La CI vérifie que le dossier `Generated` est à jour.

### Salto Space REST API (Extended)

Les packages `Community.Salto.Extended.Space.*` dans `src-extended/` reprennent le même OpenAPI épinglé, découpé **par tag** (comme Nebula Extended côté gRPC) pour réduire la taille des dépendances :

| Package NuGet | Tag OpenAPI |
|---------------|-------------|
| `Community.Salto.Extended.Space.Type` | Tous les modèles (`Community.Salto.Extended.Space.Model.Generated`, sans request builders HTTP) |
| `Community.Salto.Extended.Space.AccessLevels.V1` | `AccessLevels` |
| `Community.Salto.Extended.Space.Doors.V1` | `Doors` |
| `Community.Salto.Extended.Space.Encoders.V1` | `Encoders` |
| `Community.Salto.Extended.Space.Keys.V1` | `Keys` |
| `Community.Salto.Extended.Space.MobileKeys.V1` | `MobileKeys` |
| `Community.Salto.Extended.Space.Users.V1` | `Users` |
| `Community.Salto.Extended.Space.Zones.V1` | `Zones` |

**Quand utiliser quoi :**

- **`Community.Salto.Space` (complet)** — OAuth client credentials, injection de dépendances, helpers de pagination (`ListPageAsync` / `EnumerateAsync`), mapping d’erreurs et façade `client.V1.*`.
- **`Community.Salto.Extended.Space.*`** — surface Kiota uniquement, un domaine à la fois ; vous gérez l’`HttpClientRequestAdapter`, le token bearer et la sérialisation. Les clients par domaine embarquent les modèles dont ils ont besoin ; `Extended.Space.Type` expose le catalogue complet des DTO.

```powershell
./scripts/Generate-SpaceExtendedClients.ps1 -SkipDownload
```

La CI vérifie que les dossiers `Generated` sous `src-extended/Community.Salto.Extended.Space.*` correspondent au spec épinglé.

> **Namespaces** : le package NuGet s’appelle `.Space.Type`, mais Kiota génère les DTO dans `Community.Salto.Extended.Space.Model.Generated` (évite le segment `Type` réservé / ambigu en C#).

## Entra ↔ Salto Sync

Synchronisation **on-demand** Microsoft Entra ID (Graph) vers Salto Space ou Nebula — voir [`Community.Salto.Sync`](src/Community.Salto.Sync/README.md).

- **Integrator guide:** [`docs/entra-salto-sync-integration.md`](docs/entra-salto-sync-integration.md)
- **Console sample:** [`samples/Community.Salto.Sync.Console`](samples/Community.Salto.Sync.Console/README.md)

```bash
dotnet add package Community.Salto.Sync
```

Packages associés sur NuGet.org : `Community.Salto.Sdk.Abstractions`, `Community.Salto.Nebula`, `Community.Salto.Sync.Core`, `Community.Salto.Sync.Entra`, `Community.Salto.Sync.Space`, `Community.Salto.Sync.Nebula`.

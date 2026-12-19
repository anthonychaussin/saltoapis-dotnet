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

Package [`Community.Saltoapis.Space`](src/Community.Saltoapis.Space) — client REST typé pour **Salto Space** (SHIP), généré avec [Kiota](https://learn.microsoft.com/openapi/kiota/) à partir de l’OpenAPI `v1.json`.

```bash
dotnet add package Community.Saltoapis.Space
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

Le spec est versionné dans `src/Community.Saltoapis.Space/openapi/v1.json`. La CI vérifie que le dossier `Generated` est à jour.

# Community.Saltoapis.Extended.Space.Zones.V1

Kiota-generated REST surface for **Salto Space** (SHIP) tag `Zones`, from the pinned OpenAPI `v1.json`.

## Status (Unofficial)

These packages are **not official** SALTO packages.

- Packages under `src` are rebuilds of the SALTO code.
- Packages under `src-extended` are rebuilds of the original code with refactoring to reduce size and improve performance.

## Usage

Use this package when you only need **Zones** endpoints. For OAuth, DI, and resource helpers, prefer [Community.Saltoapis.Space](https://www.nuget.org/packages/Community.Saltoapis.Space).

``csharp
using Community.Saltoapis.Extended.Space.Zones.V1.Generated;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

var adapter = new HttpClientRequestAdapter(
    new BearerTokenAuthenticationProvider(() => Task.FromResult(accessToken)));
var client = new SaltoSpaceZonesApiClient(adapter);
await client.Api.V1.Zones.GetAsync();
``

Regenerate: `./scripts/Generate-SpaceExtendedClients.ps1 -SkipDownload`

See the [repository README](https://github.com/anthonychaussin/saltoapis-dotnet#salto-space-rest-api-extended).

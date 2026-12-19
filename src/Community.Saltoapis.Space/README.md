# Community.Saltoapis.Space

REST client for **Salto Space** (`https://space.api.saltoidm.app`), generated from the official OpenAPI spec with [Kiota](https://learn.microsoft.com/openapi/kiota/).

```csharp
await using var client = SaltoSpaceClient.CreateWithClientCredentials(clientId, clientSecret);
var doors = await client.V1.Doors.ListPageAsync(new SaltoSpacePageRequest { MaxCount = 20 });
```

See the [repository README](https://github.com/anthonychaussin/saltoapis-dotnet#salto-space-rest-api) for authentication, paging, and regeneration instructions.
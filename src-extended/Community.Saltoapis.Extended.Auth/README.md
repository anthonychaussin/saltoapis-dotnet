# Community.Saltoapis.Extended.Auth

This package is part of the saltoapis-dotnet repository.

> Some of these APIs are using gRPC. Refer to the official gRPC documentation to learn more about gRPC.

Official gRPC docs: https://docs.microsoft.com/en-us/aspnet/core/grpc/client?view=aspnetcore-5.0

## Status (Unofficial)

These packages are **not official** SALTO packages.

- Packages under `src` are rebuilds of the SALTO code.
- Packages under `src-extended` are rebuilds of the original code with refactoring to reduce size and improve performance.

## Authentication Example

```csharp
var credential = SaltoCredential
  .FromClientSecret(clientId, clientSecret)
  .CreateScoped("https://saltoapis.com/auth/nebula");

var callCredentials = SaltoapisCallCredentials.FromTokenProvider(credential);

var channel = GrpcChannel.ForAddress(
  "https://nebula.saltoapis.com",
  new GrpcChannelOptions
  {
    Credentials = ChannelCredentials.Create(new SslCredentials(), callCredentials)
  });

var invoker = channel.CreateCallInvoker();
var service = new UserService.UserServiceClient(invoker);
```

You can find more information about authentication at https://developer.saltosystems.com/nebula/api/authentication/.

## Setup

Full setup instructions are available in the repository README.

Repository: https://github.com/anthonychaussin/saltoapis-dotnet

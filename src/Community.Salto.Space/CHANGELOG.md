# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- **Breaking:** NuGet package id and root namespaces moved from `Community.Saltoapis.Space` to `Community.Salto.Space`. Update package references and `using` directives; there is no NuGet package id redirect.

### Added

- Kiota-generated client from Salto Space OpenAPI `v1.json`.
- `SaltoSpaceClient` with OAuth 2.0 client credentials and static bearer token auth.
- Ergonomic API: `client.V1` / `client.Space` resource helpers (doors, users, zones, access levels, keys, mobile keys, encoders).
- `SaltoSpaceListResult<T>`, `SaltoSpaceResult<T>`, `SaltoSpaceOperationResult` wrappers and `*RawAsync` Kiota overloads.
- `IAsyncEnumerable` paging via `EnumerateAsync` on filterable resources.
- `SaltoSpaceExceptionMapping` for `ProblemDetails`.
- `AddSaltoSpace(IConfiguration)` dependency injection overload.
- Sample `samples/Community.Salto.Space.QuickStart`.
- Integration test project gated by `SALTO_RUN_INTEGRATION_TESTS=1`.
- Multi-targeting: `net8.0`, `net9.0`, `net11.0`.

### Changed

- Resource helper methods return simplified result types instead of raw Kiota `ResponseOf*` (use `*RawAsync` for generated types).
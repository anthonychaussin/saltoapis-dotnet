#!/usr/bin/env pwsh
<#
.SYNOPSIS
  Regenerates Kiota clients for Community.Saltoapis.Extended.Space.* (per OpenAPI tag) and shared models in Extended.Space.Type.
.DESCRIPTION
  Uses the pinned OpenAPI spec from src/Community.Saltoapis.Space/openapi/v1.json.
#>
[CmdletBinding()]
param(
    [switch]$SkipDownload
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$SpecFile = Join-Path $Root "src\Community.Saltoapis.Space\openapi\v1.json"

if (-not (Test-Path $SpecFile)) {
    if ($SkipDownload) {
        throw "OpenAPI spec not found at $SpecFile. Run scripts/Generate-SpaceClient.ps1 first or omit -SkipDownload."
    }
    & (Join-Path $Root "scripts\Generate-SpaceClient.ps1") | Out-Null
}

$Domains = @(
    @{ Tag = "AccessLevels"; Suffix = "AccessLevels"; Client = "SaltoSpaceAccessLevelsApiClient" }
    @{ Tag = "Doors";        Suffix = "Doors";        Client = "SaltoSpaceDoorsApiClient" }
    @{ Tag = "Encoders";     Suffix = "Encoders";     Client = "SaltoSpaceEncodersApiClient" }
    @{ Tag = "Keys";         Suffix = "Keys";         Client = "SaltoSpaceKeysApiClient" }
    @{ Tag = "MobileKeys";   Suffix = "MobileKeys";   Client = "SaltoSpaceMobileKeysApiClient" }
    @{ Tag = "Users";        Suffix = "Users";         Client = "SaltoSpaceUsersApiClient" }
    @{ Tag = "Zones";        Suffix = "Zones";         Client = "SaltoSpaceZonesApiClient" }
)

$KiotaPackages = @(
    "Microsoft.Kiota.Abstractions"
    "Microsoft.Kiota.Http.HttpClientLibrary"
    "Microsoft.Kiota.Serialization.Form"
    "Microsoft.Kiota.Serialization.Json"
    "Microsoft.Kiota.Serialization.Multipart"
    "Microsoft.Kiota.Serialization.Text"
)

function New-ExtendedSpaceReadme {
    param(
        [string]$PackageId,
        [string]$Tag,
        [string]$ClientClassName
    )
    return @"
# $PackageId

Kiota-generated REST surface for **Salto Space** (SHIP) tag ``$Tag``, from the pinned OpenAPI ``v1.json``.

## Status (Unofficial)

These packages are **not official** SALTO packages.

- Packages under ``src`` are rebuilds of the SALTO code.
- Packages under ``src-extended`` are rebuilds of the original code with refactoring to reduce size and improve performance.

## Usage

Use this package when you only need **$Tag** endpoints. For OAuth, DI, and resource helpers, prefer [`Community.Saltoapis.Space`](https://www.nuget.org/packages/Community.Saltoapis.Space).

````csharp
using $PackageId.Generated;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

var adapter = new HttpClientRequestAdapter(
    new BearerTokenAuthenticationProvider(() => Task.FromResult(accessToken)));
var client = new $ClientClassName(adapter);
await client.Api.V1.$Tag.GetAsync();
````

Regenerate: ``./scripts/Generate-SpaceExtendedClients.ps1 -SkipDownload``

See the [repository README](https://github.com/anthonychaussin/saltoapis-dotnet#salto-space-rest-api-extended).
"@
}

function New-ExtendedSpaceDomainCsproj {
    param(
        [string]$PackageId,
        [string]$Title,
        [string]$Description,
        [string]$ClientClassName
    )

    $refs = ($KiotaPackages | ForEach-Object { "    <PackageReference Include=`"$_`" />" }) -join "`n"
    return @"
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <RootNamespace>$PackageId</RootNamespace>
    <AssemblyName>$PackageId</AssemblyName>
    <PackageId>$PackageId</PackageId>
    <Title>$Title</Title>
    <Description>$Description</Description>
    <PackageTags>salto;space;ship;openapi;kiota;extended;$($PackageId -replace 'Community.Saltoapis.Extended.Space.','' -replace '\.V1','')</PackageTags>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>
    <IncludeExtendedCommon>false</IncludeExtendedCommon>
  </PropertyGroup>

  <ItemGroup>
$refs
  </ItemGroup>

</Project>
"@
}

function New-ExtendedSpaceTypeCsproj {
    $refs = ($KiotaPackages | ForEach-Object { "    <PackageReference Include=`"$_`" />" }) -join "`n"
    return @"
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <RootNamespace>Community.Saltoapis.Extended.Space.Type</RootNamespace>
    <AssemblyName>Community.Saltoapis.Extended.Space.Type</AssemblyName>
    <PackageId>Community.Saltoapis.Extended.Space.Type</PackageId>
    <Title>Salto Space REST models (Extended)</Title>
    <Description>All Salto Space OpenAPI v1 model types (Kiota-generated), without HTTP request builders. Use with Extended.Space.* domain clients or standalone serialization.</Description>
    <PackageTags>salto;space;ship;openapi;kiota;extended;models</PackageTags>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>
    <IncludeExtendedCommon>false</IncludeExtendedCommon>
  </PropertyGroup>

  <ItemGroup>
    <Compile Remove="Generated\**\*" />
    <Compile Include="Generated\Models\**\*.cs" />
    <Compile Remove="Generated\Api\**\*.cs" />
    <Compile Remove="Generated\*ApiClient.cs" />
  </ItemGroup>

  <ItemGroup>
$refs
  </ItemGroup>

</Project>
"@
}

Push-Location $Root
try {
    dotnet tool restore | Out-Null

    # Shared models (full schema graph, no HTTP surface compiled)
    $typeDir = Join-Path $Root "src-extended\Community.Saltoapis.Extended.Space.Type"
    $typeGen = Join-Path $typeDir "Generated"
    New-Item -ItemType Directory -Force -Path $typeDir | Out-Null

    Write-Host "Kiota: Community.Saltoapis.Extended.Space.Type (models) ..."
    dotnet tool run kiota -- generate `
        -l CSharp `
        -d $SpecFile `
        -c SaltoSpaceTypeApiClient `
        -n Community.Saltoapis.Extended.Space.Model.Generated `
        -o $typeGen `
        --clean-output | Out-Null

    # Drop HTTP surface; package ships DTOs only (Kiota cannot generate schemas without paths).
    Get-ChildItem -Path $typeGen -Filter "*ApiClient.cs" -File -ErrorAction SilentlyContinue | Remove-Item -Force
    $apiDir = Join-Path $typeGen "Api"
    if (Test-Path $apiDir) {
        Remove-Item -Recurse -Force $apiDir
    }

    $typeCsproj = Join-Path $typeDir "Community.Saltoapis.Extended.Space.Type.csproj"
    if (-not (Test-Path $typeCsproj)) {
        New-ExtendedSpaceTypeCsproj | Set-Content -Path $typeCsproj -Encoding utf8
    }

    $typeReadme = Join-Path $typeDir "README.md"
    if (-not (Test-Path $typeReadme)) {
        @"
# Community.Saltoapis.Extended.Space.Type

All **Salto Space** OpenAPI v1 DTOs (Kiota-generated), without per-domain HTTP clients.

Use this package when you only need serialization types, or alongside ``Community.Saltoapis.Extended.Space.*.V1`` clients (domain packages embed their own copy of models they need; this package is the full model catalog in one reference).

Regenerate: ``./scripts/Generate-SpaceExtendedClients.ps1 -SkipDownload``

See the [repository README](https://github.com/anthonychaussin/saltoapis-dotnet#salto-space-rest-api-extended).
"@ | Set-Content -Path $typeReadme -Encoding utf8
    }

    foreach ($domain in $Domains) {
        $packageId = "Community.Saltoapis.Extended.Space.$($domain.Suffix).V1"
        $projDir = Join-Path $Root "src-extended\$packageId"
        $generated = Join-Path $projDir "Generated"
        $namespace = "$packageId.Generated"
        $includePaths = @(
            "/api/v1/$($domain.Tag)"
            "/api/v1/$($domain.Tag)/**"
        )

        New-Item -ItemType Directory -Force -Path $projDir | Out-Null
        Write-Host "Kiota: $packageId ($($includePaths -join ', ')) ..."

        $kiotaArgs = @(
            "generate"
            "-l", "CSharp"
            "-d", $SpecFile
            "-c", $domain.Client
            "-n", $namespace
            "-o", $generated
            "--clean-output"
        )
        foreach ($path in $includePaths) {
            $kiotaArgs += "-i"
            $kiotaArgs += $path
        }
        dotnet tool run kiota -- @kiotaArgs | Out-Null

        $csprojPath = Join-Path $projDir "$packageId.csproj"
        if (-not (Test-Path $csprojPath)) {
            $desc = "Kiota-generated Salto Space REST client for the ``$($domain.Tag)`` OpenAPI tag only (Extended / reduced footprint)."
            New-ExtendedSpaceDomainCsproj -PackageId $packageId `
                -Title "Salto Space $($domain.Tag) API (Extended)" `
                -Description $desc `
                -ClientClassName $domain.Client | Set-Content -Path $csprojPath -Encoding utf8
        }

        $readmePath = Join-Path $projDir "README.md"
        if (-not (Test-Path $readmePath)) {
            New-ExtendedSpaceReadme -PackageId $packageId -Tag $domain.Tag -ClientClassName $domain.Client |
                Set-Content -Path $readmePath -Encoding utf8
        }
    }
}
finally {
    Pop-Location
}

Write-Host "Done. Add projects to saltoapis-dotnet.sln if new, then: make build"
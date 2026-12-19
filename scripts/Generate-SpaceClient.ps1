#!/usr/bin/env pwsh
<#
.SYNOPSIS
  Downloads (optional) and regenerates the Salto Space Kiota C# client for Community.Saltoapis.Space.
#>
[CmdletBinding()]
param(
    [switch]$SkipDownload
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$OpenApiDir = Join-Path $Root "src\Community.Saltoapis.Space\openapi"
$GeneratedRoot = Join-Path $Root "src\Community.Saltoapis.Space\Generated"
$SpecUrl = "https://space.api.saltoidm.app/openapi/v1.json"
$SpecFile = Join-Path $OpenApiDir "v1.json"

New-Item -ItemType Directory -Force -Path $OpenApiDir | Out-Null

if (-not $SkipDownload) {
    Write-Host "Downloading OpenAPI spec from $SpecUrl ..."
    Invoke-WebRequest -Uri $SpecUrl -OutFile $SpecFile -UseBasicParsing
}

Push-Location $Root
try {
    dotnet tool restore | Out-Null
    dotnet tool run kiota generate `
        -l CSharp `
        -d $SpecFile `
        -c SaltoSpaceApiClient `
        -n Community.Saltoapis.Space.Generated `
        -o $GeneratedRoot `
        --clean-output
}
finally {
    Pop-Location
}

Write-Host "Done. Run: make build"
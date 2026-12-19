#Requires -Version 7.0
<#
.SYNOPSIS
  Pushes packed .nupkg / .snupkg to NuGet.org, skipping blocklisted product packages.
#>
param(
    [Parameter(Mandatory = $true)]
    [string] $ArtifactsDir,

    [Parameter(Mandatory = $true)]
    [string] $ApiKey,

    [string] $Source = "https://api.nuget.org/v3/index.json",

    [string] $BlocklistPath = "$PSScriptRoot/nuget-publish-blocklist.txt"
)

$ErrorActionPreference = "Stop"

$blocked = @{}
if (Test-Path $BlocklistPath) {
    Get-Content $BlocklistPath |
        Where-Object { $_ -and -not $_.TrimStart().StartsWith("#") } |
        ForEach-Object { $blocked[$_.Trim()] = $true }
}

function Get-PackageIdFromNupkg([string] $path) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($path)
    try {
        $nuspec = $zip.Entries | Where-Object { $_.FullName -match '\.nuspec$' } | Select-Object -First 1
        if (-not $nuspec) { return $null }
        $stream = $nuspec.Open()
        try {
            $reader = New-Object System.IO.StreamReader($stream)
            $xml = [xml]$reader.ReadToEnd()
            return $xml.package.metadata.id
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $zip.Dispose()
    }
}

$packages = @(Get-ChildItem -Path (Join-Path $ArtifactsDir "*.nupkg") -ErrorAction SilentlyContinue)
$symbols = @(Get-ChildItem -Path (Join-Path $ArtifactsDir "*.snupkg") -ErrorAction SilentlyContinue)

foreach ($pkg in $packages) {
    $id = Get-PackageIdFromNupkg $pkg.FullName
    if ($id -and $blocked.ContainsKey($id)) {
        Write-Host "SKIP (publish gate): $id"
        continue
    }

    Write-Host "Pushing $($pkg.Name)"
    dotnet nuget push $pkg.FullName --api-key $ApiKey --source $Source --skip-duplicate
}

foreach ($sym in $symbols) {
    $baseName = $sym.BaseName -replace '\.snupkg$', ''
    $nupkgPath = Join-Path $ArtifactsDir "$baseName.nupkg"
    if (Test-Path $nupkgPath) {
        $id = Get-PackageIdFromNupkg $nupkgPath
        if ($id -and $blocked.ContainsKey($id)) {
            Write-Host "SKIP symbol (publish gate): $id"
            continue
        }
    }

    Write-Host "Pushing $($sym.Name)"
    dotnet nuget push $sym.FullName --api-key $ApiKey --source $Source --skip-duplicate
}
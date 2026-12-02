# Checks the license of every restored NuGet package (direct and transitive, all projects)
# against scripts/allowed-licenses.json. Run after `dotnet restore`.
# Exit code 1 lists the packages that are not allowed. Works in Windows PowerShell 5.1 and PowerShell 7.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
$policy = Get-Content (Join-Path $PSScriptRoot 'allowed-licenses.json') -Raw | ConvertFrom-Json
$allowed = @($policy.allowed)
$exceptions = @($policy.exceptions.PSObject.Properties.Name)

function Find-AssetsFiles {
    # The Godot project keeps its restore output under game/.godot (hidden, hence -Force).
    $files = foreach ($folder in 'src', 'tests', 'game') {
        $path = Join-Path $root $folder
        if (Test-Path $path) {
            Get-ChildItem $path -Recurse -Force -Filter 'project.assets.json'
        }
    }
    return @($files | Sort-Object FullName)
}

function Get-PackageList($assetsFiles) {
    $packages = @{}
    foreach ($file in $assetsFiles) {
        $assets = Get-Content $file.FullName -Raw | ConvertFrom-Json
        $folders = @($assets.packageFolders.PSObject.Properties.Name)
        foreach ($library in $assets.libraries.PSObject.Properties) {
            if ($library.Value.type -ne 'package') {
                continue
            }
            $packages[$library.Name] = $folders
        }
    }
    return $packages
}

function Read-License([string]$name, $folders) {
    $id, $version = $name -split '/'
    foreach ($folder in $folders) {
        $nuspec = Join-Path $folder ("{0}\{1}\{0}.nuspec" -f $id.ToLowerInvariant(), $version)
        if (-not (Test-Path $nuspec)) {
            continue
        }
        [xml]$xml = Get-Content $nuspec
        $metadata = $xml.package.metadata
        $licenseProperty = $metadata.PSObject.Properties['license']
        if ($null -eq $licenseProperty) {
            return $null
        }
        if ($licenseProperty.Value.type -ne 'expression') {
            return $null
        }
        return $licenseProperty.Value.'#text'
    }
    return $null
}

function Test-Expression([string]$expression) {
    $tokens = @($expression -split '[\s()]+' | Where-Object { $_ -ne '' -and $_ -notin 'AND', 'OR', 'WITH' })
    if ($tokens.Count -eq 0) {
        return $false
    }
    $allowedTokens = @($tokens | Where-Object { $_ -in $allowed })
    if ($expression -match '\sOR\s') {
        return $allowedTokens.Count -gt 0
    }
    return $allowedTokens.Count -eq $tokens.Count
}

$assetsFiles = Find-AssetsFiles
if ($assetsFiles.Count -eq 0) {
    Write-Error 'No project.assets.json found; run dotnet restore first.'
    exit 1
}

$packages = Get-PackageList $assetsFiles
$problems = @()
foreach ($name in ($packages.Keys | Sort-Object)) {
    $id = ($name -split '/')[0]
    $license = Read-License $name $packages[$name]
    if ($id -in $exceptions) {
        Write-Host ("  {0}: allowed by exception" -f $name)
        continue
    }
    if ($null -eq $license) {
        $problems += "$name has no SPDX license expression (add a reasoned exception to scripts/allowed-licenses.json only after checking its license)"
        continue
    }
    if (-not (Test-Expression $license)) {
        $problems += "$name uses license '$license', which is not in scripts/allowed-licenses.json"
        continue
    }
    Write-Host ("  {0}: {1}" -f $name, $license)
}

if ($problems.Count -gt 0) {
    foreach ($problem in $problems) {
        Write-Host "License check: $problem" -ForegroundColor Red
    }
    exit 1
}

Write-Host ("License check passed for {0} packages." -f $packages.Count)

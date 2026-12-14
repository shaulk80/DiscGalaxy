# The sprite bake (docs/art-pipeline.md): builds the game's C#, then runs one step of the bake in headless Godot.
# Steps: blockouts, render (the local ComfyUI must be running), cut, all (the three in turn); check runs the sprite
# fit check that scripts/build.ps1 also runs.
# Examples: .\scripts\bake.ps1 all    .\scripts\bake.ps1 render -Only balanced    .\scripts\bake.ps1 check
# Godot is found from $env:GODOT, then `godot` on PATH. Works in Windows PowerShell 5.1 and PowerShell 7.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('blockouts', 'render', 'cut', 'all', 'check')]
    [string]$Step,
    # One subject's id from game/art/source/subjects.json, for example balanced or backdrop.
    [string]$Only = '',
    # ComfyUI's address when it is not http://127.0.0.1:8188.
    [string]$ComfyUi = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot

function Find-Godot {
    if ($env:GODOT) {
        return $env:GODOT
    }
    $command = Get-Command godot -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        return $command.Source
    }
    return $null
}

function Get-GodotArguments {
    if ($Step -eq 'check') {
        return @('--headless', '--path', 'game', 'res://checks/SpriteFitCheck.tscn')
    }
    $arguments = @('--headless', '--path', 'game', 'res://tools/SpriteBake.tscn', '--', $Step)
    if ($Only -ne '') {
        $arguments += "--only=$Only"
    }
    if ($ComfyUi -ne '') {
        $arguments += "--comfyui=$ComfyUi"
    }
    return $arguments
}

$godot = Find-Godot
if ($null -eq $godot) {
    Write-Error 'Godot not found: set GODOT to the Godot .NET console exe or put godot on PATH.'
    exit 1
}

Push-Location $root
try {
    dotnet build (Join-Path 'game' 'DiscGalaxy.csproj') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Building the game's C# failed with exit code $LASTEXITCODE."
        exit 1
    }
    # Start-Process -Wait also waits for a GUI-subsystem Godot exe, which the call operator would not.
    $process = Start-Process -FilePath $godot -ArgumentList (Get-GodotArguments) -NoNewWindow -Wait -PassThru
    exit $process.ExitCode
}
finally {
    Pop-Location
}

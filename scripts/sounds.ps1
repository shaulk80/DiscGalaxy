# The sound bake (docs/sound-pipeline.md): makes the game's sounds from prompts on a local ComfyUI.
# Steps: render (ComfyUI must be running), listen, keep, cut; see scripts/soundbake/bake.py.
# Examples: .\scripts\sounds.ps1 render    .\scripts\sounds.ps1 listen -Only shield    .\scripts\sounds.ps1 cut
# The bake runs on ComfyUI's own Python (it has numpy, scipy, soundfile and av): set COMFY_PYTHON to its python.exe,
# for example the python_embeded\python.exe of a ComfyUI portable install. Works in Windows PowerShell 5.1 and PowerShell 7.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('render', 'listen', 'keep', 'cut')]
    [string]$Step,
    # One sound id from game/sounds/source/subjects.json, for example shield, or several separated by commas.
    [string]$Only = '',
    # ComfyUI's address when it is not http://127.0.0.1:8188.
    [string]$ComfyUi = '',
    # Render candidates that already have a file again.
    [switch]$Again
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not $env:COMFY_PYTHON -or -not (Test-Path $env:COMFY_PYTHON)) {
    Write-Error "Set COMFY_PYTHON to the python.exe that runs ComfyUI (now: '$env:COMFY_PYTHON')."
    exit 1
}

$bake = Join-Path (Join-Path $PSScriptRoot 'soundbake') 'bake.py'
$arguments = @('-I', $bake, $Step)
if ($Only -ne '') {
    $arguments += @('--only', $Only)
}
if ($ComfyUi -ne '') {
    $arguments += @('--comfyui', $ComfyUi)
}
if ($Again) {
    $arguments += '--again'
}

& $env:COMFY_PYTHON @arguments
exit $LASTEXITCODE

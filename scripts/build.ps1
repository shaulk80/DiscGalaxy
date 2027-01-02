# DiscGalaxy build pipeline: the same script runs on the developer machine and in CI.
# Steps: version check, restore, build (warnings are errors), test, Godot import, UI check, export and its
# file properties, license notices, zip, checksums, smoke test.
# Works in Windows PowerShell 5.1 and PowerShell 7.
# Godot is found from -GodotPath, then $env:GODOT, then `godot` on PATH. Without Godot the
# export steps are skipped with a warning on a developer machine and fail in CI ($env:CI = true).
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$GodotPath = '',
    [string]$ExportPreset = 'Windows Desktop',
    [int]$GodotTimeoutSeconds = 300
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$isCi = $env:CI -eq 'true'

function Write-Step([string]$message) {
    Write-Host ''
    Write-Host "== $message" -ForegroundColor Cyan
}

function Invoke-Native([string]$description, [scriptblock]$command) {
    & $command
    if ($LASTEXITCODE -ne 0) {
        throw "$description failed with exit code $LASTEXITCODE"
    }
}

function Get-ProjectVersion {
    $propsPath = Join-Path $root 'Directory.Build.props'
    if (-not (Test-Path $propsPath)) {
        throw "Directory.Build.props not found; the version is read from <Version> there."
    }
    $match = Select-String -Path $propsPath -Pattern '<Version>(.+?)</Version>' | Select-Object -First 1
    if ($null -eq $match) {
        throw 'No <Version> element in Directory.Build.props.'
    }
    return $match.Matches[0].Groups[1].Value
}

function Assert-GodotVersion([string]$version) {
    # The exe's file properties take their version from config/version in game/project.godot (the export
    # preset leaves file_version and product_version empty). It must equal <Version> in Directory.Build.props.
    $projectPath = Join-Path (Join-Path $root 'game') 'project.godot'
    $match = Select-String -Path $projectPath -Pattern '^config/version="(.*)"' | Select-Object -First 1
    if ($null -eq $match) {
        throw 'No config/version in game/project.godot; set it to the <Version> of Directory.Build.props.'
    }
    $godotVersion = $match.Matches[0].Groups[1].Value
    if ($godotVersion -ne $version) {
        throw "game/project.godot has config/version ""$godotVersion"", Directory.Build.props has $version; set both to the same version."
    }
}

function Test-ExeProperties([string]$exePath, [string]$version) {
    # Without application/modify_resources the exe keeps the properties of the Godot template ("Godot Engine").
    $info = (Get-Item -LiteralPath $exePath).VersionInfo
    $problems = @()
    if ($info.ProductName -ne 'DiscGalaxy') {
        $problems += "product name is '$($info.ProductName)'"
    }
    if (-not $info.ProductVersion -or -not $info.ProductVersion.StartsWith($version)) {
        $problems += "product version is '$($info.ProductVersion)', expected $version"
    }
    foreach ($field in 'FileDescription', 'LegalCopyright', 'CompanyName') {
        if ([string]$info.$field -match 'Godot') {
            $problems += "$field is the Godot template's ('$($info.$field)')"
        }
    }
    if (-not $info.FileDescription -or -not $info.LegalCopyright) {
        $problems += 'file description or copyright is empty'
    }
    if ($problems.Count -gt 0) {
        throw "File properties of $(Split-Path -Leaf $exePath): $($problems -join '; ')."
    }
    Write-Host "File properties: $($info.ProductName) $($info.ProductVersion), '$($info.FileDescription)', '$($info.LegalCopyright)'."
}

function Get-DotNetRuntimePack([string]$stage) {
    # The export ships the .NET runtime pack the game was published with; its deps.json names the version.
    $depsFile = Get-ChildItem $stage -Recurse -Filter '*.deps.json' | Sort-Object FullName | Select-Object -First 1
    if ($null -eq $depsFile) {
        throw 'No deps.json in the export; cannot tell which .NET runtime ships with the game.'
    }
    $match = Select-String -Path $depsFile.FullName -Pattern 'runtimepack\.Microsoft\.NETCore\.App\.Runtime\.win-x64/([0-9][^"]*)' | Select-Object -First 1
    if ($null -eq $match) {
        throw "$($depsFile.Name) names no Microsoft.NETCore.App runtime pack."
    }
    $runtimeVersion = $match.Matches[0].Groups[1].Value
    $packages = $env:NUGET_PACKAGES
    if (-not $packages) {
        $packages = Join-Path (Join-Path $HOME '.nuget') 'packages'
    }
    $packFolder = Join-Path (Join-Path $packages 'microsoft.netcore.app.runtime.win-x64') $runtimeVersion
    if (-not (Test-Path -LiteralPath $packFolder)) {
        throw ".NET runtime pack $runtimeVersion not found in $packages; its license notices go into the package."
    }
    return [pscustomobject]@{ Version = $runtimeVersion; Folder = $packFolder }
}

function Add-PackageNotices([string]$stage) {
    # LICENSE.txt: the game's license. THIRD-PARTY-NOTICES.txt: Godot's notices (read from the engine by a
    # headless tool scene) and the .NET runtime pack's own LICENSE.TXT and THIRD-PARTY-NOTICES.TXT.
    # The About screen points to both files by these names (game/scripts/LegalTexts.cs).
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $stage 'LICENSE.txt')
    $godotNotices = [System.IO.Path]::GetTempFileName()
    try {
        Invoke-WithRetry 'godot notices' {
            Invoke-Godot 'godot notices' @('--headless', '--path', 'game', 'res://tools/WriteGodotNotices.tscn', '--', $godotNotices)
        }
        $godotText = [System.IO.File]::ReadAllText($godotNotices)
    }
    finally {
        Remove-Item $godotNotices -Force -ErrorAction SilentlyContinue
    }
    if ($godotText -notmatch 'Godot Engine') {
        throw 'The Godot notices tool wrote no Godot license.'
    }
    $runtime = Get-DotNetRuntimePack $stage
    $rule = [string]::new([char]0x2500, 24)
    $parts = @(
        'DiscGalaxy: third-party notices',
        '',
        'DiscGalaxy ships with Godot Engine and the .NET runtime. Their licenses and the notices of the third-party parts they contain follow.',
        '',
        $godotText.Trim(),
        '',
        $rule,
        ".NET runtime $($runtime.Version) (MIT License)",
        '',
        [System.IO.File]::ReadAllText((Join-Path $runtime.Folder 'LICENSE.TXT')).Trim(),
        '',
        $rule,
        ".NET runtime $($runtime.Version): third-party notices",
        '',
        [System.IO.File]::ReadAllText((Join-Path $runtime.Folder 'THIRD-PARTY-NOTICES.TXT')).Trim()
    )
    $noticesPath = Join-Path $stage 'THIRD-PARTY-NOTICES.txt'
    [System.IO.File]::WriteAllText($noticesPath, (($parts -join "`r`n") + "`r`n"), (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Notices: LICENSE.txt and THIRD-PARTY-NOTICES.txt (Godot, .NET runtime $($runtime.Version), $((Get-Item $noticesPath).Length) bytes)."
}

function Find-Godot {
    if ($GodotPath -ne '') {
        return $GodotPath
    }
    if ($env:GODOT) {
        return $env:GODOT
    }
    $command = Get-Command godot -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        return $command.Source
    }
    return $null
}

function Resolve-GodotExecutable([string]$path) {
    # CI (setup-godot) points GODOT at a symlink to the GUI exe. PowerShell does not wait for a
    # GUI-subsystem exe, so an export would "finish" at once with no output. Follow the link and
    # prefer the console exe that sits next to the GUI exe.
    $item = Get-Item -LiteralPath $path -ErrorAction SilentlyContinue
    if ($null -eq $item) {
        return $path
    }
    $target = $item.FullName
    if ($null -ne $item.LinkType -and $null -ne $item.Target) {
        $linkTarget = @($item.Target)[0]
        if (-not [System.IO.Path]::IsPathRooted($linkTarget)) {
            $linkTarget = Join-Path (Split-Path -Parent $item.FullName) $linkTarget
        }
        $target = $linkTarget
    }
    if ($target -match '\.exe$' -and $target -notmatch '_console\.exe$') {
        $console = $target -replace '\.exe$', '_console.exe'
        if (Test-Path -LiteralPath $console) {
            return $console
        }
    }
    return $target
}

function Invoke-Godot([string]$description, [string[]]$arguments, [int]$timeoutSeconds = $GodotTimeoutSeconds) {
    # Runs Godot as a process we wait for (works for GUI-subsystem exes too) and kills it, with its
    # children, if it does not exit in time: a headless Godot sometimes finishes its work and then
    # never exits (seen locally, export output complete, process idle at 0 CPU). A normal run takes
    # well under a minute.
    $argumentLine = ($arguments | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }) -join ' '
    $outFile = [System.IO.Path]::GetTempFileName()
    $errFile = [System.IO.Path]::GetTempFileName()
    try {
        $process = Start-Process -FilePath $script:godotExe -ArgumentList $argumentLine -PassThru -NoNewWindow -RedirectStandardOutput $outFile -RedirectStandardError $errFile
        # Reading Handle keeps ExitCode available after the process ends (Windows PowerShell 5.1 quirk).
        $process.Handle | Out-Null
        $exited = $process.WaitForExit($timeoutSeconds * 1000)
        if (-not $exited) {
            & taskkill /PID $process.Id /T /F | Out-Null
        }
        Get-Content $outFile | Write-Host
        Get-Content $errFile | Write-Host
        if (-not $exited) {
            throw "$description did not exit within $timeoutSeconds s and was killed (known intermittent Godot hang; open an issue if it repeats)"
        }
        if ($process.ExitCode -ne 0) {
            throw "$description failed with exit code $($process.ExitCode)"
        }
    }
    finally {
        Remove-Item $outFile, $errFile -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-WithRetry([string]$description, [scriptblock]$action) {
    # Windows antivirus can lock freshly written files; retry a few times.
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            & $action
            return
        }
        catch {
            if ($attempt -eq 3) {
                throw
            }
            Write-Warning "$description failed (attempt $attempt): $($_.Exception.Message). Retrying."
            Start-Sleep -Seconds 2
        }
    }
}

function New-Checksums([string]$folder) {
    $lines = Get-ChildItem $folder -File |
        Where-Object { $_.Name -ne 'SHA256SUMS.txt' } |
        Sort-Object Name |
        ForEach-Object { '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name }
    $sumsPath = Join-Path $folder 'SHA256SUMS.txt'
    [System.IO.File]::WriteAllText($sumsPath, (($lines -join "`n") + "`n"), (New-Object System.Text.UTF8Encoding($false)))
    return $sumsPath
}

function Test-Checksums([string]$sumsPath) {
    $folder = Split-Path -Parent $sumsPath
    foreach ($line in Get-Content $sumsPath) {
        $expected, $name = $line -split '  ', 2
        $actual = (Get-FileHash (Join-Path $folder $name) -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $expected) {
            throw "Checksum mismatch for $name"
        }
    }
    Write-Host 'SHA256SUMS.txt verified.'
}

function Invoke-SmokeTest([string]$zipPath, [string]$exeName) {
    # Extract the package into a new empty folder and start it headless for a few frames. The game reads the hulls,
    # weapons, enemies, fights and music as it starts and logs an error for data it cannot read, such as a file
    # missing from the package, but still exits with 0: so the log must have no error either.
    $smokeRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('discgalaxy-smoke-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $smokeRoot | Out-Null
    try {
        Expand-Archive -Path $zipPath -DestinationPath $smokeRoot
        $exe = Join-Path $smokeRoot $exeName
        $logFile = Join-Path $smokeRoot 'smoke.log'
        for ($attempt = 1; $attempt -le 2; $attempt++) {
            $process = Start-Process -FilePath $exe -ArgumentList @('--headless', '--quit-after', '60', '--log-file', $logFile) -PassThru -WorkingDirectory $smokeRoot
            $exited = $process.WaitForExit(60000)
            if (-not $exited) {
                $process.Kill()
            }
            $logOk = (Test-Path $logFile) -and ((Get-Item $logFile).Length -gt 0)
            $logErrors = @(if ($logOk) { Get-Content $logFile | Where-Object { $_ -match '^\s*(SCRIPT )?ERROR:' } })
            if ($exited -and $process.ExitCode -eq 0 -and $logOk -and $logErrors.Count -eq 0) {
                if ($attempt -eq 2) {
                    Write-Warning 'Smoke test needed a retry; open an issue (a check that needs a retry is flaky).'
                }
                Write-Host 'Smoke test passed.'
                return
            }
            Write-Warning "Smoke test attempt $attempt failed (exited=$exited, log written=$logOk, errors in the log=$($logErrors.Count))."
            $logErrors | Write-Host
        }
        throw 'Smoke test failed.'
    }
    finally {
        Remove-Item -Recurse -Force $smokeRoot -ErrorAction SilentlyContinue
    }
}

Push-Location $root
try {
    $version = Get-ProjectVersion
    Write-Host "DiscGalaxy $version, configuration $Configuration"
    Assert-GodotVersion $version

    Write-Step 'Restore'
    Invoke-Native 'dotnet restore' { dotnet restore DiscGalaxy.slnx }

    Write-Step 'License check'
    Invoke-Native 'license check' { & (Join-Path $PSScriptRoot 'check-licenses.ps1') }

    Write-Step 'Build'
    Invoke-Native 'dotnet build' { dotnet build DiscGalaxy.slnx -c $Configuration --no-restore -warnaserror }

    Write-Step 'Test'
    Invoke-Native 'dotnet test' { dotnet test DiscGalaxy.slnx -c $Configuration --no-build }

    $godot = Find-Godot
    if ($null -eq $godot) {
        if ($isCi) {
            throw 'Godot not found in CI; check the setup-godot step.'
        }
        Write-Warning 'Godot not found (set GODOT or use -GodotPath). Export, package and smoke test are skipped.'
        return
    }

    Write-Step 'Godot import'
    if (Test-Path $artifacts) {
        Remove-Item -Recurse -Force $artifacts
    }
    $stage = Join-Path $artifacts 'stage'
    New-Item -ItemType Directory -Path $stage | Out-Null
    $exeName = 'DiscGalaxy.exe'
    $script:godotExe = Resolve-GodotExecutable $godot
    Write-Host "Godot: $script:godotExe"
    if ($script:godotExe -notmatch '\.exe$') {
        # PowerShell would treat a path without .exe as a document and open it instead of running Godot.
        throw "Godot path '$script:godotExe' (from '$godot') is not an .exe. Set GODOT or -GodotPath to the Godot console exe."
    }
    # The first headless run imports assets; its exit code is not checked, the export below is.
    try {
        Invoke-Godot 'godot import' @('--headless', '--path', 'game', '--import')
    }
    catch {
        Write-Warning "$($_.Exception.Message) (ignored, the export below decides)"
    }

    Write-Step 'UI check'
    # Headless Godot's dummy audio driver never mixes, so a sound played in a check is never released: checks that
    # fire or take hits end with "ObjectDB instances were leaked" and "resources still in use". A windowed run has none.
    # Presses keys through every shell screen and path in the real main scene; exit code 1 on a wrong screen.
    Invoke-Godot 'shell flow check' @('--headless', '--path', 'game', 'res://checks/ShellFlowCheck.tscn')
    # Checks the loadout screen's hull cards, that each slot offers only the weapons that fit it, that each hull keeps its picks, and that a fight gets the picked difficulty.
    Invoke-Godot 'loadout check' @('--headless', '--path', 'game', 'res://checks/LoadoutCheck.tscn')
    # Shows the loadout screen with ten kinds of enemy and twelve fights in a group, as many as there is room for: all must fit the view.
    Invoke-Godot 'loadout room check' @('--headless', '--path', 'game', 'res://checks/LoadoutRoomCheck.tscn')
    # Presses the - and + of the custom fight: its limits hold, the lineup is kept for the session, and the arena holds exactly its ships.
    Invoke-Godot 'custom fight check' @('--headless', '--path', 'game', 'res://checks/CustomFightCheck.tscn')
    # Moves the mouse and checks that the arena camera leads toward it, also after the old view keys F2 to F5.
    Invoke-Godot 'arena view check' @('--headless', '--path', 'game', 'res://checks/ArenaViewCheck.tscn')
    # Turns the mouse wheel through every zoom level and past both ends, also in the tactical pause: the ship keeps its place on the screen.
    Invoke-Godot 'zoom check' @('--headless', '--path', 'game', 'res://checks/ZoomCheck.tscn')
    # Holds each flight key (W, S, A, D, Q, E, Ctrl) in a fresh arena and checks how the ship moved.
    Invoke-Godot 'flight check' @('--headless', '--path', 'game', 'res://checks/FlightCheck.tscn')
    # Keeps the mouse on a practice drone, holds the left button and checks that the autocannon breaks it.
    Invoke-Godot 'gunnery check' @('--headless', '--path', 'game', 'res://checks/GunneryCheck.tscn')
    # Flies the heavy hull: a click fires one siege shell from its pod at the mouse, the next click detonates it beside a practice drone; a held button does neither.
    Invoke-Godot 'heavy hull check' @('--headless', '--path', 'game', 'res://checks/HeavyHullCheck.tscn')
    # Flies the fast hull with the mouse off to its side: each shot of its front scatter turret is a fan of pellets from its pod, centered on the aim.
    Invoke-Godot 'fast hull check' @('--headless', '--path', 'game', 'res://checks/FastHullCheck.tscn')
    # Flies the balanced hull with the swarm missile on the practice drone group: each launch is a fan of missiles from the pod, each drone near the mouse locked.
    Invoke-Godot 'swarm missile check' @('--headless', '--path', 'game', 'res://checks/SwarmMissileCheck.tscn')
    # Flies the balanced hull with the wide and the pulse beam: the wide beam burns the drone group at once, the pulse beam fires a pulse a reload.
    Invoke-Godot 'beam variants check' @('--headless', '--path', 'game', 'res://checks/BeamVariantsCheck.tscn')
    # Flies the balanced hull with the mine layer: a mine laid above a drone arms, then blows up on it and spares the ship; held fire lays the cap and no more.
    Invoke-Godot 'mine check' @('--headless', '--path', 'game', 'res://checks/MineCheck.tscn')
    # Presses F on the balanced hull: Overcharge runs (HUD, free combined fire, fast recharge), then stalls the recharge; F in its cooldown does nothing.
    Invoke-Godot 'overcharge check' @('--headless', '--path', 'game', 'res://checks/OverchargeCheck.tscn')
    # Presses F on the heavy hull, nose square to a practice drone and the mouse on it: Ram lunges at it, takes its hull points and stops; the ship takes none.
    Invoke-Godot 'ram check' @('--headless', '--path', 'game', 'res://checks/RamCheck.tscn')
    # Puts the fast hull in the practice turret's range and presses F as its round comes: the round flies back and hurts the turret; the ship takes nothing.
    Invoke-Godot 'reflect check' @('--headless', '--path', 'game', 'res://checks/ReflectCheck.tscn')
    # Puts the ship in the practice turret's range: a hit takes hull points, the shield raised as the next round comes takes that one, then drops by itself and has to cool down.
    Invoke-Godot 'shield check' @('--headless', '--path', 'game', 'res://checks/ShieldCheck.tscn')
    # Puts the ship with a low hull and bar on a repair pickup, then an energy pickup: each is taken, fills its bar and comes back.
    Invoke-Godot 'pickup check' @('--headless', '--path', 'game', 'res://checks/PickupCheck.tscn')
    # Flies the ship into loose pieces of the debris field and shoots one: they move, on the screen as in the fight; light ones hardly slow the ship, heavy ones nearly stop it, and a container pushed at its end turns. A verger's branch sweeps one aside.
    Invoke-Godot 'loose debris check' @('--headless', '--path', 'game', 'res://checks/LooseDebrisCheck.tscn')
    # Flies the ship at the planet: left alone it falls straight at it, a slow touch does nothing, a dive passes the speed limit and its impact takes hull points the result screen names; an enemy knocked into it is hurt too. Every surface of the planet has its picture, and no fight draws the one before it.
    Invoke-Godot 'planet check' @('--headless', '--path', 'game', 'res://checks/PlanetCheck.tscn')
    # Holds the ship in the star's heat: about three pulses a second take hull points the result screen names while the heat roars, the shield takes them, outside the rim nothing burns; a rocket boat put into the heat is hurt and flies out.
    Invoke-Godot 'star check' @('--headless', '--path', 'game', 'res://checks/StarCheck.tscn')
    # Opens the exit portal early, charges the ship in it, moves it out (the charge resets), then lets it charge and jump: Fled.
    Invoke-Godot 'portal check' @('--headless', '--path', 'game', 'res://checks/PortalCheck.tscn')
    # Space pauses the fight: nothing moves with W and fire held, 2 and Alt+1 still work, Esc resumes without leaving.
    Invoke-Godot 'pause check' @('--headless', '--path', 'game', 'res://checks/PauseCheck.tscn')
    # F1 shows and hides the legend, whose reminder goes by itself; a damaged drone and the damaged ship get hull bars; the pause hides both.
    Invoke-Godot 'fight HUD check' @('--headless', '--path', 'game', 'res://checks/FightHudCheck.tscn')
    # Starts a fight with every gameplay option changed (Ctrl toggles the drift, the player's hull bar only, the legend shown, no camera lead), then one with the defaults: the drift lasts while Ctrl is held.
    Invoke-Godot 'gameplay settings check' @('--headless', '--path', 'game', 'res://checks/GameplaySettingsCheck.tscn')
    # Sets up the pirate fight: the fighter flies in, its nose glows and it fires; then autocannon rounds held on it break it and win.
    Invoke-Godot 'enemy check' @('--headless', '--path', 'game', 'res://checks/EnemyCheck.tscn')
    # Sets up the gunship fight: it comes in, winds up and fires; autocannon rounds into its front stop on its shield.
    Invoke-Godot 'gunship check' @('--headless', '--path', 'game', 'res://checks/GunshipCheck.tscn')
    # At Hard, launches a blast missile at the gathering pirates, then at the gunship: the pirates dash apart, the gunship turns its shield to it and holds its gun.
    Invoke-Godot 'missile reaction check' @('--headless', '--path', 'game', 'res://checks/MissileReactionCheck.tscn')
    # At Hard, raises the shield just before the gunship's, then the raider's attack is due: it waits; the shield dropped, its nose glows at once, and the shield is still cooling down.
    Invoke-Godot 'shield reaction check' @('--headless', '--path', 'game', 'res://checks/ShieldReactionCheck.tscn')
    Invoke-Godot 'turn taking check' @('--headless', '--path', 'game', 'res://checks/TurnTakingCheck.tscn')
    # Lays a mine in the mortar's way: at Hard it flies round it, at Normal it sets it off; the gunship sets one off at Hard, on its shield.
    Invoke-Godot 'mine avoidance check' @('--headless', '--path', 'game', 'res://checks/MineAvoidanceCheck.tscn')
    # Sets up the raider fight: it signals, rushes and rams the still ship, then retreats; hit by the check, it repairs part of it.
    Invoke-Godot 'raider check' @('--headless', '--path', 'game', 'res://checks/RaiderCheck.tscn')
    # Sets up the mortar fight: it winds up, marks several spots and its bursts hurt the still ship, also right beside it, and never the mortar.
    Invoke-Godot 'mortar check' @('--headless', '--path', 'game', 'res://checks/MortarCheck.tscn')
    # Pauses the mortar's fight on a marked spot and edits a copy of the art files: F9 redraws it with the new values; a bad file is named on the screen and changes nothing.
    Invoke-Godot 'art reload check' @('--headless', '--path', 'game', 'res://checks/ArtReloadCheck.tscn')
    # Sets up the rocket boat's fight: its missiles home on the still ship, burst on a rock, are shot down and point from the screen's edge.
    Invoke-Godot 'rocket boat check' @('--headless', '--path', 'game', 'res://checks/RocketBoatCheck.tscn')
    # Sets up the minelayer's fight: it lays a string of mines that creep to the still ship and hurt it, one laid beside the ship at once; the autocannon shoots one.
    Invoke-Godot 'minelayer check' @('--headless', '--path', 'game', 'res://checks/MinelayerCheck.tscn')
    # Sets up the verger's fight: it throws its branch at the still ship and has it back; the raised shield takes a hit; an asteroid sends the branch home early; between throws the branch sends a round back and destroys a missile.
    Invoke-Godot 'verger check' @('--headless', '--path', 'game', 'res://checks/VergerCheck.tscn')
    # Sets up the stalker's fight: it cloaks, shows itself before its burst and hits the still ship; the pause does not mark it while it is cloaked; a round breaks its cloak.
    Invoke-Godot 'stalker check' @('--headless', '--path', 'game', 'res://checks/StalkerCheck.tscn')
    # Sets up the marksman's fight: it marks a spot, lands on it, warns and hits the still ship; a dart points to a mark out of view, but not in the pause.
    Invoke-Godot 'marksman check' @('--headless', '--path', 'game', 'res://checks/MarksmanCheck.tscn')
    # Sets up the menders' pair: one mends the other through a link, and a hit on it cuts the link.
    Invoke-Godot 'mender check' @('--headless', '--path', 'game', 'res://checks/MenderCheck.tscn')
    # Sets up the war party (gunship, raider, pirates), then the siege party (mortar, rocket boat, menders) and the ambush party (raider, minelayer, stalker): all fly, at least two kinds hurt the still ship; the pirates gather without waiting out a regroup and never stack.
    Invoke-Godot 'mixed fight check' @('--headless', '--path', 'game', 'res://checks/MixedFightCheck.tscn')
    # The art style (decision 0017): the sprites load, and the training and gunship fights start drawn by the sprite painter.
    Invoke-Godot 'style check' @('--headless', '--path', 'game', 'res://checks/StyleCheck.tscn')
    # Each hull sprite fits its hull in the data: its size, nothing opaque outside the outline, the inside painted.
    Invoke-Godot 'sprite fit check' @('--headless', '--path', 'game', 'res://checks/SpriteFitCheck.tscn')
    # Each hull breaks into pieces that cover it exactly, so a wreck is its whole sprite.
    Invoke-Godot 'wreck check' @('--headless', '--path', 'game', 'res://checks/WreckCheck.tscn')
    # Muzzle flashes sit at the muzzle that fired, sized by the shot; missile exhaust starts behind the tail and fades.
    Invoke-Godot 'effects check' @('--headless', '--path', 'game', 'res://checks/EffectsCheck.tscn')
    # Hull hits throw sparks off the hull, shield hits ripple where they struck, kills burst by hull size, all fade.
    Invoke-Godot 'hit check' @('--headless', '--path', 'game', 'res://checks/HitCheck.tscn')
    # The fight's sound player finds every sound file of the data, and autocannon fire asks for its sound.
    Invoke-Godot 'sound check' @('--headless', '--path', 'game', 'res://checks/SoundCheck.tscn')

    Write-Step 'Export'
    Invoke-WithRetry 'godot export' {
        # A retry after a kill must not start from a half-written stage folder.
        Get-ChildItem $stage -Force | Remove-Item -Recurse -Force
        Invoke-Godot 'godot export' @('--headless', '--path', 'game', '--export-release', $ExportPreset, (Join-Path $stage $exeName))
    }
    if (-not (Test-Path (Join-Path $stage $exeName))) {
        throw "Export produced no $exeName"
    }
    Test-ExeProperties (Join-Path $stage $exeName) $version
    Add-PackageNotices $stage

    Write-Step 'Package'
    $zipName = "DiscGalaxy-$version-win-x64.zip"
    $zipPath = Join-Path $artifacts $zipName
    Invoke-WithRetry 'zip' { Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipPath -Force }
    $sumsPath = New-Checksums $artifacts
    Test-Checksums $sumsPath
    Remove-Item -Recurse -Force $stage

    Write-Step 'Smoke test'
    Invoke-SmokeTest $zipPath $exeName

    Write-Host ''
    Write-Host "Done. Packages are in $artifacts" -ForegroundColor Green
}
finally {
    Pop-Location
}

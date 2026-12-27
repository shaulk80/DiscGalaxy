# DiscGalaxy

A single-player 2D space shooter and trader in a flat, disc-shaped galaxy, inspired by Space Rangers (2002). You pilot one ship with keyboard and mouse, fight in real time with combinable weapons and manual shields, and trade between stars. "DiscGalaxy" is a working title.

## Status

Early development. Stage 0, a combat proof of concept, is done: one ship, three weapons, shields, tactical pause and three enemy types, each fought alone. Stage 1, a full combat sandbox with more ships, arenas, difficulty levels, art and sound, comes next. See `docs/status.md` for the current state and `docs/brief.md` for the full outline.

## Download and run

Platform: Windows 10 or 11, 64-bit, keyboard and mouse.

1. Download `DiscGalaxy-<version>-win-x64.zip` and `SHA256SUMS.txt` from the Releases page.
2. Check the download: in PowerShell, `Get-FileHash .\DiscGalaxy-<version>-win-x64.zip` must print the same hash as the zip's line in `SHA256SUMS.txt` (upper or lower case does not matter).
3. Extract the zip into a folder of its own and start `DiscGalaxy.exe`. Nothing is installed; delete the folder to remove the game.

**The game is not code-signed.** The first start shows a blue Windows SmartScreen window: "Windows protected your PC. Microsoft Defender SmartScreen prevented an unrecognized app from starting. Running this app might put your PC at risk." Choose "More info", check that the publisher is "Unknown publisher" and the app is `DiscGalaxy.exe`, then choose "Run anyway". Do this only for a zip whose hash you checked. The version is shown in the main menu, on the About screen and in the exe's file properties (Details tab).

## Build

Needs the .NET SDK (see `global.json`) and the Godot 4 .NET editor (version in `.github/workflows/ci.yml`; set `GODOT` to its exe or put it on PATH).

```powershell
.\scripts\build.ps1        # restore, build, test, export, zip, checksums, smoke test
godot --path game          # run the game from source
```

## Privacy

The game collects nothing and uses no network. It saves only its settings (the volumes and the gameplay options), on this computer.

## License

Copyright 2026 Shaul Kipod. Code: Apache-2.0 (see `LICENSE`). Art and audio, when added, may carry separate terms. The game ships with Godot Engine and the .NET runtime (both MIT License). The zip holds `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt` with the licenses of Godot, the .NET runtime and the third-party parts they contain; `scripts/build.ps1` writes that file from the engine and the runtime pack it exports.

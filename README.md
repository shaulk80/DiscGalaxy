# DiscGalaxy

A single-player 2D space shooter and trader in a flat, disc-shaped galaxy, inspired by Space Rangers (2002). You pilot one ship with keyboard and mouse, fight in real time with combinable weapons and manual shields, and trade between stars. "DiscGalaxy" is a working title.

## Status

Early development, stage 1: a combat sandbox to prove that flying and fighting are fun. Nothing is playable yet. See `docs/status.md` for the current state and `docs/brief.md` for the full outline.

Platform: Windows PC. Releases are not code-signed, so Windows SmartScreen will warn; choose "More info", then "Run anyway", after checking the download against `SHA256SUMS.txt`.

## Build

Needs the .NET SDK (see `global.json`) and the Godot 4 .NET editor (version in `.github/workflows/ci.yml`; set `GODOT` to its exe or put it on PATH).

```powershell
.\scripts\build.ps1        # restore, build, test, export, zip, checksums, smoke test
godot --path game          # run the game from source
```

## Privacy

The game collects nothing and uses no network.

## License

Code: Apache-2.0 (see `LICENSE`). Art and audio, when added, may carry separate terms.

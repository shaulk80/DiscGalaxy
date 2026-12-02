# DiscGalaxy: status

Updated: 2026-12-02. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 on branch `m0`, uncommitted. `.\scripts\build.ps1` passes locally end to end with Godot 4.7.2 (license check, build, 24 tests, export, zip, checksums, smoke test); the packaged game starts headless and loads `ship.json`. The owner hand-tested the standalone window: triangle, W/A/D work (docs/manual/M0.md); the F5 embedded view ignores keys. Not yet tried by the owner: the packaged exe. CI on PR #1: setup, license check, build and tests pass; the export failed twice because CI's `GODOT` is a symlink PowerShell cannot run (decision 0002). Fixed with a `ci.yml` step and a timeout plus retry for a Godot hang at exit; re-run pending. Versions are pinned as an assumption (decision 0002).

## Next

- The owner extracts the zip from `artifacts\` to a new empty folder and runs `DiscGalaxy.exe` (last open row of `docs/manual/M0.md`).
- Then: commit, push, PR, first green CI run (setup-godot with 4.7.2 is unverified), apply rulesets, `v0.0.1` dry run (plan M0 DoD).

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Visual style and camera view: decide with the owner at M1 (placeholder shapes until then).
- Tuning data format (JSON files vs Godot resources): decide at M2 (M0 uses `game/data/ship.json`).
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.

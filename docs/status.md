# DiscGalaxy: status

Updated: 2026-12-02. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 on branch `m0`, uncommitted. `.\scripts\build.ps1` passes locally end to end with Godot 4.7.2 (license check, build, 24 tests, export, zip, checksums, smoke test); the packaged game starts headless and loads `ship.json`. The owner hand-tested the standalone window: triangle, W/A/D work (docs/manual/M0.md); the F5 embedded view ignores keys. The owner also ran the packaged exe from the zip: works. CI on PR #1 is green (1m53s: build, 24 tests, export, zip, checksums, smoke test). The first two runs failed because CI's `GODOT` is a symlink PowerShell cannot run (decision 0002); fixed with a `ci.yml` step, plus a timeout and retry for an intermittent Godot hang at exit (issue #2). The artifact upload only runs on `main`, tags and manual runs, so `upload-artifact@v7` and `download-artifact@v8` are still untested. Versions are pinned as an assumption (decision 0002).

## Next

- The owner extracts the zip from `artifacts\` to a new empty folder and runs `DiscGalaxy.exe` (last open row of `docs/manual/M0.md`).
- Then: the owner merges PR #1 when satisfied (rulesets are already applied), then the `v0.0.1` dry run via `release.yml` (plan M0 DoD), which also exercises the artifact upload and download.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Visual style and camera view: decide with the owner at M1 (placeholder shapes until then).
- Tuning data format (JSON files vs Godot resources): decide at M2 (M0 uses `game/data/ship.json`).
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.

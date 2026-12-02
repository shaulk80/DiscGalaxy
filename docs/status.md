# DiscGalaxy: status

Updated: 2026-12-02. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 walking skeleton is merged (PR #1) except the `v0.0.1` dry run. `scripts/build.ps1` runs locally and in CI (license check, build, 24 tests, export, zip, checksums, smoke test). The owner hand-tested the standalone window and the packaged exe: both work (docs/manual/M0.md); the editor's embedded F5 view ignores keys, so test in the standalone window.

Godot 4.7.2 and `net10.0` are pinned (decision 0002). CI's `GODOT` is a symlink PowerShell cannot run, so `ci.yml` sets it to the console exe. A Godot hang at exit is mitigated by a timeout and retry (issue #2). `upload-artifact@v7` and `download-artifact@v8` have not run yet (upload is skipped on pull requests).

## Next

- `v0.0.1` dry run through `release.yml` (manual run, no release), then the owner pushes the `v*` tag and reviews the draft (plan M0 DoD). Then close M0 in docs/plan.md and start M1.

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Visual style and camera view: decide with the owner at M1 (placeholder shapes until then).
- Tuning data format (JSON files vs Godot resources): decide at M2 (M0 uses `game/data/ship.json`).
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.

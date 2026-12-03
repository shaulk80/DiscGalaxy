# DiscGalaxy: plan, M0 (closed)

Moved from `docs/plan.md` when M0 closed on 2026-12-02.

## M0 Walking skeleton

Goal: build, test, package and smoke-test a trivial Godot game in CI on Windows, and prove the release path before there is anything to lose.

DoD:
- Godot .NET project in `game/` shows a window with a controllable placeholder ship; Core library and one xUnit test project exist; `DiscGalaxy.slnx` builds.
- `scripts/build.ps1` runs locally and in CI: restore, build with warnings as errors, test, Godot export, zip, `SHA256SUMS.txt`, smoke test of the extracted zip (starts headless, log file appears, exit code 0).
- NuGet license check against an allow list is part of `build.ps1` (the repo is public and redistributes).
- Godot version and the .NET target it needs are chosen and pinned (`global.json`, `GODOT_VERSION` in `ci.yml`); action majors in the workflows are checked.
- A pull request merged through the protected `main` (rulesets applied after the first green run).
- `v0.0.1` pre-release pushed through `release.yml`: dry run first, then the tag, then the draft reviewed by the owner.

Result: all items met. PR #1 merged; `release.yml` dry run (manual run) and tag run green; `v0.0.1` published as a pre-release on 2026-12-02. Open follow-up: issue #2 (Godot hang at exit, mitigated by timeout and retry).

# DiscGalaxy

A single-player 2D space shooter/trader (inspired by Space Rangers, 2002) in a flat, disc-shaped galaxy. Built solo with Claude: stage 0 is a combat POC, stage 1 a full combat sandbox (decision 0016). Platform for v1: Windows PC, mouse and keyboard. Name working title, availability checked on 2026-12-02 (web, GitHub), trademark registers not yet checked (docs/decisions/0001-scope-and-name.md).

Your global rules in `~/.claude` (language, code quality, tests, commits, reviews) apply. This file only adds what is specific to this repository.

## Layout

```
src/DiscGalaxy.Core/        plain C# library, no Godot references: combat rules, energy, weapons, Result type
game/                       Godot 4 .NET project: project.godot, scenes, thin node scripts, tuning data
tests/DiscGalaxy.Core.Tests/  xUnit tests of Core (no engine needed)
scripts/                    build.ps1 (restore, build, test, export, zip, checksums, smoke test), env.ps1
docs/                       brief, status, plan, decisions, manual checklists, history
Directory.Build.props       version (single place), TreatWarningsAsErrors
DiscGalaxy.slnx             solution: Core, Core.Tests, Godot project
```

Rule of the layout: game rules live in Core and are tested without the engine. Godot nodes only read input, call Core and draw. Tuning values (ships, weapons, enemies) live in data files under `game/data/`, never in code. New art values judged by eye (colors, strengths, sizes, durations) go to `game/data/art/`, one file per effect; F9 reloads them in the running fight (decision 0049).

## Commands

```
dotnet build DiscGalaxy.slnx -c Release
dotnet test DiscGalaxy.slnx -c Release
dotnet test DiscGalaxy.slnx -c Release --filter "FullyQualifiedName~SomeTest"
.\scripts\build.ps1                      # full pipeline, same as CI
godot --path game                        # run the game (Godot .NET editor binary on PATH, or $env:GODOT)
```

## Rules

- Language: C# (.NET) with Godot 4 .NET. One type per file, records for data, errors as `Result` values. Godot types (`Node`, `Vector2`) stay out of Core.
- Commit messages and PR descriptions: no `Co-Authored-By` and no "Generated with Claude Code" line (owner rule; overrides defaults). `.claude/settings.json` sets `attribution` to empty so Claude Code does not add them.
- Commits: Conventional Commits, `type(scope): summary`, one logical change per commit. Commit per task, not per milestone.
- Tests run in CI on every target OS (Windows for v1). Coverage is a warning, never a gate. A flaky check gets one retry in its script (logged) and an issue; fix it before the next milestone.
- One task per pull request, about 800 changed lines or fewer (tests and generated files not counted).
- A problem that passes about 60 tool calls with no result: stop, write what was learned to `docs/spikes/<name>.md`, and recommend that the user start a fresh session.
- Fun is the product: after any change to flight or combat feel, say what to try in the game, because tests cannot judge it.
- Do not write files outside the repo.

## Git and CI

- `main` is protected: work on a branch, open a pull request, merge when all checks are green. Claude commits, pushes and opens the PR when told; the owner says when to merge.
- CI: one job, `Windows build` (windows-2022), runs `scripts/build.ps1`. Packages are uploaded from `main`, from `v*` tags and from manual runs.
- Release: `/release <version>`. The owner pushes the `v*` tag and publishes the draft; Claude never does.

## Environment

- Windows 10, PowerShell is the default shell, Git Bash is also available. Installed: git, gh, dotnet SDK 10.0.402 and 11.0.100, node, python. Not installed: Godot, pwsh (PowerShell 7). Windows PowerShell 5.1 must run `scripts/*.ps1`, so keep them 5.1-compatible; CI uses `pwsh`.
- Do not install software; give the user the install steps (Godot .NET editor from godotengine.org, unzip to a folder, add it to PATH or set `GODOT`).
- After an install, refresh PATH in the session with `. .\scripts\env.ps1`.

## Gotchas

- Paths: do not hardcode `\` or `/`; directory enumeration order is not guaranteed; file names are case-sensitive on Linux (a later platform).
- Pin runner images (for example `windows-2022`), not `-latest`.
- Edit files with the Edit and Write tools, never with shell heredocs (quoting breaks on Windows). Run Node and package-manager commands in PowerShell, not Git Bash.
- Never delete with a glob after `cd` (the safety check blocks it); name a new empty folder instead.
- Godot `.godot/` and `bin/`, `obj/` are generated and ignored; `export_presets.cfg` is committed (it holds no secrets while there is no signing).
- Alt+number and Ctrl+key combinations are part of the controls; they are fine in a native Windows build but would clash in a browser build, which is why web is not a target.

## Definition of done

- Build has no warnings; tests pass on every CI OS.
- The changed feature was run (the game, or a test), and the summary lists what was exercised.
- PR description: what, why, test plan. `docs/status.md` updated in 2 to 5 lines, in the same pull request (no record-only pull requests).
- Hand-test results the user reports are written into `docs/manual/<milestone>.md` in the same session.
- No TODO without an issue.

## Where to look

- `docs/status.md` - current state and next step. Start here.
- `docs/plan.md` - the current and next milestone in detail, closed ones in one line each. Full old plans: `docs/history/`.
- `docs/brief.md` - the agreed product outline (stages, rules, story). Read the section you need, not the whole file.
- `docs/manual/` - one hand-test checklist per milestone (step, expected, result, date).
- `docs/decisions/` - one short file per decision.
- GitHub Issues - bugs and backlog.

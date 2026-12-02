# 0002: Godot and .NET versions

Date: 2026-12-02. Assumption by Claude during M0, to be confirmed when the owner first runs the game in the editor.

- **Godot:** 4.7.2 (latest stable .NET release on NuGet that day). Pinned in two places that must match: `GODOT_VERSION` in `.github/workflows/ci.yml` and `Godot.NET.Sdk/4.7.2` in `game/DiscGalaxy.csproj`. The draft CI had 4.6.0; no reason was recorded for it.
- **.NET target:** `net10.0` for Core, tests and game. Why: `global.json` pins SDK 10.0.402, so one target serves Core, tests and game. Godot's documented minimum is .NET 8; newer targets are allowed by Godot's policy since 4.4. Verified 2026-12-02: the editor imports the project, `dotnet publish -r win-x64 --self-contained` works, and the exported game starts headless and loads Core and `ship.json`. The .NET 8 and 9 runtimes are also installed on the dev machine, so `net8.0` stays a possible fallback.
- **Godot solution file:** the export refuses to run without `game/DiscGalaxy.sln` (classic format with `Debug`, `ExportDebug` and `ExportRelease` configurations). The editor did not create it, so it is committed, hand-written in the format of Godot's own template. It is separate from the root `DiscGalaxy.slnx`.
- **Test framework:** xUnit 2.9.3 (named in the project CLAUDE.md and decision 0001). The global default of NUnit is not used here.
- **Not verified yet:** that `chickensoft-games/setup-godot` accepts `4.7.2` and that the bumped action majors work (CI has never run), and the game window and controls (hand test). One local `build.ps1` run hung in the export step for over 10 minutes (idle `--export-release` process, cause unknown, not reproduced in two later runs); if CI shows it, add a timeout around the Godot calls.

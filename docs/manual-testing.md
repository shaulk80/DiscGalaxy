# Manual testing

How to get and run a build for a hand test. Each milestone has a checklist in `docs/manual/<milestone>.md` (created when the milestone starts, with steps taken from the labels in the source).

## Run from source (fastest, for tuning and feel)

1. Install the Godot .NET editor (version in `GODOT_VERSION` in `.github/workflows/ci.yml`) from godotengine.org, unzip it to a folder, and put that folder on PATH or set `GODOT` to the exe.
2. `dotnet build DiscGalaxy.slnx -c Release`, then `& $env:GODOT --path game` (use the variable when `godot` is not on PATH; open a new terminal after setting it). This opens the game in its own window.
3. Pressing F5 in the editor also works for the editor's own checks, but the embedded game view did not receive keyboard input in M0 testing; hand-test controls in the standalone window.
4. Export needs the export templates for the same version (`4.7.2.stable.mono`, Windows x86_64): in the editor, Editor, Manage Export Templates. The export also needs `game/DiscGalaxy.sln`, which is committed.

## Watch the automated UI check

`build.ps1` runs `game/checks/ShellFlowCheck.tscn` headless. To watch it press through the screens in a window: `& $env:GODOT --path game res://checks/ShellFlowCheck.tscn` (exit code 0 means every step reached the expected screen).

## Run a packaged build (what a player gets)

1. From a pull request or `main`: open the CI run, download the `packages` artifact. From a release: download `DiscGalaxy-<version>-win-x64.zip` and `SHA256SUMS.txt`.
2. Check the hash: `Get-FileHash .\DiscGalaxy-<version>-win-x64.zip -Algorithm SHA256` against `SHA256SUMS.txt`.
3. Extract to a new empty folder and run `DiscGalaxy.exe`. Builds are not signed: Windows SmartScreen shows "Windows protected your PC"; choose "More info", then "Run anyway".

## Recording results

Write the result and date into the milestone checklist in the same session the owner reports it. `skipped by owner` is a valid result.

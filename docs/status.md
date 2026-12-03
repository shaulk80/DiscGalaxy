# DiscGalaxy: status

Updated: 2026-12-03. Keep this file under 3 KB. History belongs in git, pull requests and the Releases page, not here.

## Now

M0 is closed: PR #1 merged, `v0.0.1` published as a pre-release on 2026-12-02 (plan text in `docs/history/plan-M0.md`).

M1 task 1 (screen flow, branch `m1-screen-flow`): main menu, loadout, empty arena and result screens are placeholders; F7, F8 and Esc end a fight until combat exists. The flow rules are in Core (`ScreenFlow`, tested). `build.ps1` has a new "UI check" stage: it runs `game/checks/ShellFlowCheck.tscn` headless, presses keys through every path and checks that the menu is centered. The `checks/` folder is not exported.

Godot 4.7.2 and `net10.0` are pinned (decision 0002). A Godot hang at exit is mitigated by a timeout and retry (issue #2); the UI check has the timeout but no retry yet.

The owner hand-tested the flow on 2026-12-03: all steps pass (`docs/manual/M1.md`). Finding: away from the axis lines there is no visible speed cue (grid lines too faint), so speed is misjudged.

M1 task 2 (camera and style, branch `m1-camera-style`): the owner flew all nine pairs on 2026-12-03 and picked north up with mouse lead and line art (decision 0003, now the default). The speed cue: two parallax layers of dust (Core `DustField`), a velocity arrow and the speed in the status line; dust trails are off by default. F2, F3 and F4 still switch camera, style and trails until M2 closes. `ArenaViewCheck` in the UI check stage flies the ship and steps through every view.

M1 task 3 (product basics, branch `m1-product-basics`): icon (`game/icon.svg`, line art), exe file properties (name, description, version, copyright "Shaul Kipod"), an About screen off the main menu (version, privacy, Apache-2.0, Godot license), the version in the main menu, README download and SmartScreen steps. The version also lives in `game/project.godot`; `build.ps1` fails when it differs from `Directory.Build.props`, checks the exe's file properties and writes `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt` (Godot via `game/tools/`, .NET runtime pack) into the zip. Owner hand test passed 2026-12-03; the three steps for the notices file are pending.

## Next

- Owner checks the notices file (`docs/manual/M1.md`, task 3), then close M1 (move the plan text to `docs/history/`) and start M2 (flight).

## Open

- Trademark register check (USPTO, TMview, WIPO) for "DiscGalaxy" before any public release.
- Tuning data format (JSON files vs Godot resources): decide at M2 (M0 uses `game/data/ship.json`).
- Windows code signing: not eligible by default (see decision 0001); v1 ships unsigned.

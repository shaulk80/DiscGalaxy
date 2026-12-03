# DiscGalaxy: plan, M1 (closed)

Moved from `docs/plan.md` when M1 closed on 2026-12-03.

## M1 Clickable skeleton and product basics

Goal: the owner clicks through the whole game shell before features are built: main menu, loadout screen, arena (empty), result screen, back to loadout.

DoD:
- Owner reviewed the flow and the camera/visual-style decision is recorded in `docs/decisions/`.
- Product basics: icon, product name and description shown in Windows file properties, privacy statement ("collects nothing, no network"), license shown in an About screen, version shown in the UI, README with the "not signed" warning and the SmartScreen text.

Tasks (one pull request each):
1. Screen flow: main menu, loadout, arena, result as placeholder screens; flow rules in Core (`ScreenFlow`) with tests; a headless UI check (`game/checks/`) in `build.ps1` that presses keys through every path. Owner hand test: `docs/manual/M1.md`.
2. Camera and visual style: two or three switchable options in the arena (camera: follow north-up, with or without lead toward the mouse, rotating with the ship; style: line art, flat shapes, pixel art); the owner flies with each and picks; decision 0003. Each option must show speed and direction anywhere in the arena (task 1 finding: with only the two axis lines visible, the owner misjudged speed).
3. Product basics: icon, file properties, About screen (license, privacy statement), version in the UI, README.

Result: all items met. PR #3 (screen flow), PR #4 (camera and style, decision 0003), PR #5 (product basics); owner hand tests in `docs/manual/M1.md`, all pass on 2026-12-03. Carried into M2: F2, F3 and F4 view switches stay in the arena until M2 closes.

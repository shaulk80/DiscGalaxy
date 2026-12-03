# 0005: Flight assist holds the ship with side grip

Date: 2026-12-03. Decided by the owner after flying the three variants with F5 in the M2 task 1 arena (`docs/manual/M2.md`).

- **Pick: B, side grip.** With flight assist on, the sideways part of the velocity fades fast (`assistGrip` 3: 95% gone in 1 s) and the forward part is kept, so a turn bends the flight toward the nose and costs some speed. The aether drag (`assistDrag` 0.3) applies on top. The owner found it the best for circling and dodging.
- **Fits the setting:** the aether grips the ship; drift (Ctrl) is slipping free of that grip, which is now a clear change in how the ship moves, not only a lighter drag.
- **Strafe is never cancelled:** grip pauses while Q or E is held. Strafe raised to 600 (from 250) so dodging moves about one ship length in 0.3 s; the owner keeps experimenting with it.
- **A (drag only) and C (steering) are kept** in Core (`FlightAssistMode`, `FlightAssist`), at the owner's request: different hulls may fly differently (for example a heavy hull that slides like A, a racer that steers like C). Each ship's data file names its `assistMode`.
- **F5** (switch variants in the arena) was removed in M2 task 4 with F2, F3 and F4; a ship flies the `assistMode` of its data file, and `FlightCheck` checks the turn for that mode.
- **Later ideas (owner, same day):** a sideways dash paid from energy, issue #6 (M4); drift as a toggle instead of hold, as an option, issue #7 (M6).

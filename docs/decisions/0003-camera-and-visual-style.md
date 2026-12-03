# 0003: Camera and visual style

Date: 2026-12-03. Decided by the owner after flying all nine camera and style pairs in the M1 task 2 arena (`docs/manual/M1.md`).

- **Camera:** north up, leading toward the mouse. The world keeps its directions, so mouse aiming (M3) and the ship's heading do not fight each other, and the view shows more of where the player looks. The owner found it the most convenient of the three. Lead values for now: 35% of the mouse's distance from the screen center, at most 260 px, eased at rate 4 per second (`ShipCamera`); all fine for now, retune with combat in M3.
- **Visual style:** line art: thin lines on near black (`LineArtPainter`). The pick sets the direction; real art comes with the features.
- **Speed cue:** two parallax layers of dust specks, a velocity arrow from the ship and the speed in the status line. Dust speed trails are off by default: the owner found growing trails "unnatural and uneasy for eyes".
- **Rejected:** a camera that turns with the ship (W is always up, but the world turns under the mouse); flat shapes and pixel art (the pixel art was only an imitation without a low-resolution render target).
- **Kept for now:** F2 (camera), F3 (style) and F4 (dust trails) still switch in the arena, so the choice can be checked again with the real flight model in M2. Remove them, or move them to a settings screen, when M2 closes.
- **Not decided:** zoom level and arena size (M2, with bounds and asteroids), HUD look (with the energy bar in M2).

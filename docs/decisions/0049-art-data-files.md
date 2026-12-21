# 0049: Art values judged by eye live in data files, one per effect

Date: 2026-12-21. Issue #97, agreed with the owner on 2026-12-21 after the mortar's marks were tuned (0046). Extends the data format of 0004, whose "revisit when" named hot reload. Claude proposed the key and the details, open for the owner's review in this task's pull request. The owner's hand test on 2026-12-21 passed with no changes (`docs/manual/M10.md`).

- **Where:** `game/data/art/`, one small file per effect (`mortar.json`), and `colors.json` for colors that several effects share (now the shot colors). A new effect brings its own file; a color moves to `colors.json` only when a second effect uses it.
- **In the data:** colors and glow, strengths, sizes, widths, durations, numbers of sparks or embers. **In code:** how a shape is built (segment counts, proportions, seeds, fade curves).
- **Format:** a color is `[red, green, blue]`, where 1 is full and more than 1 is brighter than white and blooms. A strength is an opacity from 0 to 1; sizes and widths are pixels. What each value does is in the doc comments of its record in Core (`MortarMarkLook`, `MortarShellLook`, `ArtColors`).
- **Checks:** Core (`ArtCatalog.Parse`) reads the whole folder. A missing file, a missing or bad value, and a file that no effect reads each give an error with the file's name and the value's, such as "Art file mortar.json: 'mark.fill' must be a number from 0 to 1." A fight does not start on bad art data, as with the other data.
- **F9 reloads** the files in the running fight, also in the tactical pause, where a mark can be tuned while it stands still. A bad file changes nothing: the values in effect stay, and the error stays on the screen until the next F9.
- **Only when run from the project folder** (Godot's `editor` feature): an exported game has its data packed, so there is nothing to edit.
- **How it is reached:** the painters read `ArtStore.Current`, static like `StylePainters.Current`. It throws when the files are bad and nothing was loaded before: a drawing callback has no way to hand on an error, and the arena has checked the files by then.
- **The marks share their red:** the mark, the shell and every hostile round take `hostileShot` from `colors.json`, so a change shows on all of them.
- **The game looks the same:** ten marks and shells over a whole flight, drawn by the old and the new code side by side, were equal in every pixel.
- **Rejected:** one file for all art (it grows with every feature); a tuning panel in the game (more to build, and an editor does the job); watching the files for changes (half-written files, and the owner may want to change two before looking).
- **Next:** other effects move when they are next worked on. The folder loader (`DataFiles.LoadFolder`, sorted by name) is ready for #98.

# 0004: Tuning data format

Date: 2026-12-03. Proposed by Claude in M2 task 1, confirmed by the owner the same day.

- **Format:** plain JSON files under `game/data/`, one file per kind of thing (`ship.json` now; weapons, enemies and the asteroid layout later). Each file is parsed and validated in Core by a record with a `Parse` method that returns a `Result` with a readable message (for example `ShipParameters.Parse`); the game only reads the file's text and passes it in.
- **Why JSON:** Core has no engine types (project rule), so it cannot load Godot resources (`.tres`) without a hand-written parser; with JSON the xUnit tests load and check the same data the game uses. JSON diffs cleanly in pull requests, is edited in any text editor, and `System.Text.Json` ships with .NET (no new dependency). The export already packs `game/data/*.json` (proved in M0).
- **Rejected: Godot resources.** Pros: editing in the Godot inspector, typed fields. Cons: the values would live in `game/` types that Core cannot see, so the rules that use them could not be tested without the engine; `.tres` files carry engine ids that make diffs noisier.
- **Conventions:** property names in camelCase; units in the record's doc comment (pixels, seconds, radians); a missing or wrong value fails with a message naming the property, and the game logs it (`GD.PushError`) instead of starting with made-up values.
- **Revisit when:** the owner tunes in the editor often enough that hot reload or an in-game tuning panel would pay off (could read the same JSON).

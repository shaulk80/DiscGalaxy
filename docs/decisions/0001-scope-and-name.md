# 0001: Scope, name, platforms, stack

Date: 2026-12-02. Decided with the owner unless marked "assumption".

- **Name:** DiscGalaxy (working title from the brief). On 2026-12-02 a web search and a GitHub search found no game, company or repository with that name; related hits (Disc Room, Disc Creatures, DiscordGalaxy repos) are different products. USPTO, TMview and WIPO were not queried; the owner checks them before any public release. If the name fails, renaming is cheap now (one namespace, one folder) and expensive after a store page exists.
- **Scope:** brief stage 1 only (combat sandbox), then decide the next stage after playing it.
- **Platforms v1:** Windows only. Linux and macOS are not in scope; CI therefore has one job. Adding Linux later means a second job plus a `.tar.gz` package, and the first Linux run may find path or case problems; keep paths portable meanwhile.
- **External gates:** none for v1. Code signing: Azure Artifact Signing (public trust) is limited to organizations in USA, Canada, EU, UK and individuals in USA and Canada (Microsoft docs, checked 2026-12-02), so it may be unavailable; v1 ships unsigned and the README explains the SmartScreen warning. Steam (Steamworks fee, store page) is an optional later milestone and the game does not depend on it.
- **Stack:** Godot 4 with C# (.NET). Why: 2D engine with scenes, input, physics and export built in; free and open source; tuning in data files; game rules in a plain C# library testable with xUnit without the engine. Rejected: MonoGame (more tooling to build ourselves), GDScript (weak unit testing, ignores the owner's class-design rules), web (key clashes named in the brief).
- **Folder / repo:** `C:\Vibe\DiscGalaxy`; public GitHub repository, Apache-2.0 (code). Art and audio licensing is decided when assets exist (assumption: separate terms).
- **Not yet decided:** visual style and camera (M1), tuning data format (M2), final title.

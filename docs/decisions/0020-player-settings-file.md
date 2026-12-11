# 0020: Player settings file

Date: 2026-12-11. Made by Claude for M6 task 6a, as the plan asks ("volumes on a Settings screen, saved between sessions"); the owner can overrule it in the pull request.

- **Where:** `user://settings.json`. `project.godot` sets a custom user folder named `DiscGalaxy`, so on Windows the file is `%APPDATA%\DiscGalaxy\settings.json` instead of `%APPDATA%\Godot\app_userdata\DiscGalaxy`. Godot's own log moves with it to `%APPDATA%\DiscGalaxy\logs`.
- **What:** JSON, one value per setting: `masterVolume`, `effectsVolume`, `musicVolume`, whole percents from 0 to 100 (`PlayerSettings` in Core). The backlog settings (#7, #12, #32) join the same file later.
- **Forgiving reads:** no file means a first start and the defaults (every volume 100 %). A missing value keeps its default, a volume out of range becomes the nearest end, unknown values are ignored, so an older or newer or hand-edited file still loads. A file that is not settings JSON at all is logged as a warning and the defaults are used; it is overwritten at the next save.
- **When saved:** when the player leaves the Settings screen, and when the window is closed while a change is unsaved. Changes are heard at once while the sliders move.
- **Loudness:** a slider sets the bus to `40 * log10(percent / 100)` dB (the amplitude is the share squared), so the middle of the slider sounds about half as loud: 50 % is -12 dB, 10 % is -40 dB; 0 % mutes the bus (`VolumeCurve`).
- **Privacy:** the file holds only these settings and stays on the computer; the privacy statement in About and the README says so.
- **Checks:** the shell flow check writes its own file, `user://checks/settings.json`, never the player's.

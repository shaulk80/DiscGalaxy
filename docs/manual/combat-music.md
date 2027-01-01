# Combat music hand-test checklist (between M12 and M13)

Results are written in the same session the owner reports them. `skipped by owner` is a valid result. Run in the standalone window (`& $env:GODOT --path game`) or the packaged exe, not the editor's embedded view.

Each fight plays a random one of eight tracks, never the one of the fight before (decision 0074). `ShellFlowCheck` tests that each new fight changes the track and that one plays; open is how they sound under a fight. The console names the track of each fight ("music fight-pulse"). Volumes are in `game/data/music.json`, one `volumeDb` per track.

Owner's picks on the listening page, 2027-01-01: one of each group, except `fight-depths`: "didn't really like any of them, all sound very oppressive, I would turn off such music in-game".

| Step | Expected | Result | Date |
| --- | --- | --- | --- |
| Play several fights in a row | Each has another track than the one before; it fades in from the menu track as before, about 2 s | ok | 2027-01-01 |
| Go from a fight to the result screen and on to the loadout | The menu track comes back and plays on across both screens | ok | 2027-01-01 |
| A fight longer than 1:50 | The track loops with no click or gap | ok | 2027-01-01 |
| Each of the seven new tracks under a fight | It gives a sense of space without pulling attention from the fight; name one that distracts or presses | ok | 2027-01-01 |
| Loudness from fight to fight | No track much louder or quieter than the others; no shot or signal is lost in it | ok | 2027-01-01 |
| Tactical pause, then close the window in a fight | The music plays on in the pause; the game closes at once | ok | 2027-01-01 |

Owner, 2027-01-01: "I have tested music in-game, all ok." No volume changed.

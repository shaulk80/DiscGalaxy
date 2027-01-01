# 0074: A random music track for each fight

Date: 2027-01-01. Issue #54, between M12 and M13. Adds to 0019, which still says where the music comes from. The owner's hand test on the same day: all ok (`docs/manual/combat-music.md`).

- **Rule:** each fight draws one of the arena's tracks at random, never the track of the fight before (`MusicRotation`), so the fight music does not wear thin. The track loops to the end of the fight. The first fight after a start may get any of them.
- **Data:** in `game/data/music.json` several tracks may name the same screen; they take turns on it. So a new fight track needs a file and a line of data, no code.
- **One draw for both:** "never the last one again" is `FreshDraw`, which the surfaces of the planet (0073) use too.
- **Eight tracks:** `fight-music` and seven new ones, all ACE-Step 1.5, loops of 1:30 to 1:48, picked by the owner on the listening page. Prompts, tempo, key and loop points: `subjects.json`.

| Track | Style | Seed |
| --- | --- | --- |
| `fight-heartbeat`, `fight-vastness` | The two alternates of `fight-music` from M6, recut from 80 s to 90 s | 3, 2 |
| `fight-pulse` | Warm synth bass pulse, muted arpeggio | 3 |
| `fight-strings` | Low strings, cello, soft piano | 2 |
| `fight-starlight` | Glassy arpeggios and bells, near the menu track | 2 |
| `fight-ancients` | Dark choir-like pad, slow frame drum, far flute | 2 |
| `fight-voyage` | Distant horns, warm strings | 2 |

- **Volumes:** the bake levels each file by its loudest moment, which left the new tracks 3 to 5 dB louder on the whole than `fight-music`. `volumeDb` brings them all to its loudness (LUFS), which the owner had approved.
- `boss-music` stays out, kept for a boss fight.
- **Raw renders of music are not committed** (changes 0019): the seven would add 70 MB to a repo of 130 MB, and only a new cut needs them. They stay on the owner's machine with a backup; the `.ogg` files, prompts and seeds are in the repo (`docs/sound-pipeline.md`, Music). The renders of sound effects are small and stay committed, and so do the three music renders of M6, as deleting them would not shrink the history.

## Rejected

- Raw renders in the repo as Opus (about 25 MB) or MP3 (38 MB), or in Git LFS: more to carry or set up for files that are rarely needed.
- `fight-depths` (cold drones, ticking, suspense held back): the owner, "all sound very oppressive, I would turn off such music in-game". Fight music may be dark but must not press on the player.

**Revisit when:** a track gets tiring or distracting in fights, or a fight or an arena should have a track of its own.

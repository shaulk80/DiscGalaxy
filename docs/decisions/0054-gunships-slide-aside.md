# 0054: Gunships slide aside from each other

Date: 2026-12-22. From the owner's hand test of the custom fight (M10 task 5b, `docs/manual/M10.md`): two gunships or two mortars tend to end up joined, gunships above all; crossing in flight is fine, standing on each other is not. The owner's retest on 2026-12-22: ok, mortars too.

- **Cause:** a gunship holds off by its distance to the ship alone. It flies straight at the ship and stops at 550 px, so two that start side by side come in on nearly one line and stop on one spot. The other ships fly to a goal point, which is kept off other enemies (decision 0025).
- **Change:** the `standoff` part has a `spacing` (gunship: 220 px between centers; left out, none). Nearer than that to another of its kind, it strafes aside, its nose still where it was, with the sideways push the pirates use (`Steering.Aside`). Its brakes would stop the strafe, so meanwhile it brakes only while it still comes in at more than 20 px/s.
- **Only its own kind:** no other fight has two gunships, so every fight but the custom one plays exactly as before.
- **Measured** (Core, 45 s from each of 12 starts, Easy; "at rest": two hulls overlap, both below 30 px/s), two gunships against a ship that is still / stops and goes / circles:

| | At rest on each other | Longest | Damage in a run |
| --- | --- | --- | --- |
| Before | 71 / 61 / 57% | 41 / 20 / 31 s | 542 / 402 / 119 |
| After | 0 / 0 / 0.5% | 0 / 0 / 0.8 s | 535 / 413 / 135 |

- **Mortars are left as they are:** two of them rest on each other 0.2 / 1.1 / 10% of the time, never longer than 2.6 s, the 10% only behind a ship that circles without a break. Raiders, rocket boats and gunship with mortar are at 1% or less.
- **Rejected:** bumps between enemies (taken out by 0025, they hold each other up); keeping off every other enemy (pirates flying past would push the gunship about, and the old mixed fights would change); a wider start (they come together on the way in).
- **Revisit when:** mortars are found joined after all, or M11 adds a kind with a `standoff` that comes in numbers.
- **Changed by 0063 (M11 task 7):** the minelayer, the verger and the stalker have a `spacing` too.

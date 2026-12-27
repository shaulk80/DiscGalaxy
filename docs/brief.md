# DiscGalaxy: Outline

DiscGalaxy is the working title. All race names are placeholders.

## Highlights

- **A flat galaxy:** a disc-shaped universe with its own physical laws, in a nod to Terry Pratchett's Discworld.
- **Skill-based space combat:** keyboard piloting, mouse-aimed turrets, combinable weapons, manual shields and a tactical pause, where reading the enemy matters as much as firepower.
- **Your own captain:** choose a race, background and ship, then become a paladin, a pirate or a mercenary through your deeds.
- **A galaxy that moves:** prices react to events, systems change hands and the main threat advances while you decide what to do.
- **Cargo with consequences:** every kind of goods brings its own risk.
- **A story that changes its goal:** you start by paying off your ship and end up deciding the fate of space travel.
- **Heroic space opera with humor:** distinctive races, from warriors who love paperwork to bankers who hold your debt.

## Overview

A single-player 2D space shooter and trader. You captain one ship, travel between stars, trade, take jobs, fight, resolve conflicts and upgrade, while your choices lead the story to one of several endings.

| Topic | Decision |
|---|---|
| Genre | 2D space shooter / trader |
| Inspiration | Space Rangers (2002), mainly its real-time hyperspace battles |
| Audience | Much the same as the Space Rangers audience |
| Platform and controls | PC, mouse and keyboard |
| Tone | Heroic space opera with humor |
| Players | Single player, no online features |
| Campaign length | About 8 hours at first, growing to 20–30 hours |

## Setting

The galaxy is flat. This is a nod to Terry Pratchett's Discworld, and it makes the 2D play part of the world, with room for physical laws that differ from ours. The setting is wider than the first story, so later content can go beyond that plot.

- **Flight:** a thin aether fills space, which is why ships slow down with flight assist on. Drifting means briefly slipping free of its grip.
- **Hyperspace:** jumping means diving beneath the disc, where the Tidebound live. Jumps tear through their home.
- **The Rim:** the edge of the known world. Later expansions could go over it or to other discs.
- **Lore follows play:** if a physical law makes flying less fun, change the law.
- **A nod only:** the game uses no Discworld title, characters or signature imagery (such as the turtle and elephants), and claims no connection to the books.

## Pillars

1. **Flying is fun on its own.** A fight with no reward should still be enjoyable.
2. **Your ship is your character.** Upgrades change how you play, not only your numbers.
3. **The galaxy doesn't wait.** Your choices, and your delays, have consequences.

Flight and combat lead the design. Everything else gives you a reason to fly and a better ship to fly with.

## Core Loop

1. Dock to trade, take jobs, talk and refit.
2. Choose a destination, weighing the profit against the risks of your cargo and route.
3. Fly and handle what you meet: fight, pay, talk or flee.
4. Earn money, reputation and gear, which open new places, jobs and story events.

## Flight and Combat

Combat is about reading the enemy and answering with the right ship, weapons and flying.

### Controls

| Input | Action |
|---|---|
| W / S | Thrust / brake; double-tap W to dash forward |
| A / D | Turn |
| Q / E | Strafe; double-tap to dash |
| Shift (hold) | Afterburner |
| Ctrl (hold) | Drift: turn off flight assist; a setting makes it a toggle |
| Mouse | Aim turrets |
| Left mouse button | Fire all active weapons |
| Right mouse button (hold) | Raise shields |
| Mouse wheel | Zoom, in three steps |
| 1–4 | Select a single weapon |
| Alt + 1–4 | Add a weapon to the active set, or remove it |
| Space | Tactical pause |

This is a typical layout and may be tuned during development.

### Combat Rules

- **Flight:** ships have inertia, and the hull sets how fast a ship turns.
- **Dash:** a short sideways or forward burst paid from the energy bar at once, with a short cooldown, for dodging a signaled attack.
- **Weapons:** 2–4 slots depending on the hull. Each weapon behaves differently: beam, cannon, homing missile, mines, area blast. Weapons aim with the mouse as turrets; a hull may carry a gun of its own that rewards skill. Fixed forward mounts may come later as an option for more damage (decision 0040, #84).
- **Switching and combining:** you select one installed weapon or combine several, in real time or in pause. The combination stays until you change it. Each weapon keeps its own reload. A very short switching delay may be added if quick switching proves too strong.
- **Combined fire:** costs more energy than the sum of the weapons' own costs, so it is a burst for the right moment. The exact penalty comes from playtesting.
- **Energy:** one shared energy bar recharges over time and feeds weapons, shields, afterburner and dash.
- **Shields:** protect only while raised, for a moment at a time, then need a few seconds to recover (decision 0045). They drain energy while held and more when hit, and the bar does not recharge meanwhile. You can fire while shielded if you have the energy.
- **Counters come from behavior** more than from damage percentages. A frontal shield makes you flank, a swarm calls for area damage, and a mortar punishes standing still.
- **Preparation:** scanners reveal enemies before contact, so you can refit at a station, pick another route or run.
- **Refitting:** loadouts change only while docked. This may be revisited later.
- **Tactical pause:** gives time to adjust tactics. At first it shows information and lets you change the active weapons; more actions, such as orders to allies, come as the game mechanics grow.

## Galaxy and Travel

- You pilot the ship in real time within a star system.
- Jumps between stars are made from a galaxy map and cost days.
- A jump can drop you into a **hyperspace arena**: hazards, pickups and an exit to reach. The more you fire there, the more the Tidebound notice.
- Time stops while docked.
- The galaxy acts without you in a light form: the main threat advances, systems change hands and prices react to events. Ignoring the threat too long leads to the Silence ending.

## Captain and Ship

| Starting choice | Effect |
|---|---|
| Race | Sets reputation and one trait |
| Captain background | Sets skills and starting money or debt |
| Hull | Starting ship, replaceable later |

- **Captain skills:** a short list: Piloting, Gunnery, Trade, Tech, Leadership.
- **Upgrades:** hulls, weapons and modules (engine, shield, scanner, cargo, jump drive). Race-specific gear unlocks through reputation.

## Paths and Reputation

Alignment follows from your deeds and your reputation with each faction, not from a single good/evil meter.

| Path | Idea |
|---|---|
| Paladin | Protects, negotiates and unites |
| Pirate | Takes, smuggles and controls |
| Mercenary | Serves whoever pays; a full path with its own perks and ending, not just the middle ground |

## Races

Three races are playable and five are not. Each is recognizable by how it fights.

| Race | Playable | Role and humor | Fighting style |
|---|---|---|---|
| Humans | Yes | Improvisers who void every warranty | Balanced, flexible slots |
| Brakk | Yes | Honor-bound warriors who love paperwork | Slow, armored, heavy guns |
| Ysari | Yes | Brilliant scholars who can't stop lecturing | Fast, shielded, fragile |
| Vessk | No | Bankers who hold your debt | Hired drone swarms |
| Tidebound | No | Hyperspace dwellers, central to the plot | Drawn to weapon fire; heal by absorbing energy weapon fire, such as beams |
| Choir | No | Priests who guard the truth about jumps | Mines and area control |
| Rustborn | No | Rogue machines | Hit-and-run attacks; repair while out of the fight |
| Skarn | No | Hunters who consider ambush good manners | Cloak and strike |

Pirates and mercenaries are factions that mix races, so any captain can join them.

Some non-playable races can be present from the game's beginning. The Rustborn appear as enemies from stage 0, the Choir and Skarn from stage 1.

## Economy

Trading is a viable source of income that can carry a captain through the game, although some fights remain unavoidable.

- A small set of goods, with prices that react to events such as war, blockades and plagues.
- Contraband pays more and risks your reputation.
- Cargo does not slow the ship. Instead, each goods group carries its own risk, which grows with the amount held and is shown before departure.
- Protective modules take upgrade slots or money, and mixing goods lowers each risk.

| Goods | Risk | Possible protection |
|---|---|---|
| Valuables | Attract stronger pirates | Cargo scrambler |
| Food | Spoils | Cold hold |
| Livestock | Escapes and damages equipment | Reinforced pens |
| Medicine | Patrols may treat it as illegal drugs | License or hidden compartment |
| Electronics | Attracts the Rustborn | Shielded hold |

## Quests and Conflicts

- **Station jobs:** generated deliveries, bounties and escorts.
- **Faction chains:** hand-written, branching by your choices.
- **Text encounters:** short illustrated scenes where much of the humor lives. They are cheap to add as the game grows.
- **Resolution:** most conflicts allow fighting, paying, talking or fleeing.

## Story

Jump travel is harming the Tidebound, who live in hyperspace beneath the disc, and their attacks are partly retaliation. The story starts small and personal, then the goal changes.

1. **The Debt:** you earn payments to the Vessk for your ship. Miss one, and their drone collectors come for you. Risky jumps pay best. The deadline is generous on normal difficulty and tighter on harder ones.
2. **The Waking:** Tidebound attacks escalate, and you learn that jumps are hurting them. The goal changes from "get free" to "decide the fate of space travel".
3. **The Choice:** your deeds decide which endings are unlocked, and you pick one of them at the climax.

The Tidebound are not simply innocent victims. Act 2 shows their darker side (for example, Choir records showing that they preyed on ships before jump travel existed), so that both making peace and ending the threat can be defended.

### Endings

| Ending | Natural path | Outcome |
|---|---|---|
| The Pact | Paladin | The races unite behind a jump drive that doesn't harm the Tidebound |
| Executioner | Any, with enough military support | The Tidebound are destroyed or exiled to another universe, and space travel is safe |
| Toll Lord | Pirate | You control the only safe lanes |
| Highest Bidder | Mercenary | You sell the secret and choose who rules |
| Silence | Failure | Jumps collapse and the star systems are cut off |

Later development may add opening acts that depend on the initial choices, in the manner of Dragon Age: Origins.

## Allies

Allies arrive in development stage 5.

- Up to two companions, for a team of three ships. Each is a named character with opinions, and one may leave if your path offends them.
- **AI setup:** a role (attacker, guardian, support) plus a few "when this, do that" rules, such as "retreat when the hull is badly damaged".
- **Orders in tactical pause:** focus a target, hold, follow, retreat.
- A defeated ally is disabled and needs costly repairs. Permanent death happens only in permadeath mode.

## Difficulty, Saving and Replayability

- **Difficulty:** harder levels make enemies fight smarter (stage 1) and tighten the debt deadline.
- **Saving:** normal saves, with an optional permadeath mode.
- **Replayability:** race, captain background and hull choices, different paths, ally reactions and multiple endings.

## Out of Scope

- Walking or fighting on planet surfaces. Planets and stations are places to dock, trade and talk.
- Crew management.
- Online features.

## Development Stages

The project is built by one person with Claude's assistance, starting small and growing step by step.

| Stage | Contents | Done when |
|---|---|---|
| 0. Combat POC | One arena, human ship, three weapons, three enemy types, tactical pause | Each enemy can be beaten in two ways |
| 1. Combat sandbox | Three hulls, weapon variants, two ships each for five enemy factions, arenas with hazards, three difficulty levels, art, sound and feel | Fights stay fun after many repeats, on every hull and difficulty |
| 2. Trader's loop | A few systems, galaxy map, docking, cargo risks, upgrades, jobs, saving | Earning and upgrading feels rewarding |
| 3. The Debt | Act 1, text encounters, Vessk collectors, difficulty settings | Act 1 plays start to finish |
| 4. First campaign (about 8 hours) | Acts 2 and 3; Pact, Executioner and Silence endings | The story can be finished |
| 5. Replayability | Brakk and Ysari, captain backgrounds, allies, Toll Lord and Highest Bidder endings, permadeath | A second run feels different |
| 6. Expansion | Growth to 20–30 hours, openings that depend on initial choices | Open-ended |

Until stage 5, pirate and mercenary choices exist but lead to the Pact or Executioner ending, or to failure.

## Stage 0: Combat POC

The goal is to prove that flying and fighting are worth building on, with the least content that shows it (decision 0016). Done on 2026-12-07.

- A human ship with two weapon slots, filled from the three weapons below. Duplicates are allowed. Keys 1 and 2 select a weapon, and Alt combines them.
- The three enemies below, each met alone, plus practice drones.
- One arena with asteroids, tactical pause and simple line-art graphics. It plays at about the Easy level of stage 1.
- **Done when:** each enemy can be beaten in at least two ways, and the owner's playtest is recorded.

## Stage 1: Combat Sandbox

The goal is to prove that flying and fighting stay fun after many repeats, before anything is built around them. The bar is the depth of the best classic 2D ship duels, such as Star Control 2's melee: each ship has a strong trick and a clear weakness, and each matchup plays differently. The game takes that principle, not any game's ships. Stage 1 builds on stage 0 and replaces its placeholder content.

### Player Ships

Three hulls, one for each playable race's fighting style. Here they are only hulls to fly; Brakk and Ysari as races to play come in stage 5. All values are starting points for playtesting.

| Hull | Feel | Slots |
|---|---|---|
| Balanced (human) | Middle speed and armor | Flexible turret slots |
| Heavy (Brakk style) | Slow, armored | Turrets plus a siege cannon whose shell the pilot detonates, which rewards aim and timing (decision 0040) |
| Fast (Ysari style) | Fast, strong shield, fragile | Fewer turret slots |

- Each hull has one signature system of its own that no loadout can copy.
- The hull defines its slots: how many, turret or fixed mount, and the signature slot.
- The shared energy bar recharges over time and feeds weapons, shields, afterburner, dash and the signature system.
- Shields protect only while raised, for a moment, then have to recover (decision 0045). Hull damage lasts until the fight ends, unless a repair pickup restores it.

### Weapons

The three stage-0 weapons are the base families:

| Weapon | How it behaves | Strong against | Weakness |
|---|---|---|---|
| Autocannon | Long range, low energy use; you lead the target | Slow, large ships | Hard to hit nimble targets |
| Beam | Hits instantly while held; short range | Small, fast ships | Drains energy and forces you close |
| Blast missile | Homes on the target nearest the cursor and explodes over an area | Groups | Slow reload; a lone nimble ship can dodge it |

- Each family gets variants along one or two axes, such as a rapid and a heavy autocannon, a wide short beam and a long pulse beam, a swarm and a blast missile.
- Mines join as a fourth family.
- A few unique weapons fit only some hulls.

### Enemies

Each enemy tests a different skill and can be beaten in at least two ways. Signaled attacks, such as the gunship's wind-up or a Rustborn attack run, are moments to time your shields.

Stage 1 has at least two ship types for each of five enemy factions:

| Faction | Fighting style | Stage 0 ship |
|---|---|---|
| Pirates | Mixed crews, swarms | Pirate fighter swarm |
| Brakk renegades | Slow, armored, heavy guns | Gunship |
| Rustborn | Hit-and-run, repair while away | Raider |
| Choir | Mines and area control | None |
| Skarn | Cloak and strike | None |

- Behaviors are built from shared parts (stand off, attack in passes, rush, flank, retreat, repair, cloak, lay mines), so a new ship is mostly data.
- Enemies react to the player's tactics, such as scattering from a launched missile or waiting for the shield to drop, and the player can counter that in turn.
- Every attack is signaled before it hits. An attack that pierces shields may exist as one enemy's signaled weapon, never as a general rule.

The stage 0 enemies:

| Enemy | Behavior | Ways to beat it |
|---|---|---|
| Pirate swarm | Light fighters that attack from several sides | Catch a bunch with a missile, or drift and pick them off with the beam |
| Brakk renegade gunship | Frontal shield, slow turning, a heavy gun with a visible wind-up | Out-turn it and hit the flanks, or detonate a missile behind it |
| Rustborn raider | Rushes in, strikes, retreats and partly repairs while away | Save energy, wait for the approach, hit with everything and chase it down; or keep long-range pressure on it so it can't recover |

Starting points for tuning the Rustborn raider (taken up in decision 0014; its strike is a high-voltage discharge at point-blank range, decision 0015):

- Attack runs come every few seconds and are clearly signaled, so waiting never gets dull.
- Repairs start only after a short time without being hit, and restore only part of the damage.
- The raider is slightly faster than the player's ship, but the afterburner catches it.

### Arenas

- The open asteroid field of stage 0.
- A planet: gravity pulls ships toward it, and hitting it does damage.
- A star in the center: gravity, and heat damage that grows closer in.
- A dense debris field: many small rocks with narrow gaps. A nebula that weakens shields or scanners stays a candidate for later.
- Enemies take the hazards into account. Impact and heat hurt them too. Gravity does not bend rounds or missiles.
- These are first versions of the hyperspace arenas of later stages.

### Difficulty

- Easy, Normal and Hard. Stage 0 plays at about Easy.
- Harder levels change how enemies fight, not how much hull they have: how well they lead their shots, how fast they react, how well they coordinate, shorter wind-ups, and reading the player's shield and missiles.
- Signals stay honest on every level: shorter on Hard, never fake or missing.

### Look and Feel

- The art style is rendered sprites, at twice the stage 0 hull size, chosen on 2026-12-07 by flying them against richer line art in the arena (decisions 0016, 0017). Ships always match their collision shapes.
- Asteroids, debris, dust and space effects are drawn by code.
- Explosions, clear hit feedback, sound effects and music. No hit-stop: tried in M6, it hurt the flight and fight dynamic (decision 0018).
- No screen shake: the owner turns it off in every game.

### Arena and Session

- A bounded field with a few energy and repair pickups, and an exit portal for fleeing.
- You pick a hull, a loadout, an arena and a difficulty, preview the enemies, fight for 1–3 minutes, then refit and repeat.
- You first meet each enemy alone, then in mixed fights where your slots can't cover everything. A random mode follows.
- Tactical pause shows each enemy's kind and condition; how to beat it is for the player to find out. The only action it allows is changing the active weapons.

### Done When

1. You still want one more fight after about 30 fights, on Normal and on Hard.
2. Each hull can win the hardest mixed fight on Normal, and no loadout wins every fight.
3. After a loss, you know what you would do differently.
4. Flying and dodging feel good even without shooting.
5. Each enemy, hull and arena makes you fly differently.
6. Easy, Normal and Hard differ in how enemies fight, not only in how long they take to kill.
7. The look and sound are good enough to show the game to others.

## Notes for Technical Planning

- Start with stages 0 and 1 only; later stages will be refined by what playing them teaches.
- Weapon, ship and enemy values need to be quick to change, because finding the fun takes a lot of tuning.
- Races, weapons, goods, text encounters and story content must be easy to add, as the game grows from stage 1 to 20–30 hours of play.
- Check the control layout on the chosen platform. In a web browser, for example, Ctrl+W closes the tab and Ctrl+number switches tabs, which clashes with drifting while thrusting or selecting weapons. Alt combinations may also clash with system or browser shortcuts.

## Open Questions

None of these blocks stage 1.

- Final title. A web search on 2026-11-29 showed no game, company or trademark named DiscGalaxy or Disc Galaxy, but disc golf brands use similar names and "disc galaxy" is an astronomy term. Check game stores, trademark registers and web domains directly before any public release.
- Final race names.
- Sources for music and sound (they come in stage 1).
- When the remaining non-playable races appear. The Rustborn arrive in stage 0, the Choir and Skarn in stage 1, the Vessk collectors in stage 3.
- Race traits and what each captain background offers.
- The list of ship hulls beyond stage 1's three.
- Whether loadouts can ever change in flight.

# DiscGalaxy: plan, M8 (closed)

Moved from `docs/plan.md` on 2026-12-18, when the owner's retest of the siege cannon passed and closed M8. Hand tests: `docs/manual/M8.md`. Decisions: 0029 to 0040.

## M8 Hulls and weapons

Goal: three hulls that fly and fight differently, and a wider weapon list.

DoD: hulls defined in data (slots, turret or fixed mount, signature system); balanced, heavy (siege cannon) and fast (strong shield, fragile) hulls, each with its own signature system; variants for each weapon family; mines; a few hull-specific weapons; the loadout screen shows hulls and their slots; each slot fires from its gun pod on the hull (issue #18).

Ground rules: hulls and weapons are data; a new weapon kind or signature system is Core code with tests. Each new hull gets its sprite from the art pipeline and each new weapon or system its look and sound (Stable Audio first) in the task that adds it; the owner picks. The pick of hull and weapons holds for the session (#19 stays later). Values are starting points; balance is for M13 and M14. Enemies do not react to signatures or mines until M9.

Tasks (one pull request each):
1. Hulls in data: `ship.json` becomes `hulls.json`, a list of hulls with an id and a name; each slot is an object with its mount (turret or fixed), its pod and its starting weapon, and each weapon says which mounts it fits. The current ship becomes the balanced hull with no change in feel; the loadout screen shows a hull picker only when there is more than one hull.
2. Hardpoints (#18): each slot fires from its pod. Turrets turn full circle and aim from the pod at the mouse point, so two guns converge on the cursor; a fixed mount fires along the nose. Rounds, beams, missiles and muzzle flashes leave from the pod.
3. Heavy hull: slow, armored, a larger outline; two turrets and a fixed forward slot that only its heavy gun fits (a hull-specific weapon: a slow, hard-hitting round along the nose; replaced in task 12). Sprite.
4. Fast hull: fast and fragile, two turret slots, a strong shield (cheaper per point absorbed); one weapon that fits only it, proposed in the task. Sprite.
5. Signature systems and Overcharge (balanced hull): one signature per hull on F, paid from the energy bar, with a cooldown and a HUD mark. Overcharge: for about 4 s combined fire has no penalty and the bar recharges fast; afterward the recharge stops for a few seconds.
6. Ram (heavy hull): an armored lunge forward; the prow deals heavy damage to an enemy it meets and the ship takes none from the ram.
7. Reflect (fast hull): an enemy round that meets the shield within a short window after it is raised flies back at its shooter and can hurt it; the window and its cooldown are set in the task.
8. Cannon and missile variants: a rapid and a heavy autocannon (data); a swarm missile, several small missiles per shot with a spread, each locking on its own.
9. Beam variants: a wide short beam that hits everything in a strip, and a long pulse beam that fires pulses with a reload.
10. Mines, the fourth family: laid at the pod, they arm after a delay, blink while armed and blow up when an enemy comes near or their time runs out; a cap on mines out; they never hurt the player (as missile blasts, decision 0007).
11. Loadout screen: each hull with its sprite, hull points, speed, signature and slots (turret or fixed); each slot offers only the weapons that fit it; each hull keeps its own pick for the session.
12. Hand test: the owner flies each hull with several loadouts in single and mixed fights; values tuned and recorded; closes M8. Flown 2026-12-18: all ok but the siege cannon, which becomes a turret whose shell the pilot detonates (decision 0040); its retest passed on 2026-12-18 and closed M8.

Owner answers (2026-12-13): signatures Overcharge (balanced), Ram (heavy), Reflect (fast); turrets turn full circle and aim from their pod at the mouse point.

# 0062: A cloak without an outline

Date: 2026-12-25. M11 task 6. Replaces the look of the cloak in 0059 (a faint outline with two waves running round it); its rules stay. In the hand test the owner found the cloaked stalker "not hard to find at all, especially when it moves", and suggested "invisibility without outline, but with a slight blur". The owner's retest on the same day: ok on every row (`docs/manual/M11.md`, task 6).

- **What shows:** the sky, asteroids and shots behind the ship, slightly blurred and bent in slow waves, with a very weak blue tint. The effect fades out toward the hull's edge, so no line shows. It is easiest to notice as it passes stars or a nebula.
- **The tint is needed:** over nearly black sky there is nothing to blur, and without it the ship could not be seen at all. The agreed rule is that a faint sign shows at every level.
- **The flash stays:** the outline still lights up for a moment as the cloak comes on and goes off, so the pilot sees where it vanished.
- **How:** a shader (`game/shaders/cloak.gdshader`) on a layer of its own between the fight and the player's ship (`CloakLayer`). The shape is the alpha of the hull's sprite, so any enemy with a cloak gets it. The waves follow the fight's time and stand still in the tactical pause.
- **Values:** `game/data/art/cloak.json` (F9 in the running fight). `tint` makes it easier or harder to see anywhere, `bend` and `blur` over stars and nebulae, `edge` how soft it ends.
- **Rejected:** a weaker outline (an edge is what the eye finds first when it moves); no sign at all.
- **Revisit when:** it is too hard to find on a dark screen, or an arena of M12 has a bright background.

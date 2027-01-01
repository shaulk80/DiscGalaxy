# 0073: Looks and sounds of the planet and the star

Date: 2027-01-01. M12 task 6. Replaces the stand-in looks and sounds of 0070 to 0072; their rules stay. The owner looked at the planets and picked the sounds by ear from 8 for each, and wished for all seven planets, a random one each time, to be given a place in the plot later, and then for two more, a green-blue one and an ocean; Claude proposed the rest. The owner's hand test on the same day: ok on every row, also for the last two planets (`docs/manual/M12.md`, task 6).

- **Star:** a shader (`game/shaders/star.gdshader`) draws its boiling surface, streamers that rise from it and the glow that fades out to the line on the rim of the heat. Values in `game/data/art/star.json` (F9). It is orange, not white: a white star hid the HUD and the hull bars.
- **Planet:** a shader (`game/shaders/planet.gdshader`) wraps a rendered picture once over a ball, lit from the upper left as the asteroids are, with air around it. So there is no seam, and a planet can have any radius. Nothing turns: a landed ship would seem to slide.
- **Nine surfaces:** four rust deserts, ice, a river with violet growth, a volcanic one, a green-blue one with seas and continents, and an ocean with a storm and few islands (`surfaces` in `game/data/art/planet.json`, each with the color of its dust). Each fight in the planet arena draws one, never the one of the fight before (`SurfaceDraw`). It is only a look, so the seed of a fight does not fix it.
- **Coasts that are not Earth's:** asked for seas and continents, the model painted Earth each time. The last two are painted over a layout, a rough picture of sea, land and cloud drawn from noise (`game/art/source/layouts/`), which it may leave by about half (`denoise` in `subjects.json`). With more freedom, or with forests in the prompt, it drew a fantasy map with trees as large as mountains.
- **Burning:** each pulse licks flames off the hull, away from the star, in place of a shot's sparks. On a shield it ripples as before.
- **Impact on the planet:** dust rolls away along the ground, besides the sparks.
- **Three sounds** (Stable Audio 3): `star-heat`, a loop while the ship is in the heat, also with the shield up; `burn` for each pulse on a hull; `planet-impact` for the ship and for enemies. On a shield both hits sound as a shield hit, as before.
- **Hull bars (0064) on bright ground** faded, so each has a thin dark backing (`backing` in `hull-bar.json`). Over the sky it hardly shows.
- **HUD on bright ground** could not be read, so its boxes and bars have dark glass behind them and the lines at the top left a dark outline (`HudShade`).
- **Cloak (0062) unchanged:** in the heat near the star it is about as faint as over the sky. Over the star itself it cannot be seen, but no ship can be there.

## Rejected

- Mending the seam of the rock texture on the planet: still a grey rock, and it repeats on something this large.

**Revisit when:** the red cracks of the volcanic planet are taken for hostile shots, the sounds in the heat get tiring, or the plot gives each planet its place.

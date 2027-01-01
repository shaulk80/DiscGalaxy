// An arena's planet (decision 0073): a rendered surface wrapped over a ball, lit as the asteroids are, with its air around it.
// Drawn by PlanetBody around the planet's center, TEXTURE is the surface; the values come from game/data/art/planet.json.
// Lengths are arena pixels.
shader_type canvas_item;
render_mode unshaded;

uniform float radius = 400.0;
uniform vec3 tint : source_color = vec3(1.0);
uniform vec3 haze : source_color = vec3(0.35, 0.65, 1.0);
uniform float haze_width = 90.0;
uniform float haze_strength = 0.35;
// Toward the light: right, down and up from the arena.
uniform vec3 light = vec3(-0.36, -0.48, 0.8);
uniform float ambient = 0.2;
uniform float diffuse = 0.95;

// How much the surface bends away toward the edge: 0 lies flat, 1 is a full half of a globe.
const float BULGE = 0.7;

// Pixels over which the outline is smoothed.
const float SMOOTH = 1.5;

varying vec2 place;

void vertex() {
	place = VERTEX;
}

// Where on the surface's picture a point of the ball lies.
vec2 spot_at(vec2 offset) {
	float share = min(length(offset), 1.0);
	float way = mix(share, asin(share) * 2.0 / PI, BULGE);
	return vec2(0.5) + offset / max(length(offset), 0.001) * way * 0.5;
}

vec3 lit_at(vec3 ground, vec2 offset) {
	float up = sqrt(max(0.0, 1.0 - dot(offset, offset)));
	float lit = ambient + diffuse * max(0.0, dot(vec3(offset, up), light));

	// The air lies thicker toward the edge, where one looks through it at a slant.
	float air = haze_strength * pow(1.0 - up, 2.0);
	return mix(ground, haze, air) * lit;
}

float air_at(float distance_out, vec2 direction) {
	float share = clamp((distance_out - radius) / haze_width, 0.0, 1.0);
	float day = 0.5 + 0.5 * dot(direction, normalize(light.xy));
	return haze_strength * (1.0 - share) * (1.0 - share) * mix(0.3, 1.0, day);
}

void fragment() {
	float distance_out = length(place);
	if (distance_out > radius + haze_width) {
		discard;
	}

	vec4 color = vec4(haze, air_at(max(distance_out, radius), place / max(distance_out, 0.001)));
	float inside = 1.0 - smoothstep(radius - SMOOTH, radius, distance_out);
	vec3 ground = texture(TEXTURE, spot_at(place / radius)).rgb * tint;
	COLOR = mix(color, vec4(lit_at(ground, place / radius), 1.0), inside);
}

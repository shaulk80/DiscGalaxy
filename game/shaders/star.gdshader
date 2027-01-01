// An arena's star (decision 0073): its boiling surface, the glow and the tongues of its corona, and a thin line on the rim of its heat.
// Drawn by StarBody around the star's center; the values come from game/data/art/star.json. Lengths are arena pixels.
shader_type canvas_item;
render_mode unshaded;

uniform float radius = 300.0;
// From the center to where the heat starts.
uniform float rim = 650.0;
uniform float seconds = 0.0;
uniform vec3 core : source_color = vec3(1.6, 1.5, 1.2);
uniform vec3 edge : source_color = vec3(1.5, 0.75, 0.2);
uniform vec3 heat : source_color = vec3(1.0, 0.4, 0.1);
uniform float grain = 60.0;
uniform float churn = 0.15;
uniform float contrast = 0.6;
uniform float corona = 0.6;
uniform float heat_strength = 0.55;
uniform float rim_strength = 0.05;
uniform float rim_line = 0.35;
uniform float rim_width = 3.0;

const int OCTAVES = 4;

// Pixels over which the surface's outline is smoothed.
const float SMOOTH = 1.5;

varying vec2 place;

void vertex() {
	place = VERTEX;
}

float hash(vec3 cell) {
	cell = fract(cell * vec3(0.1031, 0.1030, 0.0973));
	cell += dot(cell, cell.yxz + 33.33);
	return fract((cell.x + cell.y) * cell.z);
}

float noise(vec3 point) {
	vec3 cell = floor(point);
	vec3 part = smoothstep(vec3(0.0), vec3(1.0), point - cell);
	vec2 step_up = vec2(0.0, 1.0);
	vec4 near = vec4(hash(cell + step_up.xxx), hash(cell + step_up.yxx), hash(cell + step_up.xyx), hash(cell + step_up.yyx));
	vec4 far = vec4(hash(cell + step_up.xxy), hash(cell + step_up.yxy), hash(cell + step_up.xyy), hash(cell + step_up.yyy));
	vec4 deep = mix(near, far, part.z);
	vec2 flat_noise = mix(deep.xz, deep.yw, part.x);
	return mix(flat_noise.x, flat_noise.y, part.y);
}

// Noise at several sizes, from 0 to 1, mostly near 0.5.
float turbulence(vec3 point) {
	float sum = 0.0;
	float share = 0.5;
	for (int octave = 0; octave < OCTAVES; octave++) {
		sum += noise(point) * share;
		point = point * 2.03 + 17.0;
		share *= 0.5;
	}
	return sum / (1.0 - pow(0.5, float(OCTAVES)));
}

// The surface as a ball seen from above: cells of hot gas between darker lanes, dimmer toward the edge.
vec3 surface_at(vec2 offset) {
	float up = sqrt(max(0.0, 1.0 - dot(offset, offset)));
	vec3 point = vec3(offset, up) * radius / grain;
	float drift = seconds * churn;
	float bend = turbulence(point * 0.5 + vec3(0.0, 0.0, drift));
	float cells = turbulence(point + bend * 2.5 + vec3(drift, 0.0, -drift));
	float glow = clamp(0.05 + 0.6 * sqrt(up) + (cells - 0.5) * 2.2 * contrast, 0.0, 1.0);
	float lanes = mix(1.0, smoothstep(0.2, 0.55, cells), contrast);
	return mix(edge, core, glow) * (0.55 + 0.45 * lanes);
}

// The glow over the heat's whole reach, and streamers that rise from the surface and die out on the way to the rim.
vec4 heat_at(float distance_out, vec2 direction) {
	float share = (distance_out - radius) / (rim - radius);
	float rising = distance_out / 110.0 - seconds * churn * 3.0;
	float streams = turbulence(vec3(direction * 6.0, rising));
	float tongues = smoothstep(0.42, 0.75, streams) * exp(-share * 5.0) * corona;
	float glow = mix(heat_strength, rim_strength, share) * (1.0 + corona * (streams - 0.5) * 2.0 * (1.0 - share));
	float line = rim_line * (1.0 - smoothstep(0.5, 0.5 + SMOOTH / rim_width, abs(distance_out - rim) / rim_width));
	return vec4(mix(heat, edge, tongues), clamp(max(glow * step(distance_out, rim) + tongues, line), 0.0, 1.0));
}

void fragment() {
	float distance_out = length(place);
	if (distance_out > rim + rim_width + SMOOTH) {
		discard;
	}

	vec2 direction = place / max(distance_out, 0.001);
	vec4 color = heat_at(max(distance_out, radius), direction);
	float inside = 1.0 - smoothstep(radius - SMOOTH, radius, distance_out);
	if (inside > 0.0) {
		color = mix(color, vec4(surface_at(place / radius), 1.0), inside);
	}

	COLOR = color;
}

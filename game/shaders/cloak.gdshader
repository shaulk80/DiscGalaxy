// A cloaked enemy (decision 0062): what lies behind its hull, slightly blurred and bent, with soft edges and no outline.
// Drawn by CloakLayer with the hull's sprite, whose alpha gives the shape; the values come from game/data/art/cloak.json.
// Lengths are arena pixels.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;

// Sprite texels per arena pixel.
uniform float texels_per_pixel = 2.0;
// Screen pixels per arena pixel: the camera's zoom and the window's stretch.
uniform float screen_scale = 1.0;
uniform float seconds = 0.0;
uniform float blur = 1.5;
uniform float bend = 3.0;
uniform float bend_length = 40.0;
uniform float bend_speed = 0.5;
uniform float edge = 5.0;
uniform vec4 tint : source_color = vec4(0.55, 0.8, 1.0, 0.02);

const int RING = 8;

float hull_at(sampler2D sprite, vec2 uv) {
	vec2 inside = step(vec2(0.0), uv) * step(uv, vec2(1.0));
	return texture(sprite, uv).a * inside.x * inside.y;
}

vec2 around(int index) {
	float angle = TAU * float(index) / float(RING);
	return vec2(cos(angle), sin(angle));
}

void fragment() {
	vec2 uv_per_pixel = TEXTURE_PIXEL_SIZE * texels_per_pixel;
	vec2 place = UV / uv_per_pixel;

	// How deep inside the hull this pixel lies: the share of the points around it that the hull covers.
	float covered = hull_at(TEXTURE, UV);
	for (int index = 0; index < RING; index++) {
		vec2 step_out = around(index) * edge * uv_per_pixel;
		covered += hull_at(TEXTURE, UV + step_out) + hull_at(TEXTURE, UV + step_out * 0.5);
	}
	covered = smoothstep(0.35, 1.0, covered / float(2 * RING + 1));

	vec2 phase = TAU * (place.yx / bend_length + seconds * bend_speed * vec2(1.0, -0.8));
	vec2 screen_per_pixel = SCREEN_PIXEL_SIZE * screen_scale;
	vec2 behind = SCREEN_UV + sin(phase) * bend * covered * screen_per_pixel;

	vec3 color = textureLod(screen_texture, behind, 0.0).rgb;
	for (int index = 0; index < RING; index++) {
		vec2 step_out = around(index) * blur * screen_per_pixel;
		color += textureLod(screen_texture, behind + step_out, 0.0).rgb + textureLod(screen_texture, behind + step_out.yx * 0.5, 0.0).rgb;
	}
	color /= float(2 * RING + 1);

	// COLOR.a: how far the cloak has settled.
	COLOR = vec4(mix(color, tint.rgb, tint.a), covered * COLOR.a);
}

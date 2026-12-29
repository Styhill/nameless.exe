// Flaques posées sur le sol mouillé : reflet plan, ronds de pluie.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never;

uniform sampler2D mirror_tex : source_color, filter_linear_mipmap, repeat_disable;
uniform float amount = 1.0;
uniform float rain = 0.0;

varying vec3 wp;

float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 q) { vec2 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }

// gouttes : un anneau qui grandit par case
vec2 rings(vec2 p) {
	vec2 cell = floor(p), f = fract(p) - 0.5;
	float t = fract(TIME * 1.1 + hash(cell));
	vec2 centre = vec2(hash(cell + 3.1), hash(cell + 7.7)) * 0.5 - 0.25;
	vec2 d = f - centre;
	float r = length(d);
	float wave = sin((r - t * 0.35) * 90.0) * smoothstep(0.05, 0.0, abs(r - t * 0.35)) * (1.0 - t);
	return d / max(r, 0.001) * wave;
}

void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	float pool = smoothstep(0.5, 0.68, noise(wp.xz * 0.6) * 0.65 + noise(wp.xz * 1.9) * 0.35);
	vec2 bend = vec2(noise(wp.xz * 9.0 + TIME) - 0.5, noise(wp.xz * 9.0 - TIME) - 0.5) * 0.006 + rings(wp.xz * 3.0) * 0.02 * rain;
	vec3 seen = textureLod(mirror_tex, clamp(vec2(SCREEN_UV.x, 1.0 - SCREEN_UV.y) + bend, 0.001, 0.999), mix(3.5, 0.3, pool)).rgb;
	float fres = 0.06 + 0.94 * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = seen;
	ALPHA = clamp((pool * 0.85 + 0.12) * (fres * 1.5 + 0.15) * amount, 0.0, 0.92);
}

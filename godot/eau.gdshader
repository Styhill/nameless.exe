// Eau : houle, rides et reflet plan de la scène.
shader_type spatial;
render_mode specular_schlick_ggx;

uniform sampler2D mirror_tex : source_color, filter_linear_mipmap, repeat_disable;

varying vec3 wp;

float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 q) { vec2 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }

float swell(vec2 p) { return sin(p.x * 0.7 + TIME * 1.1) * 0.035 + sin(p.y * 1.1 + p.x * 0.3 + TIME * 1.6) * 0.022; }
float ripples(vec2 p) {
	return noise(p * 1.7 + vec2(TIME * 0.45, TIME * 0.2)) * 0.05 + noise(p * 4.3 - vec2(TIME * 0.3, TIME * 0.7)) * 0.02 + noise(p * 11.0 + vec2(TIME)) * 0.005;
}

void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX.y += swell(wp.xz);
}

void fragment() {
	float e = 0.08;
	float h0 = ripples(wp.xz) + swell(wp.xz);
	float hx = ripples(wp.xz + vec2(e, 0.0)) + swell(wp.xz + vec2(e, 0.0));
	float hz = ripples(wp.xz + vec2(0.0, e)) + swell(wp.xz + vec2(0.0, e));
	vec3 n = normalize(vec3(-(hx - h0) / e, 1.0, -(hz - h0) / e));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	float fres = 0.05 + 0.95 * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	vec2 uv = vec2(SCREEN_UV.x, 1.0 - SCREEN_UV.y) + n.xz * vec2(0.08, 0.14);
	vec3 seen = textureLod(mirror_tex, clamp(uv, 0.001, 0.999), 0.6).rgb;
	ALBEDO = vec3(0.004, 0.014, 0.03);
	ROUGHNESS = 0.07;
	SPECULAR = 0.5;
	EMISSION = seen * clamp(fres + 0.12, 0.0, 1.0);
}

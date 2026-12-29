// Voiles et rideaux : ils se gonflent au vent et laissent passer la lumière.
shader_type spatial;
render_mode cull_disabled;

uniform vec3 tint : source_color = vec3(0.8, 0.76, 0.85);
uniform float strength = 0.14;

float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 q) { vec2 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }

float billow(vec2 uv) {
	// tenue en haut et au mât (uv.x = 0), libre ailleurs
	float free = sin(uv.x * PI * 0.85) * 0.7 + uv.x * uv.y * 0.6;
	return free * strength * (1.0 + 0.45 * sin(TIME * 1.3 + uv.y * 2.0)) + sin(uv.x * 13.0 - TIME * 4.0 + uv.y * 5.0) * 0.018 * uv.x;
}

void vertex() {
	float b = billow(UV);
	vec3 n = NORMAL;
	float e = 0.02;
	float dx = (billow(UV + vec2(e, 0.0)) - b) / e, dy = (billow(UV + vec2(0.0, e)) - b) / e;
	VERTEX += n * b;
	NORMAL = normalize(n - vec3(dx * 0.6, -dy * 0.6, 0.0));
}

void fragment() {
	float weave = noise(UV * vec2(90.0, 120.0));
	float seam = smoothstep(0.0, 0.03, abs(fract(UV.y * 5.0) - 0.5));
	ALBEDO = tint * (0.82 + 0.25 * weave) * (0.8 + 0.2 * seam);
	ROUGHNESS = 0.92;
	BACKLIGHT = ALBEDO * 0.8;
}

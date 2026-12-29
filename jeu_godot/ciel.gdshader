// Le décor peint d'origine (brouillon tant que la mémoire manque), sous un ciel qui vit.
shader_type sky;

uniform sampler2D painted : source_color, repeat_enable, filter_linear;
uniform vec3 zenith = vec3(0.01, 0.01, 0.04);
uniform float memory = 0.0;
uniform float clock = 0.0;

float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 q) { vec2 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 q) { float s = 0.0, a = 0.5; for (int i = 0; i < 5; i++) { s += a * noise(q); q *= 2.13; a *= 0.5; } return s; }

void sky() {
	vec3 d = normalize(EYEDIR);
	float flat_len = max(length(d.xz), 0.001);
	float height = 100.0 * d.y / flat_len; // sur le cylindre du décor
	vec2 uv = vec2(fract(atan(d.x, -d.z) / TAU + 1.0), clamp((102.0 - height) / 157.0, 0.001, 0.999));
	float blur = (1.0 - memory) * 0.6;
	float frame = floor(clock * 5.0);
	vec2 q = uv * vec2(160.0, 40.0);
	vec2 j = vec2(noise(q + frame * 7.3) - 0.5, noise(q + 31.0 + frame * 3.1) - 0.5) * blur * vec2(0.0024, 0.009);
	vec3 c = vec3(0.0);
	for (int x = -1; x <= 1; x++)
		for (int y = -1; y <= 1; y++)
			c += textureLod(painted, uv + j + vec2(float(x) * 0.0018, float(y) * 0.0072) * blur * blur * 1.5, 0.0).rgb;
	c /= 9.0;
	float grey = dot(c, vec3(0.3, 0.59, 0.11));
	c = mix(vec3(grey) * vec3(0.9, 0.92, 1.05), c, 0.25 + 0.75 * memory);
	float hatch = step(0.68, fract((FRAGCOORD.x + FRAGCOORD.y + noise(FRAGCOORD.xy * 0.05 + frame) * 9.0) / 9.0));
	c *= 1.0 - hatch * blur * 0.2;
	// les points clairs (lune, étoiles, fenêtres) débordent en halo
	c *= 1.0 + 2.0 * smoothstep(0.35, 0.8, grey);

	float high = smoothstep(55.0, 100.0, height);
	c = mix(c, zenith, high);
	if (d.y > 0.05) {
		// nuages qui passent, étoiles qui scintillent, filante de temps en temps
		vec2 p = d.xz / (d.y + 0.2);
		float shape = fbm(p * 1.2 + vec2(clock * 0.012, clock * 0.004));
		float cover = smoothstep(0.52, 0.8, shape) * smoothstep(0.05, 0.3, d.y);
		c = mix(c, c * 0.6 + zenith * 0.8 + vec3(0.012, 0.014, 0.025), cover * 0.75);
		vec2 cell = floor(vec2(atan(d.x, -d.z) * 55.0, d.y * 90.0));
		vec2 at = fract(vec2(atan(d.x, -d.z) * 55.0, d.y * 90.0)) - 0.5;
		if (hash(cell) > 0.965) c += vec3(0.8, 0.85, 1.0) * smoothstep(0.2, 0.0, length(at)) * (0.5 + 0.5 * sin(clock * 3.0 + hash(cell + 3.0) * 40.0)) * (1.0 - cover) * (0.4 + memory);
		float t = clock / 9.0, k = fract(t), seed = floor(t);
		if (k < 0.09) {
			vec3 a = normalize(vec3(hash(vec2(seed)) - 0.5, 0.3 + 0.3 * hash(vec2(seed + 2.0)), -0.5));
			vec3 dir = normalize(vec3(0.6, -0.25, 0.1));
			vec3 rel = d - normalize(a + dir * k * 3.0);
			float along = clamp(dot(rel, -dir), 0.0, 0.12);
			c += vec3(1.6, 1.7, 2.0) * smoothstep(0.0022, 0.0, length(rel + dir * along)) * (1.0 - along / 0.12) * sin(k / 0.09 * PI);
		}
	}
	COLOR = c;
}

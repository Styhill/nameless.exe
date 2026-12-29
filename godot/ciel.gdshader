// Ciel de nuit en haute dynamique, entièrement calculé : lune, étoiles, voie lactée, nuages qui passent.
shader_type sky;

uniform vec3 zenith = vec3(0.004, 0.007, 0.028);
uniform vec3 horizon = vec3(0.07, 0.055, 0.13);
uniform vec3 moon_dir = vec3(-0.45, 0.55, -0.7);
uniform float clouds = 0.55;

float hash(vec3 q) { q = fract(q * 0.3183099 + vec3(0.11, 0.17, 0.13)); q *= 17.0; return fract(q.x * q.y * q.z * (q.x + q.y + q.z)); }
float noise(vec3 q) {
	vec3 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f);
	float a = mix(mix(hash(i), hash(i + vec3(1,0,0)), f.x), mix(hash(i + vec3(0,1,0)), hash(i + vec3(1,1,0)), f.x), f.y);
	float b = mix(mix(hash(i + vec3(0,0,1)), hash(i + vec3(1,0,1)), f.x), mix(hash(i + vec3(0,1,1)), hash(i + vec3(1,1,1)), f.x), f.y);
	return mix(a, b, f.z);
}
float fbm(vec3 q) { float s = 0.0, a = 0.5; for (int i = 0; i < 5; i++) { s += a * noise(q); q *= 2.13; a *= 0.5; } return s; }

vec3 stars(vec3 d, float scale, float amount) {
	vec3 q = d * scale, cell = floor(q);
	float pick = hash(cell);
	if (pick < 1.0 - amount) return vec3(0.0);
	vec3 centre = cell + 0.3 + 0.4 * vec3(hash(cell + 1.7), hash(cell + 4.1), hash(cell + 9.2));
	float dist = length(q - centre);
	float twinkle = 0.7 + 0.3 * sin(TIME * (1.0 + 4.0 * hash(cell + 3.0)) + pick * 40.0);
	vec3 tint = mix(vec3(0.7, 0.8, 1.0), vec3(1.0, 0.85, 0.65), hash(cell + 6.0));
	return tint * smoothstep(0.22, 0.0, dist) * twinkle * (0.5 + 5.0 * pow(hash(cell + 8.0), 6.0));
}

void sky() {
	vec3 d = normalize(EYEDIR);
	float up = clamp(d.y, 0.0, 1.0);
	vec3 c = mix(horizon, zenith, pow(up, 0.45));
	vec3 md = normalize(moon_dir);
	float near = max(dot(d, md), 0.0);

	float band = exp(-pow(dot(d, normalize(vec3(0.5, 0.35, 0.8))) * 4.0, 2.0));
	c += vec3(0.03, 0.035, 0.06) * band * fbm(d * 7.0);
	vec3 s = stars(d, 130.0, 0.045) + stars(d, 260.0, 0.05 + 0.1 * band) * 0.45;

	// disque de la lune avec ses mers, puis son halo
	float disc = smoothstep(0.99955, 0.99972, near);
	vec3 moon = vec3(1.0, 0.96, 0.86) * (2.6 - 1.4 * smoothstep(0.45, 0.7, fbm(d * 160.0)));
	c += s * (1.0 - disc);
	c = mix(c, moon, disc);
	c += vec3(0.35, 0.42, 0.62) * (pow(near, 900.0) * 0.6 + pow(near, 40.0) * 0.08);

	// nuages : projetés sur une voûte, poussés par le vent, ourlés par la lune
	if (d.y > -0.02) {
		vec2 p = d.xz / (d.y + 0.16);
		vec3 q = vec3(p * 1.1 + vec2(TIME * 0.012, TIME * 0.004), TIME * 0.006);
		float shape = fbm(q + fbm(q * 1.7));
		float cover = smoothstep(1.0 - clouds * 0.75, 1.0 - clouds * 0.75 + 0.28, shape) * smoothstep(-0.02, 0.2, d.y);
		float edge = fbm(q + vec3(md.xz * 0.12, 0.0));
		vec3 cloud = horizon * 0.55 + vec3(0.12, 0.13, 0.2) * clamp((shape - edge) * 5.0 + 0.25, 0.0, 1.0) * (0.4 + 2.2 * pow(near, 6.0));
		c = mix(c, cloud, cover * 0.88);
	}

	// étoile filante de temps en temps
	float t = TIME / 9.0, k = fract(t), seed = floor(t);
	if (k < 0.09) {
		vec3 a = normalize(vec3(hash(vec3(seed)) - 0.5, 0.35 + 0.3 * hash(vec3(seed + 2.0)), -0.5));
		vec3 dir = normalize(vec3(0.6, -0.25, 0.1));
		vec3 head = a + dir * k * 3.0;
		vec3 rel = d - normalize(head);
		float along = clamp(dot(rel, -dir), 0.0, 0.12);
		c += vec3(1.6, 1.7, 2.0) * smoothstep(0.0022, 0.0, length(rel + dir * along)) * (1.0 - along / 0.12) * sin(k / 0.09 * PI);
	}
	if (d.y < 0.0) c = mix(c, horizon * 0.35, clamp(-d.y * 8.0, 0.0, 1.0));
	COLOR = c;
}

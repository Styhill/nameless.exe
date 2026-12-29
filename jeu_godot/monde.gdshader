// Matières calculées : bruit procédural, relief, rugosité, occlusion, vent et translucidité.
// La couleur vient des sommets ; son alpha porte le numéro de matière du jeu d'origine.
shader_type spatial;
render_mode cull_disabled;

uniform int floor_material = 0;
uniform float wind = 0.0;          // force du vent (0 à l'intérieur)
uniform float breathe = 0.0;       // personnages : respiration
uniform float mirror_plane = -100.0; // hauteur du miroir : rien en dessous dans le reflet

varying vec3 wp;
varying vec3 wn;
varying vec3 op;
varying float mat;

float hash(vec3 q) { q = fract(q * 0.3183099 + vec3(0.11, 0.17, 0.13)); q *= 17.0; return fract(q.x * q.y * q.z * (q.x + q.y + q.z)); }
float noise(vec3 q) {
	vec3 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f);
	float a = mix(mix(hash(i), hash(i + vec3(1,0,0)), f.x), mix(hash(i + vec3(0,1,0)), hash(i + vec3(1,1,0)), f.x), f.y);
	float b = mix(mix(hash(i + vec3(0,0,1)), hash(i + vec3(1,0,1)), f.x), mix(hash(i + vec3(0,1,1)), hash(i + vec3(1,1,1)), f.x), f.y);
	return mix(a, b, f.z);
}
float fbm(vec3 q) { return noise(q) * 0.52 + noise(q * 2.7) * 0.3 + noise(q * 7.3) * 0.18; }
float joint(float v, float w) { float f = fract(v); return smoothstep(0.0, w, f) * smoothstep(0.0, w, 1.0 - f); }

void vertex() {
	mat = floor(CUSTOM0.a + 0.5);
	COLOR = vec4(CUSTOM0.rgb, 1.0);
	op = CUSTOM1.xyz;
	vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	if (mat == 18.0 && wind > 0.0) {
		// rafales : tronc immobile, pointes des branches très libres
		float gust = 0.55 + 0.45 * sin(TIME * 0.53 + w.x * 0.21 + w.z * 0.13);
		float reach = clamp(length(VERTEX.xz) + VERTEX.y * 0.12, 0.0, 2.2);
		VERTEX.x += sin(TIME * 1.7 + w.x + w.z + VERTEX.y * 1.3) * 0.075 * reach * gust * wind;
		VERTEX.z += sin(TIME * 2.3 + w.x * 1.7 + VERTEX.y) * 0.04 * reach * gust * wind;
		VERTEX.y += sin(TIME * 5.1 + w.x * 7.0 + w.z * 9.0) * 0.012 * reach * wind;
	}
	if (breathe > 0.0) {
		float chest = smoothstep(0.7, 1.15, VERTEX.y) * (1.0 - smoothstep(1.45, 1.75, VERTEX.y));
		float b = sin(TIME * 1.85 + MODEL_MATRIX[3].x * 3.0);
		VERTEX += NORMAL * b * 0.007 * chest * breathe;
		VERTEX.x += sin(TIME * 0.7 + MODEL_MATRIX[3].z) * 0.012 * smoothstep(0.6, 1.7, VERTEX.y) * breathe;
	}
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wn = normalize(mat3(MODEL_MATRIX) * NORMAL);
}

// hauteur, teinte et rugosité de la matière au point q
void surface(int m, vec3 q, vec3 n, out float h, out float tone, out float rough, out float metal, out float cavity) {
	vec3 an = abs(n);
	vec2 uv = an.y > 0.6 ? q.xz : (an.x > an.z ? q.zy : q.xy);
	h = 0.0; tone = 0.92 + 0.16 * fbm(q * 3.0); rough = 0.72; metal = 0.0; cavity = 1.0;
	if (m == 1) {
		vec2 g = an.y > 0.6 ? q.xz : vec2(q.x + q.z, q.y);
		float grain = noise(vec3(g.x * 2.0, g.y * 28.0, 1.0));
		float fine = noise(vec3(g.x * 9.0, g.y * 90.0, 3.0));
		tone = 0.76 + 0.32 * grain + 0.16 * fine;
		h = grain * 0.0016 + fine * 0.0007;
		if (an.y > 0.6 && q.y < 0.06) {
			float plank = floor(q.x * 3.3);
			float gap = joint(q.x * 3.3, 0.035);
			tone *= (0.55 + 0.45 * gap) * (0.82 + 0.36 * hash(vec3(plank, floor(q.z * 0.7 + hash(vec3(plank)) * 3.0), 2.0)));
			h += gap * 0.006; cavity = 0.45 + 0.55 * gap;
		}
		rough = 0.5 + 0.35 * noise(q * 4.0);
	} else if (m == 2) {
		vec2 g = uv * vec2(1.6, 2.4); g.x += 0.5 * mod(floor(g.y), 2.0);
		float gap = joint(g.x, 0.06) * joint(g.y, 0.085);
		float rock = fbm(q * 9.0);
		tone = (0.52 + 0.48 * gap) * (0.76 + 0.32 * hash(vec3(floor(g), 4.0)) + 0.34 * (rock - 0.5));
		h = gap * 0.014 + rock * 0.008 + noise(q * 34.0) * 0.0018;
		rough = 0.6 + 0.3 * noise(q * 5.0); cavity = 0.4 + 0.6 * gap;
	} else if (m == 3) {
		tone = 0.9 + 0.2 * fbm(q * 1.7) + 0.08 * noise(q * 45.0) - 0.2 * smoothstep(0.55, 0.8, fbm(q * 0.7)) * smoothstep(1.3, 0.0, q.y);
		h = fbm(q * 14.0) * 0.003 + noise(q * 60.0) * 0.0012;
		rough = 0.86; cavity = mix(0.7, 1.0, smoothstep(0.0, 0.5, q.y));
	} else if (m == 4) {
		vec2 g = uv * 2.0;
		float gap = joint(g.x, 0.022) * joint(g.y, 0.022);
		tone = (0.55 + 0.45 * gap) * (0.92 + 0.14 * hash(vec3(floor(g), 5.0)) + 0.12 * (fbm(q * 5.0) - 0.5));
		h = gap * 0.004 + fbm(q * 3.0) * 0.001;
		rough = mix(0.85, 0.12 + 0.3 * smoothstep(0.4, 0.75, fbm(q * 1.3)), gap); cavity = 0.6 + 0.4 * gap;
	} else if (m == 5) {
		float pool = smoothstep(0.45, 0.62, fbm(q * 0.55));
		float grit = noise(q * 38.0);
		tone = 0.78 + 0.5 * grit * (1.0 - pool * 0.85) - 0.3 * pool;
		h = (grit * 0.004 + noise(q * 13.0) * 0.004) * (1.0 - pool);
		rough = mix(0.62, 0.14, pool);
	} else if (m == 6) {
		tone = 0.6 + 0.8 * fbm(q * 6.0) + 0.3 * (noise(q * 40.0) - 0.5);
		h = fbm(q * 7.0) * 0.022 + noise(q * 40.0) * 0.004; rough = 0.95; cavity = 0.55 + 0.6 * fbm(q * 7.0);
	} else if (m == 7) {
		float brush = noise(vec3(uv.x * 3.0, uv.y * 60.0, 2.0));
		tone = 0.92 + 0.16 * brush; h = brush * 0.0003; rough = 0.24 + 0.3 * noise(q * 6.0); metal = 0.75;
	} else if (m == 8 || (m >= 12 && m <= 14)) {
		float weave = sin((op.x + op.y * 1.3 + op.z) * 640.0) * clamp(1.0 - fwidth(op.y) * 260.0, 0.0, 1.0);
		float fold = noise(vec3(op.x * 11.0, op.y * 34.0, op.z * 11.0));
		tone = 0.85 + 0.2 * fold + 0.12 * weave + 0.1 * (noise(op * 140.0) - 0.5);
		h = fold * 0.004 + weave * 0.00025; rough = 0.92;
	} else if (m == 9 || m == 15 || m == 17) {
		tone = 0.96 + 0.08 * fbm(op * 55.0); h = noise(op * 260.0) * 0.00025; rough = 0.55;
	} else if (m == 16) {
		float strand = noise(vec3(op.x * 120.0, op.y * 13.0, op.z * 120.0));
		tone = 0.62 + 0.7 * strand; h = strand * 0.002; rough = 0.45;
	} else if (m == 18) {
		tone = 0.75 + 0.55 * fbm(q * 11.0); h = noise(q * 22.0) * 0.01; rough = 0.8;
	} else {
		h = fbm(q * 18.0) * 0.0012; rough = 0.55 + 0.3 * noise(q * 3.0);
	}
}

void fragment() {
	int m = int(mat + 0.5);
	vec3 c = COLOR.rgb;
	if (m == 0) {
		if (floor_material > 0 && wn.y > 0.9 && abs(wp.y) < 0.06) m = floor_material;
		else if (c.r > c.g * 1.18 && c.g > c.b * 1.05 && c.r > 0.2 && c.r < 0.72 && c.g < 0.48) m = 1;
	}
	if (m == 15 || m == 17) {
		// visage : pommettes, nez, orbites, bouche et barbe naissante
		vec3 q = vec3(abs(op.x), op.y, op.z);
		vec3 k1 = q - vec3(0.1, -0.045, 0.12), k2 = q - vec3(0.0, -0.035, 0.2), k3 = q - vec3(0.066, 0.035, 0.155);
		c *= mix(vec3(1.0), vec3(1.05, 0.84, 0.82), clamp(exp(-dot(k1, k1) * 520.0) * 0.75 + exp(-dot(k2, k2) * 1400.0) * 0.7, 0.0, 1.0));
		c *= mix(vec3(1.0), vec3(0.8, 0.74, 0.76), exp(-dot(k3, k3) * 900.0) * 0.8);
		c *= 1.0 - 0.14 * exp(-pow((op.y + 0.066) * 75.0, 2.0)) * smoothstep(0.05, 0.0, q.x - 0.012);
		if (m == 17) c *= mix(vec3(1.0), vec3(0.66, 0.69, 0.76), smoothstep(-0.055, -0.11, op.y) * smoothstep(-0.02, 0.07, op.z) * (0.45 + 0.55 * noise(op * 420.0)));
	}
	float h, tone, rough, metal, cavity;
	surface(m, wp, wn, h, tone, rough, metal, cavity);
	c = clamp(c * tone, 0.0, 1.0);
	ALBEDO = pow(c, vec3(2.2));
	ROUGHNESS = rough;
	METALLIC = metal;
	SPECULAR = 0.45;
	AO = clamp(cavity, 0.0, 1.0);
	AO_LIGHT_AFFECT = 0.55;

	// carte de relief : la normale suit les dérivées de la hauteur à l'écran
	vec3 dpx = dFdx(VERTEX), dpy = dFdy(VERTEX);
	float dhx = dFdx(h), dhy = dFdy(h);
	vec3 r1 = cross(dpy, NORMAL), r2 = cross(NORMAL, dpx);
	float det = dot(dpx, r1);
	vec3 grad = sign(det) * (dhx * r1 + dhy * r2);
	float fade = clamp(1.0 - length(VERTEX) / 30.0, 0.0, 1.0);
	NORMAL = normalize(abs(det) * NORMAL - grad * fade * 1.6);

	// lumière à travers les feuilles, les étoffes et la peau
	if (m == 18) BACKLIGHT = ALBEDO * 2.2;
	else if (m == 8 || (m >= 12 && m <= 14)) BACKLIGHT = ALBEDO * 0.25;
	else if (m == 9 || m == 15) BACKLIGHT = vec3(0.16, 0.04, 0.02);

	// la caméra du reflet (elle ne voit pas la couche 2) ne doit rien montrer sous le miroir
	if ((CAMERA_VISIBLE_LAYERS & uint(2)) == uint(0) && wp.y < mirror_plane + 0.03) discard;
}

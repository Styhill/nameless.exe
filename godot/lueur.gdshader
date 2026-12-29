// Surfaces qui éclairent d'elles-mêmes (lampes, vitres, écrans) : valeurs au-delà de 1 pour le halo.
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float mirror_plane = -100.0;
varying float height;

void vertex() { height = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y; COLOR = vec4(CUSTOM0.rgb, 1.0); }

void fragment() {
	if ((CAMERA_VISIBLE_LAYERS & uint(2)) == uint(0) && height < mirror_plane + 0.03) discard;
	vec3 c = pow(COLOR.rgb, vec3(2.2));
	float lum = dot(c, vec3(0.3, 0.59, 0.11));
	ALBEDO = c * (0.85 + 0.85 * smoothstep(0.45, 0.95, lum));
}

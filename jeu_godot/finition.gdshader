// Étourdissement, éclair et, au choix, le style dessiné.
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_linear;
uniform float daze = 0.0;
uniform float flash = 0.0;
uniform float drawn = 0.0;

void fragment() {
	vec2 q = SCREEN_UV + vec2(sin(SCREEN_UV.y * 9.0 + TIME * 2.0), cos(SCREEN_UV.x * 7.0 + TIME * 1.7)) * 0.006 * daze;
	vec3 c = texture(screen, q).rgb;
	if (daze > 0.01) {
		vec2 o = vec2(0.012 * daze * (1.0 + 0.5 * sin(TIME * 1.3)), 0.004 * daze);
		c = (c + texture(screen, q + o).rgb + texture(screen, q - o).rgb + texture(screen, q + o.yx).rgb) / 4.0;
		c *= 1.0 - dot(SCREEN_UV - 0.5, SCREEN_UV - 0.5) * daze * 1.6;
	}
	if (drawn > 0.5) {
		vec2 t = SCREEN_PIXEL_SIZE * 1.3;
		float l = dot(texture(screen, q - vec2(t.x, 0.0)).rgb - texture(screen, q + vec2(t.x, 0.0)).rgb, vec3(0.33));
		float v = dot(texture(screen, q - vec2(0.0, t.y)).rgb - texture(screen, q + vec2(0.0, t.y)).rgb, vec3(0.33));
		c = floor(pow(c, vec3(0.6)) * 8.0 + 0.5) / 8.0;
		c = pow(c, vec3(1.0 / 0.6)) * (1.0 - smoothstep(0.05, 0.16, abs(l) + abs(v)) * 0.85);
	}
	COLOR = vec4(c + vec3(flash), 1.0);
}

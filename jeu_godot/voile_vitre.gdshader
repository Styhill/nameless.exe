// Vitres et écrans transparents.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;

varying vec4 tone;

void vertex() { tone = vec4(CUSTOM0.rgb, CUSTOM1.a); }

void fragment() {
	ALBEDO = pow(tone.rgb, vec3(2.2));
	ALPHA = tone.a;
}

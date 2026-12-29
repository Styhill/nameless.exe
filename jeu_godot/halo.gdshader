// Halos, faisceaux, embruns : de la lumière ajoutée.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, fog_disabled;

varying vec4 tone;

void vertex() { tone = vec4(CUSTOM0.rgb, CUSTOM1.a); }

void fragment() {
	// le jeu d'origine ajoutait ces couleurs telles quelles à l'écran : en lumière linéaire il faut adoucir
	ALBEDO = pow(clamp(tone.rgb, 0.0, 1.0), vec3(2.2)) * 0.8;
	ALPHA = pow(clamp(tone.a, 0.0, 1.0), 1.7);
}

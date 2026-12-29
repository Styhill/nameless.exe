// Papiers, écrans et photos : une image posée dans le décor.
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform sampler2D tex : source_color, filter_linear;

varying vec4 tone;

void vertex() { tone = vec4(CUSTOM0.rgb, CUSTOM1.a); }

void fragment() {
	vec4 t = texture(tex, UV);
	if (t.a * tone.a < 0.5) discard;
	ALBEDO = t.rgb * pow(tone.rgb, vec3(2.2));
}

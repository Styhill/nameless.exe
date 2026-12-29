// Oiseaux au loin : deux ailes qui battent, puis planent.
shader_type spatial;
render_mode unshaded, cull_disabled;

void vertex() {
	float phase = float(INSTANCE_ID) * 1.7;
	float glide = smoothstep(-0.2, 0.4, sin(TIME * 0.6 + phase));
	float flap = sin(TIME * 8.0 + phase) * glide + 0.15 * (1.0 - glide);
	VERTEX.y += abs(VERTEX.x) * flap * 0.55;
}

void fragment() {
	ALBEDO = vec3(0.012, 0.012, 0.022);
}

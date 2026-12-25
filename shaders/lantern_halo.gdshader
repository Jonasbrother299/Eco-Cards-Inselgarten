shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled;

uniform float brightness=1.;

void vertex() {
	vec3 at = (VIEW_MATRIX * MODEL_MATRIX[3]).xyz;
	POSITION = PROJECTION_MATRIX * vec4(at + VERTEX + vec3(0.,0.,.27),1.);
}

void fragment() {
	vec2 q = UV*2.-1.;
	float glow = max(0.,1.-length(q));
	ALBEDO = vec3(1.,.52,.087);
	ALPHA = glow*glow*.32*brightness;
}

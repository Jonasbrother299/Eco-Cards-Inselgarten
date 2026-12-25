shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, skip_vertex_transform;

uniform vec3 tint : source_color;
uniform float energy = 5.0;
uniform float subject_depth = 0.0;
varying float intensity;

void vertex() {
	// Face the lens. Fade the entire sprite as its centre approaches the
	// subject, so even a mote just in front of the camera cannot fill it.
	vec3 centre = (VIEW_MATRIX * MODEL_MATRIX[3]).xyz;
	float scale = length(MODEL_MATRIX[0].xyz);
	float fade = smoothstep(subject_depth + 0.25, subject_depth + 2.0, -centre.z);
	intensity = fade * mix(0.35, 1.0, smoothstep(0.94, 1.12, scale));
	VERTEX = centre + vec3(VERTEX.xy * (scale * fade), 0.0);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r2 = dot(p, p);
	float centre = 1.0 - smoothstep(0.002, 0.036, r2);
	float halo = exp2(-9.0 * r2) * (1.0 - smoothstep(0.62, 1.0, r2));
	ALBEDO = tint * (1.0 + energy) + vec3(0.18, 0.28, 0.05) * centre;
	ALPHA = (0.84 * centre + 0.16 * halo) * intensity;
}

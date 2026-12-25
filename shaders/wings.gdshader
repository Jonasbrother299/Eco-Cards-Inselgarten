shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap;

uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
uniform bool distant = false;
varying vec3 pigment;

void vertex() {
	pigment = pow(COLOR.rgb, vec3(2.2));
}

void fragment() {
	float shimmer = 1.0;
	if (!distant) {
		float scale = texture(brush, UV * vec2(3.9,1.9)).r;
		shimmer = 0.87 + scale * 0.22;
	}
	ALBEDO = pigment * 0.39 * shimmer;
	EMISSION = pigment * mix(0.13,0.44,smoothstep(0.25,0.64,COLOR.a));
	ROUGHNESS = 0.88;
}

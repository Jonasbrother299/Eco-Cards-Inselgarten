shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap;

uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
varying vec3 pigment;
varying vec3 local_point;

void vertex() {
	pigment = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	local_point = VERTEX;
}

void fragment() {
	vec2 grain = (local_point.xz + local_point.xy * vec2(0.3, 0.4));
	float moss = smoothstep(0.70, 1.15, pigment.g / max(pigment.r, 0.001));
	float lichen = texture(brush, grain * 0.32).r;
	float striae = texture(brush, UV * vec2(3.2, 0.54) + 0.031 * lichen).r;
	float speck = texture(brush, grain * 2.7 + 0.04 * striae).r;
	float wood = smoothstep(0.33, 0.71, striae) * 0.30 + lichen * 0.68;
	float leaves = smoothstep(0.36, 0.82, speck) * 0.48 + lichen * 0.55;
	vec3 earth = pigment * (0.64 + mix(wood, leaves, moss) * 0.81);
	ALBEDO = mix(earth, earth * vec3(1.11, 1.17, 0.94), lichen * moss);
	ROUGHNESS = 0.95;
}

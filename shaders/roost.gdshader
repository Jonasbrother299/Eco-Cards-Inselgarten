shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap;

uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
varying vec3 pigment;
varying vec3 pattern;

void vertex() {
	pigment = pow(COLOR.rgb, vec3(2.2));
	pattern = VERTEX;
	if (COLOR.g > COLOR.r && COLOR.g > COLOR.b) {
		VERTEX.xz += vec2(0.016, 0.011) * sin(1.93 * TIME + dot(pattern, vec3(3.3,1.3,1.1)));
	}
}

void fragment() {
	vec3 base = pigment;
	if (COLOR.g < COLOR.r && COLOR.b > 0.36) {
		// Dark slits break up the pale paper bark across its grain.
		vec2 grain = vec2(pattern.x, pattern.y + 0.71 * pattern.z);
		float broad = texture(brush, grain * vec2(0.52, 0.83)).r;
		float slit = texture(brush, grain * vec2(3.8, 0.68) + broad * 0.044).r;
		float ink = smoothstep(0.68, 0.83, slit);
		base = mix(base * (0.72 + broad * 0.42), vec3(0.12,0.08,0.064), ink);
	}
	ALBEDO = base * 0.49;
	EMISSION = base * 0.094;
	ROUGHNESS = 0.94;
}

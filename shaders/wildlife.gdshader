shader_type spatial;
render_mode specular_disabled, diffuse_lambert_wrap;

// Vertex colours carry the painted markings. Their alpha tags fur, enamel,
// catchlights or ink. The two strokes follow the coat even when it bends.
uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
uniform bool distant = false;
uniform float shelter : hint_range(0.0, 1.0) = 0.0;
varying vec3 pigment;

void vertex() {
	pigment = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
}

void fragment() {
	vec3 base = pigment;
	vec3 fill = base * vec3(0.14, 0.12, 0.12);
	if (COLOR.a > 0.9) {
		float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
		if (!distant) {
			float tuft = texture(brush, UV * vec2(3.0, 0.83)).r;
			float silk = texture(brush, UV * vec2(11.0, 1.65) + tuft * 0.08).r;
			base *= 0.81 + tuft * 0.22 + silk * 0.16;
		}
		fill += rim * (base * vec3(0.35, 0.24, 0.16) + vec3(0.034, 0.016, 0.008));
	} else if (COLOR.a > 0.4) {
		fill = base * 0.9;
	} else {
		fill *= 0.6;
	}
	vec3 light = mix(vec3(1.0), vec3(0.17, 0.16, 0.22), shelter);
	ALBEDO = base * vec3(0.56, 0.55, 0.57) * light;
	EMISSION = fill * (COLOR.a > 0.4 && COLOR.a < 0.9 ? mix(light, vec3(1.0), 0.49) : light);
	ROUGHNESS = 0.94;
}

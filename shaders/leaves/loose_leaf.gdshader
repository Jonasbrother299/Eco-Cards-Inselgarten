shader_type spatial;
render_mode cull_disabled, shadows_disabled, specular_disabled;

global uniform vec4 mill_season;
uniform sampler2D leaf : source_color, filter_linear_mipmap, repeat_disable;
uniform vec3 foliage : source_color = vec3(.55, .74, .24);

// A leaf close enough to hide a large part of a photograph should disappear
// gradually. Its normal lighting and the landing fade still come from the tree.
varying float opacity;
varying vec3 pigment;

void vertex() {
	float depth = -(MODELVIEW_MATRIX * vec4(VERTEX, 1.)).z;
	float clear = smoothstep(.93, 2.38, depth);
	opacity = clear * COLOR.a * (1. - mill_season.w);
	vec3 spring = mix(foliage, vec3(.38, .59, .13), .35);
	vec3 autumn = mix(vec3(.86, .12, .018), vec3(.99, .52, .03), foliage.r);
	pigment = COLOR.rgb * mix(mix(foliage, spring, mill_season.x), autumn, mill_season.z);
}

void fragment() {
	vec4 vein = texture(leaf, UV);
	ALBEDO = vein.rgb * pigment;
	ALPHA = vein.a * opacity;
}

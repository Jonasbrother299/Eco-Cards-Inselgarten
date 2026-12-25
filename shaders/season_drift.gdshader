shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
global uniform vec4 mill_season;
global uniform float garden_clock;
uniform bool garden=false;

varying vec3 pigment;
varying float strength;

void vertex() {
	// Stable start positions and independent phases; no per-frame CPU uploads.
	vec4 seed = INSTANCE_CUSTOM;
	float t = (garden?garden_clock:TIME) * (.62 + .61*seed.w);
	float spin = seed.x*6.283 + sin(t*.987 + seed.y*6.283)*1.44;
	float fall = fract(seed.y + t * dot(mill_season,vec4(.051,-.03,.099,.111)));
	float y = 9.*(1.-fall);
	float wind = .41 + mill_season.z*.57;
	vec3 gust = vec3(wind*(sin(1.59*t+seed.z*31.)+fall*2.7),y,.53*sin(1.856*t+spin));
	vec3 centre = (MODELVIEW_MATRIX * vec4(gust,1.)).xyz;
	vec2 p = mat2(vec2(cos(spin),sin(spin)),vec2(-sin(spin),cos(spin))) * VERTEX.xy;
	float fade = smoothstep(0.,.04,fall)*(1.-smoothstep(.825,1.,fall));
	float width = dot(mill_season,vec4(.096,.037,.155,.076))*(.55+.81*seed.z);
	float flip = .48 + .52*abs(sin(t*2.529+seed.y*63.));
	p.y *= mix(flip,1.,mill_season.w+mill_season.y);
	MODELVIEW_MATRIX = mat4(vec4(1.,0.,0.,0.),vec4(0.,1.,0.,0.),vec4(0.,0.,1.,0.),vec4(centre,1.));
	VERTEX = vec3(p,0.) * width;
	strength = fade * smoothstep(1.43,3.83,-centre.z);
	pigment = mill_season.x * mix(vec3(1.,.51,.49),vec3(1.,.95,.79),seed.w)
		+ mill_season.y * vec3(1.,.85,.29)
		+ mill_season.z * mix(vec3(.83,.063,.017),vec3(1.,.52,.012),seed.x)
		+ mill_season.w * vec3(.89,.97,1.);
}

void fragment() {
	vec2 p = UV-.5;
	float flake = 1.-smoothstep(.24,.48,length(p));
	float leaf = 1.-smoothstep(.33,.51,abs(p.x)*1.41+abs(p.y)*.87);
	float shape = mix(leaf,flake,mill_season.y+mill_season.w);
	ALBEDO = pigment;
	ALPHA = strength*shape;
}

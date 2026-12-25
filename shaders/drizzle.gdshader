shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
global uniform float garden_clock;
uniform float density=0.;
uniform float snow=0.;
uniform float night=0.;
varying vec3 tint;
varying float strength;
varying float impact;

void vertex() {
	vec4 seed=INSTANCE_CUSTOM;
	float t=garden_clock;
	float period=.811+.249*seed.x;
	float rain=fract(seed.y+t*period);
	float flake=fract(seed.y+t*.146*period);
	// A smooth change of season shifts the mix of fast and slow particles
	// independently. Interpolating a shared falling speed would teleport
	// every drop as soon as the global clock is large.
	float white=smoothstep(seed.z*.884,seed.z*.884+.116,snow);
	float fall=mix(rain,flake,white);
	float splash=clamp((fall-.913)/.087,0.,1.);
	float gust=sin(t*1.52+seed.x*27.);
	float h=10.6*(1.-min(1.,fall/.913));
	vec3 drift=vec3(.195*fall*10.+white*.81*gust,h+.124,white*.539*sin(t*1.671+seed.z*16.));
	vec3 p=(MODELVIEW_MATRIX*vec4(drift,1.)).xyz;
	float distance_fade=smoothstep(.57,2.127,-p.z)*(1.-smoothstep(27.,49.,-p.z));
	float light=mix(.69,1.,seed.w);
	strength=density*distance_fade*smoothstep(.0,.038,fall)*light;
	tint=mix(vec3(.576,.878,.973),vec3(.988,.996,1.),white);
	tint*=1.-night*.387;
	impact=0.;
	if (splash>.0) {
		// The same quad becomes a widening circle on the horizontal plane.
		vec3 ground=vec3(VERTEX.x,0.,VERTEX.y)*(.053+.192*splash);
		p+=mat3(VIEW_MATRIX)*ground;
		strength*=(1.-splash)*(1.-white)*.461;
		impact=1.;
	} else {
		vec3 along=mat3(VIEW_MATRIX)*vec3(-.174,1.,0.);
		vec2 up=normalize(along.xy+vec2(.0001));
		vec2 across=vec2(up.y,-up.x);
		float width=mix(.025,.064,white)*(.718+.541*seed.w);
		float length_y=mix(.225+.111*seed.x,width,white);
		p.xy+=up*(VERTEX.y*length_y)+across*(VERTEX.x*width);
		strength*=mix(.461,.927,white);
	}
	MODELVIEW_MATRIX=mat4(1.);
	VERTEX=p;
}

void fragment() {
	float r=length(UV-.5);
	float body=1.-smoothstep(.214,.51,r);
	float ring=1.-smoothstep(.024,.092,abs(r-.389));
	ALBEDO=tint;
	ALPHA=strength*mix(body,ring,impact);
}

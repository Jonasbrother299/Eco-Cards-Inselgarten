shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;

// Local coordinates follow the direction of travel. The ripples are
// confined to a tiny patch around each bird and use the pose clock.
instance uniform vec3 current = vec3(0.0);
varying vec2 p;
void vertex() {
	p = VERTEX.xz - vec2(0.0,0.51);
}

float ribbon(float distance, float width) {
	return 1.0 - smoothstep(width*0.36,width+max(0.002,fwidth(distance)),abs(distance));
}

void fragment() {
	float t = current.x;
	float swim = current.y;
	float dip = current.z;
	float wave = sin(17.0 * p.y + t*3.4) * sin(p.x*23.0-t*2.7);
	float around = length(p*vec2(1.0,0.574)) + wave*.009;
	float shade = 1.0 - smoothstep(.266,.424,around);
	float bow = ribbon(around-.369,.013) * smoothstep(-.52,.23,p.y);
	float ring = ribbon(around-.531+.029*sin(4.0*t+3.0*p.x),.008);
	float trail = ribbon(abs(p.x) - (.378-p.y*.315+.023*wave),.015);
	float glint = smoothstep(-.4,.51,sin(11.0*p.y+p.x*5.0+t*3.1)+.46*wave);
	float stern = (1.0-smoothstep(-.25,.04,p.y)) * smoothstep(-2.01,-.52,p.y);
	float d = length(p-vec2(0.0,.786))+.011*wave;
	float drink = ribbon(d-(.11+.31*fract(t*2.4)),.014)*dip;
	float foam = bow*(.41+.26*wave)+ring*(.086+.213*glint)*(1.0-swim*.65)
		+trail*swim*stern*(.16+.397*glint) + drink*.71;
	ALBEDO = mix(vec3(.006,.068,.064),vec3(.62,.931,.776),smoothstep(.038,.39,foam));
	ALPHA = clamp(shade*.54+foam,0.0,.84);
}

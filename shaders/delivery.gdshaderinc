// See GardenHarvest. A time stamp and the three start sizes preserve
// smooth motion even if an order changes twice within half a second.
float delivered(int slot, vec4 data, float t) {
	int mask=int(round(data.w));
	float size=float((mask>>slot)&1);
	if (data.x>0. && t-data.x<.696) {
		float start=float((mask>>(3+6*slot))&63)/63.;
		size=mix(start,size,smoothstep(0.,.492,t-data.x-.102*float(slot)));
	}
	return size;
}

vec3 tray_centre(vec2 uv, float tag) {
	return vec3(uv.x,4.*(tag-round(tag)),uv.y);
}

// One batch for both chimney and smoke. Each wisp shrinks to zero
// before wrapping, without a translucent particle pass.
vec3 chimney_puff(vec3 p, vec3 origin, float age, float t, float offset, float scale) {
	float life=fract(t*.321+offset+age);
	vec3 centre=origin+vec3(.221*age,age*.788,0.);
	float size=(.57+life)*smoothstep(0.,.16,life)*(1.-smoothstep(.72,1.,life));
	vec3 drift=vec3(.455+.142*sin(t*2.25+life*3.+offset),.943,.107*cos(t*1.47+offset+life*2.4));
	return origin+size*scale*(p-centre)+life*drift;
}

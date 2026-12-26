// The same swept path bends the meadow and individual rooted plants.
// Centre and direction are in world XZ, so a rotated tile or brush does
// not change the direction of the impulse. Both vectors are zero at rest.
global uniform vec4 garden_foot;
global uniform vec4 garden_wake;

vec3 footfall(vec2 offset) {
	float along=clamp(dot(offset,garden_wake.zw),0.,1.);
	vec2 away=offset-along*garden_wake.xy;
	float pressure=(1.-smoothstep(.013,.757,dot(away,away)))*garden_foot.z*(1.-.91*along*along);
	// A passing stem leans both outwards and slightly forward. The soft
	// centre removes any sudden flip when directly crossing the root.
	vec2 push=away-.255*garden_wake.xy;
	return vec3(push*inversesqrt(dot(push,push)+.039)*pressure*garden_foot.w,pressure);
}

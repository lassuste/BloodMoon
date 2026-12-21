shader_type canvas_item;
render_mode unshaded;
uniform vec2 border;
varying vec2 world;

void vertex() {
	world = VERTEX;
}

float hash21(vec2 p) {
	vec3 v = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
	v += dot(v, v.yzx + 33.33);
	return fract((v.x + v.y) * v.z);
}

float noise_at(vec2 p) {
	vec2 i = floor(p);
	vec2 f = smoothstep(vec2(0.0), vec2(1.0), fract(p));
	return mix(mix(hash21(i), hash21(i+vec2(1,0)), f.x),
		mix(hash21(i+vec2(0,1)), hash21(i+vec2(1,1)), f.x), f.y);
}

void fragment() {
	vec2 p = floor(world/3.0)*3.0;
	vec2 outer = abs(p) - border;
	float shore = max(outer.x, outer.y);
	vec2 drift = vec2(0.18,-0.1)*TIME;
	float swell = noise_at(p/79.0 + drift);
	float small = noise_at(p/18.0 - drift);
	float rock = noise_at(p/36.0 + swell - drift*0.42);
	float heat = abs(rock*0.72 + small*0.18 + swell*0.1 - 0.5);
	vec3 rgb = vec3(0.24,0.065,0.12);
	if (heat<0.24) rgb = vec3(0.43,0.071,0.11);
	if (heat<0.16) rgb = vec3(0.68,0.09,0.08);
	if (heat<0.105) rgb = vec3(0.90,0.18,0.065);
	if (heat<0.052) rgb = vec3(1.0,0.39,0.08);
	if (heat<0.022) rgb = vec3(1.0,0.67,0.16);
	// A bubble swells, bursts into a ring and throws droplets along short arcs.
	vec2 cell = floor(p/108.0);
	float seed = hash21(cell);
	float t = fract(TIME*(0.27+seed*0.23)+seed*13.0);
	vec2 q = mod(p,108.0)-54.0 + (vec2(seed,hash21(cell+1.0))-0.5)*22.0;
	float radius = (8.0+seed*8.0);
	if (t<0.47) {
		float r = radius*t/0.47;
		if (length(q)<r) {
			rgb = length(q)<r-3.0?vec3(0.99,0.34,0.06):vec3(1.0,0.72,0.16);
			if (length(q+vec2(0.3,0.45)*r)<r*0.25) rgb = vec3(1.0,0.95,0.58);
		}
	} else if (t<0.83) {
		float a = (t-0.47)/0.36;
		if (abs(length(q*vec2(1.0,1.55))-radius-20.0*a)<3.0*(1.0-a))
			rgb = vec3(1.0,0.73,0.17);
		for (int i=-1; i<=1; i++) {
			vec2 drop = vec2(float(i)*(5.0+25.0*a),-4.0*a*(1.0-a)*(34.0-abs(float(i))*12.0));
			if (length(q-drop)<4.4-2.0*a) rgb=vec3(1.0,0.92,0.51);
		}
	}
	// A solid shelf keeps the hero silhouette readable at the walkable limit.
	float rim = shore - 32.0 - noise_at(p/21.0)*21.0;
	if (rim<9.0) rgb = vec3(1.0,0.54,0.1);
	if (rim<5.0) rgb = vec3(0.65,0.15,0.11);
	if (rim<2.0) {
		float seam = noise_at(p/23.0) + 0.18*noise_at(p/8.0);
		rgb = seam < 0.42 ? vec3(0.11,0.07,0.13) : vec3(0.21,0.14,0.20);
		if (seam>0.72) rgb=vec3(0.31,0.22,0.27);
		if (rim>-7.0) rgb+=vec3(0.20,0.025,0.005);
	}
	COLOR=vec4(rgb*mix(1.0,0.52,smoothstep(20.0,470.0,shore)),1.0);
}

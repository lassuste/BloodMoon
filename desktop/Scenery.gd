extends RefCounted

# A group starts with a landmark. Satellites come from the same habitat.
const TRAINING=[
	["tent","barrels","cart","hay"],["dummy","rack","shield","anvil"],
	["fir","rock","fir","hay"],["anvil","cart","rack","barrels"],
	["shield","dummy","rack","dummy"],["fir","fir","rock"]]
const HABITATS=[
	[["oak","fir","briar","hive"],["shrine","log","caps","briar"],["fir","log","oak","caps"]],
	[["hut","reed","lamp","pond"],["snag","glowcap","willow","reed"],["willow","glowcap","pond","lamp"]],
	[["mine","cart_ore","crane","ore"],["kiln","rock","amber","cart_ore"],["amethyst","ore","rock","amber"],
	 ["rock","ore","rock","snag"],["ore","log","briar","rock"]],
	[["arch","column","ruin","fountain"],["altar","grave","ruin","column"],["library","ruin","grave","fountain"],
	 ["ruin","briar","caps","snag"],["column","oak","rock","log"]]]
const NAMES=["rack","barrels","cart","tent","anvil","hay","shield",
	"oak","caps","log","hive","briar","shrine","reed","glowcap","pond","snag","hut","lamp",
	"amethyst","cart_ore","mine","crane","amber","kiln","arch","grave","fountain","column","altar","library"]

static func generate(seed_value:int, farm:bool, extent:Vector2):
	var rng=RandomNumberGenerator.new()
	rng.seed=seed_value
	var occupied={}
	var placements={}
	var result=[]
	for i in (62 if farm else 625):
		var center=Vector2(rng.randf_range(-extent.x,extent.x),rng.randf_range(-extent.y,extent.y))
		var biome=int(center.x+rng.randf_range(-160,160)>0)+2*int(center.y+rng.randf_range(-160,160)>0)
		var groups=TRAINING if farm else HABITATS[biome]
		var group=groups[rng.randi_range(0,groups.size()-1)]
		var angle=rng.randf()*TAU
		for j in rng.randi_range(2,5):
			angle+=rng.randf_range(1.0,2.4)
			var pos=(center+Vector2.from_angle(angle)*(rng.randf_range(78,168) if j else 0)).round()
			if absf(pos.x)>extent.x-36 or absf(pos.y)>extent.y-26: continue
			if farm and (absf(pos.x-135*cos(pos.y/720))<83 or absf(pos.y-105*sin(pos.x/520))<80): continue
			var name=group[j] if j<group.size() else group[rng.randi_range(1,group.size()-1)]
			var natural=name in ["rock","fir","oak","briar","caps","reed","ore","willow","glowcap","grave"]
			if not natural:
				var radius=290 if farm else 415
				if not placements.has(name): placements[name]=[]
				if placements[name].any(func(p): return p.distance_squared_to(pos)<radius*radius): continue
			var cell=Vector2i((pos/84).floor())
			var free=true
			for dx in range(-1,2):
				for dy in range(-1,2):
					var near=cell+Vector2i(dx,dy)
					if occupied.has(near) and pos.distance_squared_to(occupied[near])<72*72:
						free=false
			if not free: continue
			occupied[cell]=pos
			if not natural: placements[name].append(pos)
			result.append([pos,name])
	result.sort_custom(func(a,b): return a[0].y<b[0].y)
	return result

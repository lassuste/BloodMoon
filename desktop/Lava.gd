extends Node2D

# The server samples the coast once. The shader, scenery and map use the
# same piecewise-linear profile as movement and monster placement.
var border := Vector2.ZERO
var visible_world := Rect2()
var signature := ""
var samples := PackedByteArray()
var outline: ImageTexture
var amplitude: float
var mist: ImageTexture
var rim_props: Array = []

func _init():
	z_index=-1
	material=ShaderMaterial.new()
	material.shader=preload("res://lava.gdshader")
	material.set_shader_parameter("cliffs",preload("res://assets/basalt.png"))
	material.set_shader_parameter("channels",preload("res://assets/lava_flow.png"))

func inset(side:int,t:float):
	var width=samples.size()/4
	var index=clampf(t,0.,1.)*(width-1)
	var i=mini(floori(index),width-2)
	var s=side*width+i
	return lerpf(samples[s],samples[s+1],index-i)*amplitude

func clearance(p:Vector2):
	var dx=border.x-absf(p.x)-inset(0 if p.x<0 else 1,.5+.5*p.y/border.y)
	var dy=border.y-absf(p.y)-inset(2 if p.y<0 else 3,.5+.5*p.x/border.x)
	return minf(dx,dy)

func configure(extent:Vector2,profile:String):
	if border==extent and profile==signature: return
	signature=profile
	border=extent
	var farm=border.x!=border.y
	amplitude=1. if farm else 1.8
	samples=Marshalls.base64_to_raw(profile)
	if samples.size()<8 or samples.size()%4: samples=PackedByteArray([0,0,0,0,0,0,0,0])
	var strip=Image.create_from_data(samples.size()/4,4,false,Image.FORMAT_R8,samples)
	var field=preload("res://assets/farm.png") if farm else preload("res://assets/wild_ground.png")
	material.set_shader_parameter("coast",ImageTexture.create_from_image(strip))
	material.set_shader_parameter("amplitude",amplitude)
	material.set_shader_parameter("border",border)
	material.set_shader_parameter("terrain",field)
	material.set_shader_parameter("field_size",Vector2(1440,1040) if farm else extent)
	# Paint the masked margins once. Both map views then crop this same texture.
	var size=Vector2i(1088,744) if farm else Vector2i(1024,1024)
	var mask=Image.create(size.x,size.y,false,Image.FORMAT_RGBA8)
	mask.fill(Color.TRANSPARENT)
	for side in 4:
		var vertical=side<2
		var length=size.y if vertical else size.x
		var depth=size.x if vertical else size.y
		for i in length:
			var width=roundi(inset(side,(i+.5)/length)*depth/(2.*(border.x if vertical else border.y)))
			var start=0 if side%2==0 else depth-width
			var edge=width if side%2==0 else start-1
			var rect=Rect2i(start,i,width,1) if vertical else Rect2i(i,start,1,width)
			if width>0: mask.fill_rect(rect,Color("#100b17"))
			if edge>=0 and edge<depth:
				mask.set_pixel(edge if vertical else i,i if vertical else edge,Color("#e99556"))
	outline=ImageTexture.create_from_image(mask)
	build_rim(farm)

# Generate once per coastline. Use a private seed so changes to decoration
# cannot affect combat, and returning through the gate preserves the layout.
func build_rim(farm:bool):
	rim_props.clear()
	var rng=RandomNumberGenerator.new()
	rng.seed=4179
	for side in 4:
		var normal=[Vector2.LEFT,Vector2.RIGHT,Vector2.UP,Vector2.DOWN][side]
		var tangent=Vector2.DOWN if side<2 else Vector2.RIGHT
		var span=border.dot(tangent)
		var distance=absf(border.dot(normal))
		var along=-span
		while along<span:
			var bank=normal*(distance-inset(side,.5+.5*along/span))+along*tangent
			along+=rng.randf_range(32,79)
			if clearance(bank)<-1: continue
			var row=0
			if not farm:
				row=1+int(bank.x>rng.randf_range(-120,120))+2*int(bank.y>rng.randf_range(-120,120))
			# Irregular ledges, local plants or ruins, loose stones and gravel.
			for layer in 4:
				if rng.randf()>[.53,.21,.33,.41][layer]: continue
				var depth=rng.randf_range([-4,-3,14,40][layer],[21,39,98,149][layer])
				var at=bank-normal*depth+tangent*rng.randf_range(-18,18)
				if farm and absf(at.x)<155 and at.y>675: continue
				var col=layer*4+rng.randi_range(0,3)
				var size=80.*rng.randf_range(1.45,2.28)
				rim_props.append([at,Rect2(col*80,row*80,80,80),size])
	rim_props.sort_custom(func(a,b): return a[0].y<b[0].y)

func follow(offset:Vector2,screen:Rect2,fog:ImageTexture):
	var view=Rect2(screen.position-offset,screen.size)
	var inner=border-Vector2.ONE*ceilf(190.*amplitude+190.)
	visible=not Rect2(-inner,inner*2).encloses(view)
	if not visible: return
	position=offset
	material.set_shader_parameter("camera",view.get_center().round())
	if mist!=fog:
		mist=fog
		material.set_shader_parameter("mist",fog)
	if view!=visible_world:
		visible_world=view
		queue_redraw()

func _draw():
	draw_rect(visible_world,Color.WHITE)

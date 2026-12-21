extends "res://Canvas.gd"

const EVENTS=preload("res://assets/events.png")
const FX_COLORS=["ffd982","ff793f","b9f272","ff6257","72cbff","bb89ff","63d6ff","fff5bc","b4fa52","ff5146"]
const HERO_COLORS=["6ef1d4","ff8349","ffe798","c480fa","7edafa","b0a8ff"]
const NIGHT=Color("#090612")
var light=radial_texture(false)
var darkness=radial_texture(true)
var fog_key := ""
var kick_time := 0.0
var fog_texture: ImageTexture
var previous_positions := {}
var received_at = 0.0
var aim_mouse := false
var panel_mouse := false
var tower_lids = {}

# Cached radial textures keep lighting independent of the sprite atlas.
func radial_texture(shadow):
	var gradient=Gradient.new()
	gradient.offsets=PackedFloat32Array([0.0,0.42,0.68,0.88,1.0])
	if shadow:
		gradient.colors=PackedColorArray([Color(NIGHT,0),Color(NIGHT,0),Color(NIGHT,0.05),Color(NIGHT,0.32),NIGHT])
	else:
		gradient.colors=PackedColorArray([Color.WHITE,Color(1,1,1,0.44),Color(1,1,1,0.15),Color(1,1,1,0.04),Color(1,1,1,0)])
	var texture=GradientTexture2D.new()
	texture.gradient=gradient
	texture.width=768 if shadow else 96
	texture.height=texture.width
	texture.fill=GradientTexture2D.FILL_RADIAL
	texture.fill_from=Vector2(0.5,0.5)
	texture.fill_to=Vector2(1,0.5)
	return texture

func glow(pos,radius,color,opacity):
	draw_texture_rect(light,Rect2(pos-Vector2.ONE*radius,Vector2.ONE*radius*2),false,Color(color,opacity))

func torch(pos):
	var pulse=sin(clock*7+pos.x)+0.4*sin(clock*12+pos.y)
	glow(pos,86+pulse*7,Color("#ff7128"),0.36+pulse*0.07)
	for j in 3:
		var step=fmod(clock*0.65+j*0.32+abs(pos.x),1.0)
		var ember=pos+Vector2(sin(j+clock*3)*6*step,-34*step)
		draw_rect(Rect2(ember,Vector2(2,3)),Color(GOLD,1-step))
	draw_rect(Rect2(pos-Vector2(3,5+pulse*2),Vector2(6,13+pulse*2)),Color("#fff6a6"))

func animate_lids(delta):
	chest_frame=move_toward(chest_frame,4 if player.vault else 0,delta*14)
	for t in state.towers:
		tower_lids[t.number]=move_toward(tower_lids.get(t.number,0),4 if t.opening else 0,delta*14)

func camera_position():
	if previous_positions.has(player.id):
		return previous_positions[player.id].lerp(here(),clampf((clock-received_at)/0.05,0,1))
	return here()

func manual():
	return panel_mouse if sheet!="" else aim_mouse

func update_fog():
	if player.room<=0 or player.explored==fog_key:
		return
	fog_key = player.explored
	var bits = Marshalls.base64_to_raw(fog_key)
	var image = Image.create(68,47,false,Image.FORMAT_RGBA8)
	image.fill(Color("#080611"))
	for n in 68*47:
		if bits[n>>3] & (1<<(n%8)):
			image.set_pixel(n%68,n/68,Color(NIGHT,0))
	# Smooth only the visual mask. Discovery stays server-authoritative.
	image.resize(544,376,Image.INTERPOLATE_BILINEAR)
	if fog_texture:
		fog_texture.update(image)
	else:
		fog_texture = ImageTexture.create_from_image(image)

func fog(area):
	if fog_texture:
		draw_texture_rect(fog_texture,area,false)

func region(pos):
	return int(pos.x>0)+2*int(pos.y>0)

func draw_flag(pos,owner):
	draw_line(pos,pos+Vector2.UP*58,GOLD,3)
	var flutter = sin(clock*4)*4
	var pts = PackedVector2Array([pos+Vector2(0,-58),pos+Vector2(42,-54+flutter),pos+Vector2(31,-44+flutter),pos+Vector2(42,-31+flutter),pos+Vector2(0,-36)])
	draw_colored_polygon(pts,flag_color(owner))
	caption(SIGNS[int(owner)] if owner>=0 else "◇",pos+Vector2(16,-39+flutter*0.4),PAPER,14)

func chest(pos,frame):
	draw_texture_rect_region(CHESTS,Rect2(pos-Vector2(48,60),Vector2(96,96)),Rect2(96*int(frame),0,96,96))

func terrain():
	if player.room<0:
		draw_texture(CAVE,Vector2(-450,-350))
		for side in [-1,1]:
			for y in [-169,145]: torch(Vector2(side*132,y))
			var open=side<0 or player.level>=3
			var door=Vector2(side*255,0)
			var color=MINT if open else GOLD
			if not open:
				for i in range(-3,4): draw_rect(Rect2(door+Vector2(i*10-2,-42),Vector2(5,61)),Color("#65516a"))
			glow(door,43+sin(clock*2)*4,color,0.22)
			caption("◇" if open else "×",door+Vector2(0,5),color,22)
		draw_flag(Vector2(-45,167),player.flag)
		chest(Vector2(16,150),chest_frame)
		caption("Полигон",Vector2(-255,72),GOLD,20)
		caption("Общий мир",Vector2(255,72),GOLD,20)
		caption("Личная зона",Vector2(-255,94),MINT,15)
		caption("PvPvE" if player.level>=3 else "Уровень %d / 3"%player.level,Vector2(255,94),MINT if player.level>=3 else GOLD,15)
		caption("Торговец",Vector2(0,-169),GOLD)
		caption("Личный сундук",Vector2(0,193),GOLD)
		return
	if player.room>0:
		draw_texture(FARM,Vector2(-1440,-1040))
		caption("На базу",Vector2(0,910),GOLD)
		return
	var origin = (here()/960).floor()
	for j in range(-1,2):
		for i in range(-1,2):
			var corner = (origin+Vector2(i,j))*960
			var tile=LAND[region(corner+Vector2(480,480))]
			# Vegetation is baked into the ground. Keep its vertical axis upright.
			var mirror=hash(Vector2i(corner))&1
			var extent=Vector2(-960 if mirror else 960,960)
			draw_texture_rect(tile,Rect2(corner,extent),false)
	for axis in [-1,1]:
		var edge=state.edge*axis
		draw_line(Vector2(edge,-state.edge),Vector2(edge,state.edge),BORDER,5)
		draw_line(Vector2(-state.edge,edge),Vector2(state.edge,edge),BORDER,5)
	var danger = clampf(1.0-here().length()/2600,0,1)
	draw_rect(Rect2(here()-MID,2*MID),Color(0.65,0.06,0.10,danger*0.22))
	for rock in state.rocks:
		var pos = xy(rock)
		var col = [0,4,2,3][region(pos)]
		draw_texture_rect_region(PROPS,Rect2(pos-Vector2(64,104),Vector2(128,128)),Rect2(col*128,(abs(int(pos.x))%6)*128,128,128))
	for base in state.bases:
		var pos = xy(base.at)
		draw_texture(GATE,pos-Vector2(120,120))
		draw_flag(pos+Vector2(0,-65),base.flag)
		caption("Убежище" if base.flag==player.flag else "Чужая база",pos+Vector2(0,68))
	for t in state.towers:
		draw_tower(t)
	if state.encounter and state.encounter.at:
		var pos = xy(state.encounter.at)
		draw_circle(pos,70,Color("#ce7cff33"))
		draw_circle(pos,70,Color("#edbbff"),false,2)
		glow(pos,100+sin(clock*3)*8,Color("#ce7cff"),0.32)
		draw_texture_rect_region(EVENTS,Rect2(pos-Vector2(64,64),Vector2(128,128)),Rect2(state.encounter.kind*128,0,128,128))
		caption(state.encounter.name,pos+Vector2(0,48),GOLD)

func draw_tower(t):
	var pos = xy(t.at)
	var color = flag_color(t.owner)
	draw_circle(pos,144,Color(color,0.12))
	draw_circle(pos,144,color,false,2)
	paint_box(Rect2(pos-Vector2(68,88),Vector2(136,132)),INK,color)
	for y in range(6):
		for x in range(5):
			if y<2 or x==0 or x==4:
				draw_rect(Rect2(pos+Vector2(26*x-64,21*y-86),Vector2(24,19)),Color("#584359"))
	for x in range(-2,3):
		var corner=pos+Vector2(x*28-10,-102)
		draw_rect(Rect2(corner,Vector2(20,19)),Color("#785969"))
		draw_rect(Rect2(corner,Vector2(20,5)),color)
		if x%2:
			draw_rect(Rect2(corner+Vector2(5,32),Vector2(10,20)),INK)
			draw_rect(Rect2(corner+Vector2(8,35),Vector2(4,14)),GOLD)
	for side in [-1,1]:
		var anchor=pos+Vector2(side*51,-12)
		draw_rect(Rect2(anchor-Vector2(8,29),Vector2(16,58)),color)
		draw_line(anchor-Vector2(0,17),anchor+Vector2(0,14),PAPER,4)
		draw_line(anchor-Vector2(6,8),anchor+Vector2(6,-8),PAPER,4)
	draw_flag(pos+Vector2(0,-98),t.owner)
	caption("№%d · %s · %d" % [t.number,t.name,t.building],pos+Vector2(0,-164),color)
	chest(pos,tower_lids.get(t.number,0))
	caption("%d монет · %d с" % [t.stock,t.left],pos+Vector2(0,-45),GOLD)
	var label="Захват %d%% · %d с" % [t.progress,t.need]
	if t.guards: label="Стража %d · %d" % [t.guardLevel,t.guards]
	elif t.contested: label="Захват оспорен"
	elif t.owner==player.flag: label="Ваша башня"
	caption(label,pos+Vector2(0,73),color)
	bar(Rect2(pos+Vector2(-62,80),Vector2(124,5)),t.progress/100.0,color)

func draw_unit(u):
	var pos = xy(u.at)
	if previous_positions.has(u.id):
		pos = previous_positions[u.id].lerp(pos,clampf((clock-received_at)/0.05,0,1))
	var friendly = u.sprite<6 or u.flag>=0
	var color = flag_color(u.flag) if friendly else RED
	var flying = int(u.sprite) in [7,9,16]
	var phase = int(clock*9+u.id)%4
	var frame = [0,1,0,2][phase] if u.moving and not flying else 0
	var lift = 9+sin(clock*6+u.id)*4 if flying else (2 if frame else 0)
	draw_circle(pos,18,Color("#100b1888"))
	if u.id==player.id or u.id==player.target or u.shield:
		draw_circle(pos,31 if u.shield else 22,MINT if u.shield else color,false,2)
	var kind = int(u.sprite)
	var factor = 3 if kind<6 or kind==14 else 2.45
	var tint = Color(2,1.3,1.2) if u.hit else (Color("#89dafa") if u.cold else Color.WHITE)
	var body = pos+Vector2(0,8-lift)
	if u.cold: draw_circle(pos,25,Color("#92e1ff"),false,2)
	if u.hit or u.dash:
		glow(pos+Vector2.UP*17,68,GOLD,preferences.flash/100.0)
		if u.dash and previous_positions.has(u.id):
			draw_line(previous_positions[u.id],pos,MINT,4)
	actor(kind,u.facing,frame,body,factor,tint)
	var hovered = (pos+Vector2.UP*17).distance_to((point-view_offset())/camera_zoom())<27
	if friendly or hovered or u.hp<u.max:
		bar(Rect2(pos+Vector2(-24,-62),Vector2(48,5)),u.hp/u.max,color)
	if kind<6 or hovered:
		caption(SIGNS[int(u.flag)]+" "+u.name if kind<6 else db.moonSpecies[kind-6]+" · "+str(int(u.hp)),pos+Vector2(0,-69),color,14)
	if u.wind:
		caption("!",pos+Vector2(0,-84),RED,22)
	if u.id==player.id and clock-upgraded_at<1.3:
		for i in range(-1,2):
			var top=pos+Vector2(i*29,-42-(clock-upgraded_at)*68-(16 if i==0 else 0))
			glow(top,25,Color("#ffc23a"),0.55)
			draw_line(top,top+Vector2.DOWN*18,GOLD,4)
			draw_polyline(PackedVector2Array([top+Vector2(-8,8),top,top+Vector2(8,8)]),Color("#fff078"),4)

func draw_world():
	draw_rect(Rect2(Vector2.ZERO,MID*2),Color("#0c0914"))
	draw_set_transform(view_offset(),0,Vector2.ONE*camera_zoom())
	terrain()
	var loot_label=""
	var label_at=Vector2.ZERO
	for d in state.loot:
		if d.room!=player.room: continue
		var pos=xy(d.at)
		var color=Color(db.tierColors[d.gear.rarity]) if d.gear else (MINT if d.xp else GOLD)
		if d.xp: pos+=Vector2(12,-7+sin(clock*5+d.id)*3)
		glow(pos,22 if d.xp else 33,color,0.55)
		if d.gear:
			paint_box(Rect2(pos-Vector2(17,17),Vector2(34,34)),INK,color)
			draw_rect(Rect2(pos-Vector2(16,16),Vector2(32,32)),color,false,2)
			icon(d.gear,pos,30)
		elif d.xp:
			draw_colored_polygon(PackedVector2Array([pos+Vector2.UP*8,pos+Vector2.RIGHT*5,pos+Vector2.DOWN*8,pos+Vector2.LEFT*5]),MINT)
			draw_line(pos+Vector2(-1,-4),pos+Vector2(-1,2),PAPER,2)
		else: draw_circle(pos,7,GOLD)
		if d.left<=5: caption("%d"%d.left,pos+Vector2.UP*24,RED)
		if (point-view_offset()).distance_to(pos)<19:
			loot_label=item_name(d.gear) if d.gear else ("Опыт +%d"%d.xp if d.xp else "%d зол. · %d руды"%[d.gold,d.ore])
			label_at=pos+Vector2.UP*42
	for fx in state.fx:
		if fx.room!=player.room: continue
		var color=Color(FX_COLORS[fx.type] if fx.type<10 else HERO_COLORS[int(fx.type-10)%6])
		var pos=xy(fx.at)
		draw_circle(pos,fx.size,Color(color,0.17))
		draw_circle(pos,fx.size,color,false,2)
		for j in 10:
			var angle=clock*2.7+j*TAU/10+fx.id
			var spark=pos+Vector2.from_angle(angle)*fx.size*(0.8+0.12*sin(j+clock*5))
			glow(spark,12,color,preferences.flash*0.006)
			draw_rect(Rect2(spark-Vector2(2,2),Vector2(4,4)),color)
	for u in state.units:
		if u.room!=player.room or not u.wind: continue
		var target = xy(u.wind)
		if int(u.sprite) in [10,15]:
			draw_line(xy(u.at),target,RED,3)
		else:
			var radius = {12:86,11:100,14:115,8:68}.get(int(u.sprite),50)
			draw_circle(target,radius,Color("#f5443844"))
			draw_circle(target,radius,RED,false,2)
	for u in state.units:
		if u.room==player.room: draw_unit(u)
	for shot in state.shots:
		if shot.room!=player.room: continue
		var color=Color(HERO_COLORS[shot.color]) if shot.color<6 else (Color("#de94ff") if shot.color==8 else RED)
		glow(xy(shot.at),24,color,0.64)
		draw_circle(xy(shot.at),5,color)
		draw_circle(xy(shot.at),2,Color.WHITE)
	if loot_label: caption(loot_label,label_at,GOLD)
	if player.room>0:
		fog(Rect2(-1360,-930,2720,1880))
		# The backdrop has a decorative margin beyond the playable cells.
		for x in [-1440,1360]: draw_rect(Rect2(x,-1040,80,2080),NIGHT)
		draw_rect(Rect2(-1360,-1040,2720,110),NIGHT)
		draw_rect(Rect2(-1360,950,2720,90),NIGHT)
	elif player.room==0:
		var radius=state.sight
		var corner=here()-Vector2.ONE*radius
		draw_texture_rect(darkness,Rect2(corner,Vector2.ONE*radius*2),false)
		for side in [-1,1]:
			var shift=radius if side>0 else -radius-1500
			draw_rect(Rect2(here()+Vector2(shift,-1000),Vector2(1500,2000)),NIGHT)
			draw_rect(Rect2(here()+Vector2(-radius,shift),Vector2(radius*2,1500)),NIGHT)
	if manual() and player.room>=0:
		draw_circle(camera_position()+ground_aim(),12,GOLD,false,2)
	draw_set_transform(Vector2.ZERO)

func home_marker(pos):
	draw_colored_polygon(PackedVector2Array([pos+Vector2(-7,-1),pos+Vector2(0,-8),pos+Vector2(7,-1),pos+Vector2(6,6),pos+Vector2(-6,6)]),GOLD)
	draw_rect(Rect2(pos+Vector2(-2,0),Vector2(4,6)),INK)

func sight_on_map(bounds: Rect2, pos: Vector2, radius: float, color: Color):
	if bounds.grow(-radius).has_point(pos):
		draw_circle(pos,radius,color)
		return
	var circle=PackedVector2Array()
	for i in 48:
		circle.append(pos+Vector2.from_angle(i*TAU/48)*radius)
	var clip=PackedVector2Array([bounds.position,Vector2(bounds.end.x,bounds.position.y),bounds.end,Vector2(bounds.position.x,bounds.end.y)])
	for poly in Geometry2D.intersect_polygons(circle,clip):
		draw_colored_polygon(poly,color)

func map_view(area: Rect2,inset=false):
	paint_box(area)
	var center=area.get_center()
	var farm=player.room>0
	var watch=inset and player.room<0
	var scale_map=(area.size.x-20)/(2720 if farm else (760 if watch else state.edge*2))
	var origin=xy(player.home) if watch else Vector2.ZERO
	var zero=center-origin*scale_map
	if farm:
		var location=Rect2(center-Vector2(1360,930)*scale_map,Vector2(2720,1880)*scale_map)
		draw_rect(location,Color("#32443b"))
		sight_on_map(location,center+here()*scale_map,state.sight*scale_map,Color("#62947d"))
		fog(location)
		home_marker(center+Vector2(0,850*scale_map))
	else:
		if player.room==0: sight_on_map(area.grow(-1),zero+here()*scale_map,state.sight*scale_map,Color("#31504a"))
		elif player.room<0: sight_on_map(area.grow(-1),zero+xy(player.home)*scale_map,365*scale_map,Color("#59414a"))
		for t in state.towers:
			if t.owner==player.flag and not watch:
				sight_on_map(area.grow(-1),zero+xy(t.at)*scale_map,780*scale_map,Color("#24443e"))
		for base in state.bases:
			var pos=zero+xy(base.at)*scale_map
			if base.flag!=player.flag and area.grow(-6).has_point(pos):
				draw_line(pos+Vector2.UP*6,pos+Vector2.DOWN*6,GOLD,2)
				draw_rect(Rect2(pos+Vector2.UP*6,Vector2(7,6)),flag_color(base.flag))
		for t in state.towers:
			var marker=zero+xy(t.at)*scale_map
			if not area.grow(-6).has_point(marker): continue
			if t.underAttack and t.owner==player.flag: draw_circle(marker,9,RED)
			draw_rect(Rect2(marker-Vector2(4,4),Vector2(8,8)),flag_color(t.owner))
		if state.encounter and state.encounter.at:
			var pos=zero+xy(state.encounter.at)*scale_map
			if area.grow(-6).has_point(pos): caption("◆",pos+Vector2.DOWN*4,Color("#cf80ff"),14)
		home_marker(zero+xy(player.home)*scale_map)
	for u in state.units:
		if u.room!=(player.room if farm else 0): continue
		var pos=zero+xy(u.at)*scale_map
		if not area.grow(-3).has_point(pos): continue
		var color=flag_color(u.flag) if u.sprite<6 or u.flag==player.flag else RED
		draw_circle(pos,4 if u.sprite<6 else (1.8 if inset else 2.6),color)
	if player.room>=0: draw_circle(center+here()*scale_map,4,Color.WHITE)

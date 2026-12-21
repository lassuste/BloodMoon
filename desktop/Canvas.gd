extends Node2D

const GOLD = Color("#ffda98")
const PAPER = Color("#f6e1ca")
const MUTED = Color("#baa7b6")
const MINT = Color("#83ead0")
const RED = Color("#ff796b")
const INK = Color("#100c19f9")
const BORDER = Color("#725046")
const PANEL = Rect2(752, 36, 658, 770)
const MID = Vector2(720,450)
const TITLE_FONT = preload("res://assets/DejaVuSerif-Bold.ttf")
const UNITS = preload("res://assets/units.png")
const ITEMS = preload("res://assets/gear.png")
const TITLE = preload("res://assets/title.png")
const CAVE = preload("res://assets/cave.png")
const FARM = preload("res://assets/farm.png")
const PROPS = preload("res://assets/props.png")
const GATE = preload("res://assets/gate.png")
const CHESTS = preload("res://assets/chests.png")
const LAND = [preload("res://assets/land0.png"),preload("res://assets/land1.png"),preload("res://assets/land2.png"),preload("res://assets/land3.png")]
var db = JSON.parse_string(FileAccess.get_file_as_string("res://assets/catalog.json"))
var state := {}
var player := {}
var sheet := ""
var targets := []
var tip := ""
var message := ""
var message_end := 0
var clock := 0.0
var selected := 0
var drag := {}
var point := Vector2.ZERO
var hero := 0
var upgraded_at := -5.0
var chest_frame := 0.0

func toast(value):
	message = value
	message_end = Time.get_ticks_msec()+2400

func paint_box(area: Rect2, bg=INK, edge=BORDER):
	draw_rect(area,bg)
	draw_rect(area,edge,false,1.0)

func text_at(value, x, y, size=17, color=PAPER, width=-1, align=HORIZONTAL_ALIGNMENT_LEFT, serif=false):
	var font = TITLE_FONT if serif else ThemeDB.fallback_font
	draw_string(font, Vector2(x,y), str(value), align, width, size, color)

func caption(value, pos: Vector2, color=PAPER, size=16):
	var font = ThemeDB.fallback_font
	var start = pos - Vector2(font.get_string_size(str(value),0,-1,size).x/2,0)
	draw_string_outline(font,start,str(value),0,-1,size,4,Color("#130c1a"))
	draw_string(font,start,str(value),0,-1,size,color)

func button(area: Rect2, title, action, active=false, enabled=true, help=""):
	var over = area.has_point(point)
	var bg = Color("#753539") if active else Color("#382535")
	if over and enabled:
		bg = bg.lightened(0.13)
	paint_box(area,bg,GOLD if active or over else BORDER)
	text_at(title,area.position.x+3,area.get_center().y+6,16,GOLD if enabled else MUTED,area.size.x-6,HORIZONTAL_ALIGNMENT_CENTER)
	if over and help != "":
		tip = help
	if enabled:
		targets.append([area,action])

func hit_at(pos):
	for i in range(targets.size()-1,-1,-1):
		if targets[i][0].has_point(pos):
			return targets[i]
	return []

func bar(area,amount,color):
	draw_rect(area,Color("#110b17"))
	draw_rect(Rect2(area.position,Vector2(area.size.x*clampf(amount,0,1),area.size.y)),color)

func actor(sprite_id, facing, frame, pos, scale_factor, tint=Color.WHITE):
	var col = int(facing)*3+frame if sprite_id<6 else int(sprite_id)-6
	var row = mini(int(sprite_id),6)
	var src = Rect2(32*col,32*row,32,32)
	if sprite_id>=6:
		src.position.y = 192
	var origin = pos-Vector2(16,30)*scale_factor
	draw_texture_rect_region(UNITS,Rect2(origin,Vector2(32,32)*scale_factor),src,tint)

func icon(item,center,extent=42):
	var row = int(item.hero) if item.hero>=0 else 6
	var col = 10 if item.heavy else int(item.slot)
	var side = Vector2.ONE*extent
	draw_texture_rect_region(ITEMS,Rect2(center-side/2,side),Rect2(col*24,row*24,24,24))

func item_name(item):
	var slot = int(item.slot)
	if slot==0:
		if item.heavy:
			return ["Длинный лук","Посох пламени","Двуручный клинок","Глефа","Кристальный посох","Боевой молот"][item.hero]
		return db.moonWeapons[item.hero]
	if slot==1:
		return "Кинжал" if item.hero==3 else "Щит"
	return db.moonSlots[slot]

func flag_color(index):
	return Color(db.moonFlags[index]) if index>=0 else GOLD

func xy(pair):
	return Vector2(pair[0],pair[1])

func here():
	return Vector2(player.x,player.y)

func near(pair):
	return here().distance_to(xy(pair))

func world_center():
	return Vector2(378,450) if sheet!="" else MID

func camera_zoom():
	if player.room<0:
		return 0.82 if sheet!="" else 1.28
	return 1.0

func view_offset():
	return world_center() if player.room<0 else world_center()-camera_position()

func camera_position():
	return here()

func ground_aim():
	return (point-world_center())/camera_zoom()

func draw_notice():
	if Time.get_ticks_msec()<message_end:
		paint_box(Rect2(430,102,580,40))
		caption(message,Vector2(720,129),GOLD)
	if not drag.is_empty():
		icon(drag,point,50)
	elif tip!="":
		var lines = tip.split("\n")
		var pos = Vector2(minf(point.x+16,1070),minf(point.y+20,870-lines.size()*24))
		paint_box(Rect2(pos,Vector2(362,24*lines.size()+16)),INK,GOLD)
		for j in lines.size():
			var line = lines[j]
			var color = GOLD if j==0 else PAPER
			if line.begins_with("~"):
				color = MUTED
			elif line.begins_with("+"):
				color = MINT
			elif line.begins_with("!"):
				color = RED
			text_at(line.trim_prefix("~").trim_prefix("!"),pos.x+12,pos.y+25+j*24,15,color,338)

func clock_text(seconds):
	return "%d:%02d" % [int(seconds/60),int(seconds)%60]

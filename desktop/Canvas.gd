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
var card := []
var camera_kick := Vector2.ZERO
var preferences := {"fight":70, "music":30, "ambient":45, "flash":65, "shake":25}
const SIGNS = ["◆","✦","▲","✚","●","✶","⬟","■"]
var message := ""
var message_end := 0
var clock := 0.0
var selected := 0
var drag := {}
var point := Vector2.ZERO
var map_left := true
var hero := 0
var upgraded_at := -5.0
var chest_frame := 0.0

# Translate drawing, hover and the click/drag rectangles as a single unit.
func draw_anchored(offset: Vector2, draw_content: Callable):
	var first=targets.size()
	var cursor=point
	point-=offset
	draw_set_transform(offset)
	draw_content.call()
	draw_set_transform(Vector2.ZERO)
	point=cursor
	for i in range(first,targets.size()):
		var rect: Rect2=targets[i][0]
		targets[i][0]=Rect2(rect.position+offset,rect.size)

func panel_offset():
	return Vector2(position.x,-position.y) if player else Vector2.ZERO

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
	if not enabled: bg = Color("#211b29")
	paint_box(area,bg,GOLD if enabled and (active or over) else (BORDER if enabled else Color("#493944")))
	var size=16
	while size>12 and ThemeDB.fallback_font.get_string_size(title,0,-1,size).x>area.size.x-6:
		size-=1
	text_at(title,area.position.x+3,area.get_center().y+6,size,GOLD if enabled else MUTED,area.size.x-6,HORIZONTAL_ALIGNMENT_CENTER)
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
	var row = int(sprite_id) if sprite_id<6 else 6+frame
	var src = Rect2(32*col,32*row,32,32)
	var origin = pos-Vector2(16,30)*scale_factor
	draw_texture_rect_region(UNITS,Rect2(origin,Vector2(32,32)*scale_factor),src,tint)

func icon(item,center,extent=42,tint=Color.WHITE):
	var row = int(item.hero) if item.hero>=0 else 6
	var col = 10 if item.heavy else int(item.slot)
	var side = Vector2.ONE*extent
	draw_texture_rect_region(ITEMS,Rect2(center-side/2,side),Rect2(col*24,row*24,24,24),tint)

func item_name(item):
	var slot = int(item.slot)
	if slot==0:
		if item.heavy:
			return ["Длинный лук","Посох пламени","Двуручный клинок","Глефа","Кристальный посох","Боевой молот"][item.hero]
		return db.moonWeapons[item.hero]
	if slot==1:
		return "Кинжал" if item.hero==3 else "Щит"
	if slot<6 and item.hero>=0: return db.moonSlots[slot]+" · "+db.moonSets[item.hero]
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
		return 1.62 if sheet else 1.72
	return 1.0

func sidebar_width():
	return clampf(round(get_viewport_rect().size.x*.19),260,332)

func view_offset():
	if player.room<0:
		var follow=Vector2(0.52 if sheet else 0.30,0.41)
		var offset=world_center()-camera_position()*follow*camera_zoom()
		if not sheet:
			# Keep both door captions clear of the HUD as the player walks across the room.
			var sidebar=sidebar_width()+19
			var left=-position.x+(sidebar if map_left else 0)
			var right=1440+position.x-(0 if map_left else sidebar)
			offset.x=clampf(offset.x,left+525,right-555)
		return offset
	return world_center()-camera_position()+camera_kick

func camera_position():
	return here()

func ground_aim():
	return (point-world_center())/camera_zoom()

func wrapped(value,width,size=16):
	var rows=[]
	var font=ThemeDB.fallback_font
	for paragraph in value.split("\n"):
		var line=""
		for word in paragraph.split(" ",false):
			var candidate=line+" "+word if line else word
			if line and font.get_string_size(candidate,0,-1,size).x>width:
				rows.append(line)
				line=word
			else:
				line=candidate
		rows.append(line)
	return rows

func draw_notice():
	if Time.get_ticks_msec()<message_end:
		var width=clampf(ThemeDB.fallback_font.get_string_size(message,0,-1,16).x+42,250,890)
		var center=world_center().x if sheet and player else MID.x
		var top=104-position.y if player else 104
		paint_box(Rect2(center-width/2,top,width,40))
		caption(message,Vector2(center,top+26),GOLD)
	if not drag.is_empty():
		icon(drag,point,50)
		return
	if not card and tip:
		for line in wrapped(tip,338):
			card.append([line,"",GOLD if not card else PAPER])
	if not card: return
	var h=30+card.size()*25
	for row in card:
		if row[0]=="": h-=12
	var x=PANEL.position.x+panel_offset().x-384 if sheet else clampf(point.x+16,12-position.x,1056+position.x)
	var y=clampf(point.y-35,12-position.y,884+position.y-h)
	if sheet and player:
		var avatar=view_offset()+here()*camera_zoom()
		if Rect2(x,y,370,h).grow(42).has_point(avatar-Vector2(0,20)):
			var above=avatar.y-78-h
			y=above if above>=12 else minf(avatar.y+34,884-h)
	var box=Rect2(x,y,370,h)
	draw_rect(box.grow(4),Color("#09071088"))
	paint_box(box,Color("#160f20fe"),BORDER)
	draw_rect(Rect2(x+1,y+1,368,3),card[0][2])
	y+=31
	for j in card.size():
		var row=card[j]
		if row[0]=="":
			draw_line(Vector2(x+16,y-10),Vector2(x+354,y-10),BORDER)
			y+=13
			continue
		text_at(row[0],x+16,y,17 if j==0 else 16,row[2],338)
		if row[1]: text_at(row[1],x+16,y,16,row[2],338,2)
		y+=25

func clock_text(seconds):
	return "%d:%02d" % [int(seconds/60),int(seconds)%60]

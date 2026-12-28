extends Node2D

const GOLD = Color("#ffda98")
const PAPER = Color("#f6e1ca")
const MUTED = Color("#baa7b6")
const MINT = Color("#83ead0")
const GAIN = Color("#76e677")
const INACTIVE = Color("#a7a5af")
const RED = Color("#ff796b")
const INK = Color("#100c19f9")
const BORDER = Color("#876548")
const PANEL = Rect2(752, 36, 658, 770)
const MID = Vector2(720,450)
const TITLE_FONT = preload("res://assets/DejaVuSerif-Bold.ttf")
const CREATURES = preload("res://assets/creatures.png")
const ITEMS = preload("res://assets/equipment.png")
const OUTFITS = preload("res://assets/outfits.png")
var kits=JSON.parse_string(FileAccess.get_file_as_string("res://assets/kits.json"))
const TITLE = preload("res://assets/title.png")
const CAVE = preload("res://assets/cave.png")
const FARM = preload("res://assets/farm.png")
const LAND = preload("res://assets/wild_ground.png")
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
var map_left := false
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

# Small brass corner fittings used only on the large framed surfaces.
func trim(area:Rect2):
	draw_rect(area.grow(-3),Color("#bd895a45"),false,1)
	for side in [Vector2(-1,-1),Vector2(1,-1),Vector2(-1,1),Vector2(1,1)]:
		var outer=area.get_center()+side*(area.size*.5-Vector2.ONE*2)
		draw_line(outer,outer-Vector2(side.x*20,0),Color("#c99153"),2)
		draw_line(outer,outer-Vector2(0,side.y*16),Color("#c99153"),2)
		draw_line(outer-Vector2(side.x*9,0),outer-Vector2(0,side.y*9),Color("#a97349"),1)
		draw_rect(Rect2(outer-Vector2.ONE*2,Vector2.ONE*4),GOLD)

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
	if enabled and area.size.y>=30:
		var inset=area.grow(-2)
		draw_rect(Rect2(inset.position,Vector2(inset.size.x,2)),Color("#ffe3a526"))
		draw_rect(Rect2(inset.end-Vector2(inset.size.x,3),Vector2(inset.size.x,3)),Color("#130d2266"))
		if active and area.size.x>155:
			for side in [-1,1]:
				var pin=area.get_center()+Vector2(side*(area.size.x*.5-16),0)
				draw_colored_polygon(PackedVector2Array([pin+Vector2.UP*5,pin+Vector2.RIGHT*3,pin+Vector2.DOWN*5,pin+Vector2.LEFT*3]),GOLD)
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
	var filled=Rect2(area.position,Vector2(area.size.x*clampf(amount,0,1),area.size.y))
	draw_rect(filled,color)
	if area.size.y>=10 and filled.size.x>1.:
		draw_rect(Rect2(filled.position,Vector2(filled.size.x,2)),Color("#fff2db47"))
		draw_rect(Rect2(filled.position+Vector2(0,filled.size.y*.61),Vector2(filled.size.x,filled.size.y*.39)),Color("#280e2d38"))

func actor(sprite_id, facing, frame, pos, scale_factor, tint=Color.WHITE):
	draw_costume(int(sprite_id),int(facing),frame,pos,scale_factor,tint,[0,0,0,0])

func dressed_actor(u,face,frame,body,factor,tint):
	var animated_arm=face in [1,3] and u.sprite in [1,4] and u.get("offhandKit",-1)>=0 and u.get("weapon",0)!=2
	draw_costume(int(u.sprite),face,frame,body,factor,tint,u.get("outfit",[0,0,0,0]),animated_arm)

func draw_costume(hero,face,frame,body,factor,tint,pieces,animated_arm=false):
	var scale_pose=factor/3.0
	var dest=Rect2((body-Vector2(40,70)*scale_pose).round(),Vector2(80,80)*scale_pose)
	for layer in 4:
		if animated_arm and layer==2: continue
		var kit=int(pieces[[3,1,2,0][layer]])
		var row=hero*6+(kit if kit>=0 else 5)
		var col=layer*12+face*3+frame
		draw_texture_rect_region(OUTFITS,dest,Rect2(col*80,row*80,80,80),tint)

func icon(item,center,extent=42,tint=Color.WHITE):
	var row = int(item.hero)*5+int(item.get("kit",0)) if item.hero>=0 else 0
	if item.slot==9: row=int(item.get("rarity",0))
	var col = 10 if item.heavy else int(item.get("design",item.slot))
	var side = Vector2.ONE*extent
	draw_texture_rect_region(ITEMS,Rect2((center-side/2).round(),side),Rect2(col*64,row*64,64,64),tint)

func potion_timer(item,area):
	if item.slot!=9 or not player.get("potionWait",0): return
	var wait=int(player.potionWait)
	var center=area.get_center()
	draw_rect(area.grow(-2),Color("#0c0819a8"))
	draw_arc(center,14,-PI/2,-PI/2+TAU*wait/player.potionCooldown,32,GOLD,2)
	caption(str(wait),center+Vector2(0,5),GOLD,16)

func quantity(item,corner):
	if item.slot!=9: return
	var count=int(item.get("count",1))
	var width=22 if count>9 else 15
	paint_box(Rect2(corner-Vector2(width,17),Vector2(width,17)),INK,Color.TRANSPARENT)
	text_at(count,corner.x-width,corner.y-4,13,GOLD if count==16 else PAPER,width,1)

func item_name(item):
	var slot = int(item.slot)
	if slot==9:
		return {0:"Малое зелье",2:"Среднее зелье",3:"Большое зелье"}.get(int(item.get("rarity",0)),"Зелье")
	if slot==0:
		if item.heavy:
			return ["Длинный лук","Посох пламени","Двуручный клинок","Глефа","Кристальный посох","Боевой молот"][item.hero]
		return db.moonWeapons[item.hero]
	if slot==1: return ["Колчан","Гримуар","Щит","Кинжал","Фолиант","Баклер"][item.hero]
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
		return minf(1.62,(PANEL.position.x+2*position.x)/680.0) if sheet else 1.72
	return 1.0

func sidebar_width():
	return 200

func view_offset():
	if player.room<0:
		var follow=Vector2(0.52 if sheet else 0.30,0.41)
		var offset=world_center()-camera_position()*follow*camera_zoom()
		if sheet:
			var margin=335*camera_zoom()
			offset.x=clampf(offset.x,margin-position.x,PANEL.position.x+position.x-margin)
		else:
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

func draw_equipment_card():
	var width=394
	var heights={"title":36,"subtitle":31,"heading":35}
	var height=20
	for row in card:
		height+=heights.get(row[3] if row.size()>3 else "",24)
	var x=PANEL.position.x+panel_offset().x-width-14
	var y=clampf(point.y-42,12-position.y,888+position.y-height)
	var avatar=view_offset()+here()*camera_zoom()
	if Rect2(x,y,width,height).grow(42).has_point(avatar-Vector2(0,20)):
		var away=avatar.x-width-60
		if away>=12-position.x: x=minf(x,away)
	var rect=Rect2(Vector2(x,y).round(),Vector2(width,height))
	draw_rect(rect.grow(5),Color("#08051088"))
	paint_box(rect,Color("#15111efc"),Color("#62505b"))
	x=rect.position.x
	y=rect.position.y
	draw_rect(Rect2(x+1,y+1,width-2,3),card[0][2])
	paint_box(Rect2(x+15,y+11,49,49),Color("#2b2030"),card[0][2])
	icon(card[0][4],Vector2(x+39,y+35),45)
	y+=4
	for row in card:
		var style=row[3] if row.size()>3 else ""
		if style=="title":
			text_at(row[0],x+78,y+28,20,row[2],width-90,0,true)
		elif style=="subtitle":
			text_at(row[0],x+78,y+15,14,row[2],width-90)
		elif style=="heading":
			draw_rect(Rect2(x+1,y+4,width-2,28),Color("#2b2030"))
			text_at(row[0],x+16,y+24,16,GOLD)
			text_at(row[1],x+16,y+24,14,PAPER,width-32,2)
		elif style=="" and " → " in row[1]:
			var values=row[1].split(" → ")
			text_at(row[0],x+17,y+18,15,PAPER if row[2]!=INACTIVE else INACTIVE)
			text_at(values[0],x+166,y+18,15,INACTIVE,86,2)
			text_at("→",x+253,y+18,15,row[2],32,1)
			text_at(values[1],x+285,y+18,15,row[2],width-302,2)
		else:
			text_at(row[0],x+17,y+18,15,row[2],width-34)
			if row[1]: text_at(row[1],x+17,y+18,15,row[2],width-34,2)
		y+=heights.get(style,24)

func draw_notice():
	if Time.get_ticks_msec()<message_end:
		var width=clampf(ThemeDB.fallback_font.get_string_size(message,0,-1,16).x+42,250,890)
		var center=world_center().x if sheet and player else MID.x
		var top=104-position.y if player else 104
		paint_box(Rect2(center-width/2,top,width,40))
		caption(message,Vector2(center,top+26),GOLD)
	if not drag.is_empty():
		icon(drag,point,50)
		quantity(drag,point+Vector2(24,24))
		return
	if not card and tip:
		for line in wrapped(tip,338):
			card.append([line,"",GOLD if not card else PAPER])
	if not card: return
	if card[0].size()>3 and card[0][3]=="title":
		draw_equipment_card()
		return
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

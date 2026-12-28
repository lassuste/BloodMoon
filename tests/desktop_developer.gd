extends SceneTree

class Driver extends "res://Main.gd":
	var book_direction=0
	var opening=0.
	func draw_grimoire(u,kit,body,face,age,frame,tint):
		book_direction=1 if face==1 else (-1 if face==3 else 0)
		opening=book_pose(u,age)
		super.draw_grimoire(u,kit,body,face,age,frame,tint)
	var remembered=0
	var curse_text=""
	func caption(value,pos: Vector2,color=PAPER,size=16):
		if str(value).begins_with("Проклятие"): curse_text=value
		super.caption(value,pos,color,size)
	func save_settings(): pass
	func draw_tower(t,visible_now=true):
		if not visible_now: remembered+=1
		super.draw_tower(t,visible_now)

var game
var failures=0

func _initialize():
	run.call_deferred()

func check(ok,label):
	if not ok:
		failures+=1
		push_error(label)
	else:
		print("OK ",label)

func view(label=""):
	await create_timer(0.25).timeout
	if label and OS.has_environment("MOON_SHOTS") and DisplayServer.get_name()!="headless":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png(OS.get_environment("MOON_SHOTS").path_join(label+".png"))

func target(action):
	for hit in game.targets:
		if hit[1]==action:
			return Rect2(game.to_global(hit[0].position),hit[0].size)
	check(false,"Missing target "+str(action))
	return Rect2()

func click(action,destination=[],shift=false):
	for down in [true,false]:
		var event=InputEventMouseButton.new()
		event.shift_pressed=shift
		event.button_index=MOUSE_BUTTON_LEFT
		event.pressed=down
		if not down and destination is Vector2:
			event.position=destination
		else:
			event.position=target(action if down or not destination else destination).get_center()
		root.push_input(event,true)

func run():
	root.size=Vector2i(2048,800)
	game=Driver.new()
	root.add_child(game)
	game.hero=3
	game.map_left=true
	await view("start_dev")
	click(["developer"])
	var limit=Time.get_ticks_msec()+13000
	while not game.player and Time.get_ticks_msec()<limit:
		await process_frame
	if not game.state.get("developer",false):
		push_error("Developer match did not start")
		game.net.stop()
		quit(1)
		return
	await view("wide")
	check(target(["key","item1"]).position.x==20,"Quick slots at left edge")
	var mini=target(["key","map"])
	check(mini.position.x==19 and mini.size.x>mini.size.y,"Left minimap fits the room")
	click(["panel","options"])
	await view()
	click(["map_side"])
	click(["panel",""])
	await view("wide_right")
	var width=game.get_viewport_rect().size.x
	check(abs(target(["key","map"]).end.x-width+19)<1,"Move minimap to right edge")
	click(["key","map"])
	await view("wide_map")
	check(game.sheet=="map" and abs(target(["panel",""]).end.x-width+48)<1,"Map opens at right edge")
	click(["panel",""])
	var key=InputEventKey.new()
	key.pressed=true
	key.keycode=KEY_F8
	root.push_input(key,true)
	await view()
	check(game.sheet=="dev","Developer panel via F8")
	click(["cmd","devLevel",5])
	await view()
	check(game.player.level==6 and game.player.points==5,"Add levels and points")
	click(["dev_tier",4])
	click(["dev_slot",10])
	await view("developer")
	click(["dev_give"])
	await view()
	var item=game.player.bag.back()
	check(item.heavy and item.rarity==4 and item.level==6,"Legendary weapon at hero level")
	game.use_key("bag")
	await view("wide_bag")
	var pair=game.worn()[0]
	check(pair.bothHands and not pair.heavy and not game.worn().has(1),"Assassin starts with a single paired weapon")
	click(["inspect",item.id],["wear",0])
	await view()
	check(game.worn()[0].id==item.id,"Drag issued weapon to shifted equipment slot")
	check(not game.targets.any(func(hit): return hit[1]==["wear",1]),"No drop target for locked hand")
	click(["inspect",pair.id],["wear",0])
	await view()
	check(game.worn()[0].id==pair.id,"Return to paired daggers")
	var torso=game.worn()[3]
	click(["wear",3],["cell",false,4])
	await view()
	check(not game.worn().has(3) and game.pieces_in(game.worn(),game.worn()[2])==3,"Paired knives never complete a three-piece armor set")
	game.set_process(false)
	game.point=game.to_local(target(["wear",2]).get_center())
	game.queue_redraw()
	await view("armor_three")
	game.set_process(true)
	click(["inspect",torso.id],["wear",3])
	await view()
	check(game.pieces_in(game.worn(),torso)==4,"Restoring the chest piece reactivates the set")
	game.set_process(false)
	game.point=game.to_local(target(["inspect",item.id]).get_center())
	game.queue_redraw()
	await view("equipment")
	game.set_process(true)
	game.open_sheet("dev")
	await view()
	click(["dev_slot",9])
	await view()
	click(["dev_tier",2])
	await view("potion_tiers")
	click(["dev_count",16])
	click(["dev_give"])
	await view()
	game.use_key("bag")
	await view()
	check(game.at_slot(-3).count==16,"Automatic full quick stack")
	check(game.at_slot(-3).rarity==2 and game.item_name(game.at_slot(-3))=="Среднее зелье","Medium potion in developer mode")
	click(["belt",0],["cell",false,7],true)
	await view("split")
	check(game.split.get("amount")==8,"Shift drag defaults to half")
	click(["adjust",1])
	await view()
	click(["confirm_split"])
	await view("stack")
	check(game.at_slot(-3).count==7 and game.at_slot(7).count==9,"Split 16 into 7 and 9")
	var stack=game.at_slot(7)
	check(stack.heal==60 and stack.rarity==2,"Split keeps correct potion tier")
	click(["inspect",stack.id],["cell",false,6],true)
	await view()
	var bar=target(["slide"])
	click(["slide"],Vector2(bar.end.x,bar.get_center().y))
	check(game.split.get("amount")==8,"Slider leaves one potion in the original slot")
	click(["cancel_split"])
	await view()
	check(not game.split and game.at_slot(7).count==9,"Cancel split preserves stack")
	click(["inspect",stack.id],["belt",0])
	await view()
	check(game.at_slot(-3).count==16 and not game.at_slot(7),"Merge onto belt")
	click(["inspect",item.id],Vector2(640,350))
	await view()
	check(not game.item_by_id(item.id) and game.nearby()[0]=="take","Drag gear onto ground")
	check(game.key_anchor.is_finite(),"Dropped loot has an interaction prompt with the backpack open")
	game.use_key("bag")
	game.use_key("interact")
	await view()
	check(game.item_by_id(item.id).place>=0,"Pick dropped gear back up")
	game.open_sheet("dev")
	await view()
	click(["dev_slot",7])
	await view()
	click(["dev_kit",1])
	click(["dev_give"])
	await view()
	click(["dev_give"])
	await view()
	game.use_key("bag")
	await view()
	var rings=game.player.bag.filter(func(i): return i.design==7)
	check(rings.size()==2 and rings[0].kit==1,"Two identical ring designs from selected set")
	click(["inspect",rings[0].id],["wear",8])
	await view()
	check(game.worn().get(8,{}).get("id")==rings[0].id,"First ring to right slot")
	click(["inspect",rings[1].id],["wear",7])
	await view()
	check(game.worn().get(7,{}).get("id")==rings[1].id and game.worn().get(8,{}).get("id")==rings[0].id,"Either ring slot accepts the same design")
	click(["wear",8],["wear",7])
	await view("rings")
	check(game.worn().get(7,{}).get("id")==rings[0].id and game.worn().get(8,{}).get("id")==rings[1].id,"Swap worn rings by dragging")
	game.open_sheet("dev")
	await view()
	click(["dev_slot",1])
	click(["dev_give"])
	await view()
	var knife=game.player.bag.back()
	game.use_key("bag")
	await view()
	click(["wear",0],["cell",false,6])
	await view()
	click(["inspect",knife.id],["wear",1])
	await view("offhand")
	check(game.state.units.any(func(u): return u.id==game.player.id and u.offhandKit==knife.kit and not u.weapon),"Offhand visible with empty main hand")
	click(["inspect",pair.id],["wear",0])
	await view()
	check(game.state.units.any(func(u): return u.id==game.player.id and u.offhandKit==-1 and u.weapon==1),"No stale knife after equipping paired weapon")
	for size in [Vector2i(1280,800),Vector2i(1024,768),Vector2i(1600,900)]:
		root.size=size
		await view()
		width=game.get_viewport_rect().size.x
		var close=target(["panel",""])
		check(abs(close.end.x-width+48)<1 and abs(close.position.y-49)<1,"Bag aligned after resize "+str(size))
		click(["panel",""])
		await view("right_"+str(size.x))
		check(abs(target(["key","map"]).end.x-width+19)<1,"Map aligned after resize "+str(size))
		click(["key","bag"])
		await view()
	await check_world()
	game.handle(["exit_match"])
	await view()
	quit(0 if not failures else 1)

# Exercise the renderer using a copy of the running match. No position or
# exploration overrides are sent to the server.
func render_world(label):
	game.update_fog()
	game.update_lava()
	game.queue_redraw()
	await view(label)

func check_pixels(label,corner):
	if DisplayServer.get_name()=="headless": return
	var image=root.get_texture().get_image()
	var center=image.get_size()/2
	var bright=0
	# The hero's health bar and body must survive the north/south fog boundary.
	for x in range(center.x-17,center.x+18):
		for y in range(center.y-65,center.y+5):
			var pixel=image.get_pixel(x,y)
			if pixel.g>0.6 and pixel.b>0.52 and pixel.r<0.7: bright+=1
	check(bright>55,"Visible hero at "+label)
	var hot=0
	var changes=0
	var clouds=0
	var drift=0
	var samples=0
	await create_timer(.24).timeout
	await RenderingServer.frame_post_draw
	var next=root.get_texture().get_image()
	# At all eight corners, the drop must show a cool cloud layer with
	# independent motion and warm streams in the valley far below.
	for x in range(64,490,4):
		for y in range(70,344,4):
			var pos=center+Vector2i(x*signi(int(corner.x)),y*signi(int(corner.y)))
			var col=image.get_pixelv(pos)
			var delta=absf(col.r-next.get_pixelv(pos).r)
			samples+=1
			if col.r>.68 and col.r>col.b+.18:
				hot+=1
				if delta>.035: changes+=1
			elif col.b>.39 and col.b>col.g+.07:
				clouds+=1
				if delta>.012: drift+=1
	check(hot>15 and changes>6,"Animated distant lava at "+label)
	check(clouds>samples*.43 and drift>12,"Drifting cloud banks at "+label)

# Reveal a short westbound track, initially with the cliff already on screen
# but outside sight. Sample a strip beyond the rectangular map, away from UI.
func check_rim_fog(h,actor):
	var farm=h.room>0
	var w=68 if farm else 100
	var rows=47 if farm else 100
	var pad=10 if farm else 5
	var cell=40 if farm else 82
	var edge=game.bounds()
	var bits=PackedByteArray()
	bits.resize(((w+2*pad)*(rows+2*pad)+7)/8)
	var label="training" if farm else "world"
	for stage in ["hidden","close","remembered"]:
		h.x=-edge.x+(145 if stage=="close" else 580)
		h.y=0
		actor.at=[h.x,h.y]
		var extra=w*rows
		for y in range(-pad,rows+pad):
			for x in range(-pad,w+pad):
				var i=y*w+x
				if x<0 or y<0 or x>=w or y>=rows:
					i=extra
					extra+=1
				var p=Vector2(x+.5,y+.5)*cell-edge
				var nearest=Vector2(clampf(p.x,h.x,0),0)
				if p.distance_to(nearest)<game.state.sight:
					bits[i/8]|=1<<(i%8)
		if farm: h.explored=Marshalls.raw_to_base64(bits)
		else: h.worldFog=Marshalls.raw_to_base64(bits)
		await render_world(label+"_"+stage)
		var known=stage!="hidden"
		check(game.rim_charted(Vector2(-edge.x-70,0))==known and not game.rim_charted(Vector2(-edge.x-70,660)),label+" slope coverage "+stage)
		if DisplayServer.get_name()=="headless": continue
		var shot=root.get_texture().get_image()
		var origin=shot.get_size()/2-Vector2i(roundi(h.x+edge.x),0)
		var lit=0
		for dx in range(10,110,3):
			for dy in range(-110,110,3):
				var col=shot.get_pixelv(origin+Vector2i(-dx,dy))
				if col.r>.09 or col.b>.135: lit+=1
		check((lit>600 if known else lit==0),label+" cliff pixels "+stage)

func check_world():
	game.set_process(false)
	game.net.stop()
	game.sheet=""
	game.upgraded_at=-10
	game.message_end=0
	game.previous_positions.clear()
	game.map_left=false
	game.state=game.state.duplicate(true)
	var data=game.state
	game.player=data["self"]
	var h=game.player
	var actor=data.units.filter(func(u): return u.id==h.id)[0]
	data.units=[actor]
	actor.facing=0
	var original=actor.duplicate(true)
	actor.sprite=1
	actor.offhandKit=0
	actor.weapon=1
	actor.weaponKit=0
	actor.outfit=[0,0,0,0]
	actor.at=[0,0]
	actor.moving=false
	actor.swing=-1000
	h.potionWait=3
	await render_world("grimoire")
	for direction in [1,3]:
		var expected=1 if direction==1 else -1
		game.book_direction=0
		actor.facing=direction
		actor.moving=true
		await render_world("book_walk_%d"%direction)
		if DisplayServer.get_name()!="headless":
			check(game.book_direction==expected and game.opening==0.,"Closed walking grimoire points "+str(expected))
		game.book_direction=0
		actor.facing=4-direction
		actor.angle=0.0 if direction==1 else PI
		actor.swing=150
		game.received_at=game.clock
		await render_world("book_cast_%d"%direction)
		if DisplayServer.get_name()!="headless":
			check(game.book_direction==expected and game.opening>.9,"Open casting grimoire follows aim "+str(expected))
		actor.swing=-1000
	actor.moving=false
	check(game.book_pose(actor,.09)>.3 and game.book_pose(actor,.09)<.7,"Book midway through opening")
	check(game.book_pose(actor,1.99)==1. and game.book_pose(actor,2.27)==0.,"Two second hold and close")
	actor.open_since=data.t-700
	check(game.book_pose(actor,.01)==1.,"Rapid fire keeps pages open")
	actor.erase("open_since")
	check(game.at_slot(-3).heal==60 and game.player.potionCooldown==5,"Shared potion countdown on the belt")
	h.potionWait=0
	actor.merge(original,true)
	h.curse=37
	await render_world("daggers")
	check(game.curse_text=="Проклятие · −10% урона · 37 с","Curse shows percentage and seconds")
	game.sheet="bag"
	await render_world("paired_bag")
	check(not game.targets.any(func(hit): return hit[1]==["wear",1]),"No drop target with paired daggers")
	check(game.wear_block({"hero":3,"level":1,"slot":1})!="","Offhand action disabled")
	game.sheet=""
	h.curse=0
	data.towers=[]
	data.entrances=[]
	data.landmarks=[]
	data.bases=[]
	data.rocks=[]
	data.loot=[]
	data.shots=[]
	data.fx=[]
	data.encounter=null
	h.home=[-3590,-3380]
	h.room=-1
	h.x=0
	h.y=-62
	check(game.nearby()==["shop","Торговец"],"Merchant interaction within reach")
	var marker=game.interaction_anchor(game.nearby())
	h.x=25
	check(game.interaction_anchor(game.nearby())==marker and marker.y < -118,"Merchant key anchored above merchant")
	h.x=-211
	h.y=0
	var gate=game.interaction_anchor(game.nearby())
	h.x=-280
	check(game.interaction_anchor(game.nearby())==gate and gate.x==-255 and gate.y<0,"Door key stays over gate")
	h.x=0
	h.y=0
	check(game.nearby().is_empty(),"No merchant interaction outside reach")
	h.room=0
	data.loot=[{"room":0,"xp":5,"at":[1,0]}, {"room":1,"xp":0,"at":[2,0]},
		{"id":42,"room":0,"xp":0,"gear":null,"at":[95,0]}]
	var prompt=game.nearby()
	check(prompt.size()==4 and prompt[0]=="take" and prompt[2]==42,"Loot at pickup limit ignores XP and other rooms")
	check(game.interaction_anchor(prompt)==Vector2(95,-39),"Pickup key directly above item")
	h.x=-1
	check(game.nearby().is_empty(),"No pickup prompt beyond reach")
	data.loot=[]
	var bits=PackedByteArray()
	bits.resize((110*110+7)/8)
	bits.fill(255)
	h.worldFog=Marshalls.raw_to_base64(bits)
	bits.resize((88*67+7)/8)
	h.explored=Marshalls.raw_to_base64(bits)
	var art_ok=true
	for name in game.Scenery.NAMES+["fir","willow","ore","ruin","rock","dummy"]:
		if not game.SCENERY.has(name): art_ok=false
	check(art_ok,"All environment objects have a summit sprite")
	for i in 3:
		var frame=Rect2(Vector2.ZERO,game.SHEETS[i].get_size())
		check(game.CLIPS[i].size()==16 and game.CLIPS[i].all(func(r): return frame.encloses(r) and r.size.x>100 and r.size.y>100),"Complete sprite regions "+str(i))
	check(game.Regions.FORTS.size()==4 and game.Regions.LOOT.size()==12,"Tower tiers, merchant, chest and event frames")
	check(game.db.moonSpecies.size()==13 and game.battle_audio.BEASTS.size()==13,"All creature names and sounds")
	for sound in ["crab","moth"]:
		check(game.battle_audio.bank.get(sound,[]).size()==2,"Sound variants for "+sound)
	for farm in [true,false]:
		var layout=game.Scenery.generate(81,farm,Vector2(1360,930) if farm else Vector2(4100,4100))
		var kinds={}
		for p in layout: kinds[p[1]]=true
		check(kinds.size()==(10 if farm else 29),"Scenery variety "+str(kinds.size()))
	for room in [0,h.id]:
		h.room=room
		actor.room=room
		var edge=game.bounds()
		var saved=h.explored if room>0 else h.worldFog
		await check_rim_fog(h,actor)
		if room>0: h.explored=saved
		else: h.worldFog=saved
		game.update_fog()
		check(game.lava.samples.size()==260,"Server coastline for room "+str(room))
		var rows={}
		var gate_clear=true
		for piece in game.lava.rim_props:
			rows[int(piece[1].position.y/80)]=true
			if absf(piece[0].x)<155 and piece[0].y>675: gate_clear=false
		check(rows==({0:true} if room>0 else {1:true,2:true,3:true,4:true}),"Cliff scenery follows biomes in room "+str(room))
		if room>0: check(gate_clear,"Rim scenery leaves the training exit clear")
		h.x=144
		h.y=floor(edge.y-game.lava.inset(3,.5+.5*h.x/edge.x)-18)
		actor.at=[h.x,h.y]
		await render_world("volcano_%d"%room)
		for sign_pair in [Vector2(-1,-1),Vector2(1,1),Vector2(1,-1),Vector2(-1,1)]:
			var corner=edge*sign_pair
			# Find the actual walkable corner. The old rectangular corner is in lava.
			var p=corner
			for i in 400:
				if game.lava.clearance(p)>=16: break
				p-=sign_pair
			h.x=round(p.x)
			h.y=round(p.y)
			check(game.lava.clearance(p)>=15 and game.lava.clearance(p)<19 and game.lava.clearance(corner)<-60,"Land ends inside rectangular corner "+str(corner))
			actor.at=[h.x,h.y]
			await render_world("border_%d_%d_%d"%[room,sign_pair.x,sign_pair.y])
			await check_pixels(str(corner),corner)
			check(game.lava.visible and game.lava.border==edge,"Lava outside "+str(corner))
			check((game.view_offset()+game.here()).distance_to(game.MID)<1,"Hero centred at "+str(corner))
	h.room=0
	actor.room=0
	h.x=-1280
	h.y=-960
	actor.at=[h.x,h.y]
	data.landmarks=[[h.x-430,h.y]]
	await render_world("remembered")
	check(not game.lava.visible,"No lava in the interior")
	check(game.remembered>0,"Draw explored tower beyond live sight")
	var mini=target(["key","map"])
	check(mini.size==Vector2(200,200) and game.map_zoom==1,"Full world overview in compact frame")
	for zoom in [2,4,2,1]:
		var event=InputEventMouseButton.new()
		event.button_index=MOUSE_BUTTON_WHEEL_UP if zoom>game.map_zoom else MOUSE_BUTTON_WHEEL_DOWN
		event.position=mini.get_center()
		event.pressed=true
		root.push_input(event,true)
		await render_world("zoom"+str(game.map_zoom))
		check(game.map_zoom==zoom,"Map wheel zoom "+str(zoom))
	check(game.map_zoom==1,"Return to overview")

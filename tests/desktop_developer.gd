extends SceneTree

class Driver extends "res://Main.gd":
	var remembered=0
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

func click(action,destination=[]):
	for down in [true,false]:
		var event=InputEventMouseButton.new()
		event.button_index=MOUSE_BUTTON_LEFT
		event.pressed=down
		event.position=target(action if down or not destination else destination).get_center()
		root.push_input(event,true)

func run():
	root.size=Vector2i(2048,800)
	game=Driver.new()
	root.add_child(game)
	game.hero=0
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
	click(["inspect",item.id],["wear",0])
	await view()
	check(game.worn()[0].id==item.id,"Drag issued weapon to shifted equipment slot")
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
	await create_timer(.24).timeout
	await RenderingServer.frame_post_draw
	var next=root.get_texture().get_image()
	for x in range(100,300,5):
		for y in range(100,275,5):
			var pos=center+Vector2i(x*signi(int(corner.x)),y*signi(int(corner.y)))
			var col=image.get_pixelv(pos)
			if col.r>0.5 and col.r>col.b*2: hot+=1
			if abs(col.r-next.get_pixelv(pos).r)>0.08: changes+=1
	check(hot>200 and changes>50,"Animated lava at "+label)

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
	var bits=PackedByteArray()
	bits.resize(1250)
	bits.fill(255)
	h.worldFog=Marshalls.raw_to_base64(bits)
	bits.resize(400)
	h.explored=Marshalls.raw_to_base64(bits)
	for room in [0,h.id]:
		h.room=room
		actor.room=room
		var edge=game.bounds()
		for sign_pair in [Vector2(-1,-1),Vector2(1,1),Vector2(1,-1),Vector2(-1,1)]:
			var corner=edge*sign_pair
			h.x=corner.x
			h.y=corner.y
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

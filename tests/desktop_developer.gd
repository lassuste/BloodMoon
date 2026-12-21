extends SceneTree

class Driver extends "res://Main.gd":
	func save_settings(): pass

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
	game.handle(["exit_match"])
	await view()
	quit(0 if not failures else 1)

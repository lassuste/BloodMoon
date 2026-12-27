extends SceneTree

class Driver extends "res://Main.gd":
	func save_settings(): pass

var game
var guest = preload("res://Session.gd").new()
var remote = {}
var problem = ""

func _initialize():
	run.call_deferred()

func _process(_delta):
	guest.poll()
	return false

func check(condition,label):
	if condition:
		print("OK ",label)
		return true
	push_error(label+" "+problem+" "+game.message)
	quit(1)
	return false

func run():
	game=Driver.new()
	root.add_child(game)
	await process_frame
	game.endpoint.text=OS.get_environment("MOON_ENDPOINT")
	game.hero_lines=true
	game.preferences.fight=75
	AudioServer.set_bus_mute(0,false)
	game.begin(false,game.endpoint.text.is_empty())
	var timeout=Time.get_ticks_msec()+13000
	while game.net.status and Time.get_ticks_msec()<timeout:
		await process_frame
	if not check(game.state.get("phase")==0,"Lobby"): return
	guest.snapshot.connect(func(data): remote=data)
	guest.failed.connect(func(reason): problem=reason)
	guest.begin("Друг",4,game.net.address,false)
	await create_timer(0.9).timeout
	if not check(game.state.p.size()==2 and remote.get("me",0)>0,"Two clients"): return
	game.net.start_match()
	await create_timer(0.9).timeout
	if not check(remote.get("realm") and not game.state.solo and remote.self.hero==4,"LAN match"): return
	var id=remote.me
	var previous=remote.t
	guest.socket.close()
	await create_timer(2.7).timeout
	if not check(remote.me==id and remote.t>previous+1000 and not guest.status,"Resume guest"): return
	guest.send("leave")
	await create_timer(0.75).timeout
	if not check(game.state.phase==5 and game.state.winner==game.state.me,"Victory"): return
	if not check(game.voice.stream==game.lines_by_name.won,"Victory voice for match winner"): return
	guest.stop()
	game.handle(["score",1])
	await create_timer(0.25).timeout
	if not check(game.result_index==1 and game.state.scores.size()==2 and game.state.scores[1].ranks.size()==3,"Match report"): return
	if OS.has_environment("MOON_SHOTS") and DisplayServer.get_name()!="headless":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png(OS.get_environment("MOON_SHOTS").path_join("report.png"))
	game.handle(["rematch"])
	await create_timer(0.75).timeout
	if not check(game.state.phase==2 and game.state.solo,"Rematch"): return
	game.handle(["back"])
	await create_timer(0.75).timeout
	if not check(game.state.phase==0 and not game.player,"Return to lobby"): return
	var effect_playing=game.battle_audio.channels.any(func(channel): return channel.playing)
	if not check(not effect_playing and not game.voice.playing and not game.music.playing and not game.ambience.playing,"Lobby audio stopped"): return
	game.handle(["exit_match"])
	await create_timer(0.35).timeout
	quit(0)

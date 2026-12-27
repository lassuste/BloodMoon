extends Node

const FOLDER = "res://assets/sfx/"
# Indexed by the server's hero and beast sprite numbers.
const ATTACKS = ["bow", "fire", "sword", "knives", "ice", "hammer"]
const SKILLS = ["volley", "inferno", "charge", "shadow", "frost", "thunder"]
const DASHES = ["scout", "ember", "steel", "veil", "snow", "storm"]
const BEASTS = ["skeleton", "bat", "spear", "ghost", "archer", "brute",
	"spitter", "slime", "warden", "mage", "parasite", "crab", "moth"]

var bank := {}
var last_variant := {}
var channels: Array[AudioStreamPlayer] = []
var levels := {}
var next_cue := {}
var step_distance := 0.0

func _ready():
	for file in ResourceLoader.list_directory(FOLDER):
		if file.ends_with(".wav"):
			var key = file.get_basename().get_slice("_", 0)
			if not bank.has(key):
				bank[key] = []
			bank[key].append(load(FOLDER + file))
	for i in 12:
		var channel = AudioStreamPlayer.new()
		add_child(channel)
		channels.append(channel)

func set_levels(preferences):
	for group in ["fight", "ambient"]:
		levels[group] = linear_to_db(maxf(0.00001, preferences[group] / 100.0))
	for channel in channels:
		if channel.playing:
			channel.volume_db = levels[channel.get_meta("group")] + channel.get_meta("gain")

func reset():
	for channel in channels:
		channel.stop()
	step_distance = 0.0
	next_cue.clear()

func play_stream(stream, group, gain = 0.0, pitch = 1.0, distant = false):
	if AudioServer.is_bus_mute(0) or levels[group] <= -90:
		return
	# Keep four channels available for the player's actions and alerts.
	for i in range(4 if distant else 0, channels.size()):
		var channel = channels[i]
		if channel.playing:
			continue
		channel.set_meta("group", group)
		channel.set_meta("gain", gain)
		channel.volume_db = levels[group] + gain
		channel.pitch_scale = pitch
		channel.stream = stream
		channel.play()
		return

func cue(key, gain = 0.0, group = "fight", distance = 0.0, pitch = 1.0):
	if distance >= 460.0:
		return
	var variants = bank[key]
	var index = 0
	if variants.size() > 1:
		index = (last_variant.get(key, -1) + randi_range(1, variants.size()-1)) % variants.size()
	last_variant[key] = index
	var attenuation = 18.0 * smoothstep(25.0, 460.0, distance)
	play_stream(variants[index], group, gain - attenuation, pitch * randf_range(.96, 1.04), distance > 0)

func ready_for(key, tick, interval):
	if tick < next_cue.get(key, 0):
		return false
	next_cue[key] = tick + interval
	return true

func movement(player, old, actor, tick):
	if not actor.moving or actor.dash:
		step_distance = 0.0
		return
	step_distance += Vector2(player.x - old.x, player.y - old.y).length()
	if step_distance < 62 or not ready_for("step", tick, 190):
		return
	step_distance = fmod(step_distance, 62.0)
	var surface = "grass"
	if player.room < 0:
		surface = "cloth" if abs(player.y) < 40 or abs(player.x) < 40 else "stone"
	elif player.room == 0 and player.y > 0:
		surface = "stone"
	cue(surface, -15.0, "ambient")

func equipment(player, old):
	if player.vault and not old.vault:
		cue("chest", -4.0)
	if player.coins > old.coins or (player.room < 0 and player.gold != old.gold):
		cue("coins", -8.0)
	if player.revision == old.revision:
		return
	var before = {}
	for item in old.bag:
		if item.place == -1:
			before[item.slot] = item.id
	for item in player.bag:
		if item.place == -1 and before.get(item.slot) != item.id:
			cue("equip" if item.slot < 2 else "armor", -6.0)
			break

func snapshot(state, previous, prior_units):
	var player = state.self
	var old = previous.self
	var origin = Vector2(player.x, player.y)
	var tick = state.t
	equipment(player, old)
	if player.hp < old.hp:
		cue("hurt", -3.0)
	if player.dash > old.dash:
		cue(DASHES[player.hero], -3.0)
	var known_effects = {}
	for effect in previous.fx:
		known_effects[effect.id] = true
	for effect in state.fx:
		if effect.room != player.room or effect.type < 10 or known_effects.has(effect.id):
			continue
		var distance = origin.distance_to(Vector2(effect.at[0], effect.at[1]))
		cue(SKILLS[int(effect.type)-10], -2.0, "fight", distance)

	for unit in state.units:
		if unit.room != player.room:
			continue
		var prior = prior_units.get(unit.id)
		var distance = origin.distance_to(Vector2(unit.at[0], unit.at[1]))
		if distance >= 460:
			continue
		if unit.id == player.id:
			movement(player, old, unit, tick)
		elif prior and unit.hp < prior.hp and ready_for("hit", tick, 85):
			cue("hit", -6.0, "fight", distance)
		if unit.sprite >= 6:
			var species = BEASTS[int(unit.sprite)-6]
			if unit.wind and (not prior or not prior.wind):
				if ready_for("wind", tick, 90) and ready_for(species, tick, 335):
					cue(species, -5.0, "fight", distance)
			elif not prior and ready_for("arrival", tick, 1100):
				cue(species, -12.0, "ambient", distance, .85)
		elif prior and unit.swing < prior.swing and unit.swing < 250:
			if unit.id == player.id and player.cast > old.cast and unit.weapon:
				continue
			var key = ATTACKS[unit.sprite] if unit.weapon else "fist"
			cue(key, -6.0, "fight", distance, .81 if unit.weapon == 2 else 1.0)

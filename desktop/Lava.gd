extends Node2D

# The hot surface is behind the playfield. Shade only the visible strips outside it.
var border := Vector2.ZERO
var visible_world := Rect2()

func _init():
	z_index=-1
	material=ShaderMaterial.new()
	material.shader=preload("res://lava.gdshader")
	material.set_shader_parameter("cliffs",preload("res://assets/basalt.png"))
	material.set_shader_parameter("channels",preload("res://assets/lava_flow.png"))

func follow(offset: Vector2, screen: Rect2, extent: Vector2):
	var view=Rect2(screen.position-offset,screen.size)
	visible=not Rect2(-extent,extent*2).encloses(view)
	if not visible: return
	position=offset
	if border!=extent:
		border=extent
		material.set_shader_parameter("border",border)
		var farm=border.x!=border.y
		var field=preload("res://assets/farm.png") if farm else preload("res://assets/wild_ground.png")
		material.set_shader_parameter("terrain",field)
		material.set_shader_parameter("field_size",Vector2(field.get_size())*.5 if farm else extent)
	if view!=visible_world:
		visible_world=view
		queue_redraw()

func _draw():
	var inner=visible_world.intersection(Rect2(-border,border*2))
	if not inner.has_area():
		draw_rect(visible_world,Color.WHITE)
		return
	var a=visible_world.position
	var b=visible_world.end
	var l=inner.position
	var r=inner.end
	if a.y<l.y: draw_rect(Rect2(a.x,a.y,b.x-a.x,l.y-a.y),Color.WHITE)
	if r.y<b.y: draw_rect(Rect2(a.x,r.y,b.x-a.x,b.y-r.y),Color.WHITE)
	if a.x<l.x: draw_rect(Rect2(a.x,l.y,l.x-a.x,r.y-l.y),Color.WHITE)
	if r.x<b.x: draw_rect(Rect2(r.x,l.y,b.x-r.x,r.y-l.y),Color.WHITE)

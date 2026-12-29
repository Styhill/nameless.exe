extends Node3D
# Visite des lieux de Nameless avec le rendu de Godot.
# La géométrie vient du jeu d'origine (Nameless.exe --export godot/lieux).

const PLACES := ["crash", "hopital", "ecole", "gare", "chambre", "galerie", "cafe", "port", "phare", "maison"]
const OUTDOOR := ["crash", "gare", "port", "phare"]
# hauteur du miroir : flaques au sol, ou surface de la mer
const MIRROR := {"crash": 0.0, "gare": 0.0, "port": -0.55, "phare": -2.5}

var index := 0
var place: Node3D
var data := {}
var outdoor := false
var rain_on := false

var player := Camera3D.new()
var yaw := 0.0
var pitch := 0.0
var bob := 0.0
var mirror_view := SubViewport.new()
var mirror_cam := Camera3D.new()
var mirror_on := false
var mirror_height := 0.0

var env := Environment.new()
var sky_mat := ShaderMaterial.new()
var moon := DirectionalLight3D.new()
var birds: MultiMeshInstance3D
var rain_root: Node3D
var beams: Array[Node3D] = []
var label := Label.new()
var help := Label.new()


func _ready() -> void:
	player.fov = 68
	player.near = 0.08
	player.far = 400
	add_child(player)
	player.make_current()

	mirror_view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	mirror_view.positional_shadow_atlas_size = 1024
	add_child(mirror_view)
	mirror_cam.cull_mask = 1
	mirror_view.add_child(mirror_cam)
	mirror_cam.make_current()

	_setup_environment()
	_setup_hud()

	var args := OS.get_cmdline_user_args()
	var at := args.find("--captures")
	load_place(0)
	if at >= 0:
		_captures(args[at + 1])
	else:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _setup_environment() -> void:
	sky_mat.shader = preload("res://ciel.gdshader")
	var sky := Sky.new()
	sky.sky_material = sky_mat
	sky.process_mode = Sky.PROCESS_MODE_REALTIME
	sky.radiance_size = Sky.RADIANCE_SIZE_256
	env.background_mode = Environment.BG_SKY
	env.sky = sky
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_white = 6.0
	# occlusion ambiante et lumière renvoyée
	env.ssao_enabled = true
	env.ssao_radius = 0.9
	env.ssao_intensity = 2.4
	env.ssil_enabled = true
	env.ssil_intensity = 0.8
	env.glow_enabled = true
	env.glow_intensity = 0.55
	env.glow_bloom = 0.04
	env.glow_hdr_threshold = 1.0
	env.volumetric_fog_enabled = true
	env.volumetric_fog_length = 48.0
	env.volumetric_fog_anisotropy = 0.35
	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)

	moon.shadow_enabled = true
	moon.light_angular_distance = 1.2 # ombres douces : pénombre qui s'élargit avec la distance
	moon.directional_shadow_max_distance = 60.0
	moon.rotation_degrees = Vector3(-42, -32, 0)
	add_child(moon)
	sky_mat.set_shader_parameter("moon_dir", moon.basis.z)


func _setup_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	label.position = Vector2(28, 20)
	label.add_theme_font_size_override("font_size", 30)
	layer.add_child(label)
	help.text = "ZQSD / flèches : marcher · Maj : courir · souris : regarder · Page préc./suiv. ou 1-0 : changer de lieu · P : pluie · Échap : libérer la souris"
	help.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_LEFT)
	help.position += Vector2(28, -40)
	help.add_theme_font_size_override("font_size", 16)
	help.modulate = Color(1, 1, 1, 0.65)
	layer.add_child(help)


# ---------------------------------------------------------------- chargement

func _read_mesh(path: String, parts: Array) -> ArrayMesh:
	var f := FileAccess.open(path, FileAccess.READ)
	var solid := f.get_32()
	var glow := f.get_32()
	var total := solid + glow
	var pos := f.get_buffer(total * 12).to_vector3_array()
	var nor := f.get_buffer(total * 12).to_vector3_array()
	var col := f.get_buffer(total * 16).to_float32_array() # couleur, puis numéro de matière
	var mesh := ArrayMesh.new()
	var start := 0
	for i in 2:
		var n: int = [solid, glow][i]
		if n > 0:
			var a := []
			a.resize(Mesh.ARRAY_MAX)
			a[Mesh.ARRAY_VERTEX] = pos.slice(start, start + n)
			a[Mesh.ARRAY_NORMAL] = nor.slice(start, start + n)
			a[Mesh.ARRAY_CUSTOM0] = col.slice(start * 4, (start + n) * 4)
			var flags := Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT
			mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, flags)
			mesh.surface_set_material(mesh.get_surface_count() - 1, parts[i])
		start += n
	return mesh


func _materials(floor_material: int, extra := {}) -> Array:
	var world := ShaderMaterial.new()
	world.shader = preload("res://monde.gdshader")
	world.set_shader_parameter("floor_material", floor_material)
	world.set_shader_parameter("wind", 1.0 if outdoor else 0.0)
	var light := ShaderMaterial.new()
	light.shader = preload("res://lueur.gdshader")
	var plane: float = mirror_height if mirror_on else -100.0
	world.set_shader_parameter("mirror_plane", plane)
	light.set_shader_parameter("mirror_plane", plane)
	for key in extra:
		world.set_shader_parameter(key, extra[key])
	return [world, light]


func _instance(mesh: Mesh, parts_shadow := true) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	if not parts_shadow:
		mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	place.add_child(mi)
	return mi


# les surfaces lumineuses ne doivent pas faire d'ombre à leur propre lampe
func _solid_and_glow(mesh: ArrayMesh) -> void:
	var count := mesh.get_surface_count()
	for i in count:
		var one := ArrayMesh.new()
		var flags := Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT
		one.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, mesh.surface_get_arrays(i), [], {}, flags)
		var mat := mesh.surface_get_material(i) as ShaderMaterial
		one.surface_set_material(0, mat)
		_instance(one, not mat.shader.resource_path.ends_with("lueur.gdshader"))


func load_place(i: int) -> void:
	index = posmod(i, PLACES.size())
	var key: String = PLACES[index]
	if place:
		place.free()
	place = Node3D.new()
	add_child(place)
	beams.clear()
	data = JSON.parse_string(FileAccess.get_file_as_string("res://lieux/%s.json" % key))
	outdoor = key in OUTDOOR
	mirror_on = MIRROR.has(key)
	mirror_height = MIRROR.get(key, 0.0)
	mirror_view.render_target_update_mode = SubViewport.UPDATE_ALWAYS if mirror_on else SubViewport.UPDATE_DISABLED
	rain_on = key == "crash"

	_solid_and_glow(_read_mesh("res://lieux/%s.bin" % key, _materials(int(data.floorMaterial))))
	_trees()
	_people(key)
	_lamps()
	_signs()
	_atmosphere(key)
	_water(key)
	_cloth(key)
	_birds()
	_particles(key)
	_rain()

	var spawn: Array = data.spawn
	player.position = Vector3(spawn[0], 1.65, spawn[1])
	yaw = -deg_to_rad(spawn[2])
	pitch = 0.0
	label.text = String(data.title)


func _trees() -> void:
	if data.trees.is_empty():
		return
	var mats := _materials(0)
	for kind in 3:
		var list: Array = data.trees.filter(func(t): return int(t[3]) == kind)
		if list.is_empty():
			continue
		var mm := MultiMesh.new()
		mm.transform_format = MultiMesh.TRANSFORM_3D
		mm.mesh = _read_mesh("res://lieux/arbre%d.bin" % kind, mats)
		mm.instance_count = list.size()
		for n in list.size():
			var t: Array = list[n]
			var b := Basis(Vector3.UP, float(n) * 2.39996).scaled(Vector3.ONE * float(t[2]))
			mm.set_instance_transform(n, Transform3D(b, Vector3(t[0], 0, t[1])))
		var mi := MultiMeshInstance3D.new()
		mi.multimesh = mm
		place.add_child(mi)


func _people(key: String) -> void:
	var mats := _materials(0, {"breathe": 1.0, "wind": 0.0})
	for n in data.npcs.size():
		var who: Dictionary = data.npcs[n]
		var mesh := _read_mesh("res://lieux/%s_perso%d.bin" % [key, n], mats)
		# le maillage est en coordonnées du lieu : on le ramène à ses pieds
		var origin := Vector3(who.pos[0], who.pos[1], who.pos[2])
		var st := ArrayMesh.new()
		for s in mesh.get_surface_count():
			var a := mesh.surface_get_arrays(s)
			var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]
			a[Mesh.ARRAY_VERTEX] = Transform3D(Basis.IDENTITY, -origin) * v
			st.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
			st.surface_set_material(s, mesh.surface_get_material(s))
		_instance(st).position = origin


func _colour(a: Array, at := 0) -> Color:
	return Color(a[at], a[at + 1], a[at + 2])


func _lamps() -> void:
	for l in data.lamps:
		if l[1] < -1.0:
			continue
		var lamp := OmniLight3D.new()
		lamp.position = Vector3(l[0], l[1], l[2])
		var c := _colour(l, 3)
		var strength := maxf(c.r, maxf(c.g, c.b))
		lamp.light_color = c / maxf(strength, 0.01)
		lamp.light_energy = strength * (3.2 if outdoor else 2.2)
		lamp.omni_range = l[6] * 1.15
		lamp.omni_attenuation = 1.1
		lamp.shadow_enabled = true
		lamp.light_size = 0.18 # ombres douces
		lamp.shadow_bias = 0.04
		lamp.light_volumetric_fog_energy = 3.0 if outdoor else 1.6
		if l[1] < 0.9: # écran posé au sol : pas de boule de brume autour
			lamp.light_volumetric_fog_energy = 0.2
			lamp.light_energy *= 0.5
			lamp.light_specular = 0.0
		place.add_child(lamp)


func _signs() -> void:
	var font := ThemeDB.fallback_font
	for s in data.signs:
		var t := Label3D.new()
		t.text = s.text
		t.font_size = 96
		t.outline_size = 0
		t.modulate = _colour(s.ink)
		var size := font.get_multiline_string_size(s.text, HORIZONTAL_ALIGNMENT_CENTER, -1, 96)
		t.pixel_size = minf(s.width / maxf(size.x, 1.0), s.height / maxf(size.y, 1.0))
		t.position = Vector3(s.pos[0], s.pos[1], s.pos[2])
		t.rotation_degrees = Vector3(-90 if s.flat else 0, s.yaw, 0)
		place.add_child(t)


func _atmosphere(key: String) -> void:
	var fog := _colour(data.fog)
	var amb := _colour(data.ambient)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = amb
	env.ambient_light_energy = 0.85 if outdoor else 0.55
	env.tonemap_exposure = 1.15
	env.volumetric_fog_density = 0.018 if outdoor else 0.012
	env.volumetric_fog_albedo = Color(0.75, 0.78, 0.95)
	env.volumetric_fog_emission = fog
	env.volumetric_fog_emission_energy = 0.06 if outdoor else 0.0
	env.volumetric_fog_sky_affect = 0.15
	moon.light_color = _colour(data.moon).lightened(0.35)
	moon.light_energy = 0.9 if outdoor else 0.35
	sky_mat.set_shader_parameter("horizon", Vector3(fog.r, fog.g * 0.9, fog.b) * 0.55)
	sky_mat.set_shader_parameter("clouds", 0.8 if key == "crash" else 0.5)

	# faisceau tournant du phare
	var tower := {"port": Vector3(15, 7.6, -14), "phare": Vector3(0, 12.1, -10.6)}
	if tower.has(key):
		var head := Node3D.new()
		head.position = tower[key]
		place.add_child(head)
		for side in 2:
			var spot := SpotLight3D.new()
			spot.spot_range = 45
			spot.spot_angle = 6
			spot.light_color = Color(1.0, 0.9, 0.6)
			spot.light_energy = 14
			spot.light_volumetric_fog_energy = 14
			spot.rotation_degrees = Vector3(-6, side * 180, 0)
			head.add_child(spot)
		beams.append(head)


func _water(key: String) -> void:
	if mirror_on and key != "phare":
		var puddles := ShaderMaterial.new()
		puddles.shader = preload("res://flaques.gdshader")
		puddles.set_shader_parameter("mirror_tex", mirror_view.get_texture())
		puddles.set_shader_parameter("rain", 1.0 if rain_on else 0.0)
		if key == "crash":
			_plane(Vector3(0, 0.035, 0), Vector2(8, 150), puddles, 0)
		elif key == "gare":
			var b: Array = data.bounds
			puddles.set_shader_parameter("amount", 0.8)
			_plane(Vector3((b[0] + b[1]) / 2, 0.012, (b[2] + b[3]) / 2), Vector2(b[1] - b[0], b[3] - b[2]), puddles, 0)
	if key == "port" or key == "phare":
		var sea := ShaderMaterial.new()
		sea.shader = preload("res://eau.gdshader")
		sea.set_shader_parameter("mirror_tex", mirror_view.get_texture())
		if key == "port":
			_plane(Vector3(0, mirror_height, -66), Vector2(160, 120), sea, 200)
		else:
			_plane(Vector3(0, mirror_height, 0), Vector2(220, 220), sea, 220)
			# le promontoire qui porte la terrasse
			var rock := BoxMesh.new()
			rock.size = Vector3(19, 4, 20)
			var stone := StandardMaterial3D.new()
			stone.albedo_color = Color(0.09, 0.085, 0.11)
			stone.roughness = 0.9
			rock.material = stone
			_instance(rock).position = Vector3(0, -2.05, -2.4)


func _plane(at: Vector3, size: Vector2, mat: Material, cuts: int) -> void:
	var mesh := PlaneMesh.new()
	mesh.size = size
	mesh.subdivide_width = cuts
	mesh.subdivide_depth = cuts
	mesh.material = mat
	var mi := _instance(mesh, false)
	mi.position = at
	mi.layers = 2 # absent du reflet


func _sail(at: Vector3, size: Vector2, turn: float, tint: Color, strength: float, taper := 0.0) -> void:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var n := 24
	for y in n:
		for x in n:
			for corner in [[0, 0], [1, 0], [1, 1], [0, 0], [1, 1], [0, 1]]:
				var u := float(x + corner[0]) / n
				var v := float(y + corner[1]) / n
				var width := size.x * (1.0 - taper * (1.0 - v))
				st.set_uv(Vector2(u, v))
				st.set_normal(Vector3(0, 0, 1))
				st.add_vertex(Vector3(u * width, (0.5 - v) * size.y, 0))
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://voile.gdshader")
	mat.set_shader_parameter("tint", tint)
	mat.set_shader_parameter("strength", strength)
	var mi := _instance(st.commit())
	mi.material_override = mat
	mi.position = at
	mi.rotation_degrees.y = turn


func _cloth(key: String) -> void:
	if key == "port":
		_sail(Vector3(-8.04, 2.45, 2.5), Vector2(1.0, 1.3), 0, Color(0.79, 0.75, 0.85), 0.2)
		_sail(Vector3(0.05, 2.0, -8), Vector2(1.45, 2.35), 0, Color(0.88, 0.85, 0.93), 0.26, 0.92)
	elif key == "maison":
		for x in [-0.95, 0.95]:
			_sail(Vector3(x, 1.75, -4.05), Vector2(0.45, 1.6), 0 if x < 0 else 180, Color(0.55, 0.2, 0.22), 0.05)


# ---------------------------------------------------------------- ciel vivant et particules

func _birds() -> void:
	birds = null
	if not outdoor:
		return
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for side in [-1.0, 1.0]:
		for v in [Vector3(0, 0, -0.14), Vector3(side * 0.75, 0, 0.1), Vector3(0, 0, 0.12)]:
			st.add_vertex(v)
	var mesh := st.commit()
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://oiseau.gdshader")
	mesh.surface_set_material(0, mat)
	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.mesh = mesh
	mm.instance_count = 14
	birds = MultiMeshInstance3D.new()
	birds.multimesh = mm
	birds.custom_aabb = AABB(Vector3(-90, 0, -90), Vector3(180, 60, 180))
	place.add_child(birds)


func _move_birds() -> void:
	if not birds:
		return
	var t := Time.get_ticks_msec() / 1000.0
	for i in birds.multimesh.instance_count:
		var flock := i / 7
		var turn := t * (0.07 if flock == 0 else -0.05) + flock * 2.6 + (i % 7) * 0.035
		var radius := 26.0 + flock * 16.0 + (i % 7) * 1.3
		var at := Vector3(cos(turn) * radius, 11.0 + flock * 5.0 + sin(t * 0.7 + i) * 0.7 + (i % 7) * 0.35, sin(turn) * radius - 6.0)
		var heading := Basis(Vector3.UP, -turn + (PI if flock == 1 else 0.0))
		birds.multimesh.set_instance_transform(i, Transform3D(heading, at))


func _dot(size: Vector2, colour: Color, glow := true, billboard := BaseMaterial3D.BILLBOARD_PARTICLES) -> QuadMesh:
	var grad := Gradient.new()
	grad.set_color(0, Color.WHITE)
	grad.set_color(1, Color(1, 1, 1, 0))
	var tex := GradientTexture2D.new()
	tex.gradient = grad
	tex.fill = GradientTexture2D.FILL_RADIAL
	tex.fill_from = Vector2(0.5, 0.5)
	tex.fill_to = Vector2(0.5, 0.0)
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD if glow else BaseMaterial3D.BLEND_MODE_MIX
	mat.albedo_color = colour
	mat.albedo_texture = tex
	mat.billboard_mode = billboard
	mat.billboard_keep_scale = true
	var quad := QuadMesh.new()
	quad.size = size
	quad.material = mat
	return quad


func _emitter(parent: Node3D, count: int, life: float, box: Vector3, mesh: Mesh, gravity: Vector3, speed: float, sway := 0.0) -> GPUParticles3D:
	var pm := ParticleProcessMaterial.new()
	pm.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	pm.emission_box_extents = box
	pm.gravity = gravity
	pm.direction = Vector3(1, 0, 0.3)
	pm.spread = 180
	pm.initial_velocity_min = speed * 0.4
	pm.initial_velocity_max = speed
	pm.scale_min = 0.5
	pm.scale_max = 1.3
	if sway > 0.0:
		pm.turbulence_enabled = true
		pm.turbulence_noise_strength = sway
		pm.turbulence_noise_scale = 2.0
		pm.turbulence_influence_min = 0.05
		pm.turbulence_influence_max = 0.15
	var p := GPUParticles3D.new()
	p.amount = count
	p.lifetime = life
	p.preprocess = life
	p.process_material = pm
	p.draw_pass_1 = mesh
	p.visibility_aabb = AABB(Vector3(-30, -12, -30), Vector3(60, 24, 60))
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	p.layers = 2
	parent.add_child(p)
	return p


func _particles(key: String) -> void:
	if outdoor:
		# lucioles et feuilles portées par le vent
		if key != "crash":
			var fly := _emitter(place, 60, 7.0, Vector3(14, 1.2, 10), _dot(Vector2(0.05, 0.05), Color(1.6, 1.3, 0.5)), Vector3.ZERO, 0.15, 1.0)
			fly.position = Vector3(0, 1.3, 0)
		var leaf := _emitter(place, 90, 8.0, Vector3(16, 2.5, 14), _dot(Vector2(0.09, 0.05), Color(0.16, 0.1, 0.07), false), Vector3(0.25, -0.18, 0.05), 0.5, 1.5)
		leaf.position = Vector3(0, 3, 0)
	else:
		# poussière dans la lumière des lampes
		for l in data.lamps:
			var dust := _emitter(place, 70, 9.0, Vector3(1.3, 1.1, 1.3), _dot(Vector2(0.012, 0.012), Color(1.0, 0.85, 0.6, 0.55)), Vector3(0, -0.01, 0), 0.04, 0.25)
			dust.position = Vector3(l[0], l[1] - 1.2, l[2])


func _rain() -> void:
	if rain_root:
		if is_instance_valid(rain_root):
			rain_root.queue_free()
		rain_root = null
	if not rain_on:
		return
	rain_root = Node3D.new()
	place.add_child(rain_root)
	var drop := _dot(Vector2(0.012, 0.42), Color(0.55, 0.65, 0.95, 0.55), true, BaseMaterial3D.BILLBOARD_FIXED_Y)
	var fall := _emitter(rain_root, 2600, 0.7, Vector3(11, 0.3, 11), drop, Vector3(0.6, -9, 0), 0.0)
	fall.position.y = 6.0
	(fall.process_material as ParticleProcessMaterial).initial_velocity_min = 0.0
	var splash := _emitter(rain_root, 320, 0.22, Vector3(8, 0.01, 8), _dot(Vector2(0.07, 0.035), Color(0.5, 0.6, 0.85, 0.6)), Vector3(0, -2, 0), 0.0)
	splash.position.y = 0.05


# ---------------------------------------------------------------- jeu

func _blocked(x: float, z: float) -> bool:
	var r := 0.28
	var b: Array = data.bounds
	if x - r < b[0] or x + r > b[1] or z - r < b[2] or z + r > b[3]:
		return true
	for w in data.walls:
		if x + r > w[0] and x - r < w[2] and z + r > w[1] and z - r < w[3]:
			return true
	for n in data.npcs:
		if Vector2(x - n.pos[0], z - n.pos[2]).length() < r + 0.3:
			return true
	return false


func _unhandled_input(e: InputEvent) -> void:
	if e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		yaw -= e.relative.x * 0.0023
		pitch = clampf(pitch - e.relative.y * 0.0023, -1.3, 1.3)
	elif e is InputEventMouseButton and e.pressed:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	elif e is InputEventKey and e.pressed and not e.echo:
		if e.keycode == KEY_ESCAPE:
			if Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
				Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
			else:
				get_tree().quit()
		elif e.keycode == KEY_PAGEDOWN:
			load_place(index + 1)
		elif e.keycode == KEY_PAGEUP:
			load_place(index - 1)
		elif e.physical_keycode >= KEY_0 and e.physical_keycode <= KEY_9:
			load_place(posmod(e.physical_keycode - KEY_1, 10))
		elif e.keycode == KEY_P:
			rain_on = not rain_on
			_rain()


func _down(keys: Array) -> bool:
	for k in keys:
		if Input.is_physical_key_pressed(k):
			return true
	return false


func _process(dt: float) -> void:
	var move := Vector2(
		float(_down([KEY_D, KEY_RIGHT])) - float(_down([KEY_A, KEY_LEFT])),
		float(_down([KEY_S, KEY_DOWN])) - float(_down([KEY_W, KEY_UP])))
	if move != Vector2.ZERO:
		var run := 4.6 if Input.is_key_pressed(KEY_SHIFT) else 2.7
		var step := move.normalized().rotated(-yaw) * run * dt
		if not _blocked(player.position.x + step.x, player.position.z):
			player.position.x += step.x
		if not _blocked(player.position.x, player.position.z + step.y):
			player.position.z += step.y
		bob += dt * run * 2.4
		player.position.y = 1.65 + sin(bob) * 0.025
	player.rotation = Vector3(pitch, yaw, 0)

	if rain_root:
		rain_root.position = Vector3(player.position.x, 0, player.position.z)
	for b in beams:
		b.rotation.y += dt * 0.6
	_move_birds()

	# la caméra du reflet : la nôtre, vue de l'autre côté du miroir
	if mirror_on:
		var size := get_viewport().get_visible_rect().size
		mirror_view.size = Vector2i(size * 0.5)
		mirror_cam.fov = player.fov
		mirror_cam.near = player.near
		mirror_cam.far = player.far
		mirror_cam.position = Vector3(player.position.x, 2.0 * mirror_height - player.position.y, player.position.z)
		mirror_cam.rotation = Vector3(-pitch, yaw, 0)


# ---------------------------------------------------------------- captures (vérification)

const VIEWS := {
	"crash": [[0.5, 3.5, -35, -8], [-2.2, 6.0, 8, 4]],
	"hopital": [[-0.4, 7.8, 45, -6], [8, 0.8, -75, -2]],
	"gare": [[11, 2, -68, 2], [-3, 0, -95, 4]],
	"port": [[11, 7, -62, -3], [0, 2, 0, -4], [0, 2, 180, 8], [-2, 0.5, -55, -5]],
	"phare": [[0, 5.4, 0, 4], [5, 1, -60, -6]],
	"maison": [[0, 5.4, 0, -7], [-2, -2, 115, -6]],
}


func _captures(dir: String) -> void:
	DirAccess.make_dir_recursive_absolute(dir)
	var log := PackedStringArray()
	for i in PLACES.size():
		load_place(i)
		var spawn: Array = data.spawn
		var views: Array = VIEWS.get(PLACES[i], [[spawn[0], spawn[1], spawn[2], -5]])
		for v in views.size():
			var w: Array = views[v]
			player.position = Vector3(w[0], 1.65, w[1])
			yaw = -deg_to_rad(w[2])
			pitch = deg_to_rad(w[3])
			await get_tree().create_timer(2.0).timeout
			await RenderingServer.frame_post_draw
			get_viewport().get_texture().get_image().save_png("%s/%s_%d.png" % [dir, PLACES[i], v + 1])
			log.append("%s_%d : %d images/s" % [PLACES[i], v + 1, Engine.get_frames_per_second()])
	FileAccess.open(dir + "/journal.txt", FileAccess.WRITE).store_string("\n".join(log))
	get_tree().quit()

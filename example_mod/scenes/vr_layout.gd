@tool
extends Node3D

const VERSION := 3

@export_tool_button("Write config") var write_action := _write

@export var config_path := "%APPDATA%/Pratfall/pratfallvr_panels.cfg"

func _resolve_path() -> String:
	var path := config_path
	if path.contains("%APPDATA%"):
		path = path.replace("%APPDATA%", OS.get_environment("APPDATA").replace("\\", "/"))
	return path

@export var left_panel: Node3D
@export var right_panel: Node3D
@export var prompt_panel: Node3D
@export var pickaxe_aim: Node3D

func _write() -> void:
	var path := _resolve_path()
	var config := ConfigFile.new()
	config.load(path)

	_store(config, "left", left_panel)
	_store(config, "right", right_panel)
	_store(config, "prompt", prompt_panel)
	_store(config, "pickaxe_aim", pickaxe_aim)

	config.set_value("meta", "version", VERSION)

	var error := config.save(path)
	if error == OK:
		print("[VrLayout] wrote ", path)
	else:
		push_error("[VrLayout] could not write %s (%d)" % [path, error])

func _store(config: ConfigFile, section: String, node: Node3D) -> void:
	if node == null:
		push_warning("[VrLayout] '%s' is not assigned" % section)
		return

	config.set_value(section, "offset", node.position)
	config.set_value(section, "euler", node.rotation_degrees)

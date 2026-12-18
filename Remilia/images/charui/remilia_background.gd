extends Control

# 蕾米莉亚选人背景控制脚本：
# - 默认循环播放 101_Idle 并定期眨眼（401_Idle）
# - 点击蕾米莉亚立绘时播放表情/口型动画、轻弹反馈与精选主页语音

const SELECT_VOICE_DIR := "res://Remilia/audio/voices/select"

const CLICK_REACTIONS := [
	["402_Smile", "502_Smile"],
	["406_Seriously", "506_Seriously"],
	["405_Surprised", "505_Surprised"],
	["403_Angry", "503_Angry"],
]

@onready var _spine_anchor: Control = get_node_or_null("%SpineAnchor")
@onready var _spine: SpineSprite = get_node_or_null("%StandingSpine")

var _blink_timer: float = 2.4
var _reaction_reset_timer: float = 0.0
var _click_idx: int = 0
var _base_spine_scale: Vector2 = Vector2(0.95, 0.95)
var _bounce_tween: Tween = null

var _voice_player: AudioStreamPlayer
var _select_voices: Array = []
var _last_voice_idx: int = -1


func _ready() -> void:
	_voice_player = AudioStreamPlayer.new()
	_voice_player.name = "RemiliaSelectVoicePlayer"
	_voice_player.bus = _resolve_sfx_bus()
	add_child(_voice_player)

	_select_voices = _scan_audio_streams(SELECT_VOICE_DIR)

	if _spine != null:
		_base_spine_scale = _spine.scale
		var state := _spine.get_animation_state()
		if state != null:
			state.set_animation("101_Idle", true, 0)


func _process(delta: float) -> void:
	if _spine == null:
		return

	if _reaction_reset_timer > 0.0:
		_reaction_reset_timer -= delta
		if _reaction_reset_timer <= 0.0:
			var st := _spine.get_animation_state()
			if st != null:
				st.clear_track(2)
				st.set_animation("401_Idle", false, 1)
			_blink_timer = randf_range(2.2, 4.0)
		return

	_blink_timer -= delta
	if _blink_timer <= 0.0:
		_blink_timer = randf_range(3.0, 5.5)
		var state := _spine.get_animation_state()
		if state != null:
			state.set_animation("401_Idle", false, 1)


func _input(event: InputEvent) -> void:
	if not is_visible_in_tree():
		return
	if not (event is InputEventMouseButton):
		return
	var mb := event as InputEventMouseButton
	if mb.button_index != MOUSE_BUTTON_LEFT or not mb.pressed:
		return
	if not _is_click_on_remilia(mb.position):
		return
	_on_remilia_clicked()


func _is_click_on_remilia(screen_pos: Vector2) -> bool:
	if _spine == null:
		return false

	# 避让前景 UI 按钮（出发、返回、角色图标栏、进阶等）
	var vp := get_viewport()
	if vp != null:
		var hovered := vp.gui_get_hovered_control()
		if hovered != null and hovered != self and not is_ancestor_of(hovered):
			if hovered is BaseButton or hovered.mouse_filter == Control.MOUSE_FILTER_STOP:
				return false

	return _get_spine_screen_rect().has_point(screen_pos)


func _get_spine_screen_rect() -> Rect2:
	var fallback_center := Vector2(size.x * 0.60, size.y * 0.52)
	if _spine_anchor != null:
		fallback_center = _spine_anchor.global_position
	var fallback := Rect2(fallback_center - Vector2(280.0, 380.0), Vector2(560.0, 760.0))

	if _spine == null:
		return fallback
	var skel := _spine.get_skeleton()
	if skel == null:
		return fallback
	var local_b: Rect2 = skel.get_bounds()
	if local_b.size.x < 10.0 or local_b.size.y < 10.0:
		return fallback

	var xform := _spine.get_global_transform_with_canvas()
	var p1 := xform * local_b.position
	var p2 := xform * (local_b.position + local_b.size)
	var rect := Rect2(
		Vector2(minf(p1.x, p2.x), minf(p1.y, p2.y)),
		Vector2(absf(p2.x - p1.x), absf(p2.y - p1.y))
	)
	return rect.grow(-40.0)


func _on_remilia_clicked() -> void:
	var pair: Array = CLICK_REACTIONS[_click_idx % CLICK_REACTIONS.size()]
	_click_idx += 1
	_play_standing_reaction(pair[0], pair[1], 1.6)
	_play_bounce(1.038)
	_play_voice_from_pool(_select_voices)


func _play_standing_reaction(expr_anim: String, talk_anim: String, hold_sec: float) -> void:
	if _spine == null:
		return
	var data := _spine.get_skeleton_data_res()
	var state := _spine.get_animation_state()
	if data == null or state == null:
		return
	if data.find_animation(expr_anim) != null:
		state.set_animation(expr_anim, false, 1)
	if data.find_animation(talk_anim) != null:
		state.set_animation(talk_anim, false, 2)
	_reaction_reset_timer = hold_sec


func _play_bounce(peak_mult: float) -> void:
	if _spine == null:
		return
	if _bounce_tween != null and _bounce_tween.is_valid():
		_bounce_tween.kill()
	_spine.scale = _base_spine_scale * peak_mult
	_bounce_tween = create_tween()
	_bounce_tween.set_trans(Tween.TRANS_BACK)
	_bounce_tween.set_ease(Tween.EASE_OUT)
	_bounce_tween.tween_property(_spine, "scale", _base_spine_scale, 0.28)


func _play_voice_from_pool(pool: Array) -> void:
	if _voice_player == null or pool.is_empty():
		return
	if not bool(ProjectSettings.get_setting("remilia/voice_enabled", true)):
		return
	var vol_db := float(ProjectSettings.get_setting("remilia/voice_volume_db", 0.0))
	if vol_db <= -79.0:
		return
	var idx := randi() % pool.size()
	if pool.size() > 1 and idx == _last_voice_idx:
		idx = (idx + 1) % pool.size()
	_last_voice_idx = idx
	var stream := ResourceLoader.load(pool[idx]) as AudioStream
	if stream != null:
		_voice_player.volume_db = vol_db
		_voice_player.stream = stream
		_voice_player.play()
		var len_sec := stream.get_length()
		if len_sec > 0.0:
			_reaction_reset_timer = maxf(_reaction_reset_timer, clampf(len_sec, 1.5, 3.2))


func _resolve_sfx_bus() -> StringName:
	for candidate in ["SFX", "Sfx", "sfx"]:
		if AudioServer.get_bus_index(candidate) >= 0:
			return StringName(candidate)
	return &"Master"


func _scan_audio_streams(dir_path: String) -> Array:
	var results: Array = []
	var seen := {}
	var dir := DirAccess.open(dir_path)
	if dir == null:
		return results
	dir.list_dir_begin()
	var fname := dir.get_next()
	while fname != "":
		if not dir.current_is_dir():
			var clean := fname
			if clean.ends_with(".import"):
				clean = clean.substr(0, clean.length() - 7)
			var lower := clean.to_lower()
			if lower.ends_with(".wav") or lower.ends_with(".ogg") or lower.ends_with(".mp3"):
				var full := dir_path + "/" + clean
				if not seen.has(full) and ResourceLoader.exists(full):
					seen[full] = true
					results.append(full)
		fname = dir.get_next()
	dir.list_dir_end()
	results.sort()
	return results

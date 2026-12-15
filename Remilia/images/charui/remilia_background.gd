extends Control

@onready var _spine: SpineSprite = get_node_or_null("%StandingSpine")
var _blink_timer: float = 2.4

func _ready() -> void:
	if _spine == null:
		return
	var state := _spine.get_animation_state()
	if state != null:
		state.set_animation("101_Idle", true, 0)

func _process(delta: float) -> void:
	if _spine == null:
		return
	_blink_timer -= delta
	if _blink_timer <= 0.0:
		_blink_timer = randf_range(3.0, 5.5)
		var state := _spine.get_animation_state()
		if state != null:
			state.set_animation("401_Idle", false, 1)

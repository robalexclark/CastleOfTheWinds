# Run from the worktree with Desktop/run --headless --script ../Checks/orbit.gd
extends SceneTree

func _initialize():
    run.call_deferred()

func right_drag(distance, send_motion = true):
    var press = InputEventMouseButton.new()
    press.button_index = MOUSE_BUTTON_RIGHT
    press.position = Vector2(375, 325)
    press.pressed = true
    root.push_input(press, true)
    var motion = InputEventMouseMotion.new()
    motion.position = press.position + Vector2(distance, 0)
    motion.button_mask = MOUSE_BUTTON_MASK_RIGHT
    if send_motion:
        root.push_input(motion, true)
    var release = press.duplicate()
    release.position = motion.position
    release.pressed = false
    root.push_input(release, true)

func run():
    var game = load("res://Main.tscn").instantiate()
    root.add_child(game)
    await process_frame
    var camera = root.get_camera_3d()
    var original = camera.basis
    right_drag(225)
    var quarter = camera.basis
    right_drag(-225, false)
    if not is_zero_approx(original.x.dot(quarter.x)) or not camera.basis.is_equal_approx(original):
        push_error("Quarter turn or reverse drag failed")
        quit(1)
        return
    right_drag(2)
    await process_frame
    var buttons = game.find_children("*", "Button", true, false)
    var menu_open = buttons.any(func(b): return b.is_visible_in_tree() and b.text == "Wait one turn")
    if not camera.basis.is_equal_approx(original) or not menu_open:
        push_error("A short right click should open the actions menu without rotating")
        quit(1)
        return
    print("PASS right drag, reverse and short click")
    quit()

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
    game.StartDemo()
    await process_frame
    var camera = root.get_camera_3d()
    var hero = game.find_child("HeroModel", true, false).get_parent()
    hero.rotation.y = PI / 4
    var heading = hero.basis.z
    var original = camera.basis
    right_drag(225)
    await process_frame
    await process_frame
    var progress = original.x.dot(camera.basis.x)
    if progress <= 0.0 or progress >= 1.0:
        push_error("Expected an intermediate angle on the way to a quarter turn")
        quit(1)
        return
    await create_timer(0.55).timeout
    var quarter = camera.basis
    right_drag(-225, false)
    await create_timer(0.55).timeout
    if not is_zero_approx(original.x.dot(quarter.x)) or not camera.basis.is_equal_approx(original):
        push_error("Quarter turn or reverse drag failed")
        quit(1)
        return
    var turn = InputEventKey.new()
    turn.keycode = KEY_E
    turn.pressed = true
    root.push_input(turn, true)
    await process_frame
    await process_frame
    var angle = original.x.angle_to(camera.basis.x)
    if angle <= 0.0 or angle >= PI/4:
        push_error("Keyboard turn should ease toward 45 degrees")
        quit(1)
        return
    await create_timer(0.55).timeout
    if not is_equal_approx(original.x.angle_to(camera.basis.x), PI/4):
        push_error("Keyboard turn did not settle at 45 degrees")
        quit(1)
        return
    original = camera.basis
    right_drag(2)
    await process_frame
    var buttons = game.find_children("*", "Button", true, false)
    var menu_open = buttons.any(func(b): return b.is_visible_in_tree() and b.text == "Wait one turn")
    if not camera.basis.is_equal_approx(original) or not menu_open:
        push_error("A short right click should open the actions menu without rotating")
        quit(1)
        return
    for caption in ["Magic Arrow", "Cold Bolt", "Equipment", "I    Inventory"]:
        if not buttons.any(func(b): return b.is_visible_in_tree() and b.text.begins_with(caption) and b.icon != null):
            push_error("Missing icon or name for " + caption)
            quit(1)
            return
    buttons.filter(func(b): return b.is_visible_in_tree() and b.text == "Equipment")[0].pressed.emit()
    await process_frame
    for item in ["Normal Dagger", "Normal Gauntlets"]:
        if not game.find_children("*", "Button", true, false).any(func(b): return b.is_visible_in_tree() and b.text.ends_with(item) and b.icon != null):
            push_error("Missing equipment icon or name for " + item)
            quit(1)
            return
    game.find_children("*", "Button", true, false).filter(func(b): return b.is_visible_in_tree() and b.text == "Back to quick slots")[0].pressed.emit()
    await process_frame
    var search = game.find_children("*", "Button", true, false).filter(func(b): return b.is_visible_in_tree() and b.text == "Search")
    if search.size() != 1:
        push_error("Expected search on reopening the menu")
        quit(1)
        return
    search[0].pressed.emit()
    await process_frame
    if not game.find_children("*", "Label", true, false).any(func(label): return label.text.contains("You are interrupted!")):
        push_error("Missing search interruption during the kobold encounter")
        quit(1)
        return
    if not game.find_child("HeroModel", true, false).get_parent().basis.z.is_equal_approx(heading):
        push_error("Camera rotation and search should preserve the hero's map heading")
        quit(1)
        return
    print("PASS hero heading survives camera rotation and search")
    print("PASS right-click search and interruption")
    print("PASS quick slot and equipment icons")
    print("PASS smooth drag, fast reverse, keyboard easing and short click")
    quit()

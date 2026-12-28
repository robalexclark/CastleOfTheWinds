# Run with a clean XDG_DATA_HOME and COTW_ROOT pointing at an empty directory.
extends SceneTree

func _initialize():
    check.call_deferred()

func button(prefix):
    for node in root.find_children("*", "Button", true, false):
        if node.is_visible_in_tree() and node.text.begins_with(prefix):
            return node
    return null

func check():
    var scene = load("res://Main.tscn")
    var game = scene.instantiate()
    root.add_child(game)
    await process_frame
    for act in [0, 1, 2]:
        var browse = button("Browse for CASTLE%d" % max(act, 1))
        if not browse:
            push_error("Missing game file chooser")
            quit(1)
            return
        browse.pressed.emit()
        var path = "res://../../castwind/castle%d/CASTLE%d.EXE" % [act, act]
        game.find_children("*", "FileDialog", true, false)[0].file_selected.emit(ProjectSettings.globalize_path(path))
        await process_frame
    game.queue_free()
    await process_frame
    root.add_child(scene.instantiate())
    await process_frame
    if not button("New campaign"):
        push_error("Game paths were not retained")
        quit(1)
        return
    print("PASS missing files, invalid selection and remembered game paths")
    quit()

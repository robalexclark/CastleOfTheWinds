# Run with an isolated XDG_DATA_HOME. Exercise the two acts with an isolated checkpoint.
extends SceneTree

var game
var failed := false

func _initialize():
    run.call_deferred()

func visible_text(prefix):
    for node in game.find_children("*", "Control", true, false):
        if (node is Label or node is Button) and node.is_visible_in_tree() and node.text.begins_with(prefix):
            return node
    return null

func expect(prefix):
    if not visible_text(prefix):
        failed = true
        push_error("Expected visible text " + prefix)
        quit(1)

func choose(text):
    if failed: return
    var button = visible_text(text)
    if not (button is Button) or button.disabled:
        failed = true
        push_error("Missing or disabled button " + text)
        quit(1)
        return
    button.pressed.emit()
    await process_frame

func press(code):
    var key = InputEventKey.new()
    key.keycode = code
    key.pressed = true
    root.push_input(key, true)
    await process_frame

func load_save(file):
    var dialogs = game.find_children("*", "FileDialog", true, false)
    if dialogs.is_empty():
        push_error("No save chooser")
        quit(1)
        return
    var path = ProjectSettings.globalize_path("res://../../CastleOfTheWinds/evidence/ghidra/" + file)
    dialogs[0].file_selected.emit(path)
    await process_frame

func run():
    if FileAccess.file_exists("user://journey.sav"):
        push_error("Use a fresh XDG_DATA_HOME to protect the campaign checkpoint")
        quit(1)
        return
    game = load("res://Main.tscn").instantiate()
    root.add_child(game)
    await process_frame
    await choose("New campaign")
    await choose("Begin journey")
    await choose("Enter the village")
    expect("◆  ACT I   /   THE VILLAGE")
    var gate = game.find_child("RoadGate", true, false)
    var labels = game.find_children("*", "Label3D", true, false)
    if not gate or gate.position != Vector3(13, 0, 0) or labels.any(func(label): return label.text == "Passage"):
        push_error("Expected the open gate at the north end of the village road")
        quit(1)
        return
    for code in [KEY_LEFT, KEY_LEFT, KEY_DOWN, KEY_LEFT]:
        await press(code)
    expect("Bjorn the Blacksmith")
    await choose("Normal Suit of Leather Armor")
    await choose("Accept")
    await choose("Leave")
    await choose("Normal Suit of Leather Armor")
    expect("LEVEL 1      ·      450 coins")
    await press(KEY_I)
    expect("EQUIPPED")
    expect("PACK")
    await choose("Return")
    await press(KEY_F5)
    expect("Checkpoint saved.")
    await press(KEY_ESCAPE)
    await choose("Continue campaign")
    expect("LEVEL 1      ·      450 coins")
    await press(KEY_ESCAPE)
    await choose("New campaign")
    await choose("Begin journey")
    await choose("Enter the village")
    for i in 17:
        await press(KEY_UP)
    expect("◆  ACT I   /   NORTHERN PASS")
    gate = game.find_child("RoadGate", true, false)
    if not gate or gate.position != Vector3(10, 0, 39):
        push_error("Missing return gate")
        quit(1)
        return
    for step in "1".repeat(32) + "331333333133331331111" + "1".repeat(6):
        await press(KEY_UP if step == "1" else KEY_RIGHT)
    await press(KEY_PAGEUP)
    await choose("Travel and actions")
    expect("Position   25, 32")
    await choose("Return")
    await press(KEY_ESCAPE)
    await choose("Import a victorious hero")
    await load_save("application-save-page15-winner-episode-1.bin")
    await choose("Continue")
    expect("◆  ACT II   /   THE KEEP")
    await press(KEY_UP)
    await press(KEY_F5)
    expect("Checkpoint saved.")
    await press(KEY_UP)
    await press(KEY_F9)
    await choose("Travel and actions")
    expect("Position   28, 22")
    await choose("Return")
    await press(KEY_ESCAPE)
    await choose("Load a save")
    await load_save("episode-2-application-save-page15.bin")
    var keys = {"1": KEY_UP, "5": KEY_DOWN, "7": KEY_LEFT, "8": KEY_HOME}
    var descent = "1" + "8".repeat(15) + "7" + "8".repeat(23) + "1"
    for step in descent + "1".repeat(9) + "7".repeat(7) + "771111175":
        await press(keys[step])
    expect("◆  ACT II   /   DEPTH  2\nHealth  3 /")
    var actors = game.find_children("*", "Label3D", true, false)
    if not actors.any(func(actor): return actor.text == "Huge Ogre"):
        push_error("Missing Huge Ogre")
        quit(1)
        return
    if not failed:
        print("PASS village gates, diagonal passage, new hero, trade, equipment, import, checkpoints, Act II descent and recorded Huge Ogre")
        quit()

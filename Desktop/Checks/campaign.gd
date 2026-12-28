# Run with an isolated XDG_DATA_HOME. Exercise the two acts with an isolated checkpoint.
extends SceneTree

var game
var failed := false

func _initialize():
    run.call_deferred()

func visible_text(prefix, buttons_only = false):
    for node in game.find_children("*", "Control", true, false):
        if (node is Button or (not buttons_only and node is Label)) and node.is_visible_in_tree() and node.text.begins_with(prefix):
            return node
    return null

func expect(prefix):
    if not visible_text(prefix):
        failed = true
        push_error("Expected visible text " + prefix)
        quit(1)

func choose(text):
    if failed: return
    var button = visible_text(text, true)
    if not (button is Button) or button.disabled:
        failed = true
        push_error("Missing or disabled button " + text)
        quit(1)
        return
    button.pressed.emit()
    await process_frame

func use_and_wait(spell):
    var pack_button = visible_text("I    Inventory")
    await choose(spell)
    var deadline = Time.get_ticks_msec() + 5000
    while is_instance_valid(pack_button) and pack_button.is_inside_tree():
        if Time.get_ticks_msec() > deadline:
            push_error("Spell did not finish " + spell)
            quit(1)
            return
        await process_frame

func press(code):
    var key = InputEventKey.new()
    key.keycode = code
    key.pressed = true
    root.push_input(key, true)
    await process_frame

func click_tile(x, y, button = MOUSE_BUTTON_LEFT):
    await click_at(root.get_camera_3d().unproject_position(Vector3(x, 0, y)), button)

func click_at(at, button):
    for down in [true, false]:
        var click = InputEventMouseButton.new()
        click.button_index = button
        click.position = at
        click.pressed = down
        root.push_input(click, true)
        await process_frame

func inventory_item(prefix):
    var inventory = game.find_child("Inventory", true, false)
    if inventory:
        for button in inventory.find_children("*", "Button", true, false):
            if not button.icon or button.disabled: continue
            if button.accessibility_name.begins_with(prefix) or button.accessibility_name.ends_with("·   " + prefix):
                return button
    push_error("Missing inventory action " + prefix)
    failed = true
    quit(1)
    return null

func inventory_click(prefix):
    await process_frame
    var button = inventory_item(prefix)
    if button:
        await click_at(button.get_global_rect().get_center(), MOUSE_BUTTON_LEFT)

func inventory_drag(prefix, destination, accepted = true, cancel = false):
    await process_frame
    var source = inventory_item(prefix)
    if not source: return
    var start = source.get_global_rect().get_center()
    var target = game.find_child("Inventory", true, false).find_child(destination, true, false)
    var end = target.get_global_rect().get_center()
    var click = InputEventMouseButton.new()
    click.button_index = MOUSE_BUTTON_LEFT
    click.position = start
    click.pressed = true
    root.push_input(click, true)
    for point in [start + Vector2(16, 0), end]:
        var motion = InputEventMouseMotion.new()
        motion.position = point
        motion.relative = point - start
        motion.button_mask = MOUSE_BUTTON_MASK_LEFT
        root.push_input(motion, true)
        await process_frame
    if cancel:
        await press(KEY_ESCAPE)
    click = click.duplicate()
    click.position = end
    click.pressed = false
    root.push_input(click, true)
    await process_frame
    var item = inventory_item(prefix)
    if not item: return
    var area = game.find_child("Inventory", true, false).find_child(destination, true, false)
    if root.gui_is_drag_successful() != accepted or (item == area or area.is_ancestor_of(item)) != accepted:
        push_error("Unexpected drop result for " + prefix + " onto " + destination)
        failed = true
        quit(1)

func load_save(file):
    var dialogs = game.find_children("*", "FileDialog", true, false)
    if dialogs.is_empty():
        push_error("No save chooser")
        quit(1)
        return
    var path = ProjectSettings.globalize_path("res://../../CastleOfTheWinds/evidence/ghidra/" + file)
    var temp: FileAccess
    if file.ends_with(".gz"):
        var archive = ProjectSettings.globalize_path("res://../../CastleOfTheWinds/analysis/fixtures/" + file)
        temp = FileAccess.create_temp(FileAccess.READ_WRITE, "northkeep", "sav")
        temp.store_buffer(FileAccess.get_file_as_bytes(archive).decompress_dynamic(1048576, FileAccess.COMPRESSION_GZIP))
        temp.flush()
        path = temp.get_path_absolute()
    dialogs[0].file_selected.emit(path)
    await process_frame

func run():
    if FileAccess.file_exists("user://journey.sav") or FileAccess.file_exists("user://settings.cfg"):
        push_error("Use a fresh XDG_DATA_HOME to protect the campaign checkpoint")
        quit(1)
        return
    var prefs = ConfigFile.new()
    prefs.set_value("play", "volume", .62)
    prefs.save("user://settings.cfg")
    game = load("res://Main.tscn").instantiate()
    root.add_child(game)
    await process_frame
    if visible_text("Dungeon encounter", true):
        push_error("The title menu still offers the training encounter")
        quit(1)
        return
    await choose("Settings")
    var sliders = game.find_children("*", "HSlider", true, false)
    if sliders.size() != 2 or not is_equal_approx(sliders[0].value, .62) or not is_equal_approx(sliders[1].value, .62):
        push_error("Both sliders should inherit the old volume")
        quit(1)
        return
    var scale = game.find_child("HudScale", true, false)
    scale.select(3)
    scale.item_selected.emit(3)
    visible_text("Larger story").button_pressed = true
    sliders[0].value = 0
    sliders[1].value = .75
    await choose("Done")
    prefs.load("user://settings.cfg")
    var music = game.find_children("*", "AudioStreamPlayer", true, false)[0]
    if music.volume_linear > .001 or prefs.get_value("play", "music_volume") != 0 or prefs.get_value("play", "volume") != .75:
        push_error("Music mute and effects level should persist independently")
        quit(1)
        return
    print("PASS independent music and effects settings")
    await choose("New campaign")
    expect("Difficulty   1")
    print("PASS campaign menu and default difficulty")
    visible_text("Difficulty   1").select(0) # Preserve the original shop prices for this checkpoint.
    await choose("Begin journey")
    await choose("Enter the village")
    expect("◆  ACT I   /   THE VILLAGE")
    expect("XP  0")
    expect("10 to Lv 2")
    var mini = game.find_child("MiniMap", true, false)
    if mini.get_parent().scale != Vector2(1.25, 1.25) or not prefs.get_value("play", "large_print"):
        push_error("HUD scale and reading size should persist")
        quit(1)
        return
    await press(KEY_J)
    expect("The story begins")
    await choose("Places")
    expect("ACT I   /   THE VILLAGE    ·    Gate")
    await press(KEY_J)
    var motion_hint = InputEventMouseMotion.new()
    motion_hint.position = mini.get_global_rect().get_center()
    root.push_input(motion_hint, true)
    await create_timer(.55).timeout
    expect("Open explored map")
    if visible_text("Open explored map").size.y > 60:
        push_error("One-line map hint is taller than expected")
        quit(1)
        return
    await click_at(mini.get_global_rect().get_center(), MOUSE_BUTTON_LEFT)
    if visible_text("Open explored map"):
        push_error("Map hint should close on click")
        quit(1)
        return
    if not game.find_child("ExploredMap", true, false):
        push_error("Clicking the mini-map should open the explored map")
        quit(1)
        return
    await press(KEY_UP)
    await press(KEY_M)
    await press(KEY_M)
    expect("North is up")
    await choose("×")
    await press(KEY_L)
    var log = game.find_children("*", "RichTextLabel", true, false)[0]
    if not log.is_visible_in_tree() or not log.text.contains("northern road"):
        push_error("Expected event history")
        quit(1)
        return
    await press(KEY_L)
    await click_at(Vector2(62, 67), MOUSE_BUTTON_LEFT)
    expect("Character")
    await choose("×")
    await choose("Travel and actions")
    expect("Position   13, 17 ")
    await choose("×")
    print("PASS map toggle, movement blocked on the map and log history")
    var gate = game.find_child("RoadGate", true, false)
    var labels = game.find_children("*", "Label3D", true, false)
    if not gate or gate.position != Vector3(13, 0, 0) or labels.any(func(label): return label.text == "Passage"):
        push_error("Expected the open gate at the north end of the village road")
        quit(1)
        return
    await click_tile(13, 13)
    await create_timer(.85).timeout
    await choose("Travel and actions")
    expect("Position   13, 13 ")
    await choose("×")
    await click_tile(13, 17, MOUSE_BUTTON_RIGHT)
    await choose("Walk here")
    await press(KEY_ESCAPE)
    await create_timer(.4).timeout
    await choose("Travel and actions")
    expect("Position   13, 14 ")
    await choose("×")
    await click_tile(13, 17)
    await create_timer(.6).timeout
    print("PASS click travel and Escape interruption")
    for code in [KEY_LEFT, KEY_LEFT, KEY_DOWN, KEY_LEFT]:
        await press(code)
    expect("Bjorn the Blacksmith")
    expect("After trade")
    expect("Pack space left")
    await choose("Sell")
    await choose("Identify")
    await choose("Buy")
    await choose("Normal Suit of Leather Armor")
    await choose("Accept")
    await choose("Leave")
    await choose("Gear")
    await choose("Equip   ·   Normal Suit of Leather Armor")
    expect("LEVEL 1      ·      450 coins")
    await press(KEY_I)
    expect("EQUIPPED")
    expect("FLOOR")
    expect("PACK")
    expect("BELT")
    expect("No belt equipped")
    expect("Weight  ")
    await inventory_click("Normal Suit of Leather Armor")
    await press(KEY_I)
    expect("Armor")
    await inventory_click("Normal Suit of Leather Armor")
    await choose("Equip")
    await press(KEY_I)
    await choose("×")
    print("PASS inventory equipment removal and re-equipping from the pack")
    await press(KEY_F5)
    expect("Checkpoint saved.")
    await press(KEY_ESCAPE)
    await choose("Continue campaign")
    await press(KEY_J)
    expect("The story begins")
    await choose("Bestiary")
    expect("No creatures encountered yet.")
    await press(KEY_J)
    print("PASS story persists with its checkpoint, map scale, trader preview and tabs")
    expect("LEVEL 1      ·      450 coins")
    await press(KEY_ESCAPE)
    await choose("New campaign")
    visible_text("Difficulty   1").select(0) # The short sword costs 1,470 at difficulty 0.
    seed(42) # Bjorn has a short sword affordable with the starting purse.
    await choose("Begin journey")
    await choose("Enter the village")
    for code in [KEY_LEFT, KEY_LEFT, KEY_DOWN, KEY_LEFT]:
        await press(code)
    await choose("Normal Short Sword")
    await choose("Accept")
    await choose("Leave")
    await press(KEY_I)
    var dagger = game.find_child("HeroModel", true, false).mesh
    await inventory_drag("Normal Short Sword", "Equipment12", false)
    await inventory_drag("Normal Short Sword", "Equipment2", false, true)
    await inventory_drag("Normal Short Sword", "Equipment2")
    var armed = game.find_child("HeroModel", true, false).mesh
    var portrait = game.find_child("Inventory", true, false).find_children("*", "MeshInstance3D", true, false)
    if armed == dagger or portrait.size() != 1 or portrait[0].mesh != armed:
        push_error("The map and portrait must both show the newly equipped sword")
        quit(1)
        return
    print("PASS shared map and inventory model after weapon replacement")
    await inventory_click("Normal Dagger")
    await choose("Equip   ·   Replace Normal Short Sword")
    await press(KEY_I)
    await inventory_drag("Normal Short Sword", "Equipment7")
    await inventory_drag("Normal Short Sword", "Equipment2")
    await inventory_drag("Normal Short Sword", "PACK")
    await inventory_drag("Normal Dagger", "Equipment2")
    await inventory_drag("Normal Short Sword", "FLOOR")
    await inventory_drag("Normal Short Sword", "PACK")
    await choose("×")
    print("PASS sword replacement by click and drag, incompatible slot, hand, pack and floor")
    await press(KEY_ESCAPE)
    await choose("New campaign")
    seed(42)
    await choose("Begin journey")
    await choose("Enter the village")
    for code in [KEY_LEFT, KEY_LEFT, KEY_DOWN, KEY_LEFT]:
        await press(code)
    await choose("Normal Bracers")
    await choose("Accept")
    await choose("Leave")
    await press(KEY_I)
    await inventory_drag("Normal Bracers", "FLOOR")
    await inventory_drag("Normal Bracers", "Equipment6", false)
    await inventory_drag("Normal Bracers", "Equipment1")
    await inventory_drag("Normal Bracers", "PACK")
    await inventory_drag("Normal Bracers", "FLOOR")
    await inventory_drag("Normal Dagger", "Equipment7")
    await inventory_drag("Normal Bracers", "Equipment1")
    await choose("×")
    print("PASS floor bracers reject gauntlets and equip directly on wrists")
    # Act I small pack at 45,500 / 50,000 bulk. Either weapon fits, both together do not.
    for drag in [false, true]:
        await press(KEY_ESCAPE)
        await choose("Load a save")
        var chooser = game.find_children("*", "FileDialog", true, false)[0]
        chooser.file_selected.emit(ProjectSettings.globalize_path("res://../Checks/quarterstaff.sav"))
        await process_frame
        await press(KEY_I)
        var sword = inventory_item("Normal Short Sword")
        sword.mouse_entered.emit()
        expect("Damage")
        expect("1–6")
        expect("1–5")
        sword.mouse_exited.emit()
        var category = game.find_child("PackCategory", true, false)
        category.select(1)
        category.item_selected.emit(1)
        if inventory_item("Normal Short Sword").visible:
            push_error("Armour filter should hide weapons")
            quit(1)
            return
        category.select(0)
        category.item_selected.emit(0)
        await process_frame
        if drag:
            await inventory_drag("Normal Gauntlets", "Equipment7")
            await inventory_click("Normal Short Sword")
            expect("No room for Normal Quarter Staff")
            await choose("Equip   ·   Replace Normal Quarter Staff")
            await choose("Back")
            if inventory_item("Normal Quarter Staff").name != "Equipment2" or inventory_item("Normal Gauntlets").name != "Equipment7":
                push_error("A blocked weapon change moved equipped items")
                quit(1)
                return
            await inventory_drag("Normal Gauntlets", "Equipment6")
            await inventory_drag("Normal Short Sword", "Equipment2")
        else:
            await inventory_click("Normal Short Sword")
            expect("Your pack is too full. Normal Quarter Staff will go into your free hand.")
            await choose("Equip   ·   Replace Normal Quarter Staff")
            await press(KEY_I)
        if inventory_item("Normal Short Sword").name != "Equipment2" or inventory_item("Normal Quarter Staff").name != "Equipment7":
            push_error("Expected the sword equipped and the old staff in the free hand")
            quit(1)
            return
        await inventory_drag("Normal Quarter Staff", "PACK")
        await choose("×")
    print("PASS quarterstaff replacement from a nearly full pack by click and drag")
    await press(KEY_ESCAPE)
    await choose("New campaign")
    seed(2) # Large Pack at the general store.
    await choose("Begin journey")
    await choose("Enter the village")
    for code in [KEY_RIGHT, KEY_RIGHT, KEY_DOWN, KEY_RIGHT]:
        await press(code)
    await choose("Potion of Levitation")
    await choose("Accept")
    await choose("Large Pack")
    await choose("Buy and equip")
    await choose("Leave")
    await press(KEY_I)
    await inventory_drag("Small Pack", "PackSlot")
    await inventory_drag("Large Pack", "PackSlot")
    await inventory_click("Large Pack")
    await choose("Equip   ·   Small Pack")
    await press(KEY_I)
    await inventory_click("Large Pack")
    await choose("Equip pack")
    await press(KEY_I)
    expect("Potion of Levitation")
    if inventory_item("Large Pack").name != "PackSlot":
        push_error("The Large Pack was not equipped")
        quit(1)
        return
    await choose("×")
    print("PASS buy, drag and click to change packs with items inside")
    await press(KEY_ESCAPE)
    await choose("New campaign")
    seed(42) # Reproducible stock at the general store.
    await choose("Begin journey")
    await choose("Enter the village")
    var shop = game.find_children("*", "MeshInstance3D", true, false).filter(func(m): return m.position == Vector3(17, 0, 18))[0]
    var shop_pose = shop.global_transform
    await click_at(root.get_camera_3d().unproject_position(Vector3(17, 1.7, 18)), MOUSE_BUTTON_RIGHT)
    expect("Gunnhild's General Store")
    await choose("Enter")
    await create_timer(1).timeout
    expect("Gunnhild's General Store")
    if not shop.global_transform.is_equal_approx(shop_pose):
        push_error("The shop changed size or position on entry")
        quit(1)
        return
    print("PASS shop keeps its full height on entry")
    for purchase in ["2 Slot Belt", "Elixir of Heal Minor Wounds"]:
        await choose(purchase)
        await choose("Accept")
    await choose("Leave")
    await choose("Gear")
    await choose("Equip   ·   2 Slot Belt")
    await press(KEY_I)
    if game.find_children("QuickBelt*", "Button", true, false).size() != 2:
        push_error("Expected two belt buttons on the action bar")
        quit(1)
        return
    await inventory_drag("Elixir of Heal Minor Wounds", "BeltSlot0")
    await inventory_drag("Elixir of Heal Minor Wounds", "PACK")
    await inventory_click("Elixir of Heal Minor Wounds")
    await choose("Hold in free hand")
    var hand = visible_text("Drink   ·   Elixir", true)
    if not hand or hand.get_parent().get_child_count() != 1:
        push_error("Expected one held item button with no duplicate free-hand icon")
        quit(1)
        return
    await process_frame
    await click_at(hand.get_global_rect().get_center(), MOUSE_BUTTON_RIGHT)
    expect("Drink   ·   Elixir")
    await choose("Return to pack")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    expect("Belt 1   ·   Empty")
    if visible_text("Belt 3"):
        push_error("Extra item slot on a two-slot belt")
        quit(1)
        return
    await choose("Belt 2   ·   Empty")
    await choose("Store   ·   Elixir")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    expect("Belt 2   ·   Drink Elixir")
    expect("+   Assign slot 10")
    await process_frame
    await click_at(visible_text("Belt 2   ·   Drink Elixir").get_global_rect().get_center(), MOUSE_BUTTON_RIGHT)
    await choose("Return to pack   ·   Elixir")
    await press(KEY_I)
    await inventory_click("Belt 1   ·   Empty")
    await choose("Store   ·   Elixir")
    await process_frame
    var quick = game.find_child("QuickBelt0", true, false)
    await click_at(quick.get_global_rect().get_center(), MOUSE_BUTTON_RIGHT)
    expect("Return to pack   ·   Elixir")
    await choose("Back")
    await choose("×")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    await use_and_wait("Belt 1   ·   Drink Elixir")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    expect("Belt 1   ·   Empty")
    await press(KEY_ESCAPE)
    print("PASS free hand return and two belt slots independent of spell shortcuts")
    await press(KEY_ESCAPE)
    await choose("Load a save")
    game.find_children("*", "FileDialog", true, false)[0].file_selected.emit(ProjectSettings.globalize_path("res://../Checks/belt-act2.sav"))
    await process_frame
    await press(KEY_I)
    await inventory_drag("2 Slot Belt", "Equipment4")
    var potion = "Elixir of Heal Minor Wounds"
    await inventory_drag(potion, "BeltSlot1")
    await inventory_drag(potion, "Equipment7")
    await inventory_drag(potion, "BeltSlot0")
    await inventory_drag(potion, "BeltSlot1")
    await inventory_drag(potion, "PACK")
    await choose("×")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    await choose("Belt 2   ·   Empty")
    await choose("Store   ·   " + potion)
    await process_frame
    quick = game.find_child("QuickBelt1", true, false)
    await click_at(quick.get_global_rect().get_center(), MOUSE_BUTTON_RIGHT)
    await choose("Return to pack   ·   " + potion)
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    await choose("Belt 1   ·   Empty")
    await choose("Store   ·   " + potion)
    await process_frame
    quick = game.find_child("QuickBelt0", true, false)
    await click_at(quick.get_global_rect().get_center(), MOUSE_BUTTON_LEFT)
    expect("You feel healthier!")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    expect("Belt 1   ·   Empty")
    expect("Belt 2   ·   Empty")
    await press(KEY_ESCAPE)
    print("PASS Act II belt equip, pack, hand, slot rearrangement, context menu and quick use")
    # Imported hero after buying four identified items from keep merchants.
    await press(KEY_ESCAPE)
    await choose("Load a save")
    game.find_children("*", "FileDialog", true, false)[0].file_selected.emit(ProjectSettings.globalize_path("res://../Checks/belt-shop.sav"))
    await process_frame
    await press(KEY_I)
    await inventory_drag("4 Slot Belt", "Equipment4")
    await inventory_drag("Spell Book: Heal Minor Wounds", "BeltSlot3")
    await inventory_drag("Potion of Levitation", "BeltSlot1")
    await choose("×")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    await choose("Belt 4   ·   Read Spell Book")
    expect("You learn the spell of Heal Minor Wounds")
    quick = game.find_child("QuickBelt1", true, false)
    await process_frame
    var hover_belt = InputEventMouseMotion.new()
    hover_belt.position = quick.get_global_rect().get_center()
    root.push_input(hover_belt, true)
    await process_frame
    await click_at(hover_belt.position, MOUSE_BUTTON_LEFT)
    expect("You float into the air!")
    print("PASS Act II shop spellbook and levitation potion from belt slots four and two")
    await press(KEY_ESCAPE)
    await choose("New campaign")
    await choose("Begin journey")
    await choose("Enter the village")
    await choose("F    Search nearby")
    expect("You search nearby and find nothing")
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
    # The two walls on this diagonal must end on the corner-to-corner line.
    var edges = {Vector2i(24, 32): 0, Vector2i(25, 33): 0}
    for mesh in game.find_children("*", "MeshInstance3D", true, false):
        if not mesh.mesh is ArrayMesh or not mesh.material_override: continue
        for v in mesh.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
            var cell = Vector2i(roundi(v.x), roundi(v.z))
            if v.y <= 0 or not edges.has(cell): continue
            var inset = (v.x + v.z - cell.x - cell.y) * (1 if cell.x == 24 else -1)
            if inset > .001:
                push_error("A wall still projects into the diagonal passage")
                quit(1)
                return
            if absf(inset) < .001:
                edges[cell] |= 1 if v.x < cell.x else 2
    if edges.values().min() != 3:
        push_error("Missing triangular wall endpoints")
        quit(1)
        return
    await click_tile(24.75, 32.85)
    await choose("Travel and actions")
    expect("Position   25, 32")
    await choose("×")
    await press(KEY_END)
    await choose("Travel and actions")
    expect("Position   24, 33")
    await choose("×")
    print("PASS triangular walls and crossing by mouse and keyboard")
    await press(KEY_ESCAPE)
    await choose("Import a victorious hero")
    await load_save("application-save-page15-winner-episode-1.bin")
    await choose("Continue")
    expect("◆  ACT II   /   THE KEEP")
    await press(KEY_C)
    expect("Constitution")
    await choose("×")
    await press(KEY_UP)
    await press(KEY_F5)
    expect("Checkpoint saved.")
    await press(KEY_UP)
    await press(KEY_F9)
    await choose("Travel and actions")
    expect("Position   28, 22")
    await choose("×")
    await click_at(root.get_camera_3d().unproject_position(Vector3(33, 2.2, 21)), MOUSE_BUTTON_LEFT)
    await create_timer(1.5).timeout
    expect("Steinthor Thorlaksson's House of Magic")
    await choose("Leave")
    print("PASS shop entry by keyboard, right-clicking a roof and clicking a new merchant's sign")
    await press(KEY_ESCAPE)
    await choose("Load a save")
    await load_save("episode-2-application-save-page15.bin")
    var keys = {"1": KEY_UP, "5": KEY_DOWN, "7": KEY_LEFT, "8": KEY_HOME}
    var descent = "1" + "8".repeat(15) + "7" + "8".repeat(23) + "1"
    for step in descent + "1".repeat(9) + "7".repeat(7) + "771111175":
        await press(keys[step])
    expect("◆  ACT II   /   DEPTH  2")
    expect("Health   3 /")
    var actors = game.find_children("*", "Label3D", true, false)
    if not actors.any(func(actor): return actor.text == "Huge Ogre"):
        push_error("Missing Huge Ogre")
        quit(1)
        return
    await press(KEY_ESCAPE)
    await choose("Load a save")
    await load_save("shade-ghost9.sav.gz")
    expect("XP  137")
    expect("153 to Lv 5")
    var bars = game.find_children("ExperienceBar", "ProgressBar", true, false)
    if bars.size() != 1 or not bars[0].is_visible_in_tree() or not is_equal_approx(bars[0].ratio, 7.0 / 160):
        push_error("Expected 7 XP earned since level 4 on the restored character")
        quit(1)
        return
    print("PASS XP display in the village and progress within the restored Act II level")
    if visible_text("Descend", true):
        push_error("Stair buttons should only appear in the menu")
        quit(1)
        return
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    await choose("Descend")
    expect("◆  ACT II   /   DEPTH  10")
    await click_at(Vector2(405, 320), MOUSE_BUTTON_RIGHT)
    await choose("Ascend")
    expect("◆  ACT II   /   DEPTH  9")
    print("PASS right-click descent and ascent")
    await press(KEY_ESCAPE)
    await choose("Load a save")
    await load_save("shade-search7.sav.gz")
    var door = func(label): return label.text == "Door" and label.position.x == 20 and label.position.z == 59
    if game.find_children("*", "Label3D", true, false).any(door):
        push_error("Secret door visible before searching")
        quit(1)
        return
    await press(KEY_F)
    expect("You find a secret door!")
    if not game.find_children("*", "Label3D", true, false).any(door):
        push_error("Search did not reveal the door")
        quit(1)
        return
    var hinge = func():
        for h in game.find_children("DoorHinge", "Node3D", true, false):
            if h.get_parent().position == Vector3(20, 0, 59): return h
    var post = hinge.call().global_position
    var closed = hinge.call().get_child(0).global_position - post
    for action in ["Open door", "Close door"]:
        await click_tile(20, 59, MOUSE_BUTTON_RIGHT)
        await choose(action)
        await create_timer(.25).timeout
        var h = hinge.call()
        var panel = h.get_child(0).global_position - post
        var angle = PI / 2 if action == "Open door" else 0.0
        if not h.global_position.is_equal_approx(post) or absf(closed.slide(Vector3.UP).angle_to(panel.slide(Vector3.UP)) - angle) > .001:
            push_error("Door should swing a quarter turn around a fixed post")
            quit(1)
            return
    print("PASS side-hinged opening and closing")
    await press(KEY_RIGHT)
    await choose("Travel and actions")
    expect("Position   20, 59")
    await choose("×")
    await press(KEY_ESCAPE)
    await choose("Load a save")
    await load_save("shade-pit602.sav.gz")
    await press(KEY_I)
    await process_frame
    var slots = game.find_child("Inventory", true, false).find_children("Equipment*", "Button", true, false)
    if slots.size() != 13 or slots.any(func(b): return not b.icon or b.size.y > 90):
        push_error("Expected 13 equipment slots with icons and no overlap")
        quit(1)
        return
    expect("Enchanted Amulet of Kings")
    expect("Enchanted War Hammer")
    await press(KEY_ESCAPE)
    var traps = {Vector2(3, 38): "A pit", Vector2(36, 46): "A poison gas trap", Vector2(26, 55): "an acid trap"}
    var glyphs = {}
    for sprite in game.find_children("*", "Sprite3D", true, false):
        if sprite.billboard == BaseMaterial3D.BILLBOARD_DISABLED:
            glyphs[sprite.texture] = Vector2(sprite.position.x, sprite.position.z)
    for label in game.find_children("*", "Label3D", true, false):
        var tile = Vector2(label.position.x, label.position.z)
        if tile in glyphs.values() and traps.get(tile) == label.text:
            traps.erase(tile)
    if not traps.is_empty() or glyphs.size() != 3:
        push_error("Expected distinct pit, poison gas and acid glyphs with matching names")
        quit(1)
        return
    await press(KEY_J)
    await choose("Traps")
    expect("A pit    ·")
    expect("an acid trap    ·")
    await press(KEY_J)
    await click_tile(3, 38, MOUSE_BUTTON_RIGHT)
    expect("A pit")
    expect("Disarm")
    await press(KEY_ESCAPE)
    print("PASS quiet search, secret door discovery, crossing and visible traps")
    await press(KEY_ESCAPE)
    await choose("Load a save")
    await load_save("shade-terrain4.sav.gz")
    var shapes = []
    for species in ["Walking Corpse", "Giant Scorpion", "Smirking Sneak Thief", "Bandit", "Large Snake", "Viper", "Goblin Fighter", "Huge Lizard"]:
        var matches = game.find_children("*", "Label3D", true, false).filter(func(label): return label.text == species)
        if matches.is_empty() or matches[0].get_parent().get_child(2).mesh.get_instance_id() in shapes:
            push_error("Missing or shared creature model for " + species)
            quit(1)
            return
        shapes.append(matches[0].get_parent().get_child(2).mesh.get_instance_id())
    print("PASS eight distinct creature models in the depth-four encounter")
    # Level-six application save loaded with spells 3, 4 and 10, before the first step reveals the floor.
    for via_book in [false, true]:
        await press(KEY_ESCAPE)
        await choose("Load a save")
        var dialog = game.find_children("*", "FileDialog", true, false)[0]
        dialog.file_selected.emit(ProjectSettings.globalize_path("res://../Checks/targeting.sav"))
        await process_frame
        var body_point = root.get_camera_3d().unproject_position(Vector3(54, 1, 9))
        await click_at(body_point, MOUSE_BUTTON_RIGHT)
        expect("Kobold")
        if via_book:
            await choose("Spellbook")
        await choose("Magic Arrow")
        await create_timer(.55).timeout
        expect("The Magic Arrow hit the Kobold!")
        expect("Mana   4 / 5")
    print("PASS right-clicking a visible creature on unrevealed ground aims both quick slots and spellbook")
    await press(KEY_ESCAPE)
    await choose("Load a save")
    game.find_children("*", "FileDialog", true, false)[0].file_selected.emit(ProjectSettings.globalize_path("res://../Checks/targeting.sav"))
    await process_frame
    for key in [KEY_DOWN, KEY_DOWN, KEY_END, KEY_END]:
        await press(key)
    await press(KEY_G)
    await press(KEY_I)
    await inventory_click("A Book of Spells")
    expect("Casting takes time")
    await choose("Cast Identify   ·   3 MP")
    expect("Mana   2 / 5")
    if visible_text("Choose an item"):
        push_error("Identify should use the inspected book directly")
        quit(1)
        return
    print("PASS Identify from inventory targets the chosen item and consumes the spell cost")
    game.StartDemo()
    await process_frame
    await press(KEY_J)
    await choose("Bestiary")
    expect("Kobold")
    expect("First seen")
    await choose("Traps")
    expect("No traps discovered")
    await press(KEY_J)
    await press(KEY_S)
    var query = game.find_child("Spellbook", true, false).find_children("*", "LineEdit", true, false)[0]
    query.text = "ArRoW"
    query.text_changed.emit(query.text)
    expect("Magic Arrow")
    if visible_text("Phase Door"):
        push_error("Spell search should hide other spells")
        quit(1)
        return
    await choose("Slot  1")
    await choose("10   Empty")
    expect("Magic Arrow")
    await press(KEY_ESCAPE)
    print("PASS discovered traps, bestiary, spell search and slot assignment")
    await press(KEY_S)
    await choose("Magic Arrow")
    var aim = InputEventMouseMotion.new()
    aim.position = root.get_camera_3d().unproject_position(Vector3(54, 0, 9))
    root.push_input(aim, true)
    await process_frame
    await process_frame
    var enemy = game.find_children("*", "Label3D", true, false).filter(func(n): return n.text == "Kobold" and n.get_parent().position.z == 9)
    if enemy.size() != 1 or not enemy[0].get_parent().get_child(2).material_overlay:
        push_error("Target should be outlined")
        quit(1)
        return
    await click_tile(54, 9)
    await create_timer(.43).timeout
    var floating = game.find_children("*", "Label3D", true, false).map(func(n): return n.text)
    if "Slain" not in floating or "-2 HP" not in floating:
        push_error("Expected separate kill and counterattack feedback")
        quit(1)
        return
    print("PASS targeted spell outline and visible combat feedback")
    game.StartDemo()
    await process_frame
    var loot = game.find_children("*", "Sprite3D", true, false)
    var books = loot.filter(func(icon): return icon.position.x == 52 and icon.position.z == 10)
    if books.size() != 1 or books[0].texture != visible_text("S    Spellbook").icon:
        push_error("The floor book should share the spellbook icon")
        quit(1)
        return
    for code in [KEY_DOWN, KEY_END, KEY_END]:
        await press(code)
    expect("Take in free hand")
    await press(KEY_I)
    await inventory_click("A Book of Spells")
    await press(KEY_I)
    await inventory_click("A Book of Spells")
    expect("Hold in free hand")
    expect("You haven't learned Identify.")
    await choose("Back")
    await choose("×")
    # Teleport out of reach before the timed healing animation consumes random draws.
    for spell in ["Phase Door", "Phase Door", "Phase Door", "Heal Minor Wounds"]:
        await press(KEY_S)
        await use_and_wait(spell)
    await press(KEY_I)
    await inventory_click("A Book of Spells")
    await choose("Hold in free hand")
    await use_and_wait("Read   ·   A Book of Spells")
    expect("You learn the spell of Neutralize Poison")
    await press(KEY_S)
    expect("Neutralize Poison")
    if not failed:
        print("PASS floor icon, pickup, free hand, read and learn spell")
        print("PASS village gates, diagonal passage, new hero, trade, equipment, import, checkpoints, Act II descent and recorded Huge Ogre")
        quit()

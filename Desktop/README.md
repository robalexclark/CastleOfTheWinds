# Northkeep 3D

Run `Desktop/run` in the experimental worktree on Linux, or open `Desktop/bin/Linux/Northkeep.x86_64` after export. This Godot 4.6.1 .NET client runs the port locally without a server.

## Playing

Choose **New campaign** for Act I. Difficulty defaults to **1**. Name your hero, pick a starting spell and difficulty, then spend 130 to 230 points across the four attributes. Walk west and south to Bjorn the Blacksmith, south to the temple, or north through the pass toward the first dungeon. The default camera faces roughly north.

Click the portrait or press **C** to inspect your character. The bars show health, mana and progress since your last level. Hover over effect icons for their names. **Gear** opens equipment actions. **Esc** opens the menu with save and load controls.

The mini-map stays north-up. The green arrow shows which way your hero faces. Rotating the camera moves only the gold compass needle. Click the mini-map or press **M** to see explored terrain on this floor. Hover over a square to see its coordinates and known details. Press **M** again or **Esc** to close. The map does not advance time.

Press **J** for the journal. Story pages appear newest first. **Places** records discovered gates, shops and stairs. **Bestiary** shows creatures you have encountered. Drag their models to rotate them. **Traps** shows revealed hazards with their original glyphs and where you first saw them. Open the map from the journal with **M**.

Click a shop building or its name to walk to the entrance and open the shop. You can also right-click it and choose **Enter**, or use the movement keys to step onto the doorway. Choose **Buy**, **Sell** or **Identify**, then type a name to narrow the list. Hover over an offer to compare it with your equipment and check the projected balance and pack space. Prices are in copper. The engine handles payment and checks whether the item fits.

Use **Continue campaign** to return to the last F5 checkpoint or **Load a save** to open a supported application save from either act. F5 writes `user://journey.sav` via a temporary file. Opening another file leaves that file alone. Reloading restores the saved state but can produce a different future random sequence.

The desktop game writes journal notes beside its checkpoint in a separate `.journal.json` file. Keep these files together when backing up a campaign. Only notes matching the local checkpoint or victory save are restored. An older or imported save starts a new journal from what the hero can currently see.

At the Act I ending the continue button writes `user://victory.sav` and passes that victory to the engine's Act II importer. **Import a victorious hero** starts the same transfer from an existing winning save. For a reproducible preview, select `CastleOfTheWinds/evidence/ghidra/application-save-page15-winner-episode-1.bin` from the worktree. The engine reads the original episode data, including the names Hrungnir and Surtur.

Press **F**, choose **Search nearby** on the action bar or right-click and choose **Search**. This searches your square and its immediate neighbours, including diagonals. The search takes game time and nearby creatures can interrupt it. A search can miss a hidden door or trap. Once revealed, a door can be opened by stepping towards it or by right-clicking it. Revealed traps use their original floor glyphs. Right-click a glyph to see the trap name and **Disarm** action. Some traps share a glyph, including sleep, poison and slow gas.

Press **I** to see your hero and all 13 equipment slots alongside the floor, pack and belt. The top row shows total weight against rated weight, bulk, purse and bank balance. Pack and belt limits appear above their own grids. Hover for the full item name and action. Select pack items to inspect them, worn equipment to remove it, or a floor item to pick up the pile. Scroll each grid independently. Sort your pack by name, weight or bulk, or filter by item type. Sorting changes only the display. Hover over or focus a pack item to compare its weight, bulk and known equipment effects. Damage is the base range before opponent-specific effects. Right-click gear for item actions.

Select an unidentified pack item to see identification options. **Cast Identify** uses the displayed mana cost and targets that item directly. Monsters can interrupt the spell. For a paid appraisal, carry the item in your pack to Snorri the Sage in Act I or Geirmund the Sage in Act II and choose **Identify**. Use the **×** in the upper-right corner or **Esc** to close inventory.

Floor items use the inventory icons. A count beside the icon marks a pile. In Act I, use **Take in free hand** on a single item, or open your pack with **I**, select the spellbook and choose **Hold in free hand**. Then choose **Read** above the action bar or select the book in your free hand and choose **Read**. Moving a book from your pack to your hand and reading it both take time. Nearby monsters can attack during either action. Press **S** to find the learned spell.

Press **I** and drag an item onto a highlighted slot. Drag worn gear to the pack to remove it. To replace the starter dagger, drop a sword onto the dagger or click the sword and choose **Equip · Replace Normal Dagger**. The dagger goes into your pack. Changing weapons costs two actions and can stop halfway if you take damage or more enemies appear. In Act I, if your pack cannot hold both weapons at once, the old weapon goes into your free hand. Drag it back into the pack once there is room. In Act I, drag pack items to the floor to drop them. Dragging from the floor to the pack uses the normal pickup action for the whole pile.

At the general store, select a pack and choose **Buy and equip** to avoid trying to fit it inside your current pack. To switch later, click the equipped pack at the bottom left of inventory or drag another pack from your pack contents or free hand onto it. Your items transfer with you. The old pack goes inside the new one or into your free hand if it will not fit. If neither works, the exchange is cancelled. A pack change uses one inventory action. Buying and equipping together uses the purchase action.

To empty your free hand, select the held item in inventory and choose **Return to pack** if an action menu appears. Left-click the held item above the log to use it if available. Right-click it to manage it, or select **Free hand · Return to pack** in the right-click menu. Moving an item takes game time.

Equipping a belt adds one item shortcut per actual belt slot. The ten spell shortcuts are independent. In either act, select an empty belt slot on the action bar or in the right-click menu to store a pack item. Click a filled slot to use the item, or right-click it to return it to your pack. Select a belt slot in inventory to store, use or return an item. You can also drag items between the pack, free hand and empty belt slots. In Act II, consumables, books, wands and staves use the same effects from the belt and the pack. Items must fit the chosen slot. Charged items stay in place. Select a target when prompted. Some effects require a dungeon or a free monster effect timer.

Press **S** to search learned spells by name, school or **Ready only**. Select **Slot** to put a spell on the right-click menu. Select the spell itself to cast. While aiming, hover over a tile to preview the distance, visible obstacles and blast area. Hidden obstacles and the final outcome are resolved by the game. Hover over an enemy to highlight it and see its health bar. Damage and healing appear briefly above combatants.

| Input | Action |
|---|---|
| Arrows, Home, End, PgUp, PgDn | Step or strike in eight camera-relative directions |
| Left click | Walk to explored ground, strike an adjacent enemy or choose a spell target |
| Right click | Open quick slots, tile actions, spellbook and equipment. Right-click an enemy and choose a targeted spell from a shortcut or the spellbook to cast at that enemy immediately. |
| Click an empty spell slot or right-click a filled one | Assign or clear a spell. Act I stores slots in the save. Act II uses local preferences across heroes and only offers learned spells. |
| M, C, J | Explored map, character sheet or journal |
| L | Toggle the last 100 events since starting or loading a game |
| Hold Alt | Label visible floor items and piles |
| S, I | Browse spells or inventory. Scroll longer lists with the wheel. |
| Right drag, Q and E, wheel | Rotate freely, ease through 45° turns or zoom |
| G, F, Space | Pick up, search or wait |
| Comma, period | Ascend or descend. Both commands are also in the right-click menu. |
| R | Open travel and actions, or restart the training encounter |
| F5, F9 | Replace or reload the current mode's checkpoint |
| Escape | Stop walking, close a menu, cancel targeting or open the main menu. The simulation can spend mana when aiming begins. |

Hover over explored ground to preview the route and step count. Click a distant floor tile or right-click and choose **Walk here**. Each step takes its usual game time. The path avoids known traps and closed doors. You stop when a creature appears, you take damage or the game reports an event. With a creature in sight or when clicking beyond explored ground, you move one step at a time.

Settings include separate music and sound effects levels, fullscreen, smoothing, reduced motion and location labels. Scale the mini-map and vitals from 85% to 125%, or enable larger story, journal and log text. See [merchant artwork](ART.md) for the portrait atlas. The fjord backdrop, instrumental loop and sound effects are original generated assets. Houses, terrain and creatures use procedural meshes. Several species share a model. The inventory and map share a hero model that updates when you change equipment.

The 1K surface textures in `Game/Materials` are [CC0 assets from Poly Haven](https://polyhaven.com/license). Rob Tuytel created [Castle Wall Slates](https://polyhaven.com/a/castle_wall_slates), [Grass Path 3](https://polyhaven.com/a/grass_path_3), [Grey Roof Tiles 02](https://polyhaven.com/a/grey_roof_tiles_02), [Medieval Wood](https://polyhaven.com/a/medieval_wood) and [Mossy Rock](https://polyhaven.com/a/mossy_rock). Amal Kumar created [Monastery Stone Floor](https://polyhaven.com/a/monastery_stone_floor).

## What is playable

The automated Act I route covers character creation, shop purchase and equipment, temple entry, travel through the pass, dungeon entry, saving and returning to the pass. The Act II route starts with an existing victory, saves and reloads in the keep and follows the imported hero into the level-two hallway. A separate native checkpoint reproduces the Huge Ogre attack.

**A full two-act playthrough remains unverified.** The engine still refuses some moves. For example, on the tested victory import a westward step from (4, 15) on Act II level two stops before the ogre encounter. The client reports unsupported actions and logs the engine reason. Try another route or reload. Neither earning both victories nor complete coverage of every spell, item, interaction and creature has been demonstrated.

## Development

Run `Desktop/run -- --encounter` for the separate level-six training encounter. It uses `user://encounter.sav`.

Use a .NET SDK with net10.0 support and the Godot .NET editor with matching desktop release templates. The Linux scripts expect the editor directory under `~/.local/opt/cotw`. Run these commands from the worktree root.

- `dotnet run --project Desktop/Checks` verifies campaign routes, the encounter, checkpoints, transfer and content reads. Add `-- --catalog` for the recovered spell, ordinary equipment and entity tables. Entities include noncombatants. The report excludes consumables and enchantment permutations.
- `XDG_DATA_HOME="$(mktemp -d)" Desktop/run --headless --fixed-fps 60 --script ../Checks/campaign.gd` checks audio and reading settings, map hints, click travel, right-click stairs, belt and hand transfers, creature models, trade previews, equipment comparisons, import, journal persistence, targeting, combat feedback, the recorded ogre attack, spell search, slots and learning from a book. Use a fresh data directory to protect existing saves.
- `Desktop/run --headless --fixed-fps 60 --script ../Checks/orbit.gd` checks mouse and keyboard turns, reversal, short clicks and quick slot icons.
- `Desktop/export` builds Linux, Windows and unsigned macOS packages under `Desktop/bin`. Keep the executable, data directory and pack together. For a moved build or macOS app, set `COTW_ROOT` to the absolute worktree path before launch. The client reads `castwind/castle1/CASTLE1.EXE` and `castwind/castle2/CASTLE2.EXE` there. Training also requires `CastleOfTheWinds/evidence/ghidra/application-save-generated-level6-episode-1.bin`.

## Shared engine

The browser distribution (`GameDistribution=true`) and Godot reference `CastleOfTheWinds/Engine/CastleOfTheWinds.Engine.csproj`. This library builds the existing Game, Runtime and Recovery sources without the web server, self-tests or embedded development evidence. The diagnostic browser build keeps the same sources in one assembly for its compiled recovery checks and campaign tooling.

Use `OpeningGameSession` and `EpisodeTwoStartSession` commands for gameplay. Native painting can complete pending Act I actions. Call `ResolveTurn()` at a scene refresh, then render the detached `TacticalView` as often as needed. Camera rotation and zoom only use the view. The classic Act I scene endpoint shares the same paint and snapshot operation. `Desktop/Encounter.cs` owns the training checkpoint and extra starting spells.

Identify artwork by act and content type, then species, terrain ID, spell index or equipment kind and variant. Save handles identify individual items and can change on reload. Use `CampaignContent.ContinueCampaign` for the original winning-save import.

### Taking engine updates

Merge a validated port revision into the experimental branch and run `Desktop/check-engine`. It builds both browser configurations, checks the release engine binary, runs the desktop simulation checks and starts temporary loopback hosts. It compares the same Act I checkpoint, map and state after load, movement and melee, then checks the resulting saves byte for byte. For Act II it compares the winning-save import, the first move and the resulting save bytes. Run both Godot checks above and `Desktop/export`. Previously exported games gain engine changes after integration and rebuild. New content may still need artwork and interactions.

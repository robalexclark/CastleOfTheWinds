# Northkeep 3D

A Godot 4.6.1 .NET desktop experiment. From the experimental worktree on this Linux machine, run `Desktop/run` or launch `Desktop/bin/Linux/Northkeep.x86_64` after export. No server is required.

The demo opens the recorded Act I level-six dungeon with four kobolds. It teaches seven demo spells through the simulation and takes one southward step to reveal the room. Right-click a kobold and choose Cold Bolt, or press S to browse your learned spells. Unaffordable spells are dimmed. Loading an older checkpoint keeps the original character’s spell list. Press R to replay. The random seed at load is 42. A reload restores the application save, not a guaranteed identical future random stream.

| Input | Action |
|---|---|
| Arrows, Home, End, PgUp, PgDn | Step or strike in eight camera-relative directions |
| Left click | Step toward a tile, strike an adjacent enemy or choose a spell target |
| Right click | Open quick slots, tile actions, the spellbook and equipment. Targeted spells use the clicked tile immediately. |
| Click an empty slot or right-click a filled one | Assign or clear a spell. The ten slots are saved with your checkpoint. |
| S | Open the spellbook. Scroll longer lists with the wheel. |
| Hold right button and drag horizontally | Rotate the map freely. Release without dragging for actions. |
| Q and E, wheel | Ease through 45° turns and zoom |
| Escape | Close a menu or cancel targeting. The simulation spends mana when aiming begins. |
| Gear or pack button | Remove or equip an eligible item |
| G | Pick up at your feet |
| F5, F9 | Replace or load the isolated Godot user://encounter.sav checkpoint |

## Development

Use the .NET SDK with net10.0 support and the .NET editor with matching desktop release templates. The Linux scripts expect the extracted editor directory under ~/.local/opt/cotw. Run these commands from the worktree root.

- `dotnet run --project Desktop/Checks` verifies the encounter, checkpoint, transfer and content reads.
- `Desktop/run --headless --script ../Checks/orbit.gd` checks smooth mouse and keyboard turns, reversal, short-click actions and quick slot icons.
- `dotnet run --project Desktop/Checks -- --catalog` also prints act, category, ID and name for the recovered spell, ordinary equipment and entity tables. Entity names include noncombatants. The report excludes consumables and enchantment permutations.
- `Desktop/export` builds local desktop packages under Desktop/bin. Keep the executable, data directory and pack together. For a moved build or macOS app, set COTW_ROOT to the absolute worktree path before launch. The export requires external castwind/castle1/CASTLE1.EXE and CastleOfTheWinds/evidence/ghidra/application-save-generated-level6-episode-1.bin under that root. macOS export is unsigned.

Core links the committed simulation sources from the adjacent project, excluding the web host and recovery tests. Run scene processing at command boundaries only. The simulation can change state when painting. The camera only reads visible actors.

The playable scope is one encounter. Models are procedural placeholders. The winning-save transfer is tested independently. There is no playable Act II scene, town, campaign navigation or end-to-end playthrough yet.

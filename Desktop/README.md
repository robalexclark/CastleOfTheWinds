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

## Shared engine

The browser distribution (`GameDistribution=true`) and Godot reference `CastleOfTheWinds/Engine/CastleOfTheWinds.Engine.csproj`. This library builds the existing Game, Runtime and Recovery sources without the web server, self-tests or embedded development evidence. The diagnostic browser build keeps the same sources in one assembly for its compiled recovery checks and campaign tooling.

Use `OpeningGameSession` commands for gameplay. Native painting can complete pending actions. Call `ResolveTurn()` at a scene refresh, then render the detached `TacticalView` as often as needed. Camera rotation and zoom must only use the view. Spell selection and animation use the session's explicit commands. The classic scene endpoint shares the same paint and snapshot operation. `Desktop/Encounter.cs` owns the demo checkpoint and extra starting spells.

Identify artwork by act and content type, then species, terrain ID, spell index or equipment kind and variant. Save handles identify individual items and can change on reload. Use `CampaignContent.ContinueCampaign` for the original winning-save import.

### Taking engine updates

Merge a validated port revision into the experimental branch and run `Desktop/check-engine` from this worktree. It builds both browser configurations, checks the release engine binary, runs the desktop simulation checks and starts temporary loopback hosts. It compares the same checkpoint, map and state after load, movement and melee, then checks the resulting saves byte for byte. Run the Godot check above and `Desktop/export` to rebuild the local packages. A separate branch or previously exported game only gains changes after integration and rebuild. New content may still need art and interactions.

The playable scope is one encounter. Models are procedural placeholders. The winning-save transfer is tested independently. There is no playable Act II scene, town, campaign navigation or end-to-end playthrough yet.

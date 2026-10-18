# Default creature activation and capability

Source: episode-one CASTLE1.EXE SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. Existing native exports: `episode-1-entity-handlers/1090_0874*` and `episode-1-entity-actions/1090_1452*`.

Mode1 of0874 computes Chebyshev distance through1058:1178 and line of sight through10a0:14ce. Its awareness range is CS19:00bd+species*18+4. Goblin6, Kobold7 and GiantRat51 each have range3. Visibility requires line of sight and either distance strictly less than range or bit4 of the player's map-cell flags. Waking requires distance strictly less than range even if that player flag makes a farther player visible.

If the entity word at10 has neither0001 nor0200, and the player is visible within range, the creature wakes when byte10 has80 or RNG(2) returns nonzero. The80 branch consumes no RNG. An inactive creature sets its clock14 to current game time and skips actions. An active visible creature remembers player Y/X at24/25. It enters the action loop only if its unsigned32-bit clock is strictly less than game time; equality does not act.

The native loop clears entity byte26 before each action, recomputes distance, applies existing `EntityDecisionRules`, and repeats until its clock catches up. The action body can mutate coordinates, entity state and map, so these values cannot all be cached across loop iterations. The final drawing helper receives the original coordinates.

Capability1452 first calls1058:1268 with entity coordinates: this is the inclusive viewport rectangle test, not line of sight. If that predicate is true or byte10 has80, it scans the byte18-counted attack descriptors at34 with stride4, returning true if any descriptor's second byte has bit1. The three fixed second-area templates have no such descriptor, so they never select the special-attack branch regardless of viewport state.

## Validation and remaining integration

`EntityActivationRules.Prepare` implements the prefix. `check_entity_activation.py` executes native08e0 through the activation/memory/clock gates for8192 cases, supplying distance, line-of-sight and the bounded RNG result. It covers108 new activations,36 zero-result wake rolls and48 nonzero rolls. Digest `923b21928b4ec481df82b816f6406812c46fee5ce2bf5b4378364428d77700d1` matches C#. No action bodies or rendering execute in that slice.

`EntityActivationRules.HasSpecialAttack` matches8192 native descriptor scans in `check_entity_capability.py`, digest `83f66fbe92198822f179b0d8d027591d0f1f54bf6462898387376bc4a5fde6e5`. The positional predicate is supplied separately. `EntityActivationSelfTest` also checks original awareness data and all three fixed templates.

These are native-validated rules, not a complete live AI adapter. Line-of-sight14ce/15e6/2260 is now recovered and native-tested separately in `LINE_OF_SIGHT.md`. Wire these rules, actual clocks, map mutations, movement/action calls and redraw/fog state into scheduling. Player/creature combat and complete occupied transition replays remain required before exposing area2 through gameplay.

## Composed mode1 loop

`EntityTurnRules.Run` now combines real source-data opacity, line traversal, distance, activation, viewport capability, action selection, scaled delay and clock catch-up. The player position and current clock are reread for each action; visibility and capability stay fixed for this handler call, as in native0874. Map flags used by the no-memory wandering decision refer to the original creature cell. Every loop iteration clears byte26. The final redraw receives the original position even after an action moves the creature. The return activity flag is set for adjacent actions or the special ranged route, rather than for every movement.

`check_entity_turn.py` executes the complete original mode1 routine with actual local locking, distance, line of sight, capability, gameplay RNG and entity cost scaling. Action bodies are explicit logged test callbacks: add25 to the entity clock, toggle its X coordinate, and set byte26 to7. Rendering only logs its arguments. Across2048 cases, C# matches every raw creature byte, RNG state, activity result, all2227 selected action calls and redraw origins: digest `640749797682f1cb82e6c0f513a44a134a65fcbdc4c8f666f5edcb283fccad7c`.

This establishes the composed control loop with those callback effects. It does not establish actual movement, attacks, damage, death or live scheduler integration. These action implementations must be connected and compared before opening the second area to play; the existing gameplay guard remains in place.

## Actual movement callbacks

`LevelWorld.RunEntityTurn` now supplies real movement callbacks for player pursuit, stored-position pursuit, random steps and holding. Pursuit reuses native-tested candidate ordering and terrain/trait/occupant entry checks. Random walking tries at most3 RNG(8)+1 directions with mode3 entry tests. Stored pursuit uses mode1 and clears remembered Y on reaching the target. Movement commits update map indices, object ownership, reusable object handles, entity coordinates/direction and scaled clocks through the existing relocation rules.

`check_entity_live_movement.py` executes original0874 with actual1564/1590/15d4 pursuit,14b2 random walking,1b1a entry checks and18fe relocation on the constructed second area. Only screen updates and door messages are shimmed; movement actions are not replaced. Eighteen one-cost turns cover three creature types, four player directions and two remembered-target directions. `EntityLiveMovementSelfTest` compares the entire map/object table, every raw heap record, clock/RNG changes and activity results against the native before/after snapshots. Player/item ownership remains intact; movement into the existing floor-object record also exercises freeing the old creature-only object into the reusable slot.

This runtime adapter is still movement-only. Adjacent combat, extra wandering/special actions, door messages and dynamic redraw remain explicit unsupported boundaries. It is not attached to the session scheduler and the occupied-area eligibility gate remains closed until these paths and complete transition/scheduler replays are ready. Constructor handle injection is used by the native-state restoration test; live gameplay still constructs its normal original handle table.

Ordinary adjacent melee is now connected and compared against192 actual native turns; see `CREATURE_MELEE.md`. This extends the adapter beyond movement. Full death/presentation, player attacks, extra action types and session scheduler integration remain unfinished.

## Species dispatch and the Giant Bat wrapper

`1090:07a4` is the scheduler's turn dispatcher: it locks the entity record and routes species0,17,36,54,55,74 to their own handlers, every other species to the default0874 loop. Its fourth argument is1 on the only live path, so the handlers must receive it unchanged. `Game/EntityHandlerRules.Run` now reproduces that table for the recovered subset, and `LevelWorld`/`WorldScheduler` admit species54 beside the default species instead of refusing the turn.

Species54's1090:0b9a wrapper reads the entity Y/X once and only acts early when arg4 is1, its unsigned32-bit clock14 is strictly below current game time, byte10 bit0 is set (awake), `1058:1178` distance to the player is exactly1 and its own `1058:0314(2)` draw is nonzero. It then clears byte26, executes the1090:14b2 random step (up to3 `RNG(8)+1` directions through the mode3 entry test at1b1a, or a scaled50 delay when every attempt fails), calls the10a0:1418 presentation with the original coordinates, re-reads the clock and catches it up to current time only when the step left it behind, then returns activity zero. Any failed condition falls through to the untouched0874 loop with unchanged arguments. The RNG(2) draw precedes every step direction, so consumption order must be preserved.

`check_giant_bat_handler.py` executes the real dispatcher and wrapper on the constructed second area with screen/sound/draw-predicate shims and the live record self-handle at28 retained for the18fe object reference. All96 scenarios — own, walled and fully-walled positions, adjacent and far players, awake/asleep flags, due/expired clocks, forced RNG(2) results and cost factors0/4 — match the branch model: six flits (four relocations, two failed-step delays) and90 default-AI fallbacks. `EntityLiveMovementSelfTest` replays the fixture through `LevelWorld`, matching the complete map/object table, every retained heap record, clocks, RNG, ownership, activity and combat text. The remaining custom handlers (0/17/36/55/74) still refuse through `WorldScheduler`.

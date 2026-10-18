# Phase Door destination recovery

Episode I source SHA256: `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`.

`PhaseDoorRules.ChooseDestination` translates10a8:122c and its1058:0a4a/0724 selection paths. It accepts current passability and object-rejection predicates; terrain/object predicates, forced relocation, visibility and cast/scheduler composition are now connected internally. Phase Door is now castable from learned-spell controls.

The local rectangle extends ten tiles in each direction, clamped to map bounds, with exclusive right/bottom edges. The original draws a starting row, scans cyclically for a row with passable tiles, then randomly selects among that row's passable columns. An occupied actor, the player's own tile, or a category11 tile with an object record rejects the candidate and starts a new row draw. Floor contents alone are allowed. If the rectangle has no passable terrain, it consumes that failed row draw and falls back to a random whole-map starting row/column followed by cyclic linear scanning.

Up to nine accepted candidates are tried. The first with Chebyshev distance at least five wins; if all nine are near, the ninth is returned. RNG consumption includes rejected draws and the failed local draw before whole-map fallback.

`check_phase_destination.py` executes actual122c/0a4a/0724/07e0/1178 and original RNG. **1,536** fixtures cover bounded wall/passable maps, actor/floor-content objects, small maps and384 empty-neighborhood fallbacks. `PhaseDoorSelfTest` compares destination coordinates and complete RNG state. These fixtures isolate destination selection, not all terrain predicates or a complete cast.

If local passable terrain exists but every candidate is permanently rejected, the source can loop forever. If the whole map has no destination, source outputs can remain uninitialized. The managed rule rejects those states before committing RNG. No original undefined behavior equivalence is claimed.

`LevelWorld.BeginPhaseDoorSpell` now composes native mana/Constitution effects, preflighted destination and view planning, disappearance/appearance callbacks, forced position/previous-position changes, nearby and room reveal, and the original50-unit scheduler charge. The source continues through relocation/time after fatal overdraw. Planning rejects unsupported map/view states before publishing mana or RNG. Unlike Light, this immediate spell does not restore a fatal character's phase to1.

`check_phase_cast.py` and `PhaseDoorCastSelfTest` compare **72 complete native casts**: normal/declined/accepted/wrapped mana, five fatal overdraw states,24 active nearby creature scenarios, all map/object/heap bytes, vitals, position/view, RNG, calendar and message order. **102 gated presentation callbacks** also compare the state before disappearance and after relocation, before elapsed time is charged. Pixel presentation3854 is a boundary in these complete-cast fixtures, with its RNG-free helper checked separately.

`check_phase_animation.py` executes actual37cc and its1cb4 wait helper with deterministic synthetic source colors. `PhaseDoorAnimationRules.Batch` matches **12 traces,12,288 ordered samples,11,406 successful writes and192 one-centisecond waits**, including invalid-pixel skips and midnight rollover. The permutation advances by229 modulo1024, copying64 pixels before each wait. No gameplay RNG is consumed.

The session uses32 monotonically numbered frames:0..15 disappear at the old position;16..31 appear at the new position. Relocation/visibility happen between the stages, while the50-unit scheduler charge follows the final frame. The async API waits1cs after each batch. Frame retries, including the relocation boundary and final completion, preserve state. Pending casting blocks ordinary actions, and reloads resume either stage.

The client copies original terrain/avatar source pixels in the recovered order. It refreshes the current scene at relocation, reconstructs partially copied stages after failures/reloads, and hides stale terrain if reappearance scene loading fails. It does not use the healing/shield ellipse clip or animation RNG. `OpeningPhaseDoorSelfTest`, `check_play_controls.cjs` and `check_phase_http.py` cover32 stages, invalid IDs/sequences, input blocking, pending reads, failure recovery, original source assets, deferred time/mana, overdraw decline, and town/farm/occupied-area casts. Healing, Shield, Detect Objects and Light HTTP regressions pass on the same backend.

Public check: `CASTLE_HTTP_BASE=http://127.0.0.1:5098 python3 CastleOfTheWinds/analysis/check_phase_http.py`.

Original offscreen3854 rasterization and actual browser appearance remain unverified. Native pixel sampling uses synthetic source colors; client control tests use a DOM/canvas double. No original-device timing or Windows-pixel equivalence is claimed. Magic Arrow, later spells, complete campaigns, broader inventory actions and disk saves remain unfinished.

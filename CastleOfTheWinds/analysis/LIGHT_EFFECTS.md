# Light targeting geometry and map effects (2026-10-17)

Episode I source SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. Light's map effect is translated and native-verified. Spell entry, target selection, deferred time and session/API/client integration are now connected. See [targeting integration](LIGHT_TARGETING.md); rendered browser appearance remains unverified.

## Directional clipping

Native10a8:13fe(mode0) walks from the player toward the selected target using a signed-direction integer line. It checks intermediate cells with actual10a0:2260 (definition bit40). A blocking cell becomes the clipped target; it does not return the preceding clear cell. Neither endpoint is queried. Occupants do not stop mode0. Reversing a cast can change integer tie samples, so this is distinct from10a0:14ce visibility traversal, which normalizes X direction.

`SpellTargetRules.Clip` preserves those details. `check_spell_clipping.py` / `SpellClippingSelfTest` compare **4,096** native rays, **49,687** exact terrain-query positions and2,663 clipped endpoints, covering all octants, coincident/near endpoints, fully clear/opaque and mixed terrain patterns. Native13fe and2260 execute without predicate substitution; query order is logged at the real calls. The map remains unchanged.

Synthetic tile bytes range0..255. Some high bytes index relocated instruction bytes beyond ordinary terrain data. The oracle therefore records the actual loaded predicate bytes used by the executable, instead of silently comparing them to unrelocated file bytes. This validates traversal for every supplied predicate; it is not a declaration that all256 synthetic values are legitimate game terrain IDs. Actual Light-effect fixtures below use original tile values0..104, whose tables are unaffected by those relocations.

## Local lighting and rooms

Native0caa first clips the target. Without target flag20 it lights the map-clipped3x3 square: tile1->2,10->11, or marker80 tiles add27 with byte wrapping. Every affected cell ORs flags6. Other terrain/flags/object bytes remain intact.

With target flag20, native19ea fills the connected unlit room region (flag20 set, flag4 clear). It applies the same terrain conversion, sets light flag4 and marks region flag8. A target already lit is not simply an unconditional no-op: the source's initial scan can reach an unlit region to its right. `RoomLightingRules` retains that scan/queue behavior. If the player's cell has flag8 after lighting, native1776 reveals that region and visible neighbors. Rooms lit while the player is outside can remain lit without the corresponding visibility flag2 until later reveal.

`LightSpellRules.Apply` composes clipping, the3x3 branch, room lighting and the existing native-proven `RoomRevealRules`. It commits the map only after bounded-map preconditions succeed; unsupported/open-border room states reject atomically. No object ownership, gameplay RNG or clock changes are part of this map-effect module. Cursor/capture and game time are covered by the connected targeting integration.

## Evidence and limits

- `check_room_lighting.py` / `RoomLightingSelfTest`: **256** complete native19ea fills, dimensions8..20, rectangular/random/cross/grid room shapes, lit/dark seeds and partial lighting. Every map, flag, terrain and padding byte matches. The original pending-span count is asserted<=20, observed peak18.
- `check_light_effect.py` / `LightEffectSelfTest`: **256 complete native0caa effects**, running actual13fe/2236/2260/19ea/1776 with only cursor/invalidation imports shimmed. Tests cover non-room edges, clipped3x3 regions, coherent partially lit rooms, and the player inside/outside the lit region. Every map byte matches; native pending-span peak2. Unsupported managed room borders reject without partial map mutation.
- The existing visibility/reveal suite still passes, including4,096 native room-reveal cases.
- Full Release self-tests pass with the new comparisons; these effect/core checks are complemented by the targeting and public HTTP checks linked above; browser appearance remains unverified.

The original room routines use fixed20-span stacks. An exploratory whole-effect map with scattered lit holes exceeded that native limit; no parity claim is made for its memory-corrupted execution. Whole-effect fixtures use coherent partial-light rectangles within the asserted bound, while the separate lighting oracle covers fragmented shapes within the same bound. Managed stacks can safely handle larger pending sets; that safety differs from original overflow behavior. Closed room borders and valid map extents are also required.

Next are original07b4 target mode/capture state,1058:0066 coordinate validation,0332 completion,50-unit deferred time and input recovery, followed by target controls and live scene refresh. Other magic, full campaigns, broader item actions and disk saving remain unfinished.

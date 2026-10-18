# Integration status — 2026-10-18

The application now has a connected playable episode-one town and two fixed northern areas at `/play.html`, including the weapons merchant, supported equipment and live movement/combat against the four creatures in the second northern area. The second northern area's cave mouth now descends through the original stair commands into the first generated dungeon level, which constructs, renders, caches and advances live creature turns through ordinary, immunity, acid and poison attacks — poison writing the original timed-damage list — and through the Giant Bat's original flit wrapper, the first non-default species handler, while the remaining effect arms, five non-default species turn handlers and non-equipment item naming still stop a turn. It remains an incomplete game. The resource workbench and static original scene preview remain available.

## Connected gameplay

`OpeningGameSession` owns recovered player/world state and an `ItemStore` that resolves actual item handles, container parents, admission, totals, capacity and load. It supports eight-direction town/first/second-area movement, original north-exit/return/revisit transitions, persistent locked-farm messages, first-visit road markers and the one-shot ruined-farm story, the original 1,500-unit starting coin grant, shop-zero stock, known equipment names, native buy/sell quotes, payment with denomination conversion, bag purchases/sales, supported equipment activation/removal and merchant close/return movement. Six original starting spells can be selected during character creation; learned names and mana costs are shown. Heal Minor Wounds, Detect Objects, Light, Magic Arrow, Phase Door and Shield now have Cast controls, original insufficient-mana confirmation, resumable target/animation states and recovered effect/time behavior. Merchant stock and bag contents are visible in the interface. The next northern exit now enters the occupied second area with live fog, floor-item and creature graphics, native AI scheduling, bump attacks, enemy text, kills, drops and progression. Death exposes the original reason and blocks further gameplay; New character remains available. Area0/1/2 caches preserve creatures, items and stock on return/revisit. Get/G now collects supported equipment and coin piles at the current tile with native reverse order, purse/bag admission, cleanup and zero elapsed time. Actions 9 and 10 are the original up/down stair commands: they read the player's own cell, report the original "No stairs up/down here" text on the wrong terrain, detach a following creature and enter the destination through the shared loader. The second area's terrain-19 cave mouth at (29,3) now reaches generated area3, which the original constructor builds from a sampled clock seed; the player arrives on the constructor-generated up staircase recorded in the connection metadata, the two down staircases chain to area4, and leaving and returning restores the cached level instead of regenerating it. Creature turns there now reproduce the original acid and poison attacks: acid is ordinary damage plus its own extra sentence, and each poison hit appends a type-32 record to the native `DS:0504` slow list, whose per-minute scheduler ticks subtract health and, at zero, produce the original `Killed by a poison`. Generated levels 6+ and the non-procedural 7/8/9/21 stay guarded because they carry no constructor proof. Later exits and full game-over screens remain unfinished. Sessions remain memory-only.

Successful purchases remove stock, admit/append to the bag, debit coins only after insertion, then advance original transaction time. Rejected bag insertion restores the item to the end of stock, charges no money, and still consumes time. Insufficient funds and stale/duplicate item handles do not change ownership or charge money. Ordinary known shop-zero equipment can be sold back. Transfers between the bag and six equipment slots apply the recovered immediate attack/defence changes and original time costs. Unsupported additional effects are rejected before ownership changes; other merchant paths remain explicit gaps.

## Current validation

The full Release self-test suite passes. Retained original-instruction oracles cover millions of bounded arithmetic/decision cases and the connected scenarios below; those counts do not establish whole-game equivalence.

- New Game pre-world player/inventory state: 73 fixtures; complete opening loader: map, thirteen objects, positions and status order.
- Opening movement: two 4,096-command native replays, one including persistent messages. Their event exclusions remain explicit.
- Plain equipment factory: 4,096 complete item-byte/RNG cases and 128 complete 26-item stock runs.
- Merchant quotes: 8,192 cases plus all 176 acceptance combinations; known equipment names: all 248 supported subtype/quality combinations.
- Currency: 8,192 totals, 8,198 payment/change cases, 4,096 admitted credits and 8,204 sale-credit plans. Loose coin records and names match 44 native cases. Six complete wallet/bag failure and mixed-sale paths match native heap records, handles, totals, load, bank and ordered warnings. Wallet rejection creates loose coins in the bag; bag rejection frees them, preserving the original loss and warning behaviour.
- Item store: initial credit, complete stock and three purchases match every native item/container byte, logical handles, load, reserve funds and RNG.
- Connected session: original movement, merchant tile event/entry/title/stock, three purchase boundary sequences, payment/knowledge/time, close and queued return match complete item/title/container bytes and captured game state. A separate rejected-insertion scenario matches native restoration order, no debit and elapsed time.
- Connected sale and equipment sequences match native item/container bytes, attack/defence changes, elapsed time and captured game state.
- Equipment: 4,096 native dispatch and 4,096 immediate-effect cases. All six starting-spell choices match native table/list mutation. Startup clock conversion matches 40,696 native cases, including original timezone/DST rules.
- Next-area recovery: complete first fixed-area constructor map/eight objects/metadata match native execution; 1,024 level0/1 loader boundary traces pass. The runtime now connects native map RLE, recursive inventory/name serialization, stock ownership transfer and complete fixed-area cache encode/restore through LevelWorld. Three complete native loader transitions (entry, return, revisit) match map/object/item bytes, handles, position and supported story state. First-area rendering matches all2,019 native operations;16 original assets decode in an independent1536x1280 preview.
- Level storage: 128 native map-plane encode/decode cases; 4,096 native town stock leave/enter cases; five complete native inventory/name encode/restore fixtures. The complete 1,873-byte town save and 37-record restoration match original memory-cache routines, including all map bytes, object table/handles, stock, local state and timestamp. Level-effect queue storage and disk saves remain unsupported.
- Next encounters: all51 native entity templates,4,096 fixed-denomination coin factory cases, and4,096 goblin/kobold/rat health/loot/RNG cases pass. The complete second-area constructor matches map, six objects, armor, four creatures, entity list, handles and RNG before player placement. Native-tested internal AI, attacks, kills, ordinary loot merging, resumable progression and entity-capable cache helpers now exist. Session time uses the raw-world scheduler, validated by218 complete native scheduler states. Fixed-species direction following and door handling also match complete native turns. Internal encounter dispatch/time continuation now matches192 full native turns, including paused spell learning. Six complete occupied entry/departure/revisit states now match native ownership, healed creatures, clocks and caches;384 complete melee turns match enemy text. Session movement now connects encounters and publishes the live scene; the northern exit is enabled. Public API playthroughs have cleared all four creatures and verified death/action blocking. Later-area encounters, active effects and full end-game UI remain incomplete. See `analysis/LIVE_SCHEDULER.md` and `analysis/LEVEL_PROGRESSION.md` for current evidence boundaries.
- Graphics integration:8,192 native creature visibility/facing/icon cases across all51 templates and1,979 native second-area terrain draw operations match C#. Nine source templates reference absent episode-one icons; fixed-area creature assets are present. Item icons match16,897 native cases and internal terrain/item/actor tile composition matches864 full native draws, including mirrored blits and seen flags. See `analysis/LIVE_GRAPHICS.md`; 40 full native frames with77,750 normalized draw operations match fog assembly, extra creature redraws and seen-state clearing. Session scene publication is connected; original Windows/browser pixels remain unverified.
- Floor pickup:96 complete native Get commands match every owned record, map/free slot, ordered warnings/names, admission/restore, coin credit and unchanged time.248 unidentified equipment names complement the248 known names. Public pickup/equip/return/revisit and Get/G client flows pass; nested/container pickup and other item actions remain unfinished. See `analysis/FLOOR_PICKUP.md`.
- Starter casting arithmetic: 8,192 mana/overdraw/RNG and 8,192 healing cases match native instructions. Heal Minor Wounds, Detect Objects, Light, Magic Arrow, Phase Door and Shield are connected; other casting remains unavailable pending full dispatch, targeting, expiry and remaining animation integration.
- HTTP: creation, all six starting spells, original avatars, input validation, isolation, both farm messages, purchases/sales, equipment ownership/time, duplicate/insufficient-funds rejection, resume, reopen, close, real walking between both areas, stock/gear preservation on return, first-visit road messages, original farm text/modal guards/Done/revisit persistence, occupied-area entry, source asset decoding, cache return/revisit, dynamic encounter walking/bump combat, kills and death/action guards pass. A separate check walks to the second area's cave mouth, verifies both stair texts, descends into generated area3, checks the constructor-generated staircase arrival, the 48x48 scene with two down staircases and the registered population, and confirms live generated-dungeon turns narrate with the recovered creature texts and otherwise stop only at a named unrecovered gap.
- Client control-flow test: affordable buy buttons become enabled after entry, movement is blocked in the shop, bag/funds update, and closing restores movement/focus. Live scenes refresh after movement/equipment/resume, mirror transforms restore before later draws, dead characters cannot act, New character gains focus, and failed same-area scenes hide stale maps until reload. This uses a DOM/canvas test double, not a browser.

Original Windows execution and browser appearance remain unverified. The in-app browser backend was unavailable on the current attempt. REA rejects NE executables before provider loading; retained direct Ghidra analysis and Unicorn instruction execution provide current evidence.

## Remaining work

1. Finish initial setup fidelity: new sessions now seed from host local time through the original conversion with its compiled default timezone and historical DST. Custom TZ environment parsing and midnight double-date sampling remain unintegrated. Tests explicitly use deterministic seed zero. The original initial spell selection is integrated; resumable level-up learning is connected, while casting remains unfinished.
2. Complete additional inventory/equipment effects, item actions, merchant services, other item factories and merchant types. Partial callback helpers must become connected paths with native evidence.
3. Integrate complete encounters, entity scheduling/AI, combat, targeting, spells, effects, loot, death and progression. Existing arithmetic, queues and dispatch slices are not complete orchestration.
4. Recover all level generation, transitions, traps, scripted campaign events and endings; then independently establish episode-two campaign behavior. The initial town/first-area route is now connected; first-area road messages and farm story1 are now connected; the second area's stair commands now reach the first generated dungeon level. Creature attack-message coverage is now the recovered1048:0f08 subset (indices0-7, 13, 20-22, 28-32 and34 for any resistance, plus15-18 whenever native1090:2710 reports immunity, checked against a36-index native sweep whose traces are split by the actual1090:2710/2764 predicates and whose refusals are pinned by a boundary fixture); the remaining1090:224c effect arms (including life drain, paralysis and the own-breath texts), the five remaining non-default species turn handlers (0/17/36/55/74; the Giant Bat54 wrapper is now connected) and non-equipment item naming are the gates that still stop a live dungeon turn; generated levels 6+ and the non-procedural 7/8/9/21 need their own constructor/loader proof; further story events and additional encounters remain explicit gaps.
5. Extend live rendering beyond fixed area2, including buildings, procedural tiles and map/monochrome views; restore original menus/dialogs/input semantics; compare appearance against original captures.
6. Recover save semantics and implement restart-safe persistence, source discovery and publish packaging. Validate clean installation and complete campaign replays. No original-save compatibility or completed campaign is claimed.

## Story integration update

Map message events8/13/14 match4,096 native cases and8,192 repeat visits, including packed flag preservation and conversion to a spent marker. All15 shipped story pages and both sexes match native line/paragraph/gender processing. The ruined-farm event opens the original story1 text, marks its history flag, clears the event, and removes the empty object. Native comparisons cover this state and subsequent town return/area revisit, including the object free-list and cache restoration. Slot0 of the map-object table is a disposable free-list handle, not an entity record; native storage saves its marker and discards it on restoration.

HTTP checks verify the open story survives session resume, all gameplay commands reject while it is open, Done consumes no time, and the story remains spent after leaving and returning. Client DOM checks cover text, focus, inert gameplay, Done and resume. Native window/message-pump appearance and browser rendering remain unverified.

The player-step comparison now covers an additional8,192 native cases across all256 terrain byte values. The artificial terrain154 rejection is removed; HTTP verifies its normal entry and time. Second-area construction details and remaining encounter integration are in analysis/SECOND_AREA_ENCOUNTERS.md.

### Healing engine follow-up (2026-10-17)

Complete native casting evidence now covers 48 Heal Minor Wounds casts, including confirmation cancellation, Constitution overdraw/death, animation/RNG and real scheduler/calendar integration. The internal `LevelWorld.CastHealingSpell` matches every case and heap record. Supporting tests cover 1,536 lasting Intelligence/Constitution effects, 48 healing/shield animation cases (8,400 points) and an additional 8,192 signed-cost mana cases. Overdraw drains **Constitution**, correcting the earlier Intelligence label. See `analysis/STARTER_CASTING.md` for evidence and limitations. That engine-only stage is superseded by the playable healing integration below; this does not complete magic or either campaign.


### Playable healing follow-up

`OpeningGameSession` and the cast/confirm/frame API now connect Heal Minor Wounds to the browser controls. Pending confirmation/animation blocks ordinary actions; session reads/reloads resume it. Frame IDs/sequences prevent immediate retries from consuming RNG, healing or time twice. Native cast evidence now covers **72** complete calls, including 24 active nearby Kobold/Goblin/Giant Rat turns after animation. Session tests, client DOM/Canvas control tests and real HTTP cast/overdraw/cancel/retry tests pass. Actual browser rendering remains unverified because both available browser transports failed. See `analysis/BROWSER_CASTING.md` for timing/rasterization boundaries. Other spells, later campaign areas, broader item actions and disk saving remain incomplete.


### Shield expiry scheduler follow-up

`ShieldExpiryQueue` now preserves the original player queue/current record, relative/tied order, heap capacity/spare bytes, allocation counter and release behavior. The live scheduler admits Shield-only player expiry callbacks at the original cadence, subtracting6 defense and emitting the original expiry message. **255** native storage operations and **72** complete native scheduler states match all owned heap records and relevant state; unsupported effect types still reject before mutation. That scheduler-only stage is superseded by the playable Shield integration below. See `analysis/SHIELD_EXPIRY.md`.


### Playable Shield follow-up

Shield is now connected through learned-spell controls and the cast/confirm/frame API. **96** complete native cast cases cover stack counting/limit, normal/overdraw/wrapped mana, nine fatal Constitution-loss states, animation/RNG, defense, insertion/expiry, real enemy turns and all heap records/counters. **Six** native area/cache transitions preserve active global effects and defense. Session, client and HTTP checks cover five layers, the sixth cast charging mana/time without animation or a bonus, cancel/accept, area return, expiry/free through real movement and recasting after expiry. Native mode6 is destination pixel inversion; browser rendering remains unverified. Remaining magic, later areas, complete campaigns, broader item actions and disk saving are still unfinished.


### Playable Detect Objects follow-up

Detection now connects the original prepaid300-unit scheduler path, interruption without mana refund,12 ring frames/16 native arcs, no animation RNG, and floor-content-only flag2 reveal. **72** complete native cast calls, **64** reveal maps and **36** animation/busy-wait cases match. Session/client/HTTP checks cover deferred reveal, unchanged frame-time/RNG, retries, distant armor detection and interruption after50 units near a creature. Prepaid interrupted casts refresh the live creature scene. See `analysis/OBJECT_DETECTION.md`. Browser appearance, remaining magic, full campaigns, broader item actions and disk saves remain unverified/incomplete.

### Light effect follow-up

Light's directional clipping and map effect now match **4,096** native rays, **256** room-lighting fills and **256** complete native effects. This preserves first-blocking-tile clipping, endpoint exclusions, the3x3/room branches and player-dependent region reveal. All Release self-tests pass. That core-only stage is superseded by the playable Light integration below. See `analysis/LIGHT_EFFECTS.md`, including the explicit native20-span overflow and synthetic high-terrain predicate boundaries.

### Playable Light follow-up

Light now supports mouse and keyboard targets, Escape cancellation, resumable pending input and safe request retries. Mana is paid at entry; successful targeting charges50 units, while cancellation retains the mana charge and consumes no time. **72** complete native casts include224 invalid clicks,42 target completions and14 cancellations. Eight town/farm native render traces and a lit occupied-area terrain trace cover current terrain and original lit brush assets. HTTP checks cover all three areas, invalid target bounds/IDs, cancellation and completion retries, and five changed occupied-area cells. See `analysis/LIGHT_TARGETING.md`. Magic Arrow, Phase Door, later spells, full campaigns, broader inventory actions and disk saves remain incomplete.

### Phase Door destination follow-up

The destination selector now matches **1,536** complete native results and RNG states, including row sampling, actor rejection, allowed floor contents, nine near-candidate attempts and384 whole-map fallbacks. The internal cast engine also matches72 complete native casts and102 staged callback states, including relocation, visibility, deaths, active creature turns, full heap, RNG and deferred time. Its deterministic pixel order matches12 traces/12,288 samples with192 one-centisecond waits. That engine-only stage is superseded by the playable Phase Door integration below. See `analysis/PHASE_DOOR.md`.

### Playable Phase Door follow-up

Phase Door now connects32 resumable pixel-copy frames, relocation/visibility between disappearance and reappearance,1cs waits and the final50-unit scheduler charge. The client copies original background/avatar pixels and rebuilds partial stages after failure/reload. Session/client/HTTP checks pass, including invalid IDs/sequences, blocked actions, boundary/final retries, declined overdraw and casts in all three playable areas. Healing/Shield/detection/Light regressions pass on the same backend. Native offscreen rasterization and actual browser appearance remain unverified. Magic Arrow, later spells, both full campaigns, broader item actions and disk saves remain incomplete. See `analysis/PHASE_DOOR.md`.

### Magic Arrow effect follow-up

Magic Arrow's internal effect now matches192 complete native clipping/accuracy/hostility, damage/kills/loot/experience and empty-target narrative cases, including full heap and RNG. Supporting comparisons cover8,192 native accuracy branches,4,096 reaction records and2,048 projectile rays with exact terrain/actor query order. Shared hostility also retains all existing melee comparisons. This is internal effect recovery; Magic Arrow remains unavailable until projectile animation, target/cast/session and scheduler integration. See `analysis/MAGIC_ARROW.md`.

### Magic Arrow animation follow-up

The projectile path now matches256 complete native1602(kind0)/1e02 traces:4,149 original directional-icon frames and10cs waits, exact alternating background saves/restores, signed pixel interpolation, scroll and failure gates, with no gameplay RNG. All Release self-tests pass. A separate72-cast native oracle captures pending/invalid/cancel/overdraw and real creature scheduling for the next integration stage. Magic Arrow remains unavailable pending resumable target/frame, damage/time and progression continuation wiring. See `analysis/MAGIC_ARROW.md`.

### Magic Arrow complete cast engine follow-up

The internal cast now matches96 complete native calls, including320 invalid clicks,14 cancellations,66 targets and24 kill/spell-learning pauses. Mana/Constitution overdraw, raw target/cursor flags, map, all heap records, deferred damage/RNG/time, active creature scheduling, messages and learning continuations match. Target/kill state is preflighted before pending input clears. This supersedes the earlier effect-only stage; Magic Arrow remains unavailable until resumable session/API/client projectile integration and public checks. See `analysis/MAGIC_ARROW.md`.

### Playable Magic Arrow follow-up

All six starter spells are now connected. Magic Arrow supports original target/cancel behavior, directional-icon projectile frames,10cs waits, deferred damage/experience/learning/time, session reloads and safe target/frame retries. Release/session/client checks pass. Public HTTP checks decode the original icon, play nine timed town frames and kill a live occupied-area Kobold through the same API; healing, Shield, Detect Objects, Light and Phase Door regressions pass on that backend. Windows/browser rasterization remains unverified. Later magic, both complete campaigns, broader inventory/services and disk saving remain unfinished. See `analysis/MAGIC_ARROW.md`.

### Procedural dungeon generation follow-up

The next exit leads from area2 to generated area3, type2/depth1/48x48. Four room helpers now match1,024 native map/RNG cases, including726 successful ten-attempt placements, exact clearance, initial lighting and preserved flags/object/padding bytes. Sixteen original dungeon terrain/connection stages have also been captured with injected deterministic generation seeds; item/creature/trap population is explicitly excluded. Corridor/special-room/stair orchestration, population and playable generated levels remain unfinished. The public exit beyond area2 stays guarded. See `analysis/DUNGEON_GENERATION.md`.

### Dungeon corridor follow-up

Corridor carving now matches264 complete native calls captured inside the16 generated area3 layouts, including straight/diagonal terrain, corner tiles, doors, existing-floor joins, all object records,26 corridor traps and exact RNG. The native threshold selector is shared with equipment factories; existing4,096 factory and128 stock-run comparisons still pass. Full Release tests pass. Room connection orchestration, special rooms, stairs, population, graphics and playable generated-area transitions remain incomplete. See `analysis/DUNGEON_GENERATION.md`.

### Dungeon room connection follow-up

Room-exit orchestration now matches148 complete native calls, and new-room connections match116 complete calls, including signed special-room ports, exact native search/RNG, all corridor map effects and26 trap records. Separate unsupported-state checks preserve maps/RNG on impossible searches. The18 random special-room definitions and all14 shape header/grid copies also match original allocation/copy outputs. Full Release tests pass. Special-room application/placement, stairs, population, graphics, playable dungeon transitions and both complete campaigns remain unfinished. See `analysis/DUNGEON_GENERATION.md`.

### Special-room application and placement follow-up

Special-room application now matches344 complete native map/lighting/event scenarios and547 records, including all18 shipped random definitions and explicitly synthetic event-packing/payload cases. The composed selector/placement/application/corridor builder matches18 complete native calls: six successful rooms and twelve failed searches, with exact rectangles, map/object records and RNG. Full Release tests pass. Temporary Win16 copy handles remain outside that boundary. Stair selection, complete terrain orchestration, population, fixed quest definitions, rendering and playable dungeon transitions remain unfinished. See `analysis/DUNGEON_GENERATION.md`.

### Complete ordinary dungeon terrain follow-up

The assembled terrain stage now matches48 complete native level3/4/5 constructions across48x48/56x56/64x64 maps. All room/corridor/special-room/stair bytes, connection metadata, object records, stored seeds and RNG match. Supporting floor selection matches1,024 native searches, including957 successes and67 failures. Full Release tests pass. Population, fixed quest levels, host seed/loader integration, graphics and stair controls remain unfinished; generated dungeons are not yet public gameplay. Temporary Win16 handle identities remain outside the terrain comparison. See `analysis/DUNGEON_GENERATION.md`.

### Dungeon item population rules follow-up

Random item-category/subtype selection and regular/coin population counts now match16,384 native comparisons. Eight complete native item-population runs also execute real factories/nested inventories:136 floor piles,141 owned items and15 observed kinds, with bounded heap and ownership checks. Those full runs are recovery oracles, not yet C# population equivalence. Complete family factories, recursive construction, placement/cleanup, creature/trap population and playable generated levels remain unfinished. See `analysis/DUNGEON_POPULATION.md`.

### Dungeon item factory continuation

Random currency generation now matches 4,096 original mode-32 calls. The shared `1070:258e` enchantment helper matches 8,192 native cases; the complete kind-13 builder matches another 4,096 native calls, including all subtypes, random selection, magical/cursed values, stored effects and RNG. Existing checks and the full Release self-test suite pass. See `analysis/DUNGEON_POPULATION.md` for evidence and limitations. Remaining item families and nested container orchestration still block complete dungeon population integration; no new public levels are claimed.

### Equipment factory continuation

Complete kind-7..11 builders now support normal and dungeon mode-32 generation alongside existing plain modes. A further 20,480 original-executable cases verify subtype selection, enchantments, additional effects, price, complete allocated record bytes and RNG. Plain starting/merchant/area equipment now uses these shared builders. The full Release suite passes after integration, including existing stock, inventory and transition cases. Playable dungeon loading still awaits the remaining population work; no new public levels are claimed.

### Weapon factory continuation

Complete weapon construction now recovers original subtype selection, random/forced enchantments, unique effects and strength distribution, curses, special effects and pricing. Two native oracles cover 16,384 complete factory calls across all 18 subtypes and forced-mode/level boundaries. Plain weapon creation delegates to the same builder. Full Release self-tests pass, including existing equipment, merchant, opening/area and transition checks. Other item families and container orchestration remain prerequisites for complete dungeon population; the full game is not yet complete.

### Additional item-family continuation

Recovered complete kind-5/12/14 construction and charged kind-3/4 construction for their documented modes, including dungeon mode 32. A further 24,576 native factory calls verify full allocated bytes, selection/rerolls, charge counts, curses, effects, prices and RNG. Full Release self-tests pass. This extends internal population support; remaining families and containers still prevent claiming complete dungeon loot or new playable levels.

### Consumable factory continuation

Original kind-1/2 item construction now matches 16,384 complete native calls, including timed reversal pairs, spell selection from changing availability, price, stored effects and RNG. Dungeon mode 32 is included. Full Release self-tests pass. This recovers construction only; container orchestration, full dungeon population and item-use actions remain incomplete.

### Container header continuation

Empty-container construction for item kinds 15/16 now matches 8,192 native header-stage captures, including original allocation sizes, values, capacities, fixed slots and restriction flags. Full Release self-tests pass. Recursive contents and insertion/ownership remain outstanding; this stage does not enable complete dungeon population or new playable levels.

### Recursive container orchestration continuation

Recovered original container content chances, recursive create requests, forced modes, slot/check modes and failure disposal/continuation order. C# matches 8,192 native orchestration cases with 4,628 controlled nested creation calls and exact shared RNG. Full Release self-tests pass. Actual recursive item/slot/ownership integration remains outstanding; no complete populated-container or playable-dungeon claim is made.

### Runtime nested-container ownership continuation

Checked container appends are now connected to `ItemStore`, resolving real child records and maintaining parent links/totals. A new 4,096-case original-executable fixture compares complete heap records and return values for two-level nested appends, including rejection and storage growth; all match. Full Release self-tests pass. Full recursive loot creation still needs fixed-slot insertion, unchecked/stacking paths and whole-population integration; public nested pickup remains guarded.

### Runtime fixed-slot insertion continuation

Connected ordinary and nested fixed-slot insertion to `ItemStore`, including the original capacity-check bypass used by generated kind-15 contents. A 4,096-case original-executable fixture compares complete records, totals, parent links, accepted/rejected results and RNG; all match. Full Release self-tests pass, including existing player equipment flows. Recursive factory assembly and currency-purse stacking remain outstanding; complete dungeon loot is not yet enabled.

### Complete recursive dungeon item factory

`GeneratedItemFactory` now connects all random item families, currencies, real recursive contents, inventory insertion and failed-child disposal. A complete original-executable fixture verifies 4,096 calls and 6,247 exact live records across all random families, both container families, currencies and dungeon depths. Final RNG, handles, totals and ownership all match. Full Release self-tests pass. This is an internal factory milestone; whole floor population and playable dungeon/campaign integration remain incomplete. Currency-purse stacking is still needed for later inventory actions, but generated purses have no child-generation entries.

### Complete dungeon item population

`DungeonItemPopulationBuilder` now connects original pile selection/object allocation, floor inventories, real recursive item generation, unchecked insertion and cleanup. C# matches 24 complete original item-population runs across levels 3/4/5: 408 piles, 417 owned items, all data/globals/map/object-table bytes below the native heap region, every retained record, allocation order and RNG. Full Release self-tests pass. Creature/additional-trap population, dungeon loader/graphics/stair integration and fixed quest rooms are still required; no new playable levels are exposed.

### Additional dungeon trap population

Recovered original additional-trap counts, selection, placement, map-object reuse and special-level substitution. C# matches 40 native stage fixtures: 24 generated level-3/4/5 maps at difficulties 0..3, plus 16 labelled isolated special-level fixtures. All 321 traps, eight substitutions, retained heaps, data/map/table, allocation order and RNG match; 34 traps retain shared item piles. Full Release self-tests pass. Creature population, quest rooms, dungeon loader/graphics/stair integration and trap interaction effects remain incomplete; no new playable dungeon levels are exposed.

### Creature population continuation

Recovered creature attempt counts and RNG against 8,192 original arithmetic cases; full Release self-tests pass. Added a complete native creature-population oracle: eight generated-map runs produce 84 creatures across 12 species, with validated map positions, self-handles and registry membership. This oracle is evidence for the next translation step, not managed spawning equivalence. Species selection and additional initialization/loot paths remain incomplete, alongside playable dungeon integration and campaigns.

### Creature species-selection continuation

Recovered original depth/tier weighted species selection and reverse group lookup, preserving inclusive thresholds, zero-depth normalization, sentinel and exact RNG draws. C# matches 8,192 actual random-selection paths plus 8,192 group lookups. Full Release self-tests pass. Full initialization/loot for additional species and placement/registration remain incomplete; no new playable dungeon levels are exposed.

### Broader creature creation continuation

Expanded `EntityCreationRules` from three fixed creatures to all 45 nonzero species with zero or coin loot, including original random-denomination loot. Complete records, health, allocation order, loot and RNG match 8,192 native creation calls with original mode-0 dispatch. Full Release self-tests pass, including existing fixed-area creation and gameplay. This does not add AI/combat behavior or playable levels; spawn placement/registration, other loot paths and species-0 initialization remain unfinished.

### Connected dungeon creature population

`DungeonCreaturePopulationBuilder` now connects hidden-floor search, original species selection, real creation/loot, activation flags, relocation/time, map objects and entity registration. C# matches 24 complete native creature-population runs across levels 3/4/5: 261 creatures across 15 species, all retained records, globals/map/table, registry growth, handles and RNG. Full Release self-tests pass. Other loot/species-0 initialization, combined population/loader integration, complete AI/combat, quest rooms and stair behavior remain unfinished; new playable levels remain guarded.

### Combined dungeon population verification

Item, creature and additional-trap stages now run together in original order against 24 complete native population fixtures on levels 3/4/5. All 261 creatures, 154 additional traps, globals/map/table, retained heaps, registry, handles, allocation order and shared RNG match. Full Release self-tests pass. This replay begins at the post-geometry item-stage boundary; whole-generator seed/flag/ownership integration, loader/cache/stairs/rendering, remaining behaviors and campaigns remain unfinished.

### Seeded whole dungeon constructor

Connected `DungeonLevelBuilder` from empty geometry through item/creature/trap population, with original generation-flag lifetime and runtime object registration. C# matches 24 complete original seeded constructors on levels 3/4/5: map/stairs/metadata, seed/RNG/flags, all owned records and aliases/parent/self references after heap-ID normalization. All unrelated retained records remain unchanged and the full Release suite passes. Original clock conversion, loader/cache/entry placement, renderer/stair input, quest rooms and remaining behaviors are unfinished; public dungeon exits remain guarded.

### Original clock sampling and constructor wiring

Recovered the original date/time/date sampler and month/day-only midnight handling, reusing the already native-verified calendar/timezone/DST conversion. C# matches 8,192 actual wrapper/conversion cases. The clocked dungeon constructor samples under the generation flag before geometry, stores the native seed and clears the flag after population; constructor phase checks, all 24 seeded native comparisons and full Release self-tests pass. New-game creation now uses the sampler, with HTTP create/resume verified on the current build at port5100. Browser appearance, loader/cache/stair integration, remaining behaviors, campaigns and saves remain unfinished.

### Ordinary higher-level loader orchestration

Extended the shared loader rule to ordinary explicit entries across the full supplied metadata range0..21, preserving type-2 regeneration as a separate guarded branch. C# matches 4,096 native higher-level control-flow/event cases, including memory/disk fallback, full32-bit saved clocks and generated entry coordinates. Existing fixed-level fixtures and full Release self-tests pass. This is boundary-order verification; actual cache/story/renderer integration and public dungeon gameplay remain unfinished and guarded.

### Dungeon return-time replenishment and actor catch-up

Recovered native0714 type-2 replenishment and local tick arithmetic: 8,192 native cases match C#, including absent registries and unsigned/16-bit boundaries. Connected an internal dungeon-return builder to the existing spawner without an extra count RNG draw, with registry-ordered healing/clock synchronization for existing and newly spawned actors. All120 complete native generated-world returns match globals/map, all retained records, allocation order and RNG; 24 returns replenish136 creatures. Active local effect countdowns reject before mutation. The full Release suite passes. Public dungeon exits remain guarded; complete campaigns, remaining behaviors, disk saving and rendered browser verification remain unfinished.

### Explicit stair-entry gates

Recovered up/down terrain, occupant and repeat gates from native1040. All8,192 original dispatcher comparisons and full Release self-tests pass. Retained new disassembly/decompilation for the adjacent stair-following creature selection/detachment path, which must connect to accompanying-actor loader ownership before public stair commands are enabled. These gates are staged rules, not newly playable dungeon access; campaign/behavior/save/rendering work remains incomplete.

### Stair-following creature detachment and ownership

Connected native09c4/1dba selection, local-effect exclusion, species stair flags, map detachment, empty-object/cache cleanup and registry removal. All256 native wrapper cases match C#, including121 selected actors,19 discarded objects,nine cache fills, all retained records/globals and unchanged allocation order. Shared1090:0000 unregister logic now also serves kills; the full Release suite, including existing combat/loot regressions, passes. Destination accompanying-actor placement/registration and complete public stair/dungeon gameplay remain unfinished.

### Accompanying creature arrival and loader callback

Connected destination companion placement, original timing/direction/arrival flag, free-object cache reuse and registry creation/growth. All128 native0494 arrival-tail cases match complete globals/map/retained heaps and allocation order. Shared placement now also serves initial dungeon spawning, retaining all existing native population/construction comparisons. Loader orchestration schedules companion placement after catch-up and before refresh;4,096 native control-flow cases match, including story-mutated metadata with retained entry coordinates. Full Release self-tests and client checks pass. Complete stair/save/restore replay, public stair access and the remaining campaign/behavior/save/rendering work are unfinished.

### Complete companion transfer across cached levels

Verified six complete native/C# states through two stair-wrapper transfers and three cache revisits. Real source detachment/unregistration, old-level memory serialization/free, destination restore/catch-up, companion placement/registration and later cached ownership match every retained record and captured global/map range. The transferred Kobold survives once, with native handle reassignment on cache restore. Full Release self-tests pass. Player placement/stair terrain are injected at wrapper boundaries; normal stair input, public dungeons, disk saves and rendering remain unfinished.

### Generated dungeon scene rendering

Extended the live normal-color, zero-scroll renderer to metadata-matching generated levels3/4/5 and recovered discovered/hidden trap icons with trap-aware tile caching. All96 native generated-world scene captures match308,236 drawing operations, including90 revealed-trap draws, floor items, actor composition/mirroring and creature-seen mutations. All existing tile/fixed-scene fixtures and full Release self-tests pass. Original/browser pixels, partial redraws, scrolling/map/monochrome modes and public dungeon gameplay remain unverified or unfinished.

### Live dungeon calendar spawning

Connected hourly spawning to real creature creation/loot/placement and registry growth, with original generation-flag timing, clock publication, shared RNG and mandatory second-spawn draw. All96 native full-scheduler cases match globals/map, all records and allocation order:48 no-spawn,28 single-spawn,20 double-spawn cases, totaling68 creatures across13 species. Full Release self-tests pass. Existing-creature AI/effects guards still apply, so newly spawned unsupported species cannot yet take subsequent turns; public dungeon access and remaining gameplay/save/rendering work are unfinished.

### Public generated-dungeon entry

Connected the procedural constructor to the public loader. `LevelWorld.CanEnter` now admits metadata type-2 destinations and sources, and the surrounding species preflight is skipped while a generated level is the source, since a generated level legitimately holds species beyond the previously integrated6/7/51. `Construct` dispatches type-2 levels to `DungeonLevelBuilder` using the connected `1010:0846` clock sampler, and `EnterStory` routes generated destinations to `DungeonLevelResumeBuilder` for the native `0714` type-2 replenishment/catch-up branch instead of the fixed-area per-actor healing loop. Actions9/10 are now accepted commands: `MovementEntryRules.EvaluateStair` reads the player's own cell, the original text `0x1cf`/`0x1d0` is reported on the wrong terrain, `DetachStairCompanion` runs before the shared loader, and an occupied matching stair still refuses because its encounter route is unrecovered. Level bounds, dimensions, generated entry coordinates, staircase terrain, chained connections, creature registration and the cache round-trip are compared by `DungeonEntrySelfTest`, which also proves the cache comparison is non-vacuous by showing a later sampled clock yields a different generation. Generated levels 6 and above and the non-procedural7/8/9/21 remain guarded because only levels3/4/5 carry the complete constructor proof. `OpeningSessionSelfTest` now asserts out-of-range rejection with actions0/11 instead of9/10, and `check_opening_http.py` asserts the two stair texts. A live API walk reaches the second area's cave mouth, descends into generated area3 (48x48, arrival on the constructor-generated up staircase, two down staircases to area4, registered creatures) and confirms generated-dungeon turns narrate through the recovered1048:0f08 index set. Levels3..5 populations carry only species whose descriptor indices, attack arms and turn handlers are recovered, so the walk now accepts nothing but the still-guarded player bump against species outside6/7/51; three consecutive clock-seeded walks ran every action without refusal. Full Release self-tests (216) and all HTTP checks pass.

### Acid, poison and live timed damage

Connected the1090:224c effect arms the previous milestone left unsupported. Index3 (acid) is ordinary damage whose1048:0f08 entry carries the extra sentence `0x224` "You are covered with acid!". Indices5/6/7 (poison) share the case0/1/2 arm: each landed hit pushes one1080:03e0 type-32 record into the native `DS:0504` slow list, and the four-byte header, five-word entries, capacity growth and release are reproduced byte-for-byte by the new `Game/TimedEffectRules` codec and `Runtime/TimedDamageQueue`. `WorldScheduler` keeps the verified order — fractional carry, seconds carry, fast `DS:0506` list, five-second carry, player/world expiry, slow `DS:0504` list, health regeneration — and the slow ticks subtract their remaining count from player health through the calendar; reaching zero raises the real1060:4d72 subject `0x27d`, which `check_death_text.py` now formats natively as `Killed by a poison`. The classification self-test's routing oracle now emulates the shared dispatch table at CS:2356 to the effect arm itself, so the pinned digest (`28c6de75…`,94,720 cases) covers route3 = the case0/1/2 arm instead of the shared dispatch point. The36-index message sweep is split per trace by the actual1090:2710 immunity and1090:2764 style predicates rather than an index list:174 traces are replayed (up from153) and150 stay refused, and `EntityMessageBoundarySelfTest` now proves both fixtures partition the sweep. Release self-tests (215) and all10 HTTP checks pass; the live generated-dungeon walk runs its turns through the recovered set without refusal.

### Giant Bat turn handler and species dispatch

Connected the first non-default species handler. The original1090:07a4 dispatcher routes species0,17,36,54,55,74 to their own handlers and every other species to the default0874 loop; `Game/EntityHandlerRules` reproduces that table for the recovered subset and `LevelWorld`/`WorldScheduler` admit species54 instead of refusing the turn. Species54's1090:0b9a wrapper only acts early when the bat is awake, due (`clock` strictly below `DS:3cfa`), exactly one cell from the player and its own gameplay RNG(2) draw is nonzero: it clears byte26, runs the1090:14b2 random step (up to three `RNG(8)+1` directions through the mode3 entry test, or a scaled50 delay when every attempt fails), redraws the original coordinates, catches the clock up to current time only when the step left it behind and reports no activity. Every failed condition falls through to the unmodified0874 loop with unchanged arguments. `check_giant_bat_handler.py` executes the real dispatcher and wrapper on the constructed second area across96 scenarios (own/walled/fully-walled positions, near/far player, awake/asleep flags, due/expired clocks, forced RNG(2) results, cost factor0/4) with only screen/sound/draw boundaries shimmed; the native branch matches the model in every case, six turns flit (four relocations and two failed-step delays) and90 fall through. `EntityLiveMovementSelfTest` replays all96 through `LevelWorld`, matching the complete map/object table, every retained heap record, clocks, RNG, ownership, activity and combat text. Levels3..5 populations carry only species whose descriptor indices, attack arms and turn handlers are recovered, so the level3 live walk now accepts no handler or attack refusal. Release self-tests (216) and all HTTP checks pass. See `analysis/DEFAULT_ENTITY_AI.md`; the remaining handlers (0/17/36/55/74), the unrecovered1090:224c arms and non-equipment item naming still stop deeper turns.

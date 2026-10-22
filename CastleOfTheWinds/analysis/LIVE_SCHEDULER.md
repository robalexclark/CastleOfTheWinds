# Live raw-world scheduler integration

`WorldScheduler.Advance` now composes the recovered scheduler with actual `LevelWorld.RunEntityTurn` movement/melee callbacks. `OpeningGameSession.Advance` uses this path for existing gameplay time advances. The session's duplicate persistent turn/calendar caches were removed: snapshots, merchant restocking, progression and future actions read the original data segment as authoritative state.

Before each creature call the adapter publishes the scheduler clock to3cfa, resets the shared signed attack penalty4d28 once per nonzero advance, then runs original-equivalent default turn rules. It rereads creature clocks, player vitals and death phase after each call. Nearby-object activity uses the original clipped-square predicate. Calendar cadence runs after creature processing, including player regeneration and periodic creature healing. Actor clocks are written back after normalization; repeated list handles share the same logical clock object, retaining alias behavior.

The adapter preflights unsupported effect queues/pending effects and spawning before mutation. `DS:4154/4de0` admits only creature-targeted tuples `(0x8c, actor, 0, 0)`, `(0x8d, actor, -50, 0)` and `(0x8e, actor, -50, 0)`; the native `1080:070a` expiry callbacks change the retained actor record and narrate only through original line of sight. Other world-effect types or tuple values still refuse before mutation. At the native hourly carry, the adapter visits all four signed Modifier2 attributes and restores up to five points from each negative component through `PlayerAttributeEffects.Apply`; fixed-species direction following and closed-door handling are also connected, while unrecovered creature handlers remain unsupported. Empty elapsed time is a no-op. UI refreshes and host input-queue flushing are outside its state comparison. Enemy text generation is independently compared in384 melee turns and192 full encounter turns.

## Native evidence

`check_live_scheduler.py` runs actual1058:0bb0 and real default handlers, pursuit/movement, adjacent hit/damage/death, nearby detection, calendar recovery and clock normalization on the constructed second area. Four creatures are present with one initially active. The fixtures vary active species, elapsed25/50/100, stop-on-activity, calendar carry boundaries, mana-recovery flags, injured creature/player health, lethal health and near-normalization clocks. Presentation/sound callbacks are shimmed; the drawing predicate1628 returns0. That fixture has no active queues, debuffs or spawns; targeted world expiry is covered separately by `check_shield_scheduler.py`.

The218 fixtures include22 player deaths and27 clock normalizations. Two final cases remove active creature storage and advance directly from clockfffffff0. These exposed an overly broad existing near-wrap guard: the expensive50-step loop exists only when entity storage is present. `SchedulerTurnRules` now limits that guard accordingly, retaining the safe direct-clock path when the list is absent.

`EntityLiveMovementSelfTest` imports each native before-state and compares every raw heap record/handle, full map/object table, RNG/global clock, calendar, health/mana, phase/flags, shared penalty and death reason against the native after-state and boolean result. Compressed evidence is `live-scheduler-episode-1.json.gz`. Full self-tests also retain all prior movement, attack, kill, loot, progression and paused-choice checks.

`WorldSchedulerBoundarySelfTest` checks nine unsupported effect/spawn/debuff/calendar states, including a malformed `0x8c` tuple, for complete data/ownership preservation and verifies zero-time calls do not reset penalty or touch state. The expiry scheduler fixture has107 full native traces:72 Shield states, one Levitation expiry, five type35–39 resistance expiries,22 hourly Modifier2 recoveries and seven creature-targeted effects. Those seven traces cover the5999/6000 expiry boundary, visible messages for all three effect types, blocked-line-of-sight narration, an inactive target and tied callback order. C# compares scheduler results/messages, map/object bytes, effect queue/local state, actor heap records, ownership and time. These are native queue/callback traces; targeted-item selection and producer actions remain disconnected.

## Live session verification and remaining work

The latest Release build has zero warnings/errors, and all241 self-test groups pass. HTTP checks against the isolated5091 server pass the existing town/merchant/first-area/story/cache/equipment contracts after switching session time to this adapter. Client DOM-double checks pass; browser appearance remains unverified. Existing5080 sessions were retained.

The occupied exit is now enabled for fixed area2. Session encounter input, enemy message display and live actor/item/fog frames are connected and public encounter/death playthroughs pass. Fixed-area occupied transition/revisit now matches six complete native loader states; see `OCCUPIED_LEVEL_STORAGE.md`. The native item-targeting paths that enqueue these effects, other world-effect types, other creature handlers, casting, saving and both full campaigns remain unfinished.

Direction following now matches6,144 native control cases and24 complete map/heap turns. Closed doors match48 complete turns across three fixed species and eight headings, including visible and hidden doors. See `DIRECTION_AND_DOORS.md`.

Internal player encounter scheduling and resumable level-up continuation now match192 complete native dispatcher turns, including16 deaths and27 spell dialogs. Session input now invokes this continuation; see `ENCOUNTER_DISPATCH.md`.


### Level17 native scheduler coverage — 2026-10-19

`check_dungeon_scheduler_spawning.py` now includes40 level17 cases from eight complete constructor worlds, with five calendar profiles per world and eight hourly spawn-boundary traces. All40 managed replays match native data, messages, heap records, RNG, clocks and allocation position; level17 creates19 creatures (7 single,6 double), including one hourly spawn. The 488-case scheduler fixture includes level17's 40 native replays. The session now admits level17 through level16's recorded down stairs and returns to cached level16; HTTP traversal remains unverified, and levels18–20 stay guarded.


### Level18 scheduler and cached route — 2026-10-19

The native `0bb0` fixture adds40 Level18 cases across eight constructor worlds and five calendar profiles, with eight hourly-boundary traces. All state, messages, heaps, RNG and allocation order match C#; Level18 creates23 creatures (13 single,5 double). The session connects Level17 and18 through both recorded down/up stair pairs with cached returns. HTTP traversal remains unverified; levels19–20 stay guarded.

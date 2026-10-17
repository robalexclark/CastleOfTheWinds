# Live raw-world scheduler integration

`WorldScheduler.Advance` now composes the recovered scheduler with actual `LevelWorld.RunEntityTurn` movement/melee callbacks. `OpeningGameSession.Advance` uses this path for existing gameplay time advances. The session's duplicate persistent turn/calendar caches were removed: snapshots, merchant restocking, progression and future actions read the original data segment as authoritative state.

Before each creature call the adapter publishes the scheduler clock to3cfa, resets the shared signed attack penalty4d28 once per nonzero advance, then runs original-equivalent default turn rules. It rereads creature clocks, player vitals and death phase after each call. Nearby-object activity uses the original clipped-square predicate. Calendar cadence runs after creature processing, including player regeneration and periodic creature healing. Actor clocks are written back after normalization; repeated list handles share the same logical clock object, retaining alias behavior.

The adapter currently preflights effect queues/pending effects, negative temporary attribute modifiers and spawning before mutation. Fixed-species direction following and closed-door handling are now connected; other creature handlers remain unsupported. Empty elapsed time is a no-op. UI refreshes and host input-queue flushing are outside its state comparison. Enemy text generation is independently compared in384 melee turns and192 full encounter turns.

## Native evidence

`check_live_scheduler.py` runs actual1058:0bb0 and real default handlers, pursuit/movement, adjacent hit/damage/death, nearby detection, calendar recovery and clock normalization on the constructed second area. Four creatures are present with one initially active. The fixtures vary active species, elapsed25/50/100, stop-on-activity, calendar carry boundaries, mana-recovery flags, injured creature/player health, lethal health and near-normalization clocks. Presentation/sound callbacks are shimmed; the drawing predicate1628 returns0. Active queues, debuffs and spawns are absent.

The218 fixtures include22 player deaths and27 clock normalizations. Two final cases remove active creature storage and advance directly from clockfffffff0. These exposed an overly broad existing near-wrap guard: the expensive50-step loop exists only when entity storage is present. `SchedulerTurnRules` now limits that guard accordingly, retaining the safe direct-clock path when the list is absent.

`EntityLiveMovementSelfTest` imports each native before-state and compares every raw heap record/handle, full map/object table, RNG/global clock, calendar, health/mana, phase/flags, shared penalty and death reason against the native after-state and boolean result. Compressed evidence is `live-scheduler-episode-1.json.gz`. Full self-tests also retain all prior movement, attack, kill, loot, progression and paused-choice checks.

`WorldSchedulerBoundarySelfTest` checks nine effect/spawn/debuff/calendar rejection cases for complete data/ownership preservation and verifies zero-time calls do not reset penalty or touch state. All previous scheduler core traces continue to pass.

## Live session verification and remaining work

Latest Release self-tests pass. HTTP checks against the isolated5091 server pass the existing town/merchant/first-area/story/cache/equipment contracts after switching session time to this adapter. Client DOM-double checks pass; browser appearance remains unverified. Existing5080 sessions were retained.

The occupied exit is now enabled for fixed area2. Session encounter input, enemy message display and live actor/item/fog frames are connected and public encounter/death playthroughs pass. Fixed-area occupied transition/revisit now matches six complete native loader states; see `OCCUPIED_LEVEL_STORAGE.md`. Effects, spawning, other creature handlers, casting, saving and both full campaigns remain unfinished. The complete campaigns remain unfinished.

Direction following now matches6,144 native control cases and24 complete map/heap turns. Closed doors match48 complete turns across three fixed species and eight headings, including visible and hidden doors. See `DIRECTION_AND_DOORS.md`.

Internal player encounter scheduling and resumable level-up continuation now match192 complete native dispatcher turns, including16 deaths and27 spell dialogs. Session input now invokes this continuation; see `ENCOUNTER_DISPATCH.md`.

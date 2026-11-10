# Recovery decisions

## 2026-11-07: general gameplay recovery

The approved revision supersedes the earlier campaign ledger roadmap.
Complete Episode I before Episode II using existing recovered rules and assets.
Ghidra and Unicorn remain development tools only.

- Freeze new fixtures and capture scripts until the machine-readable ledger and first turn milestone are underway. Existing captures remain regressions.
- Stage B proves character creation, town, dungeon, return, shop and save/reload. Placeholders may replace presentation only.
- Default contract/regression suite budget: measured baseline plus 25 percent. Full evidence validation remains a milestone requirement.
- Begin with local build/test gates; do not create a remote or hosted runner.
- Reserve 32 held-out seeds crossed with three floors, three builds and every native difficulty, with at least 32 turns per live trajectory. Inspecting a failure promotes it to regression; reserve replacements before further rule changes.
- Mandatory saves: load original saves and round-trip managed saves across fresh processes, preserving floors, inventory, effects, story and progression. Original loading of managed saves remains a stretch target.
- No new world-hash, seed, move-number or captured-position admissions. Existing admissions require operation-specific ledger entries and milestone expiry.
- Compare gameplay and ordered RNG draws exactly. Structural differences need written justification; incidental exclusions require specific ranges and evidence.
- Preserve atomic refusal for unrecovered operations. Never remove guards merely to admit another captured state.
- Report behavior coverage, admissions, held-out results, clean-start progress, save loading and runtime. No overall completion estimate before the turn milestone.

## Current phase

Phase 0 is in progress. Baseline source commit 9ca357633264ecd67e28356230878d10adb1b345 is tagged baseline-20261107: Release build has zero warnings/errors; full suite exited 0 with 925 PASS groups in 203.26 seconds. Suite classification is implemented, with the default suite measured at 60.87 seconds and a fixed 76.09-second ceiling. The default and evidence selections together preserve all 925 original PASS groups. Release builds enforce ledger validity/summary freshness, admission-candidate growth and new explicit refusal references. Existing guard migration covers three turn-path files. The semantic admission audit, complete guard inventory and runtime fixture-access detector remain pending. No new native evidence was generated.

- 2026-11-08: Release default suite passed 230 groups in 63.071 seconds (90.06-second budget). The actor-present near-wrap probe confirms native reaches clock2 with four ordered RNG draws after the first wrapped 50-unit step; managed behavior remains an atomic, named refusal until the repeated callback loop is recovered. The driver regression confirms refused state data, logical records and allocator handle are unchanged.
- 2026-11-08: Actor-present near-wrap handling now executes the first wrapped 50-unit scheduler pass for the transaction-wrapped runtime. The native activity case matches full state, heap, messages and four ordered RNG draws; an inactive first pass refuses and rolls back atomically. The default suite passed 230 groups in 60.153 seconds; repeated callback continuation remains unresolved.
- 2026-11-08: Extended actor-present near-wrap handling to skip only callbacks proven inert by recovered default-handler wake/due gates: all actors must be awake default handlers with next-action deadlines at/after target, and the first nearby check must be clear. Active first-step behavior matches native; the no-activity long native loop is not run due to its roughly 86 million callback iterations, so that fast-forward is checked with deterministic scheduler and state-input assertions, not an end-to-end native result. Release default passed 230 groups in 61.846 seconds.


## Suite and gate implementation

- Keep legacy `--self-test` as the full ordered run. Add `--suite default|contract|regression|evidence|all`.
- Default contains contract and regression groups. The two exhaustive captured Episode II generated-room/movement explorations are evidence groups and remain required at milestones.
- Preserve the fresh Episode II movement/story tests as one dependent group.
- Use the local validation command for timing enforcement. Direct suite execution remains diagnostic; builds run the static recovery checks.
- The admission baseline is an unreviewed no-growth inventory, not approved recovery coverage. Do not regenerate it to admit new behavior. Finish operation-specific review before Phase 0 exit.
- Run the managed test process from the project directory, matching existing fixture-path conventions used by `dotnet run`.


## Shared native/managed turn boundary

- Extract only the reusable NE machine setup from the opening capture. Preserve the legacy setup namespace so existing harness hooks keep their contracts.
- Development step drivers consume states over JSON lines and never generate fixtures. Native setup/turn checks reject attempted evidence writes.
- Observe every native and managed RNG draw, including zero bounds. Keep managed observers thread-local and restore them after each request.
- Preserve complete logical heap comparisons, including the native free map-object buffer. Return actual state on managed refusal so the harness can expose partial mutation.
- Compare the initial gameplay/structural/incidental ranges documented in recovery/README.md. Do not promote current single-floor development regressions to held-out or general coverage.


## Observable runtime evidence and compiled read boundary

- Route the three existing Episode II scene-resource reads through a shared observer; preserve their outputs and failure behavior. This is debt instrumentation, not Episode II gameplay recovery.
- Fail turn differential checks on any observed evidence read. Test the detector against a real legacy scene lookup and a missing-resource attempt, and restore observers after each step.
- Inspect compiled calls during Release builds to reject new direct read sites and production calls into self-test helpers. Allow only the original executable input and the existing registered resource sites; validate alias detection without performing the forbidden reads.
- Record the reviewed scene-read migration against e2-scene-composition with episode-2-complete expiry. Keep the broader candidate inventory explicitly unreviewed until its semantic audit is finished.
- Separate player-expiry and world-expiry dependencies: the original scheduler calls 1080:02e4 with current/pending bindings 4e1e/4ce6 and 4de0/4154 respectively; both dequeue through 1080:0332 and callback 1080:070a. Remaining callback/producer coverage is not inferred from queue-storage tests.

- 2026-11-08: Recovered Episode I world-effect callback index1 as the shared object-reveal rule and index0x1a as the shared Rune initiation rule. Held-out native/managed cases match active and pending queue behavior, map/gameplay state, messages and ordered RNG. Other type0x69 indices remain guarded under e1-effect-105.

- 2026-11-08: Recovered Episode I world-effect callback index9 by routing it to the shared trap-detection rule from 10a8:1036. Two held-out RNG states match native map flags, messages and ordered RNG; other type0x69 indices remain guarded under e1-effect-105.

- 2026-11-08: Extended the held-out Rune producer test through two scheduler steps. A queued world callback is first promoted into the current slot, then executes on the next step; native and managed match the Rune expiry tuple and ordered RNG, closing the earlier promotion-only coverage limitation.

- 2026-11-08: Recovered Episode I world-effect callback index0x0b as the shared levitation resistance and expiry rule. Two held-out cases match the fixed15-tick expiry, native notice, signed resistance wrap and ordered RNG; other type0x69 indices remain guarded under e1-effect-105.

- 2026-11-08: Recovered Episode I world-effect callback index0x0b as the shared levitation resistance and expiry rule. Two held-out cases match the fixed15-tick expiry, native notice, signed resistance wrap and ordered RNG; other type0x69 indices remain guarded under e1-effect-105.

- 2026-11-08: Recovered Episode I world-effect callback index4 through the existing general Phase Door planner. Two held-out RNG states match destination, floor map, gameplay state and RNG. Tier C excludes only DS:4140-4143, the original GDI compatible-DC stock selection flags from1058:1e92/1f08. Cached-floor resume receives the same handler; callers without level context refuse before mutation.

- 2026-11-08: Extended Episode I scheduler near-wrap handling for an allocated but empty creature registry. The native first 50-unit step and nearby-object activity check match in the native differential test. When that runtime check reports no activity, its read-only map predicate permits an equivalent jump to the target; actor-present near-wrap remains guarded.
- 2026-11-09: Removed the generated-dungeon HTTP check's up-to-24 fresh-character retries and time-based seed selection. It now uses Phase Door through existing endpoints in one public session and reports a terrain-only connectivity diagnostic. Two one-shot runs reached areas3–6 and returned through the cached area5 stair; one subsequent floor5 turn sample died to a Goblin Fighter and one completed without refusal. An earlier ground-only route attempt found two terrain-connected stairs but no route, exposing a harness limitation. These managed HTTP observations were not compared with native states and do not establish native parity or complete-campaign validation.
- 2026-11-09: On a clone of the existing public Episode I area8 session, normal movement reached (13,3), adjacent to terrain0x9b. Twenty-four public search actions left that wall unchanged and did not reach its connection at (12,0). This is an unclassified route observation for one existing map, not native differential evidence or a new fixture. IAB discovery failed and the Playwright transport closed, so the rendered browser flow was not checked; public HTTP endpoints remained available.
- 2026-11-09: Corrected the area8 route finding. From the actual native entry at (12,39), ordinary eight-direction movement reached the north connection (12,0) in39 actions and entered area9 through the public HTTP endpoint. The earlier 546-cell scene result omitted diagonal transitions around the wall; Search was not required. Added a non-mutating route assertion from the deterministic regression entry to (12,1); the existing direct event setup remains because executing those extra turns changes later clock-seeded campaign maps in the same long self-test. This proves the managed route on its deterministic regression map and public route execution, not native differential parity or the complete browser campaign.
- 2026-11-09: Traced the level7 return wrapper 1050:09c4 and its caller 1040:0000. The wrapper only detaches a stair-following creature when the current tile is terrain0x12/0x13, then delegates to the loader; it does not activate level7's terrain3 town links. Rune callback 1080:070a selects a different floor destination and also does not establish those links' activation. Kept the guard and recorded these direct sources in e1-level7-town-return; native activation command/event/effect and town-cache transition remain missing.
- 2026-11-09: Revalidated the Release gates at b89bfca1: clean build (0 warnings/errors), managed `all` (232 groups, 274.835s), native turn driver (173 tests, 202.720s, frozen reservation skipped), and `validate_recovery.py --suite all` (483.25s of 593.94s). A separate one-character difficulty0 public HTTP smoke route died to a Walking Corpse before level6 while the terrain-only stair diagnostic reported both down stairs reachable; the route harness did not retain a native-comparable pre-death step, so this is an unclassified public outcome, not a fidelity result or a reserved case. No seed or fixture was selected or added. Ledger status remains149 general,15 captured-only,16 stub and2 not-started.
- 2026-11-09: A second single-session public HTTP probe used difficulty0, Shield, attributes72/20/66/72 and the existing purchased/equipped starter gear path. It entered level3, where both down stairs were unreachable in the terrain-only BFS; the check reported this expected map classification and made no replacement attempt. No seed or fixture was selected or added; this does not establish native parity or campaign progression.

- 2026-11-10: Corrected the shared HTTP validation helper to tolerate empty/non-JSON error bodies after the expected status is verified; an invalid ushort move payload returned a non-JSON 400 and had stopped the public dungeon harness before gameplay. The opening HTTP contract passed. One isolated public difficulty0 route reached Level6 then died to a Skeleton during item inspection; the native/managed queued move matched with four ordered RNG draws, so this is a valid death outcome. Gates: Release build 0 warnings/errors; managed all 232 groups/206.016s; native turn driver 176 tests/202.119s (one intentional skip because the frozen reservation was already consumed); aggregate all 429.649s within593.94s, including fresh-process public saves and clean distribution. Frozen 12-case reservation not rerun. Ledger remains150 general,15 captured-only,16 stub,2 not-started; Part One, all-difficulty campaign completion, and the semantic admission/runtime-fixture audit remain open.

- 2026-11-10 campaign route harness: healing checks the live spell list so a later learned Heal spell can be used below the health threshold, independent of the starting spell. A one-shot difficulty0 Phase Door/Hammer route reached Level6, inspected eight item tiles, then died to a Goblin Fighter; native and managed matched with three ordered RNG draws. No Heal was learned, so the new learned-Heal branch is not yet exercised. A Heal-start route died to a Viper on a 0/2 pre-pop stair map with parity. No reservation, seed, fixture or production admission changed. Both the IAB backend and browser host were unavailable, leaving visible-browser and complete-campaign checks open.

- 2026-11-10: Changed the public Episode I save check to persist downloaded saves as temporary `.sav` files, stop the source server process, and load bytes read from disk in fresh server processes. The managed session sample preserved cache slots0/1/2, inventory/equipment, the active Shield effect, progression fields and1920 scene cells. The Part One story sample preserved story flag1 and756 scene cells. These properties are checked across two saves rather than one naturally completed campaign save. `validate_recovery.py --suite all` passed in424.686s/593.94s: Release build0 warnings/errors, managed all232 groups/207.747s, native176 tests/203.004s with the already-consumed reservation skipped, fresh-process disk save/load, and clean distribution. Frozen reservation not replayed. Complete campaign and single-save combined persistence remain open.

- 2026-11-10 public item/persistence integration: Level6 inspection now collects each exposed ground record through `/items/get` before testing for the fixed parchment. On a loaded existing native Level6 save, public pickup raised wallet240->801 from two copper piles; a following Kobold killed the character and the queued action matched native with3 ordered RNG draws. A fresh Heal-start run reached Level6 and collected exposed gear/currency, then died to a Giant Bat before tile(55,20), matching native movement with8 draws. A Shield-start route collected copper, cast Shield before secret searches, then died to a Wild Dog with4 draws. No potion was reached, so emergency potion use is not verified. No reservation, fixture, seed admission or production code changed; Part One remains unreached. The aggregate build/suites passed after this harness change at commit 01a4ef41; only public harness source changed in these probes.

- 2026-11-10 gate checkpoint `01a4ef41`: `validate_recovery.py --suite all` passed in 426.561s under the 593.94s budget; Release build 0 warnings/errors, managed suite 232 groups/210.885s, native driver 176 tests/202.482s with the consumed held-out reservation skipped, fresh-process disk save/load checks passed, and clean published build passed. This validates the public item-pickup harness change; it does not complete a campaign or replay the frozen reservation.

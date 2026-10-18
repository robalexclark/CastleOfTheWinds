# Native-code recovery

Ghidra runs directly here because REA 6.5.0 rejects the NE format before reaching a provider. This does not repair or change REA configuration.

Toolchain used:

- Ghidra 12.1.4 PUBLIC, official release `Ghidra_12.1.4_build`, downloaded from https://github.com/NationalSecurityAgency/ghidra/releases/tag/Ghidra_12.1.4_build
- Archive SHA-256 verified against the GitHub release asset digest: `ddac49f903da9d5bac833e5cc79395098b9c33cfd3279be5f31bd00387d2d4db`
- Installation: `/home/robin/.local/opt/ghidra_12.1.4_PUBLIC`
- Java: existing system OpenJDK 25.0.4.1
- Oracle only: Unicorn 2.1.4, installed in the local `analysis/venv` Python virtual environment. The C# application needs neither Python nor Unicorn.

Run the following from the workspace root (the directory containing `castwind` and `CastleOfTheWinds`). The import commands are for new projects; use the process command for existing projects rather than overwriting them.

```sh
/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/support/analyzeHeadless \
  CastleOfTheWinds/analysis/projects CastleEpisode1 \
  -import castwind/castle1/CASTLE1.EXE \
  -scriptPath CastleOfTheWinds/analysis/scripts \
  -postScript RecoverCastle.java CastleOfTheWinds/evidence/ghidra/episode-1 CREATECHARDLGPROC \
  -analysisTimeoutPerFile 180 \
  -log CastleOfTheWinds/evidence/ghidra/import-episode-1.log
```

For episode two use project `CastleEpisode2`, source `castwind/castle2/CASTLE2.EXE` and output `episode-2`.

Read an existing saved project without repeating auto-analysis:

```sh
/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/support/analyzeHeadless \
  CastleOfTheWinds/analysis/projects CastleEpisode1 \
  -process CASTLE1.EXE -noanalysis -readOnly \
  -scriptPath CastleOfTheWinds/analysis/scripts \
  -postScript RecoverCastle.java CastleOfTheWinds/evidence/ghidra/episode-1-dungeon DUNGEONWNDPROC FUN_1080_15a0
```

The exporter selects named functions or Ghidra `segment:offset` addresses and their immediate callees. It writes inventories, pseudocode and address/byte/instruction listings. It excludes non-executable synthetic import stubs. Pseudocode signatures and types are provisional. Windows export-name mappings come from Ghidra's bundled win16 tables and are not proof of exact DLL revision compatibility. Check assembly before translating a rule.

Reproduce the original-instruction allocation oracles:

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_allocation.py 1
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_allocation.py 2
```

To recreate the optional oracle environment:

```sh
python3 -m venv CastleOfTheWinds/analysis/venv
CastleOfTheWinds/analysis/venv/bin/pip install unicorn==2.1.4
```

The oracle pins the complete source file digest, extracts the original code segment, executes the default initialization block, then runs the 79-byte allocation-clipping block in Unicorn. That block contains only local arithmetic, branches and DS-relative memory reads: no far calls, imported Windows functions or protected-mode selector operations. Real-mode segment bases in the harness are sufficient for this isolated block; they do not emulate Windows protected-mode loading. A 100-instruction bound prevents hangs. It compares 1,075,953 cases per episode, including individually valid combinations that may not be reachable within a complete four-attribute character.

Result digest encoding and representative cases are retained in `evidence/ghidra/allocation-oracle*.json`. The ordinary C# `--self-test` recomputes the same result digest and checks the pinned source/slice hashes; it does not rerun Unicorn. Full original-game execution, dialog dispatch and save compatibility remain untested.


## Input, terrain, boundaries and opening scene

Run these from the workspace root to regenerate the newer original-instruction oracles:

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_input.py 1
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_input.py 2
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_terrain.py 1
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_terrain.py 2
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_boundaries.py 1
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_boundaries.py 2
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_opening_map.py
```

Each script pins the original source digest and retains result hashes, ordering, byte encoding and limits under `evidence/ghidra`. Every emulated block has an instruction-count limit and checks that it reached the intended exit. The input harness supplies GETKEYSTATE’s result after the API call; the terrain harness records its two emulator-only segment relocations; boundary cleanup calls are unreachable with mouse capture off; and the opening-map harness executes only the base terrain copy loop. These tests do not replay the full game.

Native exports for these traces are in `episode-1-movement`, `episode-2-movement`, `episode-1-tiles`, `episode-2-tiles`, `episode-1-world`, and `episode-1-rendering`. Reuse the saved Ghidra projects and `RecoverCastle.java` with the function names/address coordinates recorded in those files. The C# regression command stays `dotnet run --project CastleOfTheWinds -c Release -- --self-test` and needs no Python installation.


## Fixed-object and static-renderer oracles

Run in order from the workspace root:

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_objects.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_scene_graphics.py
```

The first script saves constructor memory used by the second. Both pin the original executable and retain source hashes, memory-only patches and shim assumptions in `evidence/ghidra/objects-oracle-episode-1.json` and `scene-graphics-oracle-episode-1.json`. The allocator scan covers 1,280 occupancy patterns. The renderer trace covers all 704 operations in a normal-color, zero-scroll static opening scene. Resource and GDI calls are logging shims; this verifies draw decisions, not original GDI raster output or full Windows execution. Native exports are in `episode-1-objects`, `episode-1-drawing`, `episode-1-assets` and `episode-1-graphics-init`. C# regressions require neither Python nor Ghidra.


## Movement-entry oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_movement_entry.py
```

This episode-one trace executes the door change and occupant routing in segment 9, stopping before terrain or encounter execution. It checks 9,216 cases and the redraw arguments. The only skipped call is redraw; no combat or time behavior is supplied by a mock. `movement-entry-oracle-episode-1.json` retains the source slice hash and complete result encoding. The regular C# self-test checks the same digest. This does not enable an interactive movement loop.


## Running and cost-scaling oracles

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_running.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_cost.py
```

Running tests execute the original dispatcher gates, interest helper and category helper. Cost tests execute the original scaler bodies and multiply/divide helpers. Internal far-call segment operands are relocated in emulator memory only; neither test substitutes those helpers or calls Windows APIs. Both scripts pin the full source, bound instruction execution, assert exit and stack balance, and retain ranges, patches, ordering and result hashes in their respective episode-one JSON oracles. Regular C# `--self-test` checks both result digests and source ranges. Position/view and scheduler traces are retained in `episode-1-position-time`; they are not thereby validated gameplay behavior.


## Position and view oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_position.py
```

This executes the original position body and the original axial flag-region scan. Two SETSCROLLPOS calls are logged and skipped; their argument bytes are checked and removed. No game logic is mocked. A fixed LCG produces 12,000 valid map/view cases and four flag patterns. The native output digest covers position bytes, view bounds and every ordered scroll request. See `position-oracle-episode-1.json` for source hashes, encoding, generator and limits. C# `--self-test` reproduces the generator and checks the independent digest plus invalid-input guards. The scheduler itself is still a static trace, not a translated or verified turn loop.


## Proximity and periodic entity-word oracles

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_periodic.py
```

Both native bodies execute without external calls, API shims or relocation patches. The harness supplies object/list movable-handle pointer chains and stops before the epilogues. It checks bounded execution, exit and stack balance. Fixed-seed inputs cover 8,192 proximity cases and 4,096 periodic list cases, including duplicates, absent lists and signed word boundaries. `periodic-oracle-episode-1.json` records hashes and encodings; the ordinary C# self-test replays the generators and checks both digests. Raw word semantics, main scheduler cadence and entity AI remain unresolved. The next static traces are in `episode-1-entity-handlers`.


## Entity decision and arithmetic oracles

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_entity_decision.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_entity_math.py
```

The decision trace starts with already-computed distance/visibility/capability inputs and stops before selected action bodies. Its only supplied call result is RNG(2), with argument verification; it does not validate the RNG algorithm. The arithmetic trace executes the original distance and entity-cost blocks without calls or patches. Both pin source identity, bound execution and retain result encodings under `evidence/ghidra/entity-*-oracle-episode-1.json`. C# regressions check 98,304 decisions, 8,192 distances and 3,870 costs. Action-body effects and full AI are not thereby tested. Next native traces are in `episode-1-entity-actions`.


## Entity entry, pursuit, door and adjacent sequence oracles

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_entity_entry.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_pursuit.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_entity_door.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_adjacent_sequence.py
```

Entry executes native trait/terrain helpers with a memory-only far-call relocation and supplied species-zero trait data. Pursuit supplies predicate answers and stops before commit/cost. The door branch executes trait/cost helpers while logging drawing/messages and supplying visibility. Adjacent sequencing skips action effects after verifying arguments and entry addresses, with mouse capture disabled. Each script pins source identity, bounds execution and retains exact encodings/shim boundaries in its matching episode-one oracle JSON. C# checks the independent digests: 50,688 entry cases, 10,368 pursuit choices, 864 door cases and 5,120 adjacent states. These establish the individual rules, not full AI, movement relocation, visibility or combat. Next traces: `episode-1-entity-movement`, especially commit `1090:19c6..1b0d` and action body `1090:2044`.


## Ordinary entity relocation oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_entity_relocation.py
```

The harness executes original commit/discardability/allocation/direction/cost code with DS=SS, required for the allocator's near stack output pointer. It supplies cached zeroed blocks and logical Win16 lock/unlock/destructor shims. It does not emulate linked-list disposal or the Windows heap. The retained JSON lists every call relocation, source range and encoding. All 3,456 cases, including 360 exhausted-slot cases, are compared by the C# self-test across all logical records. The partial mutation on exhausted allocation is preserved. This is not full live movement, scheduler or combat verification.


## RNG, hit and damage arithmetic oracles

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_hit.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_damage_roll.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_health_damage.py
```

The first runs the original RNG and hit routine with original multiply/divide helpers; no rolls are supplied. The second runs ordinary damage dice and resistance shifting with actual RNG, after classification/immunity. Internal far calls are relocated in emulator memory. The third checks wrapped health subtraction and logs/skips phase/formatter/display calls after verifying their arguments. All scripts pin source identity, bound execution and retain exact ranges, encodings and limitations in their matching episode-one JSON oracles. C# self-tests compare 524,288 RNG, 32,256 hit, 6,240 dice/shift and 393,216 health cases. Initial seeds, classification/immunity, special attacks, full death effects and complete combat remain unverified.


## Attack classification and immunity oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_attack_classification.py
```

The original helper bodies and damage-routing prefix execute without patches or API shims. The real CS resistance mapping is retained; supplied signed resistance words cover their full 16-bit domain. Native comparisons cover 65,536 classifier inputs, 2,424,832 immunity cases and 94,720 routing cases. The JSON retains mapping, source identities and exact encodings. C# checks all three independent digests, recovered mapping identity, invalid modern inputs and episode-two rejection. These tests stop before dice or special-effect bodies and do not reorder the outer hit-before-damage flow. Special-effect/scheduler traces are described in `RECONSTRUCTION.md`.


## Timed queue and type-32 effect oracles

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_timed_effects.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_timed_damage.py
```

The first executes insertion and expiry with logical heap/memmove shims and logged effect callbacks (4,096 cases each). The second executes the queue through the actual type-32 dispatcher branch, immunity and health subtraction, logging only heap/phase/text/status boundaries (4,096 cases). Both pin source identity and retain exact generators, record encodings, relocations where needed and limits. C# checks all three independent digests. Queue-changing callbacks, other effect types, heap failure and the full scheduler remain unverified; see `episode-1-timed-effects` for the next traces.


## Resistance effects and relative-delay expiry oracles

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_resistance_effects.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_delta_effects.py
```

Resistance tests execute original numeric/message selection and selected apply/reverse dispatcher branches; only UI formatting/display/invalidation calls are logged/skipped. Relative-delay tests execute original insertion/expiry/dequeue with logical successful heap, memmove and release shims; effect callbacks are logged, not executed. C# checks 2,816 resistance-helper, 4,560 resistance-dispatch, 4,096 insertion and 4,096 expiry cases against retained native digests. The expiration queue is distinct from the periodic queue. Its callback passes mode 1 and reverse 0; do not assume expiration means automatic negation. See `RECONSTRUCTION.md` and each oracle JSON for field encodings, source hashes and limits.

## Attribute component oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_attribute_effects.py
```

Executes original `1080:118e` component updates and `15a0` derived-stat helpers in 9,216 cases. C# checks component bytes, derived words, phase requests and ordered refreshes against the retained digest. Inventory handle is zero: strength capacity/item recalculation is excluded. UI format/load shims write empty strings; display/phase/status boundaries are logged. The JSON records source hashes, generator, serialization and limits; exports are in `episode-1-attribute-effects`. These isolated raw-state checks do not verify full scheduler/player initialization or episode-two parity.

## Inventory capacity oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_capacity.py
```

Runs original `1080:175e` for all 256 strength bytes with inventory absent/present. C# checks all 512 capacity words and downstream recalculation requests against the retained digest. Synthetic handle/record memory replaces the player inventory; downstream `1068:1ce4` is logged, not executed. See `capacity-oracle-episode-1.json` for source identity, ordering and limitations.

## Inventory load oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_encumbrance.py
```

Executes `1068:1ce4` and original 32-bit multiplication/division helpers for 8,192 cases. Two memory-only far-call segment relocations connect the helpers; synthetic inventory records supply existing weight/capacity. Status refresh 2 is logged, not executed. The retained oracle JSON specifies hashes, encoding and generator. This tests load arithmetic, not item-weight summation or full inventory integration.

## Nested-container totals oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_totals.py
```

Executes the original `1068:044a` body without game-call shims for 4,096 valid synthetic handle chains. C# compares all updated totals and the final player-identity flag. Flags suppress onward contributions only after updating the current node. The return flag is overwritten at every node. The oracle JSON retains source hashes, input generator, encoding and limits. Item-contribution tables, pointer/heap behavior and complete transfer integration are not tested.

## Item contribution oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_item_contributions.py
```

Executes original `1078:0000` without shims, including CS-relative subtype table loads and raw container contribution fields. All 8,192 cases match the C# digest. Source identity, record-generation order and encoding are retained in the oracle JSON. Raw subtype cases do not establish valid gameplay subtype counts; the integration add/remove checks are C# composition checks, not original full-transfer execution.

## Inventory admission oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_entry.py
```

Runs original `1068:0326` decision logic for 8,192 synthetic acyclic chains. UI text loading, item-name formatting and display are skipped; message IDs and admission results are compared. Prospective totals and player double-capacity arithmetic wrap to 32 bits. The retained JSON documents exact inputs, encoding and source identity. No item insertion, heap operations or total mutation is executed by this predicate.

## Slot compatibility oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_slot.py
```

Runs original `1068:0614` for 8,192 cases and compares compatibility/conflict/message outputs. Only conflict display is skipped/logged. Synthetic records preserve the slot-2/+35 and slot-5/+44 occupancy aliases. Raw constraints, kind/subtype IDs, masked wildcards, player context and zero/nonzero silent modes are tested. The retained JSON and script specify identity, digest and generation; item insertion and equipment effects are excluded.

## Recursive nesting safeguard oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_nesting.py
```

Executes original `1068:04d4`, including recursive calls and prologues, for 8,192 valid synthetic trees/chains. Only message display is skipped/logged. C# compares blocked flags and message IDs. The retained JSON records source identity, generator, tree topology and digest. This is conditional raw-flag compatibility, not cycle detection, pointer validation or complete item transfer.

## Item removal integration oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_removal.py
```

Executes original removal plus contribution and nested-total helpers for 4,096 cases. A memory-only far-call relocation connects the contribution segment; successful logical lock/unlock shims supply container memory. Final load recalculation is logged, not executed. C# compares slot count/storage, totals, item parent and load requests against the retained digest. Includes fixed/list slots and explicit/search removal. Missing-item scans, malformed pointers, heap failure and complete source-to-destination transfers are excluded.

## Ordinary append integration oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_append.py
```

Executes ordinary `1068:0162` append with original item-contribution and nested-total helpers for 4,096 cases. Admission mode is zero, index -1, incoming container flag clear, and destination ordinary. Successful logical lock/unlock/reallocation shims preserve storage; load recalculation is logged. Tests cover capacity growth and full fixed-slot rejection. The oracle JSON/script retain source identity, generator, serialization and limits. Checked admission, special stacking, container insertion and allocation failure are excluded.

## Checked ordinary append oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_checked_append.py
```

Executes the original ordinary append path with admission mode one for 4,096 cases. Original item contributions, capacity checks and total propagation execute together. Successful logical lock/unlock/reallocation shims supply memory; UI text/name/display and final load recalculation are logged/skipped. C# compares complete slot/count/capacity/total/load-request outputs plus rejection messages against the retained digest. Container items, special stacking destinations, explicit slots and allocation failure remain excluded.

## Checked explicit-slot insertion oracle

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_inventory_slot_insert.py
```

Executes original explicit-slot insertion plus admission, compatibility, contribution and total helpers in 4,096 cases. Successful logical locks and one contribution-call segment relocation supply memory; UI/load boundaries are logged/skipped. C# compares all slots, totals, success, load requests and ordered messages. Includes forced equipment conflicts and marked-slot rejection. Special stacking, incoming containers, heap failure and equipment effects are excluded.

## Integrated turn and inventory oracles

Run each script with `CastleOfTheWinds/analysis/venv/bin/python`:

- `analysis/check_inventory_container_append.py`: checked container append, nested flag safeguard, growth/totals/parent (4,096 cases).
- `analysis/check_inventory_stack.py` and `analysis/check_inventory_stack_transfer.py`: single quantity stacking and four-stack partial-commit transfer (4,096 each).
- `analysis/check_player_initialization.py`: pre-inventory field reset and actual derived-stat helpers (4,096).
- `analysis/check_scheduler.py`, `analysis/check_scheduler_turn.py`, `analysis/check_scheduler_complete.py`: cadence (8,192), entity clock/list loop (4,096), complete scheduler body with callback boundaries (4,096).
- `analysis/check_player_step.py` and `analysis/check_player_movement.py`: combined entry decisions and unoccupied full-map-view movement through actual position/time helpers (8,192 each).

The original executable SHA is pinned in every script; C# checks corresponding digests and source slices in the full self-test. Inventory memory and UI/scheduler/action boundaries are explicitly shimmed as documented in each JSON. Full scheduler callbacks do not implement entity/effect bodies. Player movement requests do not implement observation/pickup/rendering. Near-wrap scheduler cases that can take billions of native iterations are excluded/rejected explicitly. See `RECONSTRUCTION.md` for current scope and `INTEGRATION_STATUS.md` for the remaining route to playability.

## Connected opening-area milestone

The application now serves `/play.html` with character allocation, original male/female icons, eight-direction movement and status/time display. `Runtime/OpeningGameSession.cs` connects recovered initialization, world loading, movement and scheduler rules. `INTEGRATION_STATUS.md` describes its explicit bounds; earlier statements that the app has no sessions or movement are superseded.

Retained oracles include `check_new_game_inventory.py` (73 full initialization fixtures), `check_opening_world.py` (complete opening loader), and `check_opening_walk.py` (4,096 sequential commands; 69 event attempts excluded). The NE loader applies relocation chains only in emulated memory and supplies bounded logical heap/UI imports; it does not alter the binaries or run Windows. DS and SS must agree for compiler-generated near stack pointers. Import stack cleanup follows observed signatures rather than blindly trusting Ghidra's Windows export annotations.

Current opening walk digest: `bb2e038250d8b4f6d0df70a20230fb71cf8d230ddddd82529ec15e9590ea95d8`. Player-step/movement coverage now includes terrain 0..131, superseding the earlier smaller domain: digests `ef3274c0673075781a0a246b6af6f88fcdcbd136c04d7442ed854dfa1c92ef3e` and `c0e58b3cab4ed39ee85ccdaa1f0d5572d70f9ce1bf090ee13a63affdce6a7878`. Movement request names now distinguish map/player-area invalidation, nearby marking and tile events; the tile-event routine is not a generic pickup operation.

With the server running, `python3 CastleOfTheWinds/analysis/check_opening_http.py` from the workspace root checks creation/resume/movement, input rejection, session isolation, event-boundary atomicity and original avatar payloads (requires Pillow in the checking Python environment only). JavaScript syntax and the full Release self-test suite pass. Actual browser verification remains blocked by the unavailable in-app browser backend. Sessions reset with the server, and campaign/event/combat/save support is incomplete.

## Persistent opening messages

The two locked-farm entrances at (7,7) and (18,6) now execute their recovered persistent-message behavior. Event kind 8 in `1088:0b70` calls `1048:0298` without clearing the tile flag or object. Original `1060:0000` resolves message `0x36c` through a CS-relative pointer in segment 13; the recovered bytes say "The door to the farm is locked." The application reads these original bytes rather than substituting new text.

`analysis/check_opening_signs.py` reuses the complete native world initialization, executes the original dispatcher and string lookup/copy, and replaces only message-display/UpdateWindow host boundaries. It checks both messages twice and confirms tile/object preservation. A second 4,096-command native walk enables this path: digest `cb9b95f92ef8ad021223867eac0fc5e1d913a44b1f2932d18de83af58ee00412`, 53 other event attempts excluded. C# self-tests match state plus ordered message bytes. The HTTP smoke test reaches both entrances through real movement commands and verifies text. Browser rendering remains unverified.

Opening shop entries route through `1088:0704` (event 1 -> shop 2, event 3 -> shop 0, event 4 -> shop 1, event 6 -> shop 3); event 5 opens dialog `0x136`. The northern event 7 uses level/exit metadata and calls `1050:0494`. These are static findings retained in `evidence/ghidra/episode-1-opening-events`; complete interactions remain unresolved and disabled. Static call recovery does not establish a functioning merchant or transition.

## Merchant stock orchestration

`Game/ShopStockRules.cs` translates episode-one `1088:07ee` initial-stock construction and `1088:090e` restocking. `Recovery/ShopDataRecovery.cs` reads the original six fixed shop-zero requests and 22-kind count/weight tables for stock-bearing shops 0, 1, 4, 5, 6 and 7. Shops 2 and 3 bypass these stock routines in the original entry path and are outside this helper's supported domain.

Initial construction allocates a container, adds the six fixed requests for shop zero, then visits kinds in ascending order, generating the original number of each. Generation level draws use bound 3 on world level zero and 7 elsewhere, then add one. Factory mode is 3 for shop zero and 2 for other stock-bearing shops. Each successful builder result receives flag-byte-9 bit 1 before append. Builder or append failure returns the partially filled container; previous appends and consumed RNG remain committed.

Restocking subtracts unsigned 32-bit clocks, divides by 54,000, truncates to signed AX and caps positive quantities at 15. It randomly removes enough existing entries to leave room near the original 15-item target, releases them, and uses the count table as weights for new requests. Builder/insertion failure ends immediately after earlier mutations. This routine does not update the visit timestamp; do not add that write without tracing its caller/close path.

One native pathology is deliberately rejected: the signed removal-count expression can wrap positive for a negative quantity and fewer than 15 items, causing removal past the original inventory. C# rejects a computed removal count greater than available stock before consuming RNG or invoking callbacks. Native negative-quotient fixtures use at least 15 items to avoid this unsafe loop; no equivalence is claimed for the rejected states. Stock lists over 255 entries are outside the checked domain.

`analysis/check_shop_stock.py` executes the original stock loops, actual RNG and unsigned division with bounded logical allocation/item-builder/inventory/disposal boundaries. The C# self-test reproduces complete ordered builder/append/free logs, observed flag bits, final stock handles and RNG state. Initial stock: 4,096 cases, 1,927 allocation/builder/append failures, digest `f064ecbeb174679e8b60f251961c0e9a2f9002e707c369129c04a2fbc679d1c9`. Restocking: 4,096 cases, 792 builder/append failures and 840 safe negative-quotient fixtures, digest `3cf2dce436136a87880d6b6bc596db32eb1b7e8bb30f99e6b4b04c51cd223854`. The invalid-shop and unsafe-removal guards also have pre-mutation regressions. Full Release self-tests pass.

This establishes stock orchestration, not generated item contents, complete ownership operations, merchant entry/exit, prices, purchases or a merchant interface. Those boundaries remain disabled in the playable session. The retained shop Ghidra exports are under `evidence/ghidra/episode-1-shops`; the next required integrations are the complete item factory and merchant ownership/entry/close path.

## Merchant entry and close

`Game/ShopEntryRules.cs` now translates `1088:0704` and `1088:0ab6`, using a resolved current map-object record and original data state. Entry checks the original `0508` blocker, lazily creates or replenishes cached stock except for merchant types 2 and 3, lazily allocates the cached title, saves the map object's second word in `05b0`, attaches the stock handle there, records merchant type in `05ae`, and requests the original asynchronous inventory command (window from `4cc0`, message `0x111`, command `0x68`, parameter zero). Allocation returning zero does not invent a new early-exit path: the native routine still attaches the returned handle and posts the request.

A blocked entry emits original message `0x2b5` and sets queued action `032c` to the return direction from the current position to the previous position. Closing writes the **current clock** into that merchant's visit timestamp, marks `05ae` inactive (`0xffff`), restores the saved map-object link and queues the same return direction. It does not move the player immediately; the queued action is processed later. This resolves the timestamp ownership left open by stock recovery.

`ShopDataRecovery.ReadTitleIds` reads the original eight CS-relative title IDs: 627, 628, 590, 711, 620, 707, 630, 708. `analysis/check_shop_entry.py` executes native entry/close plus the original return-direction helper, with logged stock/title/message/post/lock boundaries. Across 4,096 fixtures, 2,744 entries open and close and 1,352 are blocked. The C# test matches ordered requests, all eight merchant descriptors, active/saved-link fields, object bytes, timestamps and queued actions: digest `09aacd8fe81605c761c77d5496459d9958a8a313c084b2bde44da31e80058489`. Fixtures cover all merchant types, cached/uncached titles and stock, zero allocator results, arbitrary bounded previous/current positions and wrap-range timestamps. Inactive close and invalid merchant entry are rejected before mutation in additional managed regressions.

The entry/close helpers require complete 64-KiB data and a resolved eight-byte map object; current/previous coordinates are restricted to 0..63. The caller must supply the actual current object's record and execute the callbacks. Native behavior under broken handles or out-of-map coordinates is outside the checked domain. Stock generation, title allocation and UI dispatch are still boundaries in this entry test, not proof of working purchases or a Windows inventory window. Merchant gameplay stays disabled until the complete item factory, transfer/pricing paths and interface are integrated.

## Actual plain-equipment factory and first merchant stock

`Game/PlainItemFactoryRules.cs` now produces the original ordinary records for kinds 6 through 11 in modes 1, 3, 65 and 67. These modes have the plain-item bit set, so this implementation does not substitute or stub enchantment generation. It reads the original subtype thresholds/value/effect tables from the episode-one builder segment through `ItemDataRecovery.ReadBuilderSegment` and uses the recovered RNG and effect-record storage.

The original subtype selector draws a nonzero-threshold index, repeatedly narrows its random bound when that subtype exceeds the supplied level, and applies mode-bit-2 fallback from subtype zero to one. Kind ten forces subtype one before selection; kind eleven may consume subtype-selection RNG first and then forces subtype one. The distinction is preserved. Kind nine retains its table-defined extra effects and the special subtype-eight effect sequence, even in these plain-generation modes. Item effect capacity/growth bytes and unused zero storage are preserved.

`analysis/check_plain_item_factory.py` executes actual original `1068:07c2`, the six builder bodies, subtype selection, RNG, effect insertion and allocation helpers, with successful logical Kernel local-heap imports only. Across 4,096 fixtures, complete item bytes and resulting RNG match C#: digest `e558558eb15e98728028e3a789cd808119f73a37d4b3c896d16886385e5e4405`. Inputs cover supported modes, explicit/random subtypes and levels 0 through 40. Subtypes are bounded to their actual tables; malformed fallback tables and unsupported magic modes are rejected before RNG mutation.

A further 128 reference runs execute the **complete original shop-zero initial stock routine**, actual factory/builders and original inventory admission/insertion/totals bodies. Each creates six fixed and twenty generated items. Composing C# `ShopStockRules.Create` with the new factory matches all 26 item records, their ordering, known-bit updates and final RNG in every run: digest `96c454db7e92163aee42935d235557b9419bf14468d5783667c5ddff0f5d5c12`. The C# comparison uses a successful append collector and compares item bytes/RNG, not raw stock-container bytes; container ownership/capacity/insertion remains separately checked rather than claimed by this combined comparison. The oracle retains the first complete stock as an inspectable sample.

Full Release self-tests pass. This removes the item-generation stub for the first merchant's plain-equipment stock. Other categories/magic modes, item descriptions/pricing, purchasing, original startup RNG seeding and a connected merchant interface remain unresolved. The playable session still rejects shop entry. All twenty builder bodies and immediate callees were retained under `evidence/ghidra/episode-1-item-factory` for the remaining factory work; their static presence does not establish those other builders' correctness.

## Merchant quotes and original equipment names — 2026-10-16

`Game/MerchantPricingRules.cs` now implements original buy quotes (`1088:1a74`), sale quotes (`1070:2a9c`), acceptance weights (`1088:0b2e`) and defined identification fees (`1088:0250`). Purchase computation preserves the signed merchant-markup word, wrapped uint32 products/addition, wrapped 16-bit level factor and separate unsigned divisions. Sale computation preserves per-subtype knowledge for kinds 1..4, the known-item discount factor, table-based unknown-equipment valuation and fallback values. Merchant type three's cap is taken from assembly: offers become 25 unless the item is individually identified, has positive signed-32-bit value, and the calculated offer is below 25. The provisional sale pseudocode omitted that final branch and the default-value table; assembly and actual instruction execution establish both.

`analysis/check_merchant_pricing.py` executes original pricing, multiplication/division helpers and knowledge checks without pricing stubs. The C# regression matches 8,192 synthetic-value/flag/knowledge/coefficient fixtures and all 176 merchant-kind acceptance weights: digest `75d57ae2f47afcce3faf0c535e830ceadd29ce3d3ff35345d778177327dec582`. Input samples include zero, small and uint32-boundary values and coefficients/levels from the full 16-bit domain; the domain is sampled, not exhaustively enumerated. Fee comparison is restricted to kinds 1..18: other original kinds leave an undefined high return word and are rejected by the managed fee API. Quote functions do not charge money or transfer ownership.

`Recovery/EquipmentNameRecovery.cs` reads original base names for known ordinary equipment kinds 6..11, including the original quality prefixes. The supported mode corresponds to native `1078:0808` parameter-two value 1, which bypasses custom-name handles. Template and component IDs come from original segment-16 tables; the original CS-relative text pointer lookup is shared in `OriginalTextRecovery` with opening messages. This is a byte-preserving Latin-1 view; all names in the checked domain are ASCII. Only the table-defined zero-, one- and two-text-argument templates are implemented here, not a general substitute for the game's formatter.

`analysis/check_equipment_names.py` runs the actual original naming function, string lookup, formatter and string helpers. All 248 supported subtype/quality combinations match C# byte for byte: digest `49959daf18bc55b1c2ddb914f1c5230b24cb7e0f64ef1fb47f1e00608d490170`. Known-state validation rejects unidentified input rather than describing it as known. Full Release self-tests pass, including the opening-message replays after their text lookup was consolidated.

Pricing, equipment names and plain stock generation are now recovered building blocks. Merchant transactions, currency mutation, complete transfer failure/rollback behavior, custom names, unidentified descriptions, other item categories and a connected merchant interface remain incomplete. The playable session still disables shops. Native pricing/name evidence is retained in the respective JSON oracles and the `episode-1-pricing`/`episode-1-sale-price` Ghidra directories.

## Connected weapons merchant and original starting funds — 2026-10-16

The playable session now connects shop-zero entry, actual stock/item factories, original known equipment names and purchase quotes, item/container ownership, currency debit and merchant close/queued movement. The interface exposes stock/prices, explicit purchase buttons, carried/reserve funds and bag contents. Other merchants, sales and equipping remain disabled.

The previous opening session stopped before a real initialization step: full New Game credits 1,500 units of denomination index zero through `1058:18f6` after world creation. `ItemStore` now admits that credit and resolves inner-to-outer container chains for contributions, removal/append, capacity and load. Currency rules match 8,192 native totals, 8,198 payments/change cases and 4,096 admitted credits. Currency effects remain ordered; failed-admission coin fallback is not enabled.

Native `check_item_store.py` executes the real initial credit, complete stock generation, source removal, checked bag append, debit, nested totals and load bodies. Every item/container byte, logical handle, load, reserve and final RNG matches C#: digest `8e12cd39b2502c1e5e5c014f19ef43c99eaf0185f210e5cdd24409dc2b39cf06`, three purchases at 1050, 105 and 105 using explicit replay seed12345678.

`check_merchant_session.py` goes further: real movement `(6,7,7)` into shop-zero, actual tile-event/entry/title/stock functions, three purchase boundary sequences including knowledge/time/scheduler, original close and the queued eastward return dispatch. The C# session matches complete item/title/container bytes plus captured positions, clocks, load, reserve, RNG, descriptors, saved link, queued action and restored merchant object: `d2d0f1507520be1760f30ec7953bdfab770ba8297e6246c4c8fbc2177e5c5337`. Final position is column11,row18 and clock401, wallet240. The purchase driver follows the instruction-observed call order; it bypasses drag/drop coordinates and confirmation dialogs and is not a claim of complete Windows dispatcher execution.

Its `--blocked` scenario sets starting-bag weight capacity to zero, executes one failed admission, restores the item through native mode-zero append, advances transaction time, then closes/returns. C# preserves the native stock reordering (failed item moves to the end), no debit and final clock201: `6e76cc664c108bfe3913f0d25a4faa4bc8e317725a34d06902b2f45cb0c597da`. Transaction cost is scaled 100 via `1058:10b8`; unlike ordinary movement it is not first multiplied by the load percentage. Insufficient-funds/cancel paths stop before ownership changes and scheduling. The runtime additionally rejects stale item handles before mutation.

The shared item store uses raw original records with deterministic logical handles and successful managed storage growth. It does not reproduce Win16 heap addresses or memory exhaustion. Shops currently use shipped initial RNG state zero; original startup seeding is still being traced. The original dialog after the coin grant is starting spell selection (`LEARNSPELLDLGPROC`, resource0x133); previous generic references to an intro/story dialog do not establish story behavior there.

Full Release self-tests, JavaScript syntax and HTTP purchase/resume/reopen/close/error checks pass. `analysis/check_play_controls.cjs` verifies client request/control/focus flow with a DOM test double and guards against leaving every buy button disabled after shop entry. Actual browser appearance remains unverified because the in-app backend was unavailable. This connected milestone supersedes earlier statements that all shops were disabled; it does not complete inventory, merchants, combat, campaigns or saves.


### Connected sales, equipment, initial spells and currency fallback — 2026-10-16

The playable episode-one session now exposes ordinary known-equipment sales and transfers between the bag and six equipment slots. Native connected replays verify sale credit and four equipment transfers, including item/container bytes, attack/defence changes and transaction time. Initial spell selection offers all six original choices, with native learning table/list mutation. New sessions seed the RNG through the original DOS date/time conversion using host local time and the compiled default timezone/DST; 40,696 native conversion cases pass. Custom TZ parsing and midnight double-date sampling are excluded.

Wallet admission failure now follows original 1058:18f6: ordered capacity warning, loose quantity-item allocation, bag admission, and disposal if the bag rejects it. Six complete native fallback scenarios cover missing/full containers and mixed sale denominations, matching heap bytes, handles, totals, load, bank and message IDs. Quantity builder/name recovery covers all four denominations and signed display overflow in 44 native cases. Native naming preserves the distinction between a fresh zeroed builder record and allocator byte10 marker0x10.

Public HTTP checks pass all starting choices, buy/sell/gear ownership/time, rejection, resume and merchant close/reopen. A DOM test double checks sale/equip/remove controls and excludes loose-coin actions. Browser appearance and full Windows execution remain unverified; the in-app browser backend was unavailable. Spell casting, campaigns, combat and saving remain incomplete. See INTEGRATION_STATUS.md for the current boundary rather than earlier historical statements.


### Level cache storage recovered — 2026-10-16

Recovered native map-plane RLE, merchant stock ownership transfer, recursive container/item/custom-name serialization and restoration. `LevelStorage` reproduces a complete unoccupied-town memory save after stock generation and three purchases:1,873 encoded bytes and37 restored object/item records match native map, object table, new handles, parent links, stock, local state and timestamp. Additional checks cover128 map variations,4,096 ownership cases and five recursive inventory fixtures. The full map check fixed flags outside the opening constructor's28 initialized rows.

These components are ready for transition integration; they do not yet enable leaving town. Entity/effect queue storage, story, level transition rendering, disk saves and complete campaign progression remain unfinished. See analysis/OPENING_TRANSITIONS.md and INTEGRATION_STATUS.md.


### Connected town and first northern area — 2026-10-16

The playable session now crosses the original northern town exit, explores the first fixed area and returns/revisits with merchant stock, bag, currency and equipped gear preserved. Runtime LevelWorld integrates native-tested cache encode/restore, stock ownership transfer, recursive release/allocation, constructors, position/visibility and supported initial story branches. Three complete native loader transitions match map/table, all object/item records and handles, position and story state. HTTP checks separately exercise real walking, resume, stock/gear preservation and atomic unsupported-dialogue rejection.

The first area's original tile/resource/anchor decisions match all2,019 native draw operations. The16 original assets render independently to a1536x1280 preview. Browser scene changes load the correct dimensions and centre the avatar; a failed scene load hides the stale map and preserves reload recovery. Browser appearance and Windows GDI pixels remain unverified.

This enables only the initial level0/1 route. Dialogue/story events, the isolated terrain154 movement case, further connections, combat, casting, other campaigns and durable saving remain incomplete. See INTEGRATION_STATUS.md and analysis/OPENING_TRANSITIONS.md.


### Road messages and ruined-farm story connected — 2026-10-16

Ordinary map message events8/13/14 now preserve persistent text and native first-visit-to-spent marker mutation, matching8,192 native visits. The first-area ruined farm opens original story1, marks history, clears and removes its empty event object, and keeps the story spent through town return and area revisit. All15 source story pages and both sexes match original text unwrapping, paragraphs and gender expansion.

Full native farm/cache comparisons use the verified30-byte CreateWindow stack purge, correcting an erroneous34-byte Ghidra XML signature. The map-object table's slot0 free-list marker is now encoded and discarded on restoration as native does. Entity storage remains unsupported. HTTP and client DOM checks cover pending-story resume, disabled gameplay, Done without time charge, first-visit marker persistence and story removal after revisiting. Browser/native-window appearance, further campaign areas, combat, casting and disk saving remain incomplete.


### Second-area creatures and constructor recovered — 2026-10-16

Recovered all51 native entity templates and the next area's kobold, goblin and two giant rats. Added4,096 native health/loot/ownership/RNG comparisons and4,096 allocated random coin factory cases. The complete C# second-area constructor matches the native map, six objects, floor armor/container, four creature/loot records, list growth, handles and RNG before player placement. A full-state mismatch caught reversed timing bindings; native entity byte7 is the factor and byte6 is the speed divisor.

The first-area terrain154 movement gap is removed after8,192 additional native player-step cases covering all256 byte values; live HTTP verifies passable entry and elapsed time. Existing full self-tests pass. The next exit remains disabled: live AI/combat, occupied-area cache, pickup and dynamic/fog rendering still need integration. See analysis/SECOND_AREA_ENCOUNTERS.md.

### Giant Bat turn handler and species dispatch — 2026-10-18

`analysis/check_giant_bat_handler.py` executes the real1090:07a4 dispatcher and species54's1090:0b9a wrapper on the constructed second area, with only screen/sound/draw-predicate boundaries shimmed and the live record self-handle at28 retained for the18fe object reference. All96 scenarios (own/walled/fully-walled positions, near/far player, awake/asleep flags, due/expired clocks, forced RNG(2) results, cost factors0/4) match the branch model: six flits (four relocations, two failed-step delays) and90 default-AI fallbacks; the fixture is `evidence/ghidra/entity-giant-bat-episode-1.json.gz`. `EntityLiveMovementSelfTest` replays it through `LevelWorld` and compares the complete map/object table, every retained heap record, clocks, RNG, ownership, activity and combat text, raising the Release self-test count to216. See `analysis/DEFAULT_ENTITY_AI.md` for the dispatcher table and the exact wrapper order; species0/36/55/74 still refuse their turns.

### Gruesome Troll regeneration prefix — 2026-10-18

`analysis/check_gruesome_troll_handler.py` executes the real1090:07a4 dispatcher and species17's1090:0c6a regeneration prefix on the constructed second area, with only screen/sound/draw boundaries shimmed. All96 scenarios (negative/wounded/full/above-maximum signed health, zero/due/pending/wrapped offset30 timers against the low time word at `DS:3cfa`, awake/asleep flags, adjacent/far player, due/expired32-bit clocks and a fully-walled pocket) match the branch model: twelve turns arm the timer and twenty-four heal, four of those also relocating; the fixture is `evidence/ghidra/entity-gruesome-troll-episode-1.json.gz`. `EntityLiveMovementSelfTest` replays it through `LevelWorld` and compares the complete map/object table, every retained heap record, clocks, RNG, ownership, activity and combat text, raising the Release self-test count to217. Species0/36/55/74 still refuse their turns; species17 first enters the native selection at depth6 (level8).

### Hrungnir dispatcher routing — 2026-10-18

The initial12 routing cases in `analysis/check_hrungnir_handler.py` execute species74's1090:0cd6 mode1 forwarding into the1090:0874 loop; visible-far states were excluded at that stage. `EntityLiveMovementSelfTest` replayed those cases through `LevelWorld`, raising the Release self-test count to218. The subsequent section records the recovered special route. At this milestone species74 still failed the generic odd-descriptor scheduler gate; a later update admits supported odd-kind attacks, but species74 itself remains refused because 0cd6 message modes2/3 (byte0 0x10 unique-entity naming) remain unrecovered.

### Manticore and Gelatinous Glob handler analysis — 2026-10-18

Pinned the two remaining custom turn handlers and exported the shared attack executor they call. Species55's1090:0d76 and species36's1090:0f48 keep the0874 distance/line-of-sight prefix but replace the wake bypass (both always consume `RNG(2)`, the Glob tests byte10 bit0 alone) and, when awake and due, replace the action loop with a direct `1090:2044` call carrying a stack-built four-byte descriptor, returning1 without the0874 exit redraw. The Manticore fires effect31 six times behind range/line-of-sight, `1058:1268` viewport or byte10 0x80, a nonzero word30 counter (species55 starts at4) and `RNG(3)`; the Glob first absorbs the floor list on its own cell into its word8 loot list through `1068:0572` and fires effect33 once when adjacent with `RNG(3)` zero and `DS:4944` zero. Effect31 is already narrated (0x2af "tailspikes hit") and classifies ordinary; effect33 (0x2b2 paralyzes, extra0x2b1) classifies Special and needs the1090:224c paralysis arm. New exports in `evidence/ghidra/episode-1-entity-movement`: 1090:2044/21b4/224c/2764, 1058:1140/1268/1628, 1048:0f08/1120/0298, 1000:1e2e, 1038:0ad6, 10a0:1cc2/1e02/1326; logs `export-episode-1-entity-movement{,-2}.log`. No handler is connected; `WorldScheduler` keeps refusing 0/36/55. See `analysis/DEFAULT_ENTITY_AI.md`.

### Manticore tailspikes connected — 2026-10-18

Connected species55's1090:0d76 prefix and refactored the shared attack executor. `EntityMeleeActions` now exposes the native1090:2044 body for explicit four-byte descriptors (`Execute`), with the adjacent-action1090:1fd8 rotation calling the same body and the charge flag taking the native first argument. `EntityHandlerRules.RunManticore` adds the prefix: the0874 wake gates without the byte10 `0x80` bypass, a clock-gate exit that writes current time and returns without the0874 exit redraw when the creature is inactive or not due, and the six-hit effect31 tailspikes volley from the stack descriptor{02,3f,00,66} behind range/line-of-sight, the1058:1268 viewport test or byte10 `0x80`, a nonzero word30 counter and nonzero `RNG(3)`, decrementing word30 and returning activity1. `check_manticore_handler.py` executes the real dispatcher across25 states (adjacent and three-cell distances on both sides, the definition-range distance, the walled pocket,0x0e/0x0f/0x80/0x8e/0x8f/0x20e flags, due and expired clocks, viewport containment, counter0/1/2/4 and seeded `RNG(2)`/`RNG(3)` draws), asserting each case's spiked/forwarded/clock-gated branch and word30 decrement, and `EntityLiveMovementSelfTest` replays `evidence/ghidra/entity-manticore-episode-1.json.gz`, raising the Release self-test count to219. Species0/36 still refuse; the Glob needs the1090:224c paralysis arm, its loot variant word8=1 and the `DS:4944` producer. See `analysis/DEFAULT_ENTITY_AI.md`.

### Gelatinous Glob handler and random-item loot connected — 2026-10-18

Connected species36's `1090:0f48` turn prefix, effect33's native paralysis/time-queue arm, and the random-item loot variant1 used by its template. `LevelWorld` absorbs the floor list on the Glob's tile and carries the queued action39/600 through the shared scheduler while setting `DS:4944`; the `1038:04a4` queue consumer export confirms the native guard lifetime. `check_glob_handler.py` compares10 native turns and `check_glob_creation.py` compares15 native `1098:0e20` creations spanning the random loot kinds selectable on generated levels3..5. Release self-tests replay both fixtures and pass220 checks. At that milestone the Thief turn was still guarded; its mode1 connection is recorded below. The new queue-consumer exports are in `evidence/ghidra/episode-1-entity-time-dispatch`.

### Smirking Sneak Thief turn connected — 2026-10-18

The mode0 purse initializer remains covered by `check_thief_creation.py` and its12-case native creation fixture. `ThiefTurnRules` and `LevelWorld` now connect `1090:1140` mode1: seeded wake/theft/escape RNG, direct and nested item removal, capped currency shares into the purse in the Thief's word8 inventory, native escape destination search and relocation, and the720-turn cooldown that frees stolen items after the retained purse slot. `check_thief_handler.py` executes10 dispatcher turns, including successful and failed theft, escape, cooldown expiry, the not-due gate and default-AI forwarding; `EntityLiveMovementSelfTest` compares the full map/object table, all retained records, allocator position, clocks, RNG, load and text. The fixture is `evidence/ghidra/entity-thief-handler-episode-1.json.gz`; UI/menu, sound and successful local-heap allocation boundaries are shimmed. The mode0 escape fallback explicitly refuses origin, player and occupied-entity destinations. Release self-tests pass221 checks. Species0 is absent at depths1..3 (generated areas3..5); its first eligible area6 remains guarded.

### Hrungnir boulder routine recovered — 2026-10-18

Ghidra export of1090:1e62 and its immediate callees is under `evidence/ghidra/episode-1-entity-hrungnir`. The expanded `check_hrungnir_handler.py` executes the actual dispatcher on18 states and enters1e62 three times: two boulder hits and a single-miss path, with viewport/byte10 `0x80` capability, RNG selection, due and LOS gates. `EntityMeleeActions.RunSpecial` selects the first descriptor with odd kind byte and reuses the explicit-descriptor executor; it preserves1e62's generic single-miss text0x1b and native charge. The `1090:1cc2` animation remains a presentation shim. Release self-tests replay the complete map, object table, heap, clocks, RNG, ownership, activity and text states (221 groups). At this milestone the generic odd-descriptor gate still refused species74; the later routing update admits supported odd-kind attacks, but species74 remains gated by its unrecovered `0cd6` message modes2/3.

### Life-drain experience loss connected — 2026-10-18

Connected `1090:224c` effect8 through `EntityMeleeActions.Execute`. Native instructions compute a percentage of peak XP (`DS:4d0a`), scale it with the descriptor's resistance, subtract it from current XP (`DS:4d06`), enter phase4 at nonpositive XP, or drop levels using the distinct `1058:12e2` threshold and `1058:155c` helper. Each lost level applies native random health/mana reductions, refreshes learned spell costs, and prints the original text0x2f level-loss message. The C# implementation preserves the high-water XP value, signed resistance shifts, 16-bit stat wrapping, the original RNG draws and possible consecutive level losses.

`check_entity_melee.py --life-drain` records12 original dispatcher turns across resistance -1/0/+1, zero drain, XP underflow, level thresholds, two consecutive level losses, low-health phase4 and high Constitution/Intelligence. `entity-life-drain-melee-episode-1.json.gz` is replayed through `LevelWorld` and compares ordered texts, XP/level, health/mana, learned spell costs, phase, RNG, map and heap. The all-index message sweep now replays183 supported traces and pins141 refusals. New exports for `1058:155c` and its immediate callees are in `evidence/ghidra/episode-1-life-drain`; existing `1058:14f8/12e2` and arithmetic exports remain in the timed-effects and combat folders. Release self-tests pass222 groups. Presentation shims and the closed species74 scheduler gate are unchanged.


## Generated dungeon trap interaction

Run the original dispatcher oracle with:

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_dungeon_traps.py
```

It restores actual generated population records and calls native `1088:0b70` for14 cases covering trap types1..7, the early area gate, and the unsigned Dexterity boundary, seeded RNG, teleport destination search, hit/miss and resistance messages, damage/death and type5 cleanup. `DungeonTrapDispatchSelfTest` checks the retained fixture against C# game data through `0x5fff`, every reachable item/map-object record, allocation position, RNG and ordered messages. The original UI/presentation imports are shimmed, and raw segment bytes above `0x5fff` are outside the state comparison; retained heap records are compared separately. Other tile-event kinds and trap kinds outside1..7 remain explicit gaps.

### Supported odd-kind default-AI attacks — 2026-10-18

Removed the scheduler's blanket odd-kind-descriptor refusal. Admission still requires a recovered handler, narrative and effect route for every descriptor, so unknown specials continue to refuse. `check_entity_odd_descriptor.py` runs native `1090:0874` with species1's actual kind-`0x45` descriptor, records its `1090:1e62` entry and original arrow-hit text, and emits `entity-odd-descriptor-episode-1.json.gz`; `EntityLiveMovementSelfTest` replays the state through `LevelWorld`. The boundary self-test admits species1, explicitly refuses species44's unrecovered type9 attack and keeps species74 behind its unrecovered `1090:0cd6` message modes2/3. Release self-tests pass224 groups. This fixture covers one successful odd-kind path, not the full `1e62` selection matrix or player-attack gates.

### Fixed dungeon room tables — 2026-10-18

Expanded the native `10b8:0000` copy fixture from the18 randomly selected definitions to all23 original 25-byte definitions. Indices18–22 are referenced by fixed-room records, including level6's index18. The fixture now also retains the six original per-level 27-byte descriptor tables at levels6,10,13,15 and17,20. All14 `10b8:071a` shape header/grid copies remain byte-exact, with no gameplay RNG changes. `SpecialRoomRecovery` exposes these source bytes. Disassembly review maps the `1050:224c` item/entity branches and level6's exact arguments, but no full state replay or managed implementation exists; levels6+ remain gated.

### Fixed non-equipment item names — 2026-10-18

`FixedItemNameRecovery` adds the native base-name cases for kinds17,19 and20, including kind19's known/unknown label and all four quality prefixes. `check_fixed_item_names.py` executes24 original `1078:0808` calls through the original text lookup/formatter, covering flags0..7 for each kind. `OpeningGameSession` routes these names for ground and bag snapshots; all other unrecovered item kinds now refuse with their kind number.

### Known table non-equipment names — 2026-10-18

`TableItemNameRecovery` connects original `1078:0808` names for potion/scroll kinds1/2 and known table names for kinds3–5 and12–16. Unidentified potions/scrolls use native generic labels; spell books consult the current `DS:063a` spell name and learned-state table. The fixture now executes2,087 calls across all185 supported subtypes, quality flags, generic labels, all36 spell-book indices and learned-state branches, wand/staff charges, kind4 quantities, kind12 selectors and bit `0x80`; managed Release self-tests compare each returned string. Ordinary kinds1–5 and12–14, plus fixed kinds17,19 and20, now follow native `1038:0af6` Get pickup, checked insertion, warning and floor restoration. Other unrecovered descriptions, kind12 fallback selector6 and container kinds15/16 remain refused; item-use actions remain separate.

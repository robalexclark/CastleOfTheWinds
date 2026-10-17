# Opening town to first fixed area

Source: supplied episode-one `CASTLE1.EXE`, SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. Exports: `evidence/ghidra/episode-1-opening-transitions` and `episode-1-world/10d0_0000*`. Assembly takes precedence over provisional decompiler types.

Town's northern exit at (13,0), terrain109/object13/event7, enters the event dispatcher1088:0b70 tail187d..18cb. Actual1050:097a resolves destination level1, connection0; the loader call is1050:0494(0,0,1). The connection-tail oracle executes lookup and logs the loader boundary. Level1 is fixed type1, constructed by10d0:0000, dimensions48x40, initial location(10,39). Its eight fixed objects and complete 64-stride map now match an actual constructor/copy/allocator oracle in `first-area-oracle-episode-1.json`; `FirstAreaRecovery` reproduces that constructor state, before loader position/story/visibility work.

`LevelTransitionRules` reproduces 1,024 native loader boundary-order and map-clear cases for explicit level0/1 entries. Storage, graphics, object ownership, position and story are callbacks, not completed implementations. This helper alone does not justify enabling the exit.

The loader0494 calls leave-story0664 when phase1, then memory serializer10b0:1c8e (or temporary-file24c2 when configured/required), world release1b22, complete map/object-table clear1af4 and graphics release20f2. It sets level/dimensions, loads graphics, tries memory1efc and file2776 restoration, constructs only if neither yields a saved timestamp, then positions, runs entry-story0714 and refreshes status4. A cache must preserve complete objects and owned contents, entity lists, level queues and elapsed-time timestamp. A map-only snapshot is insufficient.

Town ownership is especially important: leave-story invokes1088:1910, attaching cached merchant stock handles from shop descriptor+0c back to their map object+2 and clearing the descriptors. Town entry invokes1088:1998, performing the inverse transfer. Independent copies of shops and map objects would duplicate stock ownership.

Entry-story0714 sets temporary suppression bit80 and busy0484. Type1 checks for item kind20 through1058:1b00; when present and flag8 is clear, it prompts36a, sets flag8 and invokes story2. Flag8 can redirect the first connection to level21 (burned town); flag10 alters two map object events. The initial starting inventory has no kind20, but later returns cannot assume this branch stays absent. On saved levels, entry also advances elapsed effects/entity state. Full entry-story and storage bodies remain to be translated and integrated.

Level1's north exit(24,0) leads to level2. Level2's type3 constructor10d8 creates items and entities; its link at(29,3) leads to first procedural level3/type2. These paths need actual inventory/entity ownership, encounters and generation, not just connection lookup.

The initial level0/1 transitions are now connected in the runtime as described below. Original-save compatibility, complete campaign replay and Windows execution remain unverified.

## Storage implementation update

`LevelMapStorage` now matches 128 native map-plane RLE encode/decode cases. `ShopStockOwnershipRules.Transfer` matches 4,096 native leave/enter cases across both town shop ranges. The shipped fourth descriptor points to a tile with object index0; native entry reads its null sentinel rather than a normal object. The supported empty-entity branch preserves that behaviour.

`InventoryStorage` now matches native recursive encoding and restoration for the player, pack, purse, merchant stock and custom names on both a container and an ordinary item. Restore reallocates handles in native traversal order, repairs container parents, sets capacity from stored count and preserves native ordinary-item allocation-nibble normalization. Names use a byte length followed by unterminated bytes on disk and regain their terminator in memory. Input is parsed before owned records are allocated.

`LevelStorage.EncodeUnoccupied/DecodeUnoccupied` match a complete native town cache after stock creation and three purchases: all1,873 encoded bytes and all37 restored object/item records, map/table bytes, handles, local state and timestamp. Original1c8e/1efc and1910 execute with successful global-memory/logical heap shims in `check_level_storage.py`. Native entity records and level-effect queues are explicitly rejected by this bounded path; disk and connected transition orchestration remain unfinished.

The full-map comparison exposed an opening initialization mismatch: flags6 belong only to the constructor's28 stride64 rows, not all64 rows. `OpeningGameRecovery` now leaves the remaining rows zero as native clearing does. Complete cache equivalence retains regression coverage for that difference.

## Connected fixed-area runtime

`Runtime/LevelWorld.cs` supplies loader storage, ownership, construction, position/visibility and the supported initial story branches. The existing player and item store remain owned while map-owned stock is serialized, freed and restored. Object records belong to the world; item/title records belong to ItemStore. The level-effect queue, entities, disk-cache mode, quest flags8/10 and kind20 are rejected before this bounded transition is enabled.

`check_fixed_area_transition.py` executes actual0494,1910/1998,1c8e/1efc, release helpers, fixed constructors,0780 position/visibility and0714 story on a town-stock fixture through first entry, town return and first-area revisit. C# comparisons match all map/table, object/item records and handles, positions and supported story state across allthree transitions. This is a loader-boundary replay; actual Windows UI and walking dispatcher are not part of that native oracle. HTTP checks separately walk both exits and prove purchased/equipped items and shop stock survive, including resume and rejection of unsupported dialogue.

The first-area renderer matches2,019 native drawing operations in `first-area-graphics-oracle-episode-1.json`; its original16 image assets decode in `first-area-preview.png`. Browser scene switching updates canvas size and scrolls to the player. Failed scene loading hides the stale map, blocks further input and preserves the session for reload.

Connected first-area messages now cover events13/14, and the ruined-farm event9/story1 is integrated. Remaining blockers include further story interactions, additional connections, and the isolated terrain154 at(43,29), whose movement case still needs verification. Its original draw decisions are preserved. Full campaign, spell/encounter integration and durable saves remain unfinished.

## Farm story and object free-list

`check_farm_story.py` executes dispatcher9, actual1aee resource/history/text/window setup and one-shot cleanup, then actual0494 return/revisit. The successful UI boundary uses GetDC0 and CreateWindow30-byte purge, verified from the callsite; Ghidra's USER export XML incorrectly says34 and would clobber preserved registers. The final oracle and C# comparisons use the corrected convention. Window-child creation and the native message pump remain outside this trace.

`LevelWorld.RemoveIfEmpty` reproduces1088:1a2a/0196 for the current empty event object. Object-table slot0 retains its cleared record as a free-list handle. `LevelStorage` now preserves that marker in the encoded table and discards it on decode, matching1efc. Treating it as an entity list would wrongly reject a valid cache after the farm story. Actual entities remain at4eba and in object word0; their storage remains unfinished.

The connected session blocks movement, transfers and merchant actions while the story window is pending. The original1aee window is modeless and disables the main window; its caller still completes event cleanup and movement scheduling. Done reenables input without advancing time. Story1 is marked at4d2f and its tile event stays cleared across cache restoration. `StoryTextRecovery` matches all15 resource pages for both sexes through the actual in-place203c formatter.

## Second-area construction update

`SecondAreaBuilder` now matches the full native type3 constructor before player placement: map, six objects, one floor armor item/container, kobold/goblin/two giant rats, optional coin loot, creature clocks, list, handles and RNG. See SECOND_AREA_ENCOUNTERS.md. The gameplay exit remains disabled pending live AI/combat, occupied-level persistence and dynamic rendering. The earlier terrain154 movement limitation is resolved by an additional8,192 native player-step cases across all256 values and a live entry/time check.

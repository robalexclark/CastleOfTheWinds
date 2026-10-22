# Dungeon population recovery

Episode I source SHA256: `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`.

Current connection: item, creature and additional-trap population now match 24 native runs on generated levels 3..5, including 408 floor piles, 417 owned items, 261 creatures and 154 traps. Seeded construction and the public loader/cache/stair route are connected for levels 3..5; those levels are playable through the sampled entry check. See `INTEGRATION_STATUS.md` for the live boundary. This population fixture does not establish reachability for every native seed or construction on other levels.

Terrain generation is compared separately in [DUNGEON_GENERATION.md](DUNGEON_GENERATION.md). This document keeps the population stages' native evidence and bounded allocation assumptions together; it is not whole-game equivalence proof.

Native1050:1b90 first places ordinary random items, then extra coin piles on levels3..6. Both use04f4 mode2: reject existing floor contents but permit an actor record. It allocates/reuses the map object, creates an unbounded floor inventory, calls1068:07c2, and appends through0162. A factory/append failure cleans up the item/container as appropriate and returns early. Successful placement and cleanup orchestration are now translated; allocator-pressure failures remain outside the native comparison.

`DungeonItemPopulationRules.Counts` translates regular and coin counts. The source clamps unsigned16-bit expressions and then tests signed loop counts; replacing this with ordinary unbounded integer clamps changes wrapped states. `ItemFactorySelectionRules.Select` translates07c2's category/subtype branch. One RNG(850) draw selects among16 random categories using17 cumulative thresholds. Kinds4/5 substitute lower-level categories below levels8/4 respectively; this applies only to random selection. Random selection resets subtype to0. Explicit requests1..20 preserve subtype and consume no category-selection RNG. Coins and some special kinds are explicitly requested rather than selected by this850-way distribution.

`check_item_population_rules.py` / `ItemPopulationRulesSelfTest` compare **8,192 original category/subtype/RNG branches and8,192 original count arithmetic cases**, including level boundaries and synthetic full16-bit values. These are dispatcher/count slices, not complete C# item factories or population.

`check_dungeon_item_population.py` now executes **eight actual area3 item-population runs after original terrain generation**, including complete original factories, recursive container generation and inventory insertion. It captures exact before/after1b90 state, all logical records and141 factory calls with parent relationships, arguments, entry/return RNG and created-record snapshots. The runs create136 floor piles containing141 owned items across15 observed kinds, including five nested factory calls. These are native integration oracles awaiting managed factory/placement comparisons; they do not establish C# equivalence yet.

The previous fixed512-byte-slot test heap exhausted its54 slots on populated levels. This driver now uses bounded16-byte-aligned first-fit successful local allocation/reallocation imports, preserving logical handles, contents and zero-initialized growth while allowing movable records. Original game instructions remain unchanged. Assertions check non-overlapping live heap ranges, valid inventory capacities/children, acyclic container trees, unique item ownership and agreement between retained root factory results and floor piles. Unrelated prior-world records remain held outside current map references. Allocation failure, original Windows heap pressure and complete loader cleanup are not claimed.

Reproduction:

```sh
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_item_population_rules.py
CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/check_dungeon_item_population.py
```

Next: translate complete random item families and nested factory orchestration, then floor inventory placement/cleanup against these native runs. Recover creature and additional-trap population, connect the loader/graphics/stair commands and validate gameplay. Both full campaigns, fixed quest rooms, broader item actions/services and disk saves remain incomplete.

Random currency family follow-up: `CurrencyFactoryRules.CreateRandom` now executes the recovered level-limited denomination selection before the existing quantity/scaling builder. `check_random_currency_factory.py` runs 4,096 original mode-32 factory calls with random subtypes, including level 0/1/5/6 boundaries and full-width price/discount inputs. The C# records and final RNG match native SHA256 `0492c408fb3b400b6d7ec8dd14e3dc672299a7d46916bf18748866904804f577`; the existing 4,096 fixed-denomination cases and full Release self-test suite still pass. Successful allocation only; dungeon placement and other random item families remain separate work.

## Shared enchantment and kind-13 builder

`ItemEnchantmentRules.Apply` translates original `1070:258e`: depth-dependent signed strength, mode overrides, cursed value clearing, wrapped 32-bit magical value increases and preservation of unrelated header flags. `check_item_enchantment.py` executes 8,192 original helper calls, including full-width prices and level/threshold boundaries; C# records, returned strength and RNG match SHA256 `c5af23fb8bece35baf2a0f283f5a43efaddbac6749e5f2ff4ad982e8a33ed10a`.

`EffectItemFactoryRules.Create` translates complete `1070:1804` item-kind-13 construction for modes 0/32/64/1/3/65/67. It uses original subtype/value/effect tables, shared level selection and enchantment helpers, and existing effect-record append storage. `check_effect_item_factory.py` executes 4,096 original dispatcher/allocation/builder calls, covering all seven subtypes and random selection. Full records and final RNG match SHA256 `54ddff2b9aa3242f8e7810695fe7b675f593268b833b90235ea1702f86f726ea`. The full Release self-test suite passes with these checks.

These oracles use successful logical heap imports. Allocation failures, remaining builders, nested container orchestration and whole dungeon population equivalence remain outstanding; this does not enable new playable levels.

## Equipment kinds 7 through 11

`EffectItemFactoryRules.Create` now also translates `1070:02ac/1c3c/10e4/07ea/0eda` for kinds 7..11 in modes 0/1/2/3/32/64/65/67; mode2 is admitted only for equipment kinds7..11 used by shop4. The recovered paths include subtype selection; depth-dependent enchantment chance with unsigned 16-bit wrapping; strength/price changes; extra armor effects and price bonuses; special shield effects; and subtype-specific kind-10/11 effect parameters. Each native effect append retains its capacity/spare storage bytes. Other modes remain rejected rather than approximated.

`check_equipment_10_11_factory.py` executes 8,192 original dispatcher/allocation/builder calls; complete records and RNG match SHA256 `8a6d0563ce4567629b91315795e707f76bc44b739a7116bf8d129ffa1d4eb019`. `check_equipment_7_8_9_factory.py` executes another 12,288 calls, with complete records/RNG matching SHA256 `78fd777b6eb798244e5a484d879815f25d29fa55c583dec6302999ee3e397a15`. `check_shop4_stock.py` executes the complete original `1088:07ee` shop4 routine and the real mode2 builders across128 stock runs. Every stock contains14 identified records from kinds7..11; C# `ShopStockRules.Create` and `EffectItemFactoryRules.Create` match order, complete item bytes and final RNG (SHA256 `7c4fb8cb83b5f461fd61608ab8be35b2c2e6abe006db6700fd877bfe1fa7a453`). `check_merchant_session.py --shop4` also follows native kind15 through `1088:0618/0704`, purchases and resells a kind7 item, then compares complete records and session state through close/return (SHA256 `ea5856fb8a0da782a5a2de0d08ac242b7da94d4b7f6d4496c376275dc5fea0b7`). It uses a memory-only event-selector patch to reach kind15 from the opening map; the native dispatcher/handler and transaction bodies execute, while drag/drop UI and natural shop4 placement are not established.

Successful heap imports only; original allocation failures are outside these oracles.

The plain-equipment factory delegates kinds 7..11 to these same builders, removing duplicate construction logic. The full Release self-test suite passes after this integration, including 4,096 existing plain-equipment cases, 128 complete merchant stock runs, starting inventory, item store, fixed area objects and occupied transitions. Weapon enchantment (`1070:2686`), other item families, nested containers and complete dungeon population integration remain outstanding.

## Complete weapon construction

`WeaponFactoryRules.Create` translates original `1070:23ea` plus enchantment `2686` and triangular pricing helper `29fe`. It preserves subtype selection, the level-zero no-chance-roll rule, forced-generation mode precedence, 24-point cap, unique effect selection, capped random strength distribution, signed cursed parameters, special/additional effects, 16/32-bit price arithmetic, and final cursed price clearing. Stored effects use the existing native-layout append helper. All mode bits are handled according to these original paths, including ignored bits; allocation failure remains outside this managed successful-storage model.

`check_weapon_factory.py` verifies 8,192 complete original dispatcher/allocator/builder calls across all 18 subtypes. SHA256 over full allocated records and final RNG is `8c432791bef7f03a84fc282edb09195a1c0499775ef4f6ec9a358ae14d3089b1`. The native run includes 6,101 ordinary, 906 magical and 1,185 cursed records, with one to six stored effects. `check_weapon_factory_modes.py` adds 8,192 calls covering forced modes, all subtypes, low-level boundaries and full-width mode/level inputs; SHA256 is `e4ee2f5370d665f3ac433d97697fa0e95de170dc63f8eb55a811d4c51c1e1f7f`. Raw coverage counters and source SHA are retained in the JSON oracles. Ghidra output for `2686` and its immediate callees is retained under `episode-1-weapon-enchantment`.

The plain-equipment entry point now delegates weapon creation to this builder; no duplicate plain weapon construction remains. Full Release self-tests pass after integration, including all existing item, stock, starting-inventory, area and transition fixtures. Remaining random families, container contents/ownership and population/loader integration are still incomplete. No new playable dungeon levels are claimed.

## Further equipment and charged-item families

`EffectItemFactoryRules` now includes original `1070:0900/068a/0000` builders for kinds 12, 14 and 5 in the already recovered modes 0/32/64/1/3/65/67. These preserve forced plain subtypes, subtype rerolls, level adjustment, effect flags, cursed prices and additional effects. Kind 12 uses the shared enchantment helper for subtype 2; kind 14 retains its distinct quality flags; kind 5 retains its 55-percent ordinary curse roll and subtype-10 identification/additional effect.

`check_equipment_12_14_factory.py` compares 8,192 complete original calls (digest `1a3436818beedff5a25b93993facca9bd3febf8364bf26bf5738a00874f28d0c`). `check_kind_5_factory.py` compares another 8,192 calls (digest `3390b2ed88586eea44a523bd43c0a6ed13dfa5e4f11b47df0f9a8a3a1c82b6ef`). Both hash complete allocated records and final RNG.

`ChargedItemFactoryRules` translates `1070:212e/1e1e` for kinds 3/4 in modes 0/32/64/1/65. It retains the different random charge draws, 16-bit sum wrapping before division, 32-bit price multiplication/addition and both stored charge/action records, including signed arguments for kind-3 subtype 7. Original tables with zero charge divisors are rejected before publishing RNG. `check_charged_item_factory.py` compares 8,192 complete original calls (digest `9b580aa47163eed7db8e7bd04806ed3e20b98ca9541086e9a3f7b47dcca0111b`). Other modes remain rejected; their filtering paths are not approximated.

The full Release self-test suite passes after adding these 24,576 native cases, alongside the existing gameplay/merchant/equipment/transition fixtures. All new oracles use successful logical heap imports. Remaining random families 1/2, container builders 15/16 and nested ownership, special fixed items and complete floor population integration remain outstanding.

## Consumable families 1 and 2

`ConsumableItemFactoryRules.Create` translates original `1070:131e/193e` for item kinds 1/2 in modes 0/32/64/1/65. Kind 1 copies both original effect definitions, appends timed reversal/action pairs in original order, preserves signed parameters and stored effect growth, and sets the original value/quality flags. Kind 2 preserves its separate one-in-five subtype choice, ordinary subtype/effect/value table and subtype-1 spell generation. Spell selection scans only the first 32 live spell entries, stops at the original level threshold, rerolls availability byte `fe`, and keeps the original low-word spell price calculation. Unsupported filtering modes are rejected.

`check_consumable_item_factory.py` executes 8,192 complete native dispatcher/allocation/builder calls across both families, with full record/RNG digest `f527a8a7179163ad52dcbf05815919c25c2b9c41c91acb068a29a7d691b3b111`. `check_spell_item_availability.py` executes 8,192 further calls with deterministic changing spell availability, retaining the original thresholds and at least one eligible spell; digest `4372b3f524222d77b2829003cdb56c6e836795fa782e188a8b66a2fd4e690f5e`. The managed guard rejects an all-unavailable table without publishing RNG, where the source selection loop would not terminate. These remain successful logical-heap oracles; allocation failures and item-use actions are separate work.

The full Release self-test suite passes with these 16,384 native cases and the malformed-table guard. Container builders 15/16 and their recursive creation/insertion/ownership paths are now the main remaining gap in random dungeon item construction, followed by full population integration and special fixed items.

## Container header construction

`ContainerFactoryRules.CreateEmpty` now translates original `1070:0470/0a58` through the recursive contents branch for kinds 15/16 in modes 0/32/64/1/65. It preserves subtype selection and plain-mode rerolls, exact allocated lengths, base values, load/capacity fields, fixed slot counts, slot restriction bytes, type flags and special subtype-13 storage. This is explicitly the empty-container stage, not a substitute for complete factory execution.

`check_container_headers.py` executes 8,192 original dispatcher/allocation/header construction cases and stops at `1070:058f` or `1070:0bf2`, immediately before the contents branches. Full allocated record bytes and RNG match SHA256 `089e7be3a4fccd8c923d6f7e39471cd7b77ff1469f13ce68d0099904e4d435c5`; the supplied episode-one source SHA is retained in `container-header-oracle-episode-1.json`. Successful logical heap imports only. Recursive creation, insertion/disposal, allocation failures and entire populated-container equivalence remain outstanding.

Full Release self-tests pass after adding this header-stage comparison. The next integration step is original recursive content orchestration against the existing whole-population native captures, including exact slot insertion and ownership.

## Recursive content orchestration

`ContainerContentRules.Populate` translates original kind-15 content branch `1070:058f` and kind-16 content branch `1070:0bf2`. It forwards mode/level and a shared RNG reference to recursive item creation, preserves 34/50-percent chances and forced-generation bit 128, maps table kind 21 to random kind 0, and requests original checked/unchecked slot insertion. Failed creation continues; failed insertion releases the new child. Kind 15 returns immediately after that release, while kind 16 continues remaining entries. Subtype zero and modes without bit 32 produce no content attempts.

`check_container_contents.py` runs 8,192 original root dispatcher/header/content paths with deterministic nested creation, insertion and disposal callbacks, including failures. Native chance draws execute normally; nested callbacks consume controlled shared RNG and record exact requests/outcomes. The 4,628 creation calls, insertion/disposal order and final RNG match C# digest `c87f77fff0cd378a568c72d4c88c6b162e7d0f3ad47b43e6dc103263cd4681e9`. The existing empty-header modes now also admit 96/160, whose generation bits only affect this subsequent content stage.

Full Release self-tests pass after this addition. This proves orchestration with controlled callbacks; it does not yet prove real recursive item records, slot mutations or ownership. Next integrate actual family builders and original insertion/stacking into the runtime owner, then compare populated records and full dungeon population against the previously captured native heaps.

## Runtime nested-container appends

`ItemStore.Append` now routes checked container items through the existing native-derived `InventoryAppendRules.AppendContainerChecked`. The owner resolves actual child handles into a candidate tree, rejecting unresolved, cyclic or duplicated ownership before mutation. Successful insertion applies the original capacity/nesting checks, storage growth, total propagation and parent link; ordinary appends retain their shared path.

`check_item_store_nested_append.py` executes real original empty-container builders and `1068:0162` insertion twice per case: first a grandchild into a child, then the child into the destination. All records and both return values match C# across 4,096 cases, digest `18f59795e90e67d01a14da70d189f0f3ae685b8912258c60ed30786897331a71`. Native outcomes cover both successful insertions (1,075), child success/destination rejection (1,320), child rejection/destination success (1,184), and both rejected (517). Original contribution/capacity/nesting helpers, resize, totals and parent writes execute with successful logical heap imports. Message rendering is suppressed and messages are not compared. Destination subtype 13 currency stacking is excluded.

Full Release self-tests pass after this owner integration, including existing ordinary inventory/merchant/transition fixtures and a malformed cyclic-candidate rejection check. Unchecked container append, fixed-slot insertion for generated contents, currency stacking and complete recursive factory/population comparisons remain outstanding. Existing public merge/pickup guards remain until their complete paths are recovered.

## Runtime fixed-slot insertion

`InventoryInsertionRules` now shares its original explicit-slot path between checked and unchecked capacity modes. Unchecked insertion skips only capacity admission; slot compatibility, nested-container restrictions, totals and parent writes remain active. `ItemStore.Insert` resolves the destination chain and candidate tree and applies the resulting totals. Existing `InsertPlayer` delegates to this same owner path. Currency-purse destinations explicitly retain their separate stacking requirement.

`check_item_store_fixed_insert.py` executes original kind-15 destination construction, actual kind-1/2/16 incoming construction, then `1068:0162` fixed-slot insertion across 4,096 cases. Half the destinations have zero capacity limits, and checked/unchecked modes are varied. Complete allocated records, return values and final RNG match C# digest `8bd3a8bd11d11948031a5ad99bb72c6ac09d52e15c4ef4f47384b51d3b234f9f`; native results are 2,906 accepted and 1,190 rejected. Nested incoming items include original parent writes. Logical heap imports succeed; native message rendering is suppressed and messages are not compared.

The full Release self-test suite passes after this integration, including existing checked insertion, player equipment, item store and transition fixtures. Complete recursive factory assembly and currency-purse stacking are still needed before whole populated-container and dungeon-population equivalence can be claimed.

## Complete recursive runtime factory

`GeneratedItemFactory` now connects category selection, all 16 random item families, original currency construction, empty container headers, recursive content orchestration, actual `ItemStore` insertion and failed-child disposal. It accepts the original dungeon requests (mode 32) and separate explicit coin population requests (mode 0, kind 18). Kind-2 generation reads the live spell-table bytes from owned game data. Every recursive call shares the same RNG reference and logical allocator.

`check_generated_item_factory.py` executes the entire original `1068:07c2` recursive path, including real child factories, insertion, totals, parent writes and disposal. Its compressed fixture retains input requests, source SHA, final RNG, return handles and every live allocated record for 4,096 cases. C# matches all 6,247 records byte for byte. Coverage includes all random families 1..16 and currency 18, both explicit container families, and all 24 request-kind/depth profiles across levels 1/3/6/10/15/20. Maximum live records in a captured run: six. Native message rendering is suppressed; UI/message equivalence and allocation failures are outside this fixture.

Generated subtype-13 currency purses have no child-generation table entries, so purse stacking is not required to complete these factory paths. Purse stacking remains a separate inventory-action gap. Full Release self-tests pass with the integrated recursive factory and existing gameplay checks. No dungeon levels are exposed yet: complete floor population, creature/trap population, loader/graphics/stair integration, special fixed items and campaign behavior still remain.

## Complete dungeon item population

`DungeonItemPopulationBuilder.Populate` connects original `1050:1b90` counts and floor selection to real object-slot allocation, floor inventories, `GeneratedItemFactory`, unchecked append and cleanup. It preserves ordinary-items-before-coins order, permits existing actor/trap objects without contents, consumes the same RNG, records the same handles in the object table, and keeps earlier placements on early return. Map object records remain owned separately from item records, following the existing fixed-area owner model.

Unchecked nested-container append now shares the original append implementation with checked append, bypassing capacity admission while retaining nesting checks, storage growth, totals and parent writes. Runtime handle resolution guards cyclic/duplicated candidate ownership before mutation.

`check_dungeon_item_population.py` now captures allocator positions alongside full before/after states for 24 original area-3/4/5 terrain-plus-item-population runs (eight seeds at each of 48x48, 56x56 and 64x64). Creature/additional-trap population remains skipped. C# replays `1b90` from its actual native entry state and matches every data byte below `0x6000` (including all globals, map, RNG and object table), every retained heap record and final logical allocator position. The comparisons include all 408 floor piles and 417 owned items, including nested contents. Native logical allocation succeeds; original allocation failure, Win16 heap-pressure behavior and rendering remain outside this proof. The entire Release self-test suite passes alongside existing gameplay/transition checks.

This completes the compared item-population stage for these generated levels; it does not enable playable dungeons. Next recover creature and additional-trap population, then connect original loader/graphics/stair behavior. Quest rooms, both complete campaigns, broader item actions/services and disk saving remain unfinished.

## Additional trap population

`DungeonTrapPopulationBuilder.Populate` translates original `1050:1e02`: the mandatory initial depth-bound random draw, wrapped signed-16-bit trap count, mode-1 floor search, live trap threshold selection, kind-11 replacement on levels 6/20, map-object reuse/allocation and exact terrain/flag/trap-field writes. Existing contents are retained, existing actor occupancy is excluded by the shared floor-placement rule, and object flag bit 128 is preserved. Final RNG is published on early return as well as completion.

`check_dungeon_trap_population.py` captures 24 actual procedural terrain/item/trap runs across levels 3/4/5 and difficulties 0..3, with creature population skipped. Sixteen additional isolated trap-stage fixtures use a real captured map to exercise levels 6/20; level 6 deliberately uses synthetic depth 4 to reach the substitution branch. These isolated fixtures do not claim fixed quest-room construction. Across all 40 fixtures, C# matches every data byte below `0x6000`, all retained heap records, object allocation order and final RNG: 321 new traps, eight kind-11 substitutions and 34 traps sharing existing item piles. Successful compact logical heap imports are used; allocation failures and rendering remain excluded.

The full Release self-test suite passes. Creature population is now the remaining procedural population stage before integrated loader/graphics/stair work; complete quest rooms, campaigns, trap interaction effects, broader item actions/services and disk saves remain unfinished.

## Creature population evidence and count rule

`DungeonCreaturePopulationRules.Attempts` translates `1050:1dbc` count setup: always draw RNG(depth), add `DS:00a0 * difficulty + 3`, and retain the unsigned 16-bit wrapped count. Unlike the additional-trap loop, the creature loop counts down to zero rather than checking a signed positive bound. `check_dungeon_creature_count.py` compares 8,192 actual original count/RNG executions, including zero depth and full-width multiplication/wrapping; C# digest `0af156caff376b63e210ec0080b91c4c51e7f5861f05f64426c6a07be4dd5395` matches. Full Release self-tests pass.

`check_dungeon_creature_population.py` now executes the complete original creature-population stage after actual procedural terrain and item generation, retaining before/after data, all records and allocator positions. Eight level-3 runs at difficulties 0..3 produce creature counts 3/8/13/18 twice, totaling 84 creatures across 12 species. Structural assertions check unique map actor references, each actor position/self-handle, registry bounds and exact registry/map membership. Original species selection, initialization, loot, placement and registration run with compact successful heap imports and the existing bounded UI/graphics shims; additional-trap population remains skipped. This is a native oracle, not proof of managed creature-population equivalence or rendered behavior.

Managed species selection and the additional initializer/loot paths remain unfinished. The existing fixed-creature builder still supports only species 6/7/51. Next recover `1098:0dee/1390` selection, then connect complete `0e20` creation and `12a6/133a` placement/registration against these retained native states.

## Weighted creature species selection

`EntitySpeciesSelectionRules.Select` translates the random-group branch of `1098:0e20` through allocation entry, including `0dee`'s depth/tier table and `1390`'s reverse group-bound search. Depth zero becomes one; RNG(20) chooses the tier; RNG(100) selects the first cumulative threshold greater than or equal to the roll. The table's species byte and highest admitting group bound are returned without extra random draws. `GroupOf` preserves the `ffff` sentinel. Original selection bytes are recovered with a source-identity check by `EntityDataRecovery.ReadSelectionSegment`.

`check_entity_species_selection.py` executes 8,192 actual pre-allocation random-selection paths across depths 0..20 and 8,192 original group lookups, including boundaries and sentinel. Combined species/group/RNG digest `815d0f9e097862bd680ae3a0cd3ae14d9db7a07d916239888398332832fe9e8e` matches C#. Unsupported depth rejection leaves RNG unchanged. Allocation, explicit-group random-subtype eligibility filtering, creature initialization and loot remain separate. The full Release self-test suite passes.

Next connect these selected species to the full `0e20` template/health/loot/initializer paths, then compare actual `12a6/133a` placement and registration against the retained complete native creature-population oracle. This selection milestone does not yet enable additional playable creatures or dungeon levels.

## Zero/coin-loot creature construction

`EntityCreationRules.Create` now supports all nonzero species whose original loot field is zero or 6..10. Dispatcher `1090:07a4` and its species-specific handlers leave mode 0 unchanged for these nonzero species; the species-0 initializer remains separate. The builder preserves complete template bytes, self-handle and clock, health rolls, mandatory drop-chance draw, group-16 exception, floor inventory allocation and coin insertion. Loot 6..9 selects a fixed denomination; loot 10 uses original random denomination selection through `CurrencyFactoryRules.CreateRandom(0, ...)`. Attackless 34-byte templates are admitted according to native template sizing.

`check_entity_default_creation.py` executes 8,192 complete native `1098:0e20` calls across all 45 eligible species, including actual original mode-0 dispatch, full-width level/price/discount inputs and logical heap records. Complete heap/handle/health/loot/RNG digest `8fd4187ea125f783aa2db62a9b2ec2703cd96911b2e9ad3e1db1513833baba72` matches C#. Native allocation outcomes are 5,544 entity-only and 2,648 entity/container/coin cases. Successful logical imports are used; initial allocation failure remains separately checked by the existing fixed-species regression. The existing Goblin/Kobold/Giant Rat creation fixture and complete Release suite still pass.

This extends creation support, not AI/combat support or playable dungeon access. Random-item/special loot, species-0 initialization, explicit-group random-subtype filtering and complete spawn placement/registration remain to be connected. The next step can now use the recovered species selection and these creation paths against the full native population oracle.

## Connected creature population on levels 3 through 5

`DungeonCreaturePopulationBuilder.Populate` now connects native `1050:1dbc` attempt counts to the `1098:133a/12a6` spawn path: repeated mode-1 floor selection until outside original line of sight, weighted species/group selection, real template/health/coin-loot construction, original activation-bit RNG (including the group-byte-5 no-draw branch), first-position relocation/action time, map-object allocation/reuse, registry insertion and final RNG publication. Existing floor contents are retained. Successful logical allocation is modeled; other loot categories/species-0 initialization still reject through the creation boundary before any level is published.

`DungeonCreaturePopulationSelfTest` replays the expanded native fixture from `check_dungeon_creature_population_expanded.py`. All 24 original level-3/4/5 terrain/item/creature runs at difficulties 0..3 match: 261 creatures across 15 species, every data byte below `0x6000`, every retained heap record, registry/list growth, actor positions, activation flags, loot, object handles, allocation order and RNG. Additional-trap population remains skipped in these creature-stage fixtures. The original eight level-3 fixture is also retained as evidence; it is superseded by the expanded comparison.

The full Release self-test suite passes with existing gameplay and creation regressions. This is construction equivalence for the captured species/levels, not a claim of complete creature AI/combat or playable dungeon access. Next combine all population stages, recover remaining loot and species-0 initialization, and integrate the original loader, renderer and stair commands before exposing new levels.

## Combined population comparison

`DungeonPopulationCombinedSelfTest` now runs item, creature and additional-trap builders in original order from the actual native item-population entry state. `check_dungeon_population_combined.py` executes all three original population routines without skipping any, after real procedural terrain generation at levels 3/4/5 and difficulties 0..3. The comparison covers shared RNG consumption and interactions between existing item piles, actor occupancy and subsequent trap selection.

All 24 combined fixtures match: 261 creatures, 154 additional traps, every data byte below `0x6000`, all retained item/creature/loot/map-object records, registry growth, handles and final allocator position. The combined trap total differs from the creature-skipped trap fixtures because creature generation consumes RNG first. The full Release self-test suite passes. Logical allocation succeeds; original rendering, allocation pressure and full level-loader ownership are outside this comparison. Unrelated prior-world records are retained by the native fixture.

This proves the connected population stages at their native boundary, not a complete generator from an empty world. Next integrate geometry and population with original seed sampling, the in-progress flag lifetime and object-handle ownership, then connect loader/cache/stair/rendering behavior. Remaining loot/initialization, AI/combat and fixed quest rooms still prevent exposing full dungeon gameplay.

Seeded whole-constructor follow-up: `DungeonLevelBuilder` now runs geometry and all population stages while maintaining generation-flag lifetime and runtime object ownership. Twenty-four complete native constructor fixtures pass after bijective heap-ID normalization, including all published data and retained record bytes. This supersedes the earlier post-geometry-only boundary; actual clock conversion and loader/gameplay work remain separate. See `DUNGEON_GENERATION.md` for comparison details.

## Random-item loot for Gelatinous Glob

`EntityCreationRules.Create` now handles loot variants1–5 with the original `1068:07c2` random-item loop; the existing coin/rare paths handle variants6–11. The Glob's `1098:0e20` mode-0 creation fixture compares15 actual native calls at levels3..5, including generated kind/subtype, item record, logical allocation and final RNG state. `DungeonCreaturePopulationBuilder` supplies the same item factory used by dungeon item generation. Variant values outside0..11 remain guarded. The Level20 Hrungnir's carried item request (mode6, subtype10, kind5, level8) has a separate exact native factory case; its public level remains guarded. The Thief turn is connected, and the levels3..5 fixture reaches only the random categories selectable at those depths.

The recovered weighted-selection table contains no species0 entry at depths1..3 (generated areas3..5); species0 first becomes selectable at depth4, area6. Its mode-0 purse initializer matches12 original `1098:0e20` creations, including the four denomination records, two seeded amounts, freed temporary record, final handles and RNG. Its mode-1 turn matches10 native dispatcher traces; area6 remains guarded as required.

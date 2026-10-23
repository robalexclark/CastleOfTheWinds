# Reconstruction evidence — 2026-10-15

## Source identity

| Episode | Supplied file | SHA-256 | Resources | Segments | Icon images | Bitmaps |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| I | `../castwind/castle1/CASTLE1.EXE` | `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0` | 894 | 32 | 457 | 98 |
| II | `../castwind/castle2/CASTLE2.EXE` | `a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e` | 1090 | 28 | 561 | 123 |

These are Windows NE/MZ executables, not .NET or Win32 PE assemblies. Both NE headers occur at file offset 1024, and both entry points are segment 3, offset 26. Neither executable has been launched as a Windows application. The later native-code milestone below executes isolated instruction slices under emulation. Resource observations come from local binary parsing, not REA decompilation.

## REA result

REA 6.5.0 `open_binary` on the original CASTLE1.EXE returned:

```json
{"code":"target_unavailable","category":"unsupported_target","message":"Cannot open artifact: unsupported NE executable in MZ image.","retryable":false,"details":{"reason":"unsupported NE executable in MZ image","constraint":"file_format_rejected"}}
```

The refusal occurred before native-provider analysis. Session inspection found Hopper available, Ghidra unconfigured, and IDA unconfigured. Installing Ghidra alone would not establish NE support through REA's current front-end. The refusal is retained here as a tool-output transcription; the exported REA ledger does not record failed calls as successful analysis evidence.

REA unresolved question: `unk_f7dcb0d311bdf61154d9866985ca70e23d8f732b8a7f16e0176a4c12c930819b`.
Ledger mutation evidence: `ev_35b3732999189eae374eb9c90ed71de5e9eaf9e306331b85173e1a8c4259c7b6`.
This records an open investigation question, not evidence of recovered gameplay. The complete exported ledger is in `evidence/rea-session.json`.

## Recovered observations

- Both import KERNEL, GDI, USER and COMMDLG modules. Function ordinal resolution remains undone.
- Both have 31 callable NE entry records and 33 named records, including module/description records with ordinal zero. Exported handlers include DUNGEONWNDPROC, INVENTORYWNDPROC, CREATECHARDLGPROC, CASTSPELLDLGPROC, LEARNSPELLDLGPROC and CHURCHDLGPROC. A name establishes a handler entry, not its internal behavior.
- Each contains three standard menus and fourteen dialog templates. Menus are decoded; dialog templates remain opaque bytes.
- Original New Game is command 117. Other command IDs and menu hierarchy are in each manifest, with original accelerator markers preserved.
- Custom type 260 has 15 resources in episode I and 26 in episode II. Readable content strongly suggests story text. The leading `#` and other control semantics are not decoded.
- Custom type 261 contains two resources per episode whose headers resemble Windows metafiles. This is an inference; they remain raw.
- All resource and segment locations, lengths, flags and resource hashes are in `recovered/episode-*/manifest.json`. Segment `.relocations.bin` files include the original count word followed by relocation entries. No loader fixups have been applied.

The supplied `../castwind/castle1/CHANGES.DOC` documents version 1.1 behaviors, including difficulty affecting monster/trap counts, object/money availability, store prices and experience thresholds; distinct rest commands for health and mana; and levitation protecting against gravity traps but not magic traps. These are document observations, not execution proof or recovered formulas. Their applicability to both supplied executable revisions has not been established.

## Required work for a faithful port

1. Establish an NE-capable static-analysis route that preserves 16-bit segment addressing, movable entries, relocation chains and Windows imported-call semantics. Do not reinterpret the whole executable as flat x86 code and call the result a decompilation.
2. Decode NE import ordinals and relocation records; map handlers and command IDs into a call graph. Start at CREATECHARDLGPROC and DUNGEONWNDPROC. Translate only routines with established types, structures and semantics, with source coordinates recorded alongside each translated rule.
3. Recover player, map, monster, item and spell structures; RNG and generation; combat/magic/experience/time rules; inventory, shops, story progression and both episode endings. Infer nothing from graphics alone.
4. Decode original save/load routines and validate against original saves. Never write to supplied saves during experimentation.
5. Run the original in an isolated Windows 3.1-compatible runtime. Record character creation, movement, inventory, combat, spell casting, level transitions and save/reload. Compare both episodes against the C# implementation, controlling randomness where possible.
6. Build the game UI against those recovered models and original assets, then verify keyboard/mouse commands and rendering against the original.

Current coverage: resource/layout recovery and menus are implemented and checked. The first character-allocation rule has now been translated and compared against original instructions as described below. Full dialogs, cursors, help files, metafiles, remaining gameplay, saves and Windows runtime fidelity remain unresolved.


## Native-code milestone: direct Ghidra route established

Ghidra 12.1.4 successfully imported both original files with its New Executable loader and `x86:LE:16:Protected Mode:default` language/compiler configuration. Auto-analysis completed and the projects were saved under `analysis/projects`. Inventory identified 811 functions in episode I and 829 in episode II; these are analyzer-recognized functions, not a completeness guarantee. Instructions, provisional pseudocode and inventories are retained in `evidence/ghidra/episode-1`, `episode-2`, and `episode-1-dungeon`. Import logs retain warnings, including unresolved memory flows in unrelated routines and approximate win16 library export mappings. No pseudocode is treated as compilable original source.

REA still rejects NE: this progress uses Ghidra directly without modifying REA or its configuration. The earlier REA ledger remains an accurate historical record of that blocker; its broad gameplay question is not resolved by this one recovered rule.

### Recovered character-allocation rule

`Game/CharacterCreationRules.cs` implements the arithmetic in CREATECHARDLGPROC:

| Evidence | Episode I | Episode II |
| --- | --- | --- |
| Handler entry in Ghidra | `1030:14d2` | `1018:14e8` |
| NE code segment number | 7 | 4 |
| Default initialization block, end exclusive | `1505..1519` | `151b..152f` |
| Adjustment clipping block, end exclusive | `1ac6..1b15` | `1af0..1b3f` |
| DS offset of attribute array | `4cec` | `4df2` |
| DS offset of available points | `3d66` | `3d76` |

The fresh-allocation branch writes four bytes of 45 and gives 50 available points. The surrounding handler also has a path restoring previously retained attributes with zero available points; that whole dialog lifecycle is not translated. Resource 308 in episode I labels the attributes Strength, Intelligence, Constitution and Dexterity, in that order.

The adjustment rule limits an attribute to 20..72, spending at most the remaining points when increasing it and allowing the spare pool to grow to at most 100 when decreasing it. The applied delta is subtracted from spare points and added to the selected attribute, preserving their sum. The Windows handler maps scroll actions to +1, -1, +5, -5 or a thumb-position delta; those event/UI paths remain outside the translated method.

Validation executes the original initialization block and clipping arithmetic using Unicorn 2.1.4. Each episode's 1,075,953 input combinations (values 20..72, spare points 0..100, requests -100..100) matched the proposed rule. Both produced result SHA-256 `62fdadbeabd51a660d8cb231fd767ca4ef20212037796e0f9ee94238948507d3`. The C# regression checks the same digest, source identity and instruction bytes. See `allocation-oracle.json` and `allocation-oracle-episode-2.json` for exact slice identities, encoding and cases. C# additionally rejects invalid attribute/pool states and handles extreme integer requests without overflow; those are modern API safeguards, not claims about original invalid-input behavior.

This is controlled execution of small original instruction slices, not a replay of the full game. No Windows API behavior, dialog redraw, combat, map generation or save compatibility is established by these checks.

### Next trace already prepared

The dungeon handler (`1000:0b72` in episode I) routes WM_CHAR through `FUN_1038_0000` and then `FUN_1038_04a4`, and selected WM_KEYDOWN events through `FUN_1038_0328` into the same action handler. Those routines and their assembly are exported in `episode-1-dungeon`. These input routines, the adjacent-coordinate helper, boundary candidate handling and terrain predicate have now been translated and checked in the movement milestone below. The attribute-effect routine `FUN_1080_15a0` and its immediate callees are exported as a second starting point for initial player statistics; their inferred meanings have not yet been validated.

Reproduction commands and toolchain details: `analysis/README.md`.


## Movement and opening-map milestone

Implemented `Game/InputRules.cs`, `Game/MovementRules.cs`, `Game/TerrainRules.cs` and `Recovery/OpeningMapRecovery.cs`. The full movement dispatcher is still not translated: these methods cover the verified input/candidate/terrain portions only.

### Input and coordinate observations

- Normal `k,u,l,n,j,b,h,y` map to actions 1..8. Their uppercase versions select actions 43..50 and set both repeat words to 1. The Win16 navigation keys produce the same directions; Shift selects the running versions. Navigation input in normal mode writes repeat words to 0 or 1 even for an unrecognized key, while character input generally preserves them.
- Pending directional prompts change the action mapping. Enter returns the pending action, Esc produces cancel action 21, and `.` has mode-specific results. The decoder also has unusual low-byte arithmetic for unrecognized pending actions; the C# port preserves it rather than silently normalizing those states. The original raw pending/repeat/stair words are retained in `InputState`.
- Space/period, stairs, inventory, rest and other character commands return their original numeric action IDs. Their gameplay handlers are not thereby implemented. `(` and `)` additionally write the stair-modifier word; its downstream meaning is not fully established.
- The adjacent-coordinate helper accepts actions 1..8 and 43..50, applies one step, and otherwise leaves caller outputs unchanged. C# represents an unsupported action with `null`. Arithmetic retains original 16-bit wrapping. In standard screen coordinates, X is column and Y is row: up decrements Y. In episode I the player’s stored Y/X bytes are `DS:4d1c/4d1d`; map indexing is `(Y * 64 + X) * 3`. The map redraw assembly at `10a0:1326` confirms the coordinate-to-rectangle ordering; decompiler argument lists alone were not used to assign the axes.
- The movement caller clamps each coordinate independently at -1 or the relevant dimension. A diagonal candidate at an edge can therefore advance along the remaining axis. Any clamp clears the repeat word. C# validates positive dimensions and an in-bounds origin before calculating this candidate. Mouse-capture cleanup was disabled in the boundary oracle and is not ported.

### Terrain predicate

Episode I `1040:07e0` calls `10a0:21ce` and `10a0:228a`; episode II `1028:0804` calls `1088:224e` and `1088:230a`. Definition flags are read from **CS**, not DS: episode I segment 21 at `010e + type*4`, episode II segment 18 at `00f6 + type*4`. Pseudocode omits that distinction, so the assembly was checked.

The predicate normally returns definition bit 7. For tile types 103..118 in episode I and 103..128 in episode II, a nonzero resolved appearance plus a nonzero object index also permits entry. The resolved appearance is definition bits 0..5, except marker 48 reads a mutable per-type byte (`DS:4037+type` or `DS:411f+type`). `TerrainRules` receives these definition/state inputs explicitly. This predicate is downstream of the movement caller’s active-entity encounter check, so a `true` result alone never proves the player can safely move into a cell without an encounter.

### Independent comparisons

The following original-instruction comparisons succeeded. C# regression checks recompute the corresponding output digests and pin source instruction/data hashes.

| Rule | Episode I cases | Episode II cases | Retained evidence |
| --- | ---: | ---: | --- |
| Character decoder | 241,848 | 241,848 | `input-oracle-episode-*.json` |
| Navigation decoder | 90,480 | 90,480 | `input-oracle-episode-*.json` |
| Adjacent coordinate helper | 78,276 | 78,276 | `input-oracle-episode-*.json` |
| Candidate map boundaries | 313,632 | 313,632 | `boundaries-oracle-episode-*.json` |
| Terrain entry predicate | 91,392 | 99,072 | `terrain-oracle-episode-*.json` |

Input coverage includes every 16-bit character value in normal and both directional families; representative other modes/flags; and navigation modifier cases. Adjacent-coordinate coverage includes every 16-bit action ID and signed-coordinate edge values. Boundary coverage includes every cell in the tested map sizes 1, 2, 32 and 64 on each axis, all sixteen movement/run IDs, and two repeat-word states. Terrain coverage uses original definition flags through the observed special-range bounds, every mutable appearance byte, and object indices 0, 1 and 255. That bounded terrain search is not a claim that larger type IDs are invalid: the opening-map literal contains additional types.

The terrain oracle executes the original predicate and both original helpers, applying only the two relevant far-call segment relocations in **emulator memory**. Original and relocated operand bytes are recorded in each JSON fixture. Other input/coordinate blocks have no executed external calls. Navigation begins after GETKEYSTATE, with its sign result supplied; full Windows keyboard behavior is not tested. Neither executable file was modified.

### Original opening-map data

Episode-one level-table initializer `1050:0000` copies 792 bytes (22 records of 36 bytes) from code segment 11 offset `0063`. The initial record specifies 28 rows, 27 columns and start row/column 17/13. Loader `1050:0494` selects the type-zero constructor `10c0:0000` through `1050:0694`.

That constructor reads 1,792 terrain bytes from NE segment 25 offset `015a` at a 64-cell storage stride, writing each terrain byte into a three-byte cell and setting cell flags to 6. Its copy loop leaves the third byte unchanged. The isolated oracle starts that destination at zero; it does not claim that the loop itself clears object indices. The 37 trailing storage-padding bytes are loader-zero-filled, outside the 27-column visible crop. The C# reader exposes the original 756 visible base terrain bytes, not replacement geography.

The constructor then consumes thirteen 13-byte records at segment 25 offset `00b1`: row, column, three cell bytes and eight bytes copied into an allocated object. Recovery exposes the original record payloads with coordinates but does not allocate objects, assign indices or apply overlays. `opening-map-oracle.json` binds the original copy loop, visible terrain, metadata and raw object records by SHA-256.

The workbench links `/api/1/opening-map`; fresh exports include `episode-1/opening-map.json`. The endpoint and export are tested. No original sprite mapping, fog/visibility behavior or interactive level is claimed yet.

### Remaining work

This document began as a 2026-10-15 workbench snapshot; later runtime progress is tracked in [INTEGRATION_STATUS.md](INTEGRATION_STATUS.md) and fixture detail in [analysis/README.md](analysis/README.md). Episode I now connects captured public routes through generated levels3–6 and recorded fixed-level stairs up to level20. Episode II now has native-backed startup, import/save handling, and selected public routes through level two. The full campaigns are still incomplete: broad movement and encounter states, remaining creatures and item effects, most Episode II floor routes, natural save/reload persistence, all-seed reachability, original Windows interaction and pixel comparison remain unverified or guarded.


## Fixed objects and static graphics milestone

The episode-one constructor `10c0:0000` now has an original-instruction oracle including its thirteen object allocations. Allocator `1088:0000` scans slots 1..255 for the first zero entry; zero signals exhaustion. The fresh scene uses slots 1..13, applies each three-byte cell overlay and retains each eight-byte object state. `Game/MapObjectAllocation.cs` translates the index scan; `Recovery/OpeningSceneRecovery.cs` constructs the visible scene. Win16 movable-memory handles and allocation failure are not emulated in C#.

`analysis/check_objects.py` executes the native constructor and allocator with bounded memory-copy/allocation shims. Constructor cells and object states match C# hashes; 1,280 separate occupancy patterns match the native slot scan. The constructor harness requires DS=SS for its near stack pointers. The memory snapshot and oracle JSON retain the exact inputs, source identities and shim boundaries.

`Recovery/SceneGraphicsRecovery.cs` reproduces renderer `10a0:08c4` decisions for the fixed opening scene: original tile definitions, brushes, icon-group selection and multi-cell building bitmaps. Startup `1008:04ca` establishes the olive/green solid brushes and bitmap-180 pattern. Dynamic appearances come from `10a0:212a`; icon selection follows `10a0:1282/12ea`. Only the original 32×32, four-bit icon variants are selected here. Unsupported procedural or state-dependent paths fail explicitly instead of receiving invented graphics.

`analysis/check_scene_graphics.py` executes the original loader, renderer and icon-selection code against the saved constructor memory. Its GDI/resource shims record drawing decisions rather than running Windows GDI. All 704 ordered operations match C# SHA-256 `e4a773f719cd6700fa80b4167dc916f1bb423918f2abba68741b9b502e6a7dc9`; source ranges, shims and operation encoding are retained in `scene-graphics-oracle-episode-1.json`.

The workbench now links `/opening-scene.html` and `/api/1/opening-scene`; fresh exports include `episode-1/opening-scene.json`. HTTP checks decoded all twelve referenced assets and verified the operation digest. An independent Pillow render is retained as `evidence/ghidra/opening-scene-preview.png`. This is a static full-map view with no player, story, live visibility or gameplay actions. The browser automation backend was unavailable; browser rendering and pixel equivalence with original Windows GDI remain unverified. Neither original executable was modified.


## Movement entry: doors and occupant routing

`Game/MovementEntryRules.cs` translates episode-one dispatcher `1040:019e..020a`, after boundary handling and before the terrain predicate or encounter body. It returns the changed terrain byte, repeat word, extra raw cost, redraw request and next route. It does not mutate scene storage or execute those effects.

- With repeat zero, terrain 16 becomes 17, preserving the cell flag and object-index bytes. The native code requests redraw `(1,x,y)` and assigns 50 to its initially-zero local cost accumulator.
- This happens **before** the occupant check. A destination can therefore open and then route to an encounter.
- An object index alone does not establish an active encounter. The dispatcher dereferences its object-table handle and tests the object's first word. An absent object or zero first word continues to the terrain predicate.
- A nonzero first word with repeat zero routes to `1040:125a`. With nonzero repeat it clears repeat and returns before that encounter routine. The run branch does not open terrain 16.

The new `analysis/check_movement_entry.py` oracle pins segment 9 bytes `019e..020a`, executes the original branches and skips only redraw at `01d0`, verifying and removing its six argument bytes. It stops at the terrain call boundary (`0276`), encounter boundary (`020a`) or dispatcher exit (`03b5`). All 9,216 combinations of 256 terrain values, three cell flags, three repeat values and absent/inactive/two active object states match the C# output digest `b5a4f4a8aed40872246b3a302048b6bcee694ea11876947c2bf7cdee1e3978fd`. Source hash, encoding, ordering and shim limits are in `evidence/ghidra/movement-entry-oracle-episode-1.json`.

The 50 is a raw dispatcher accumulator value, not yet interpreted as elapsed game time: the final path passes it through `1058:10fc`, `1058:10b8` and `1058:0bb0`. Ordinary movement later adds another 50. Those conversions and encounter effects remain unresolved in this isolated helper analysis. Episode II equivalence is not claimed for this rule. Later captured movement routes are documented in `INTEGRATION_STATUS.md`; they do not establish general dispatcher coverage.

Next trace coordinates: running checks `1040:027f..02e2`, position commit through `1040:0444`, encounter entry `1040:125a`, and final cost processing `1040:0397`. Encounter entry accesses a larger locked entity structure and calls additional routines; its field meanings and effects need independent validation before translation.


## Running gates and raw cost scaling

`Game/RunningRules.cs` now translates `1040:027f..02e2` and the interest helper `1040:03c2`. This begins only after terrain entry succeeds. It distinguishes cancelling the candidate step from allowing the step while clearing repeat:

- Repeat zero bypasses running checks.
- Category 11 without destination flag `0x10` cancels the step. With raw mode `DS:0332` zero, entering flag `0x20` from a cell without that flag also cancels it.
- If raw option `DS:00b2` is nonzero, the interest helper may clear repeat **without cancelling this step**. Interest includes a nonzero category (except terrain 34/61 with flag `0x10`), a nonzero object second word, or leaving origin flag `0x20` for a cell without it. These raw field meanings are not inferred from graphics.

The native oracle executes both original routines and category helper `10a0:2210`, with just two far-call segment relocations in memory. It uses original category bytes at CS `010f + terrain*4` for terrain 0..131. All 63,360 combinations match SHA-256 `afdc178ecaad5c2cb0a19fa83154fc9e4180ccf909a5613973fab4a284d8eb2d`. Exact ordering, ranges and relocation bytes are in `running-oracle-episode-1.json`. Larger terrain types and episode two are not covered.

`Game/ActionCostRules.cs` now translates the arithmetic of `1058:10b8` and `1058:10fc`. The first computes `cost * DS:4d16 / DS:4d14`; the second computes `cost * DS:4d18 / 100`. Multiplication wraps to unsigned 32 bits, division is unsigned, and a zero full quotient becomes one. Otherwise the function returns only the low 16 bits, which can be zero even for a nonzero full quotient. C# rejects divisor zero; the original divides by zero. No speed/statistic label has been assigned to these source fields.

`check_cost.py` executes both original scaler bodies and original multiply/divide helpers `1010:0b0a/0bb8`, without arithmetic mocks. Four memory-only far-call relocations connect them. All 9,100 cases match SHA-256 `532ca47c7e33be0d849bef0b0dc1715442fdbed19f9e2dad9d1fd2d7a1a07525`, including zero factors, overflow and low-word truncation. Full evidence is in `cost-oracle-episode-1.json`.

The position-commit trace is exported in `episode-1-position-time`: `1040:0444` saves the prior player position, may invoke `1040:056c` to adjust the view when crossing flag `0x20`, writes the new position and adjusts scroll state. `056c` scans cell flags along both axes; it has not been translated. The downstream scheduler `1058:0bb0` advances a multiword clock and calls entity/event routines. Its larger state changes remain unresolved. The static preview therefore remains static; these methods are tested core rules, not a complete playable loop. Neither supplied executable was modified.


## Position and viewport milestone

`Game/PositionRules.cs` now translates episode-one position update `1040:0444` and its complete region-scan helper `1040:056c`. This supersedes the earlier note that the helper was untranslated. The C# API returns the current and previous positions, resulting view, and ordered scrollbar requests; it does not issue Windows calls or redraw the map. Caller-side collision/encounter checks must have completed before this method is used.

Assembly establishes that the previous Y/X bytes at `DS:4d1e/4d1f` are saved and new Y/X bytes at `4d1c/4d1d` are written **before** the optional region scan. With raw option `DS:00b4` nonzero, a destination flag `0x20` triggers scanning if the force argument is nonzero or the origin lacks that flag. The helper scans from the destination along both axes until the flag clears or a map boundary is reached; the resulting bounds influence the viewport. No room or visibility meaning is assigned to that flag.

After the scan, each axis is recentered if the new player coordinate lies beyond its margin. The horizontal scrollbar request precedes the vertical one. The translation preserves the helper's mix of unsigned comparisons and signed clipping using explicit 16-bit conversions. Modern API guards require valid positions, map dimensions 1..64, bounded view spans/offsets, margins up to half the span, centers within the span, and a 64-cell-stride flag array. These guards are not claims about invalid original state.

`analysis/check_position.py` executes the original position body and original scan helper. Only the two SETSCROLLPOS calls at `0505/055a` are logged and skipped, removing their eight argument bytes and checking redraw/window arguments. No native game-logic call is replaced. It checks exit and stack balance and retains a fixed-seed generator covering 12,000 map/view/position/option cases with blank, full, divided and scattered flag patterns. All four position bytes, four view bounds, and all 14,780 ordered scrollbar requests match C# SHA-256 `aa738a45c6194a4c040214789bff9eaa6c07ffe9eda7f73dcdad2c0ab9980966`. Source ranges, generator and encoding are retained in `position-oracle-episode-1.json`. C# also checks rejection of out-of-bounds positions, invalid view spans and short flag arrays.

The turn-scheduler trace `1058:0bb0` remains partially understood, not translated. Assembly and provisional pseudocode show a 32-bit clock at `DS:3cfa/3cfc`, an entity-list handle at `4eba`, calls to the entity handler `1090:07a4`, and a proximity scan at `1058:0ff6`. Handler result bits affect the loop and whether it reloads the entity list. Subsequent code cascades byte counters and invokes periodic routines, so advancing the clock alone would omit gameplay effects. These are static trace observations, not validated scheduler behavior. Next work should recover the entity structure and these handler/periodic effects with original-instruction oracles before integrating interactive movement. The preview remains static; episode two and original Windows rendering are outside this milestone.


## Proximity and periodic entity-word helpers

`Game/EntityPeriodicRules.cs` now translates two episode-one scheduler callees with raw field names, without assigning health/AI meanings:

- `1058:0ff6` scans the square from player minus radius through player plus radius, clipped to the map. The player cell and diagonal cells are included. A cell contributes only when its object index is nonzero and the referenced object's first word is nonzero. The routine reads no terrain or cell-visibility flags; this helper alone does not implement line of sight or an encounter.
- `1058:0fa0` visits entries in the entity list. It compares signed words at entity offsets 2 and 4 and increments offset 2 by one when it is smaller. An absent list does nothing. Duplicate entries revisit the same entity and can increment it repeatedly, up to the comparison limit; the C# method preserves entry order and aliases rather than deduplicating them. Its index validation happens before mutation to prevent partial updates on malformed modern API input.

`analysis/check_periodic.py` executes both original bodies with no API shims, far-call patches or substituted game routines. It initializes the original movable-handle pointer chains and uses a fixed-seed generator. The proximity oracle covers 8,192 valid maps/positions/radii with empty, scattered, row and column object patterns, including inactive object words. Its output digest is `44535d833f605011de0f6446500e36e8f70bdf19523114dbeb0df837330ef6f2`. The periodic oracle covers 4,096 eight-entity states, signed boundary words, duplicate entries, empty lists and absent lists; its digest is `d3b67ee526cfb5df64ff53b81afdcc8fb9b22bfcc5552414b954aa9b30dfb863`. C# recomputes both independent digests and checks invalid inputs without partial mutation. Source slice identities, encodings and generator order are in `periodic-oracle-episode-1.json`.

Proximity API validation bounds maps and tested radii to 1..64 and 0..64 respectively, uses the original 64-cell storage stride and requires a 256-word object table. Larger original radii and episode two remain unverified. The periodic update is now recovered, but its scheduler cadence and full entity/statistic meanings are not yet established.

Further entity-handler analysis is retained in `episode-1-entity-handlers`. Static dispatcher `1090:07a4` selects handlers from entity byte offset 1, with special cases 0,17,36,54,55,74 and a default path `1090:0874`. The default path reads entity time words at offsets 14/16, position bytes 22/23 and flag bytes 10/11, calls distance/visibility routines, and can invoke movement or attack routines. Those are static observations, not a translated or execution-verified AI model. The main scheduler and all handler side effects remain the next integration dependency; interactive movement stays disabled.


## Entity action selection and arithmetic

`Game/EntityDecisionRules.cs` translates the per-action branch `1090:09ab..0a7b`, after activation, visibility, distance and scheduling checks have already supplied their inputs. It returns the selected native routine, the flags byte after any inline change, whether a random result was requested, and whether the inline wait synchronizes the entity clock. It does not run the selected routine. Unknown routine meanings retain their original offsets in the enum.

The branch prioritizes flags in byte offset 10: bit `0x20` within the bit-2 family selects random stepping; absent bit 4 selects inline wait; bit `0x10` selects hold. Other branches choose pursuit of the player or the stored position, or routines `17c6/1e62`. The pursuit labels are established by wrappers `1564/1590` passing player or stored coordinates to `15d4`; they are not claims that complete pursuit is implemented. At distance one, flag `0x04` in byte offset 11 selects a scaled delay and clears that flag before the scaler call. Other adjacent cases select `1fd8`; its body remains outside this translated selector. Inline wait writes the current global clock into entity words 14/16.

`analysis/check_entity_decision.py` executes every branch for all 256 flag-10 bytes and combinations of flag-11 bit 4, distances 0/1/2, visibility/capability inputs, remembered-position sentinel, marker byte, origin cell flag and random result. The RNG call is supplied with 0 or 1 after checking its argument 2; the RNG algorithm is not executed. The oracle stops before each chosen action body or delay-scaler call. All 98,304 choices, random-call counts, inline flag changes and inline clock writes match SHA-256 `55b01183d8cafa67cc43d6429f0b66574f0443839622811678b93aeed979b05c`. `entity-decision-oracle-episode-1.json` retains the source slice, result encoding, route coverage and limits.

Two actual arithmetic dependencies are translated separately:

- `MovementRules.GetDistance` implements `1058:1178`, the signed maximum of wrapped 16-bit absolute coordinate differences. Within normal map coordinates this is square-grid distance. It deliberately preserves the original `-32768` absolute-value overflow instead of substituting modern unbounded arithmetic.
- `ActionCostRules.ScaleEntity` implements `1058:1140`: multiply a raw 16-bit cost by entity byte offset 7, discard the product's high word, divide by entity byte offset 6 and replace a zero quotient with one. This differs from the player scalers' 32-bit product. C# rejects divisor zero.

`analysis/check_entity_math.py` executes both original arithmetic bodies without calls or patches. The 8,192 distance cases include all combinations of eight signed coordinate boundaries and 4,096 deterministic full-word cases; digest `6e97f93c6fa9689e526b0f7bdec66f5f127b8849a227744ed73a19c9cc496603`. The 3,870 entity-cost cases include multiply truncation and zero factors; digest `fc78916e146f15910cefd34ff50613c7b91eb9c876cd4e65efca4fcf60723138`. C# checks both independent digests, source ranges and divisor rejection.

Further native traces are retained in `episode-1-entity-actions`. Movement candidate validation (`1b1a`), movement commit (`18fe/15d4`), attack effects (`2044`), visibility, RNG, activation and the complete scheduler are still required before the selector can become live AI. No original action-body effect or combat result is claimed by these selector checks. The preview remains static and episode-two equivalence is unverified.


## Entity entry, pursuit, door action and adjacent sequencing

`Game/EntityMovementRules.cs` now implements the episode-one entity-entry predicate `1090:1b1a`. It rejects adjacent outer bounds, the player's cell and active occupants. Unlike the player predicate, it tests the species trait word at CS `00c9 + type*18`: terrain 16 accepts any bit in mask 6, terrain 25 accepts bit 64, and terrain 0/9/38..41/65..68/93..96 can accept bit 32 subject to origin terrain or movement mode. The remaining cases fall through to terrain definition bit 7. The modern API also rejects candidates farther outside the map; native tests cover the adjacent outer boundary only.

`check_entity_entry.py` executes the original predicate, original trait helper `2c0c` and original terrain helper `10a0:228a`. One far-call segment operand is relocated in memory. Species-zero trait data is supplied as all 16 combinations of relevant bits; actual species assignments are not inferred. All 50,688 terrain/trait/mode/origin/occupant cases and five boundary/player cases match C#. Result digest: `46d470667b06c0618c43fbbebd2f4ef0ee8d01205bb887ac8844148f5a99b14a`. Source ranges, definition bytes and the patch are retained in `entity-entry-oracle-episode-1.json`.

`EntityMovementRules.ChooseStep` implements pursuit candidate ordering from `1090:15d4`. It tries the direct diagonal, vertical and horizontal candidates when applicable, then fixed diagonal fallbacks. Repeated coordinates are intentional and are not deduplicated. A supplied entry predicate decides each candidate. Success selects the commit destination; total failure clears the remembered-Y byte to 255 and requests a delay. It does not execute relocation or charge that delay. `check_pursuit.py` executes the native candidate generator with controlled entry-check answers, stopping before commit or the failure cost call. All 10,368 response-mask cases match selected position, complete candidate trace and failure sentinel; digest `04e6d7667177c19183ad05602a443c86faf6de8ecb2e3aec7a0718582978b890`. This is the original local stepping strategy, not a new pathfinding algorithm.

The closed-door branch of commit `1090:18fe` is translated as `ChangeClosedDoor`. Trait bit 2 changes terrain 16 to 17; without it the result is terrain 42. It preserves cell flags and object index, requests redraw, charges scaled entity cost 50 with 32-bit clock wrapping, and leaves entity position unchanged. When supplied visibility is true, it selects original message ID `033e` or `033f`. `check_entity_door.py` executes the original branch plus original trait/cost helpers, logging redraw/message calls and supplying visibility. All 864 cases match digest `9242ce56c52af0dffa68c75f3c0e254e3a1c3e9342369627ef3b649e508f5fdd`. Visibility computation and Windows drawing remain unverified.

`EntityDecisionRules.NextAdjacentAction` translates the byte-index cycling and last-action marker in `1090:1fd8`. The original increments the current index before use, resets it only when equal to the entry count, and preserves byte wrapping even for unusual count/index states. Repeat is cleared even when action count is zero. The method accepts fresh current entity bytes for each action rather than assuming previous action effects cannot change them. `check_adjacent_sequence.py` logs and skips the action call after validating its computed entry address. Across 5,120 states, all 652,800 selections, final indices and last markers match digest `ca971bdba10d5721f39b2be7ba6287466fb09cdd7d262598f1db73a7dc56b288`. This fixture uses no-op action effects and disables mouse capture. It does not validate `2044` hit/damage behavior or mutation caused by real actions.

The ordinary movement-commit path still needs recovery: it clears the old map-object header, merges/reuses/allocates destination object records, updates position/direction and charges time. Those object-lifecycle effects cannot be replaced with a coordinate assignment. Native exports are in `episode-1-entity-movement`; the remaining commit path, hit/damage routines, RNG, visibility and scheduler integration remain outstanding. All new checks are episode one only. The static preview has not been connected to incomplete live gameplay.


## Ordinary entity relocation milestone

`Game/EntityRelocationRules.cs` now translates the non-door branch of episode-one `1090:18fe`. This supersedes the earlier unresolved note about logical map-object relocation. It updates the cell's object slot, the entity reference within the eight-byte record, entity coordinates, direction and clock. It does not reproduce Win16 heap handles or destruction of linked contents.

`MapObjectRecord` represents the eight original bytes plus a resolved nested contents-count word. The discardability test is the original `1088:1a2a`: entity reference zero, flags byte 5 masked with `fc` zero, flags byte 4 masked with `7f` zero, word 6 zero, and either no contents reference or zero nested word at offset `24`. Ignored flag bits and an empty contents reference are preserved when a record is reused.

The commit clears the old record's entity reference first. If that record becomes discardable, the old cell's index is cleared. With an existing destination record, the old discardable slot is released and the destination record's entity word is overwritten, preserving its other bytes. With no destination record, a discardable old record is reused; otherwise the allocator's first free slot is used. Retained old contents keep their old slot and cell index after the entity reference is cleared. Spawning has no origin record and sets direction to 255. Ordinary direction comes from the original 49-byte table at CS `0627`, using clipped coordinate differences. Successful commit adds scaled entity cost 50 to the 32-bit entity clock.

Slot exhaustion has an observable partial-update behavior: if the old record was retained, its entity reference has already been cleared when allocation returns zero. The entity's coordinates, direction and clock remain unchanged. C# preserves that native behavior for valid state. Modern API errors (invalid positions, same-cell movement, array sizes, missing origin records, active destination records, aliased slots or zero cost divisor) are checked before mutation. The tested contract requires distinct cells and inactive destinations; broader original callers remain outside this milestone.

`analysis/check_entity_relocation.py` executes the original commit body, original discardability helper, allocator scan/cache, direction lookup and entity-cost helper. Locks/unlocks use logical host shims. The destructor boundary clears the slot and record; it does not execute linked-list destruction or Windows heap management. The allocator has a cached zeroed eight-byte block, so actual heap allocation failure is not tested; full slot tables are tested. Exact emulator-only call relocations are retained in `entity-relocation-oracle-episode-1.json`.

All 3,456 cases match C# digest `cb5b67f2f54a6a68dbb302eb6f42dfc42d0906625730920cbe37e1bf1ddd899c`, including 360 exhausted-slot cases. The digest covers success/failure, coordinates, direction, clock, origin/destination indices, released index, and occupied/raw state of every logical slot 1..255. Cases include absent/empty/retained origins, ignored flags, linked empty/nonempty contents, existing destination records, full tables, clock wrapping and four destinations. C# additionally checks invalid input leaves origin state intact.

This completes the tested logical relocation rule, not a live entity simulation. The movement wrappers still need integration with activation, visibility, RNG, action effects and the scheduler. Hit/damage effects (`1090:2044` and its callees), linked-object resource disposal, episode-two parity and original Windows execution remain unresolved. The preview remains static.


## Seeded RNG, hit check and ordinary damage arithmetic

`Game/OriginalRandomRules.cs` now implements episode-one `1058:0314`: advance the 32-bit state as `state * 69069 + 1` modulo `2^32`, then return the high 16 bits of `(newState >> 16) * bound`. A bound of zero still advances state and returns zero. This recovers deterministic generation from a supplied state, not acquisition of the original initial seed. `check_hit.py` executes the native generator and native multiply helper for all 65,536 bounds at eight boundary states. All 524,288 results and resulting states match C# digest `6009d32bbdc6e3ac2c44c6366cd061e7fa5b9ccd1d5df32bb2f7a57528fce9db`.

`CombatRules.CheckHit` translates `1090:21b4`. A nonzero high nibble in attack byte 2 returns hit without advancing RNG. Otherwise it forms the wrapped signed 16-bit value `speciesWord * 10 - signedByte(DS:4d28) - word(DS:4d0e) + 265`, squares it and divides by 1000 using the original unsigned arithmetic helpers. It adds the low word of `(DS:4c60 - 1) * DS:00a4` and preserves the original low-word threshold and high-word sign check. A native RNG(100) result below that threshold hits. No modern percentage clamp is added. Raw player/species meanings remain provisional beyond their source coordinates.

The same oracle executes the complete hit branch and actual RNG/multiply/divide helpers; it supplies no random results and calls no Windows APIs. Species-zero CS word `00bd` is supplied as input. All 32,256 hit results, RNG-call counts and final states match digest `d41de4f0561f477e95ec05c1e40f665912089d67c7ebadc9bf567d86906055fe`. Exact source slices, emulator-only call relocations, ordering and limits are in `hit-oracle-episode-1.json`.

`CombatRules.RollOrdinaryDamage` translates only `1090:2297..231d`, after classification/immunity checks. Packed dice count is attack byte 0 shifted right once; sides are byte 3's high nibble. Damage begins at the count and adds that many native RNG(sides) results. Thus sides zero still consumes one RNG step per die. If the supplied attack-to-resistance mapping exists and its signed resistance word is nonzero, positive resistance arithmetic-shifts right and selects message `0159`; negative resistance shifts left with 16-bit truncation and selects message `0316`. Shift counts preserve the original low-five-bit CPU semantics. Mapping and immunity selection are not inferred by this method.

`check_damage_roll.py` executes that native dice/shift branch with actual RNG and multiplication, supplying either an absent mapping or mapping index zero. All 6,240 results, messages and final RNG states match digest `8d7453e39d20d1b144e58bab0948bfe43f9ed831b5c0671385afd71dd8443eae`. Counts include zero and 127; sides cover 0..15; resistance tests include signed and shift-mask boundaries. Modern API guards reject counts above 127 or sides above 15. Source identities and relocation bytes are in `damage-roll-oracle-episode-1.json`.

`CombatRules.ApplyHealthDamage` implements `1090:268a`: subtract the signed damage word from `DS:4cfc` with 16-bit wrapping, request phase 4 when the signed result is nonpositive, and always request the status refresh. It returns these effects rather than performing a game-over transition or writing text. `check_health_damage.py` executes the native branch, logging/checking/skipping phase, formatter and refresh calls. All 393,216 combinations of every signed health word with six damage boundaries match digest `100d470364d8f0c14bd69d6ac7b8f62c506a12e4bab6c3ff440ed037102fda7b`. Extreme/negative test states are arithmetic coverage, not reachable-gameplay claims.

All new C# checks pass alongside the earlier suite. This milestone provides the verified arithmetic pieces of an ordinary attack. Initial seed acquisition, attack classification/immunity mappings, special damage/status effects, messages, complete death handling, combat orchestration and scheduler integration remain outstanding. The static preview is not yet playable and episode-two parity is unverified. Native combat exports are in `episode-1-combat`.


## Attack classification, resistance mapping and immunity

`Recovery/CombatDataRecovery.cs` now reads the original 37 signed mapping entries from episode-one code segment 19 at `0073..00bd`. Each is -1 (unmapped) or an index 0..10 into resistance words at `DS:4918`. The reader pins the supplied episode-one executable and rejects episode two. The mapping is recovered data, not an invented assignment of elemental/effect names.

`Game/AttackClassificationRules.cs` translates both native helpers and the `1090:224c` routing prefix. `2764` selects a dedicated branch for types 5..12, 14..19, 33 and 35; other values use its ordinary/default result. `2710` blocks types 5..7 or 15..18 only when the mapped signed resistance is positive. Negative resistance does not confer immunity. The routing prefix checks immunity first and selects original message `0159` on that route. Otherwise an even attack byte 0 plus the ordinary classifier selects dice damage; all remaining cases select special dispatch. The low bit of attack byte 1 is ignored when extracting its type.

These are the checks inside the damage resolver. The enclosing attack routine still performs its hit check before invoking this resolver; the new method does not reorder the whole combat sequence. It returns the resolved resistance along with its route so callers can pass the original mapping result to ordinary damage scaling.

`analysis/check_attack_classification.py` executes the original classifier, immunity helper and routing prefix with the actual mapping table, no substituted calls and no emulator patches. It checks all 65,536 classifier inputs, all 65,536 signed resistance values for each type 0..36 (2,424,832 immunity cases), and 94,720 routing cases including both low-bit variants of the kind byte and every attack-byte-0 value. The three C# digests match native output: classifier `1a2bc9b529e183c1244eb39ab50cbc299efc6290c1ae0551a5f229c859264090`, immunity `49ad75c867cd55c4d871b18958fbf68c0df7cdaeab3080b995dbc2b5d0a950a3`, routing `5c0ee96c7ac3022cdfd71795ad58bf900df35d1f659a87c9c6ba13687ca8be96`. Source slices, mapping digest and encodings are retained in `attack-classification-oracle-episode-1.json`. The mapped API rejects larger packed types instead of interpreting bytes beyond the established table. C# also rejects malformed mapping indices/sizes.

Static special-effect traces: types 5/6/7 pass their high-nibble magnitude and operation 1/2/3 to `1080:03e0` using state pointer `0504`; type 27 passes an entity word with pointer `0506`. These timed-effect operations remain untranslated. Type 33 writes `DS:032c=57` and `DS:032e=600`. These are separate from the directional input pending-action word at `DS:032a`. The main action dispatcher later selects the queued action, and action 57 clears `032e`, brackets a call to `1058:0bb0(0, savedValue)` with `DS:4944=1/0`. That is static trace evidence of a scheduler dependency, not proof of an effect name, wall-clock duration or a verified complete special attack.

Special-effect execution, timed-effect expiration, resistance-stat meanings, ordinary-attack orchestration and scheduler integration remain outstanding. No special effect has been silently treated as ordinary damage or as a no-op. The preview remains static; original Windows execution and episode-two equivalence are still unverified.


## Timed-effect queues and type-32 integration

`Game/TimedEffectRules.cs` now translates logical insertion `1080:03e0` and ticking/expiration `1080:0618`. A record has five raw 16-bit words: remaining ticks, effect type, parameter and two extra arguments. New records are inserted before the first existing record whose remaining duration is greater than or equal to theirs. Equal-duration insertions therefore precede older entries; records are not merged or deduplicated. Original storage starts with capacity one and grows by four; C# uses standard `List` storage rather than reproducing Win16 capacities/handles.

On each positive signed step, the original calls `1080:070a(0,0,arg0,arg1,parameter,type)` before decrementing that record's duration. A decrement to zero removes the record and compacts the list without skipping the shifted next record. Removing the final record releases the logical list and ends processing. Zero/negative steps do not invoke effects. An initial duration of zero wraps to 65,535 after its first invocation and remains present. The queue is not resorted after this wrap. The C# callback runs inline in the same order; its current contract permits game-state changes but excludes modifications to the queue itself. Queue-changing callbacks remain unverified.

`analysis/check_timed_effects.py` executes the original insertion and tick bodies with successful logical heap/reallocation, lock/unlock and overlap-safe memmove shims. Effect calls are logged rather than executed in this first oracle. Source ranges and encoding are in `timed-effects-oracle-episode-1.json`. All 4,096 insertion cases match digest `659ff8b8a57b6b27a667592299f5e69f259417e78293ebcca8ffec1ee59e54ae`; all 4,096 tick/compaction/release/callback traces match `aea7330d385929d55f6246faa24e311a6a83b7addc3bd77dda1b33319b901e90`. Inputs include duplicate, zero and high unsigned durations, empty/absent lists and negative/zero/positive steps. Actual heap failures and Win16 ownership are not tested.

A second oracle now executes a real effect body through the queue. `CombatRules.ApplyTimedDamage32` implements `1080:070a` type 32: check immunity for attack type 5 (the actual mapping points to resistance word 8); if not immune, apply the record's raw parameter as the signed damage word. Positive resistance suppresses this effect entirely; otherwise health subtraction, death requests and status refresh follow the existing verified health rule. This does not assign an elemental or status name to type 32.

`analysis/check_timed_damage.py` runs the original queue, original effect dispatcher/type-32 body, original immunity helper and original health subtraction together. Only logical memory operations and death/text/status boundaries are shimmed. It verifies original message-source argument `027d` at the death-formatting boundary. All 4,096 integration cases match C# digest `c0063fd8496f185ef73e4c9226b48b3f26e56de60f446f44870b9754d06c9191`, covering remaining record bytes, release/presence, health, handler count and phase/status requests. Exact relocations, source identities and generator are in `timed-damage-oracle-episode-1.json`.

The broader effect dispatcher still has many unresolved branches: attributes, resistance counters, restoration, entity changes and transitions. Timed list insertion/expiry and type-32 damage are verified; remaining effect bodies, callbacks altering queues, main-scheduler cadence, complete death handling, original Windows behavior and episode-two parity are not. The static preview remains disconnected from incomplete live gameplay. Native exports are in `episode-1-timed-effects`.


## Resistance updates and the separate expiration queue

`Game/ResistanceEffectRules.cs` now translates raw resistance/effect-word updates in `1080:146c` and 19 selected branches in `1080:070a`. Signed addition wraps to 16 bits. Reverse mode negates the raw parameter with the same wrapping. Supported types map to indices 0..10,11,14..20; type 101 clears index 14 using its current value regardless of the supplied parameter/reverse flag. Type 73 additionally requests map invalidation. Other effect types fail explicitly instead of being treated as no-ops.

The helper returns original message IDs/formatter fields rather than inventing display strings. Indices 0..6 select state/change phrases; the sign test uses the **low signed word** of `current * delta`, preserving multiplication overflow. Indices 11/12/13/21 select simple gain/loss messages at specific zero transitions. The original 15 message-table words at CS `1581..159f` are now read by `CombatDataRecovery.ReadResistanceMessages`, pinned to episode one.

`analysis/check_resistance_effects.py` executes the original helper and selected dispatcher branches, logging only formatter/display/invalidation calls and checking their arguments. No game-logic call is replaced and no code is patched. All 2,816 helper cases match digest `7040b8e3e30cd8827e7cc996f9e17aaee47d53d5d59d1390409815abde96cb9a`; all 4,560 dispatcher/reverse cases match `c9b75eb184edea4e523d8b3e45d539aa34e36f4189c35e35a650cb3761b8831e`. Tests cover signed boundaries, negative/zero/positive adjustments, nonzero reverse words, clearing, message fields and all 22 resulting state words. Native UI strings are not rendered. Evidence is retained in `resistance-effects-oracle-episode-1.json`.

The investigation also distinguishes two native timing mechanisms. `03e0/0618`, recovered earlier, invoke periodic effects on every positive signed step. `0000/02e4/0332` instead maintain a current record and pending records whose durations are **relative delays**. These structures share a five-word record layout but require different algorithms. `Game/ExpiringEffectRules.cs` now translates the latter logical insertion and expiry behavior, reusing `TimedEffect` only as its raw record shape.

Expiration insertion can swap an earlier new event into the current record, then inserts the displaced/new event into pending delays, subtracting preceding delays and adjusting the following delay. Equal current durations retain the existing current record; equal pending delays insert before the existing pending record. Advancing uses an unsigned elapsed word, can expire several records and flush zero-delay ties, and carries unused elapsed time to the next current delay. A current duration of zero is an inactive sentinel: it does not behave like the periodic list's zero-to-65,535 wrapping. Removing the final pending record releases pending storage while leaving the loaded current record active if its delay is positive.

The expiry callback is exactly `070a(1,0,arg0,arg1,parameter,type)`. Its second argument is zero, so expiry does **not** automatically select the dispatcher's reverse mode. Actual reversal can be encoded by the queued record/caller; those creation call sites still need tracing before assigning full buff/debuff semantics. Both C# timing APIs currently exclude callbacks that modify their current/queue storage; that limit is explicit in code.

`analysis/check_delta_effects.py` executes original relative-delay insertion, elapsed-time processing and dequeue helper with successful logical heap/memmove/free shims and logged effect callbacks. All 4,096 insertions match digest `85477e3de5275846b6ef1df342cea32be3e0addc37824192edbe5ae30f3672ff`; all 4,096 expiry traces match `042e3f14956d593b2592f9074126a7d3037d79bb054858e74681c4206fd724d6`. The comparison includes the current record, every pending record, presence/release and ordered callbacks. Sources, encodings and generators are in `delta-effects-oracle-episode-1.json`; native exports are in `episode-1-effect-expiry`. Inputs include raw boundary states and do not establish that every generated state is reachable in gameplay.

All new checks pass alongside the existing suite. Main-scheduler cadence/integration, attribute-effect bodies, actual expiration-record creation semantics, queue-changing callbacks, heap failure, complete UI/death effects, original Windows behavior and episode-two parity remain outstanding. The preview remains static.

## Attribute components and derived statistics

`Game/AttributeEffectRules.cs` translates episode-one `1080:118e` component updates and `1080:15a0` derived-stat arithmetic. Four attributes each have a signed base byte, three signed modifier bytes and an effective value. Component-selection flags use priority 1, 2, 4, 8; updates wrap to a byte, with a negative updated base clamped to zero. The signed component sum is clamped to 0..100 for the effective value; a negative sum requests phase 4. These runtime limits differ from character-creation allocation limits.

The handler removes the old derived contribution before changing components and adds the new contribution afterward. Recovered arithmetic updates strength's raw word at DS:4d12, intelligence's current/maximum mana, constitution's current/maximum health, and dexterity's defense/raw DS:4d10 word. Level multiplication, signed truncation and word wrapping are preserved. Constitution's final nonpositive health requests phase 4; health/mana status refreshes preserve native order. Raw word names remain where gameplay meaning is not yet established.

`analysis/check_attribute_effects.py` executes the original component handler and derived helpers, including the strength helper with inventory handle DS:4dea set to zero. All 9,216 cases match C# digest `bacf305a6ca2675cc1b5527802d48c4abf43dbd5de369827675d5286c3705fd5`. Comparison covers five component bytes, eight derived words, phase-request count and ordered status refreshes. Inputs span all four attributes, all 16 component flag combinations, signed delta boundaries and synthetic raw component/derived states. The oracle pins original source/slice hashes, exact generator and encoding in `attribute-effects-oracle-episode-1.json`; exports are in `episode-1-attribute-effects`.

UI formatter/text-loader shims supply empty strings, and display/phase/status boundaries are logged. C# does not yet translate those attribute messages or execute death/UI behavior. Strength's nonzero-inventory capacity and item-recalculation path remains unimplemented and unverified. Dispatcher integration, effect creation/reversal semantics, scheduler cadence, queue-changing callbacks, original Windows execution and episode-two parity remain outstanding. This supersedes earlier notes listing all attribute bodies as unresolved; it does not establish a playable game loop.

## Strength-derived inventory capacity

`Game/InventoryCapacityRules.cs` translates the capacity write and downstream recalculation request in episode-one `1080:175e`. With no inventory handle, capacity remains unchanged and no recalculation is requested. With an inventory, effective strength 32..48 gives capacity 25,000 raw units, values below 32 subtract 500 per point, and normal values above 48 give `strength * 1000 - 23000` (77,000 at strength 100). No physical unit is assigned without further evidence.

The implementation preserves the actual signed-byte extension, unsigned comparisons, low-word multiplication/addition and final carry rather than extrapolating the normal-range formula to malformed strength bytes. `analysis/check_capacity.py` executes the original helper for all 256 bytes with inventory absent/present. It supplies a synthetic inventory handle and record and logs/skips only the downstream `1068:1ce4` call. All 512 capacity/recalculation-request cases match digest `9c7606a8d26194f79c20bea3811259dca4e4293ce69eeed7ecc1c7a9c3405de0`; the source/slice identity and encoding are retained in `capacity-oracle-episode-1.json`.

This recovers the capacity portion previously excluded from the attribute milestone. The rule is an independent game-core method, not yet wired into a full player/inventory model. Downstream inventory weight/item recalculation, integration with attribute changes, UI, scheduler and episode-two parity remain unverified.

## Inventory load recalculation

`InventoryCapacityRules.RecalculateLoad` now translates episode-one `1068:1ce4`. Contrary to the earlier provisional description, this routine does not sum item weights: it reads the inventory record's existing unsigned 32-bit weight at +0c and capacity at +14, then updates raw player word DS:4d18 and requests status refresh 2. The gameplay meaning of this word awaits tracing its consumers.

Absent inventory leaves the word unchanged and requests no refresh. With an inventory, weight below `capacity >> 1` writes 50. Otherwise the result is the low word of `50 + numerator / capacity`, where `numerator = ((weight * 2 - (capacity & 0xfffffffe)) * 50)` wraps to 32 bits. The mask clears the capacity's least significant bit; no floating-point approximation or saturation is introduced. Capacity zero is rejected by C# for a present inventory instead of reproducing the native divide fault; absent inventory still permits zero.

`analysis/check_encumbrance.py` executes the original routine plus actual `1010:0b0a` multiplication and `1010:0bb8` unsigned division helpers. Two in-memory far-call segment relocations connect those helpers; the original executable remains untouched. A synthetic inventory handle/record supplies weight/capacity. Only status refresh is logged/skipped. All 8,192 boundary/random/overflow cases match C# digest `925c5fa4e2c9ea635fed1ea299be58b34446913890b262d22eb7309e531f0330`; source slices, serialization, generator and limits are in `encumbrance-oracle-episode-1.json`. Native exports are in `episode-1-inventory-weight`.

This supersedes the previously unresolved downstream arithmetic portion of the strength-capacity helper. Capacity and load methods remain separately callable core rules, with no live inventory model wiring. Item-weight summation, DS:4d18 consumers, complete strength-to-inventory integration, UI execution, scheduler and episode-two equivalence remain outstanding.

## Incremental nested-container totals

`Game/InventoryTotalRules.cs` translates episode-one `1068:044a`, reached by item insertion/removal and stack-transfer paths. Totals are maintained incrementally, not by this routine walking all contained items. It adds two unsigned 32-bit contributions to each container at offsets +0c (weight) and +10 (meaning still provisional), following its parent handle at +0a. Add mode zero negates both contributions modulo 32 bits; any nonzero mode adds them. All total updates wrap to 32 bits.

After applying contributions to the current container, flag 0x20 suppresses further propagation of the +10 contribution and flag 0x10 suppresses further weight propagation. The current container still receives both contributions. The output player-inventory flag is overwritten on every iteration: it identifies whether the final node is the player inventory, rather than whether any node matched. C# preserves that behavior. Callers provide a resolved, nonempty, inner-to-outer chain and a player index or -1; invalid indices are rejected before mutation. Native handle resolution, malformed/cyclic pointers and heap behavior are outside this logical rule.

`analysis/check_inventory_totals.py` executes the original handler body without game-call shims for 4,096 synthetic chains of one to six nodes. Cases cover raw flag bytes, player identity at different depths, add modes 0/1/2 and full-word overflow/underflow. C# matches every updated pair of totals and the final flag, digest `5ec2424e5efa79baf7d297ad03e0d78a780ff0c492ef8ec7327a1dc0cb492b90`. Source/slice hashes, encoding and exact generator are retained in `inventory-totals-oracle-episode-1.json`. Native exports in `episode-1-inventory-items` also retain the insertion/removal callers and item-contribution helper `1078:0000` for the next trace.

Per-item contribution tables, complete insertion/removal/stacking behavior, physical units, full inventory model wiring, UI and episode-two parity remain unresolved. The +10 field deliberately retains a raw name. This supersedes earlier broad statements that all weight-total updates were unresolved, but does not establish complete item-weight calculation or playable inventory.

## Per-item contributions

`Game/ItemContributionRules.cs` translates episode-one `1078:0000`. It returns the weight contribution and the second raw contribution used at container offset +10. Ordinary kinds use original fixed constants, except kinds 6/7/8/9, whose subtype records are read from CS-relative tables at 0454/06f6/05e8/056a with strides 13/12/14/14. `Recovery/ItemDataRecovery.cs` supplies the original segment bytes and rejects episode two. Table payloads are read directly rather than manually copied or inferred from strings.

Flag 0x80 selects a container record: weight comes from +0c unless flag 0x10 selects +1c; the second contribution comes from +10 unless flag 0x20 selects +20. Kind 18 copies its raw +12 dword to both outputs. Unknown ordinary kinds retain the native default of 200 for both outputs. Item names, physical units and valid subtype counts are not assigned. C# validates the record length and lookup byte bounds, but those bounds do not prove that a subtype is a valid gameplay item.

`analysis/check_item_contributions.py` executes the original body without shims for 8,192 raw kind/subtype/flag cases, including all byte kinds, subtypes 0..15, fixed/table/container branches and full-width record fields. The digest `37435830b0069097a7cc5de259c2c0fbb7fbdcafa651b2e5f5a79bc0d21d2797` matches C#. The original segment SHA is pinned; the retained `item-contributions-oracle-episode-1.json` records generator, serialization and limits. The test also feeds each recovered contribution through the previously verified nested-total addition/removal and verifies restoration. Those composition checks are C# checks, not a new native end-to-end item-transfer oracle.

Per-item contribution arithmetic is now recovered, superseding the earlier milestone's unresolved-table statement. Complete insertion/removal, subtype validity, item naming, stack rules, allocation failures, live inventory/UI integration and episode-two equivalence remain outstanding. The workbench preview remains static.

## Inventory admission checks

`Game/InventoryEntryRules.cs` translates episode-one `1068:0326`, called before checked insertion and stack transfer. It reads the same inner-to-outer chain as total propagation, checks prospective wrapped 32-bit weight and +10 totals against capacity fields +14 and +18, and returns without modifying totals. The player-inventory weight limit is twice its capacity, wrapping to 32 bits; ordinary containers use their unscaled capacity. The second capacity is not doubled. Equality is accepted. Flags 0x10/0x20 suppress onward contributions only after the current container passes both checks. Existing totals in parents are still checked when an onward contribution is zero.

Weight failure is checked before second-capacity failure at each node. Native silent bit 0x80 suppresses messages but does not change admission. Raw message IDs are 0343/0344 for player weight/second-capacity failure and 02be/02bd for other containers. Text loading, container-name formatting and display remain outside this core rule. C# validates a nonempty resolved chain and player index before checking it. The second total/capacity retain raw names pending evidence of their gameplay meaning.

`analysis/check_inventory_entry.py` executes the original decision body for 8,192 valid synthetic chains, with UI text/name/display calls logged/skipped. All admission flags and message IDs match C# digest `abad4019280f28590c31e54b039812656a36d87255628bf8ae3f1a7f6437e496`. Cases include unsigned overflow, equality, maximum capacities, arbitrary flags, silent mode and player identity at different depths. The oracle JSON pins source/slice hashes and exact generator/encoding. C# also explicitly checks player double-capacity equality, one-over-limit rejection, second-capacity rejection and invalid chain/index inputs.

The predicate is now available alongside item contributions and total updates. It is not a complete transfer operation: destination-slot compatibility, stacking, inventory cycles, handle allocation/failure and live UI/model wiring remain unresolved. No full native item-transfer integration or episode-two parity is claimed.

## Inventory slot compatibility

`Game/InventorySlotRules.cs` translates episode-one `1068:0614`. A destination must be empty. Its kind constraint is masked with 0x7f; zero permits any item kind, otherwise an exact byte match is required. A zero subtype constraint permits any subtype, otherwise it must match exactly. The slot's other raw byte is ignored by this predicate.

For the player inventory, two conflicts are tested before ordinary compatibility: inserting kind 8 into slot 5 is rejected if the item in slot 2 has subtype 17; inserting kind 6/subtype 17 into slot 2 is rejected if slot 5 is occupied. These are raw IDs, not yet named equipment semantics. Conflict returns message 02dc when the silent word is zero; any nonzero silent word suppresses it. Ordinary occupancy/type/subtype failure returns no message from this helper. Its insertion caller can produce an additional generic failure message, which is not part of this predicate.

`analysis/check_inventory_slot.py` executes the original body for 8,192 raw slot/type/subtype/constraint/context combinations, logging only the conflict-display boundary. C# matches acceptance and message digest `75b654c9a862f988c04ec11c3b516d6485831248db7077667cce3ee47eee1749`. Synthetic native records preserve physical aliasing: slot 2's occupancy is the handle at +35 and slot 5's occupancy is the word at +44. C# receives resolved occupancy and the referenced subtype. The retained oracle JSON pins source/slice hashes and input ordering; the script specifies generation overrides and aliasing. Extra C# checks cover a masked wildcard and the conflict message. Negative slot indices fail explicitly.

Slot compatibility is now available alongside admission, contributions and total propagation, superseding earlier broad unresolved-slot notes. Equipment names/effects, complete insertion/removal and stacking, heap failures, transfer orchestration, UI and episode-two parity remain outstanding. This is still tested game-core logic, not a playable inventory screen.

## Recursive container flag safeguard

`Game/InventoryNestingRules.cs` translates episode-one `1068:04d4`. The insertion caller invokes it for incoming records marked with flag 0x80. This helper is a conditional flag-compatibility check, not cycle detection. When passed a destination handle it walks destination parents; only a node whose `(flags & 6) == 2` triggers inspection of the incoming container. If no destination ancestor matches, it permits insertion without scanning the candidate. A null native destination explicitly requests a candidate scan (represented by an empty destination-flags span in C#).

Candidate inspection first tests the candidate itself for `(flags & 6) == 2`. Otherwise it recursively visits occupied children only when their own flags include 0x80. A match returns blocked and message 0428; no match permits insertion. Bit 4 therefore cancels the bit-2 pattern, rather than any bit-2 presence being sufficient. The raw flag meanings remain unnamed. C# takes a resolved candidate tree and destination flags; callers must supply an acyclic logical tree. Native pointer resolution, malformed/cyclic structures and allocation behavior are excluded.

`analysis/check_inventory_nesting.py` executes the original complete recursive routine and its prologues for 8,192 synthetic candidate trees/destination chains. Only the display boundary is logged/skipped. All blocked/message outputs match C# digest `c3cc6449e385ea1e684fef11fe7e96b4662a243298ec0f0d224adce02b991408`. Trees contain seven nodes and destination chains three nodes, with raw flag bytes from the retained generator; every fourth test uses direct candidate scan mode. The oracle JSON pins executable/slice identity, ordering and limits. Extra C# cases check null children, skipped non-container children, nested restrictions, non-triggering ancestors, the exact bit pattern and null candidate rejection.

The predicate is now available alongside capacity admission, slot compatibility, contributions and total propagation. Full insertion/removal orchestration, cycle policy, stacking, logical heap failures, equipment effects, live UI and episode-two equivalence remain outstanding. The static workbench is not a playable inventory UI.

## Logical item removal integration

`Game/InventoryRemovalRules.cs` now translates the logical mutation path of episode-one `1068:06d4`, composing the recovered item-contribution and nested-total rules. An explicit index selects a slot; index -1 finds the first matching item handle. Fixed-slot containers (flag 0x40) clear only the slot's handle, retaining constraints and count. Other containers compact subsequent five-byte records and decrement count; unused trailing storage remains unchanged, matching the original memmove rather than being cleared.

After slot mutation, the original path reads item contributions and subtracts them through the container-parent chain. Container items (flag 0x80) have their parent handle cleared; ordinary items retain the raw field. Load recalculation is requested when the total-propagation helper's final-node player flag is set. C# returns that request; it does not execute UI or native heap operations. The caller provides resolved slot storage, item bytes and an acyclic chain. As deliberate boundary safeguards, C# validates inputs and contribution lookup before any mutation, rejects missing-item searches instead of reproducing the native unbounded scan, and rejects a zero item handle. Explicit-index mode preserves the native behavior of not searching for or comparing the supplied item handle.

`analysis/check_inventory_removal.py` executes original removal, actual `1078:0000` contributions and actual `1068:044a` total propagation together for 4,096 cases. One in-memory far-call segment relocation links the contribution helper. Successful logical LocalLock/LocalUnlock shims supply the record; the final load-recalculation request is logged/skipped, with its arithmetic already tested independently. Original executables remain untouched. Cases include one to eight slots, explicit/search selection, fixed/list removal, raw item and container flags, two-container propagation, full-width arithmetic and varied player identity.

All C# integration outputs match digest `0850485dd7133867dc51223e80b3dfb5fbfdde7756fd0c83b1fd449be35eed78`: active count, every original slot-storage byte including stale tail, both containers' totals, item-parent bytes and load-request count. Source/slice hashes and serialization are retained in `inventory-removal-oracle-episode-1.json`; the script retains the exact input generator. Additional C# checks verify missing-item and invalid-table failures leave inventory state intact.

This supersedes earlier broad statements that all removal orchestration remained unresolved. Logical removal is now verified under the stated successful-memory assumptions. Insertion, complete source-to-destination transfers, stacking, heap failures, cycle validation, equipment/UI effects and episode-two parity remain outstanding. No live inventory screen or original Windows execution is established.

## Ordinary append integration

`Game/InventoryAppendRules.cs` translates the ordinary append branch of episode-one `1068:0162`, with native admission mode zero, index -1 and non-container incoming items. The method is explicitly named `AppendUnchecked`: it does not silently claim to run capacity admission, slot compatibility or nesting checks. A full fixed-slot container (flag 0x40) rejects append without changing state. A full list grows its allocated slot capacity by two, preserving existing bytes. Appending writes only the new slot handle and increments count; raw constraint bytes are preserved. It then adds the item's recovered contributions through the container chain and returns the load-recalculation request.

Managed storage uses Array.Resize when additional byte storage is needed. It does not model Win16 movable handles or allocation failure. Native reallocation requests `(count + 10) * 5` bytes including the 40-byte header, equivalent to two additional five-byte slots. C# rejects invalid count/capacity/storage, zero item handles, invalid player indices and unsupported container items before mutation. Capacity growth that cannot fit the logical ushort count fails explicitly. The caller must supply an ordinary destination: special destination kind 16/subtype 13 uses a separate native stacking path and is outside this API.

`analysis/check_inventory_append.py` executes original ordinary append plus actual item-contribution and nested-total helpers for 4,096 cases. Successful logical LocalLock/LocalUnlock/LocalReAlloc shims preserve synthetic record storage; one memory-only far-call relocation connects the contribution segment. Final load recalculation is logged/skipped. The comparison includes success, count, allocated capacity, original/spare slot bytes, both containers' totals and the load request. C# matches digest `ae170dc801124cd7fb99f3fe8542d1c20c45641badba84ea3dcd40c3422031de`. The retained oracle JSON pins source identity and encoding, with exact generator in the script. Additional C# checks exercise actual managed-array growth from empty storage and unchanged state on unsupported-container rejection.

This supersedes earlier statements that every insertion path was unresolved. Ordinary unchecked append and logical removal now have separate native integration tests. Checked admission integration, explicit-slot insertion, container parent/nesting integration, stacking, allocation failure, atomic source-to-destination transfer, UI/equipment effects and episode-two parity remain outstanding. The preview remains static.

## Checked ordinary append integration

`InventoryAppendRules.AppendChecked` now composes original item contributions, container-chain admission and the recovered ordinary append commit. Its container-capacity records hold both current totals and limits, avoiding separately supplied inconsistent copies. Admission failure returns the original raw message ID and leaves slot storage, count, allocated capacity and all totals untouched. Success uses the existing append implementation, then publishes updated totals while retaining capacity fields. Silent mode suppresses rejection messages without changing admission. Container-item append remains explicitly unsupported; ordinary special-stacking destinations remain excluded by the caller contract.

`analysis/check_inventory_checked_append.py` executes original `1068:0162` with nonzero admission mode, index -1, an ordinary destination and incoming flag 0x80 clear. Original contributions, `0326` capacity admission and `044a` propagation execute together; successful logical memory shims and one memory-only far-call relocation are retained from the unchecked oracle. Text loading/name formatting/display are logged/skipped, as is final load recalculation. C# matches 4,096 combined outputs, digest `cf763932b200cb5566c433da001fb435caa2f573f95e843f6eb2d619075d8589`: success, count/capacity, all original/spare slot bytes, both container totals, load request and rejection message ID. The oracle JSON/script retain source identity, exact generation and serialization. Additional C# assertions cover untouched state on rejection, silent rejection and accepted equality followed by managed storage growth.

Checked ordinary append is now integrated under the stated successful-memory assumptions, superseding earlier broad unresolved checked-append notes. Explicit-slot insertion, container-item/nesting integration, stacking, atomic source-to-destination transfers, allocation failure, cycle validation, equipment/UI effects and episode-two parity remain outstanding. Admission and load requests are logical results, not proof of Windows UI execution.

## Checked explicit-slot insertion integration

`Game/InventoryInsertionRules.cs` now translates the ordinary, non-container incoming-item explicit-slot branch of episode-one `1068:0162`. It composes original item contributions, capacity admission, slot compatibility and total propagation. It writes the item handle only after all checks pass, then updates container totals and returns the load-recalculation request. Slot constraints and list count remain unchanged. Original destination type 16/subtype 13 and incoming flag-0x80 container paths remain outside this API.

Admission failure returns its raw message if not suppressed. Slot compatibility is then called in its native mode zero: an equipment conflict emits 02dc, followed by the insertion caller's generic 0268 message; ordinary occupancy/type/subtype failure emits only 0268. Admission silent mode does not silence these later slot messages. After compatibility succeeds, a slot with bit 0x80 rejects an incoming item with flag 0x40 without a message. This extra gate is separate from the masked slot-kind predicate. C# preserves ordered message IDs without formatting or displaying them. Player slot-2 subtype is supplied from a resolved handle, with its presence validated when needed for the slot-5 conflict check.

`analysis/check_inventory_slot_insert.py` executes original checked explicit-slot insertion together with actual admission, slot, contribution and total helpers for 4,096 cases. Successful logical lock/unlock shims supply memory, and one memory-only far-call relocation connects contributions. UI text/name/display and final load recalculation are logged/skipped. All success flags, 15 raw slot records, container totals, load requests and ordered messages match digest `3b05084f12a16aa59c9dc4bd1d369fb8946067e24343f3db28d1e99553c9ad4c`. The oracle JSON pins source identity and serialization; its script retains exact random generation and forced conflict/marked-slot cases. Additional C# checks cover unchanged inventory on equipment conflict, two-message order despite silent admission mode, silent marked-slot rejection and invalid index rejection.

Explicit-slot ordinary insertion is now integrated, superseding earlier broad unresolved explicit-slot notes. Container insertion and nesting integration, special stacking, atomic source-to-destination transfer, heap failure, cycle handling, equipment/UI effects and episode-two parity remain outstanding. This still does not establish a live inventory screen or Windows runtime equivalence.

## Integrated recovery pass: containers, stacking, initialization and turns

Checked container append now uses the original admission, recursive nesting, append/growth, total-update and parent-link sequence. `InventoryAppendRules.AppendContainerChecked` preserves rejection messages and leaves parent/storage/totals unchanged on failure; on success it updates the incoming container's parent handle. The caller supplies a resolved acyclic candidate tree and destination chain; a direct self-insertion is rejected as a modern safeguard. `check_inventory_container_append.py` compares 4,096 combined native cases, digest `ec82439ba8006f82d656a789e6d8045d844c8fd48210117fc0fd145e5a9e7fdb`. Explicit-slot container integration and complete cycle/handle resolution remain outstanding.

`InventoryStackRules.Add` translates quantity stacking at `1068:179a`; original contributions, admission, quantity and total updates match 4,096 native cases, digest `b9c25c3f63989d804bf99d70f846e652b5058ba75e49f8c137d92f2b854f5c49`. Subtype zero succeeds without change; successful nonzero subtype requests load recalculation even outside the player chain. `TransferFour` translates the bounded `1834` path for four ordinary type-18/subtype-1..4 records. It subtracts the current source quantity, attempts destination stacking and restores only that current source contribution on failure. Earlier stacks remain committed and zeroed. All 4,096 cases match digest `4c62ac75bee850af990a8ae0bca7048c9261e2e70d8b541e5a280c1f270dfa48`, including 978 failures and 217 partial commits. This is not an atomic transfer API. Native quantity disposal and the full drag/drop dispatcher remain separate.

`PlayerInitializationRules.Initialize` translates raw player-field initialization `1008:3194..324a`, before inventory creation. It preserves surrounding bytes, resets original attribute modifier/counter/calendar spans, initializes level and ratio words and base health/mana 10/5, then applies the original chosen-attribute derived contributions. All 4,096 native cases match digest `81f4d02de4e3981f676b693512aed788ff8085383513c5a6b9a90a5f25f9c3f4`, including ordered status requests 1 then 0. Creation attribute bounds 20..72 are required, inventory must be absent, and the creation caller still owns the point-budget check. The native reference executes actual derived and strength helpers with absent inventory and a memory-only far-call relocation. Starting item creation/equipment, story, RNG seeding and world initialization are not covered by this slice.

`SchedulerTurnRules.AdvanceEntities` translates `1058:0bbf..0d73`: target/stepped clock advancement, entity callback order, activity accumulation, phase-4 handling, list restart/removal, effective elapsed time and clock/entity-time normalization. All 4,096 native callback traces match digest `62b0b95ec830a722e9c67c6453d93f88d0dddb6a7c80f2305a492102c2cee0f7`. A near-wrap state in which a 50-unit step wraps while its target does not can require billions of native iterations; the oracle generator replaces these cases with clock fffff000, and C# rejects them before mutation. Callback list changes require original result bit 2; malformed/unbounded callback behavior is not made safe by this recovery.

`SchedulerRules.AdvanceCalendar` translates cadence `0d73..0f36`, matching 8,192 cases, digest `e4d6088ce6b21672525f26bd5c6182c1d564afd5707dcf311bb9bab232521fc3`. It preserves ordered fast/slow periodic and player/world expiry requests, regeneration, recovery requests and spawn/RNG timing. Spawn RNG is consumed even if the first spawn fills the cap. `SchedulerRules.Advance` joins entity processing, calendar processing and final activity notification/return. The complete original body through `0f49` matches another 4,096 cases, digest `12f8dcaf9a75c9e2a3e8373bcee2d10dcdec371916a058836fd1813aa411a924`. The normal native return is one when no activity was detected, not an unconditional success flag; zero elapsed returns one and phase-4 exit zero. Entity/effect/recovery/spawn/notification bodies remain callbacks, not silently implemented effects. Complete-scheduler reference fixtures disable spawning; the independent cadence oracle covers spawn behavior.

`PlayerStepRules.Evaluate` composes original adjacency, independent axis clamping, door/occupant routing, terrain entry and running gates. All 8,192 combined native cases match digest `f82070835a01ed7f6e28969f2c5a743311bb5d5548253f53bcaf2f60b45a447e`. `PlayerMovementRules.Complete` supplies the following unoccupied movement result and ordered observation/render/inspection/collection/scheduler requests, with original load and ratio time scaling. With a full-map view, another 8,192 native traces match digest `30be114640a1f5ef61e03b5f0c7fbe6a39a035124b52c2f4716cc49855438144`, including actual original position and arithmetic helpers. Requests are recorded boundaries: observation, pickup, drawing, encounters and live scheduler effects are not executed by this method. Non-full-map position/view behavior is separately tested in `PositionRules` but not integrated into this wrapper. Stairs and UI input-mode cancellation effects remain outside this path.

All source identities, slice hashes, exact generators, encodings and shim limits are retained in the corresponding new oracle JSON/scripts. These integrations supersede earlier blanket unresolved notes for the named paths. The application still lacks a central live simulation, complete starting inventory, observation/lighting, all entity/combat/spell bodies, campaign transitions, persistence, browser gameplay UI and episode-two behavior parity. See `INTEGRATION_STATUS.md` for the completion checklist; no complete-game or original-Windows equivalence is claimed.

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

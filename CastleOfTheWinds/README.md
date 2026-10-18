# Castle of the Winds — C# recovery foundation

This dependency-free .NET 10 reconstruction includes a **playable episode-one town and two northern areas with starting spell selection, the weapons merchant, supported equipment, basic creature combat and Heal Minor Wounds, Detect Objects, Light, Magic Arrow, Phase Door and Shield**, using original graphics and recovered player, inventory, movement and time rules. Both locked-farm entrances display their original persistent message. Road markers show their original first-visit text, and the ruined farm opens its original story page once, with gameplay disabled until Done. The northern town exit reaches the first fixed area; returning preserves bag contents, equipped gear and merchant stock through the recovered original memory-cache format. The next northern exit now leads to live encounters with a Kobold, Goblin and two Giant Rats, using recovered fog/item/creature graphics, AI, attacks, drops and progression. Returning and revisiting preserve the occupied world. The second area's cave mouth now descends through the original up/down stair commands into a generated dungeon level, which the original constructor builds from a sampled clock seed; arrival is placed on the constructor-generated staircase, the next staircases chain deeper, and leaving and returning restore the cached level. Generated levels above the constructor-verified ones, and the later fixed levels, remain guarded. Get/G collects supported equipment and coin piles at your feet, using original transfer, admission and zero-time behavior. It remains incomplete: a live dungeon turn still stops where creature attack messages, non-default creature turn handlers and non-equipment item naming are unrecovered; container pickup, other item actions, other merchants, additional effects, other spell casting, later story events/areas and disk saving remain unavailable. Death displays the original reason and blocks gameplay; New character starts again. Both supplied episodes are available in the resource workbench. See [INTEGRATION_STATUS.md](INTEGRATION_STATUS.md) for current evidence and remaining work.
Run from this directory:

```sh
dotnet run
```

Open http://127.0.0.1:5080 for the resource workbench. It displays original icon images, bitmaps (including RLE4), menu trees with command IDs, and story resource text. Other resource types remain downloadable as original bytes. Open http://127.0.0.1:5080/opening-scene.html for the static opening-scene preview using original graphics and thirteen allocated fixed objects. The raw opening-map JSON remains available separately. Open http://127.0.0.1:5080/play.html to create a character and move with arrow keys or buttons. Sessions live in server memory and reset on restart; unsupported event tiles reject movement before changing state. The weapons merchant is at column 10, row 18: from the starting position move southwest, west, west. New characters receive the original 1,500-unit coin grant. The static preview has no gameplay input. The workbench UI is new; it is not a reconstruction of the original game window. It reads the sibling `../castwind` directory without modifying it.

```sh
dotnet run -- --self-test
dotnet run -- --export recovered-new
```

Export requires a new directory and writes episode-one `opening-map.json` and `opening-scene.json`, manifests, ASCII candidates with file offsets, raw resource payloads, BMP/ICO wrappers, raw segments and relocation tables. Export paths are relative to this project directory when using `dotnet run`, even with `--project` from its parent. `recovered/` contains the initial completed export.

If the application has been moved, start with `dotnet run -- --source /absolute/path/to/castwind`. The source directory must contain `castle1/CASTLE1.EXE` and `castle2/CASTLE2.EXE`. The default source resolution assumes the development build layout; a published standalone distribution is not configured.

## Evidence and current limits

See [RECONSTRUCTION.md](RECONSTRUCTION.md) for binary identities, recovered facts, the REA blocker, and remaining work. [evidence/rea-session.json](evidence/rea-session.json) retains the REA unresolved-question ledger. REA has not decompiled the game: its `open_binary` rejects Windows NE executables before provider loading. Direct Ghidra analysis now succeeds for both episodes; native-code evidence and reproduction instructions are in `analysis/README.md`.

`Recovery/NeImage.cs` bounds-checks NE headers, segment/resource tables, entry bundles, exported names and imports, and decodes original standard menu templates. It preserves raw segment relocation records, but does not apply them or resolve imported function ordinals. Resource lengths include alignment padding. ASCII candidate lists include accidental strings and are not proof of program behavior. Text uses Latin-1 as a byte-preserving view; original Windows code-page rendering is not established. Story resource type 260 is inferred from readable content and retains its original markers.

`Recovery/Images.cs` adds standard BMP/ICO container headers without changing DIB payloads, palettes, XOR pixels or AND masks. Cursor and group-icon resources remain raw; individual icon images are shown without assigning gameplay meanings.

Validation completed:

- Merchant quotes: 8,192 native pricing/knowledge/fee cases and all 176 acceptance combinations; known equipment names: all 248 supported subtype/quality combinations match original naming/formatting. Transactions remain unavailable.

- Plain-equipment generation: 4,096 complete native item-byte/RNG cases and 128 complete first-merchant stock runs of 26 items each; other factories and merchant gameplay remain incomplete.

- Merchant entry/close: 4,096 native fixtures match cached stock/title selection, inventory attachment/restoration, timestamps, return directions and logged UI requests; the merchant interface remains unavailable.

- Merchant stock orchestration: 4,096 initial-stock and 4,096 replenishment cases match original loops/RNG with item-builder and inventory boundaries stubbed; this does not enable merchant gameplay.

- Release build: zero warnings/errors.
- Self-checks for both episodes: expected inventories, exported entry resolution, New Game menu command, original image payload preservation, resource hashes, and rejected truncated/corrupt input.
- Recovered character allocation: 1,075,953 C# cases match original-instruction oracle digests from both episodes, plus default initialization, source/slice identity and invalid-input checks.
- Input/movement recovery: 241,848 character-decoder, 90,480 navigation-decoder, 78,276 adjacent-coordinate and 313,632 boundary cases match original instructions in each episode. Terrain entry matches 91,392 cases in episode I and 99,072 in episode II.
- Episode-one running gates: 63,360 cases match the original dispatcher and helpers; raw cost scaling matches 9,100 original arithmetic cases. Position/view commit is checked separately below; scheduler effects remain unresolved.
- Episode-one position/view: 12,000 cases and all 14,780 scrollbar requests match original instructions, including the complete axial flag scan. Invalid positions, view spans and flag-array sizes are rejected.
- Episode-one scheduler helpers: 8,192 proximity cases and 4,096 periodic entity-word cases match original instructions. The main scheduler, entity AI and the words’ gameplay meanings remain unresolved.
- Episode-one entity selection: 98,304 action decisions, 8,192 distance cases and 3,870 entity-cost cases match original instructions. Selected movement/attack bodies and RNG remain unresolved.
- Episode-one entity movement: 50,688 entry cases, 10,368 pursuit choices and 864 door-only commit cases match native execution. Adjacent sequencing matches 5,120 states and 652,800 selections with action effects skipped. Logical relocation is checked separately below; hit/damage remains unresolved.
- Episode-one logical entity relocation: 3,456 cases, including 360 slot-exhaustion cases, match original commit/allocator/discardability/direction/cost execution. Win16 memory management and linked-list disposal use logical oracle shims.
- Episode-one combat arithmetic: 524,288 seeded RNG cases, 32,256 hit cases, 6,240 ordinary dice/resistance-shift cases and 393,216 health-subtraction cases match native traces. Classification/immunity is checked separately below; special attacks, full death effects and combat orchestration remain unresolved.
- Episode-one attack classification: the original resistance mapping, 65,536 classifier inputs, 2,424,832 immunity cases and 94,720 routing cases match native execution. Special-effect bodies and timed effects remain unresolved.
- Episode-one timed effects: 4,096 insertion and 4,096 expiry cases match native queues; another 4,096 cases run through actual type-32 damage, immunity and health subtraction. Other effect bodies, queue-changing callbacks and full scheduler cadence remain unresolved.
- Episode-one resistance updates: 2,816 helper and 4,560 apply/reverse cases match native state/message traces. The distinct relative-delay expiration queue matches 4,096 insertions and 4,096 expiry traces; full scheduler integration remains unresolved.
- Episode-one attribute components/derived statistics: 9,216 cases match original instructions, including byte/word wrapping, health/mana updates and ordered phase/status requests. Attribute message rendering remains unimplemented; inventory capacity is checked separately below.
- Episode-one inventory capacity: 512 strength/inventory-presence cases match native capacity writes and recalculation requests; downstream load arithmetic is checked separately below.
- Episode-one inventory load: 8,192 existing-weight/capacity cases match native arithmetic and status-refresh requests; item-weight summation and live inventory integration remain unresolved.
- Episode-one nested-container totals: 4,096 incremental add/remove propagation cases match original instructions, including suppression flags and overflow. Per-item contributions are checked separately below; complete inventory transfers remain unresolved.
- Episode-one item contributions: 8,192 fixed/table/container cases match native instructions; C# add/remove composition checks restore container totals. Valid subtype ranges, names and full item transfers remain unresolved.
- Episode-one inventory admission: 8,192 acceptance/rejection and message cases match original instructions, including player double-weight capacity and nested-container limits. Slot compatibility is checked separately below; complete item transfers remain unresolved.
- Episode-one slot compatibility: 8,192 native occupancy/type/subtype/equipment-conflict and message cases match. Full transfer and equipment effects remain unresolved.
- Episode-one nested-container safeguard: 8,192 recursive flag-compatibility/message cases match original instructions. Cycle handling and full transfer orchestration remain unresolved.
- Episode-one logical removal: 4,096 native integration cases match slot compaction/clearing, item contributions, nested totals, parent clearing and load requests. Insertion, stacking and full transfers remain unresolved.
- Episode-one ordinary unchecked append: 4,096 native slot/growth/contribution/total/load-request cases match. Checked append is verified separately below; container items, stacking and complete transfers remain unresolved.
- Episode-one checked ordinary append: 4,096 native admission/append/growth/total/message cases match; rejected items leave inventory unchanged. Explicit-slot insertion is verified separately below; container items and full transfers remain unresolved.
- Episode-one checked explicit-slot insertion: 4,096 native admission/compatibility/commit/total/ordered-message cases match. Container items, stacking and full transfers remain unresolved.
- Integrated recovery pass: checked container append, quantity/four-stack transfers, pre-inventory player initialization, scheduler orchestration and unoccupied movement requests now have combined native reference checks. Exact counts, digests and callback limits are documented in `RECONSTRUCTION.md`; the supported opening paths are now connected in a live session.
- Episode-one movement entry: 9,216 door-change and occupant-routing cases match original instructions. Encounter resolution and full movement remain unimplemented.
- Episode-one base-map copy-loop output, level metadata and all 13 fixed-object records checked; map JSON endpoint and export verified.
- Opening-scene constructor output, 1,280 allocator cases and all 704 drawing operations match original-instruction oracles. All 12 referenced assets decode over HTTP; an independent 864×896 Pillow render is retained in `evidence/ghidra/opening-scene-preview.png`.
- Independent Pillow decoding of all 1,239 exported BMP/ICO images.
- HTTP smoke checks: workbench page, manifests, resource inventories, image/text/menu endpoints, invalid-index/episode 404 responses.

Browser automation could not connect to the in-app browser; visual layout and interactive controls have not been verified. Full original-game execution and overall gameplay equivalence have not been tested. Only the documented rule blocks, scene constructor, allocator and renderer decisions were executed under emulation. GDI calls were logged or shimmed, so these checks do not establish pixel equivalence with Windows. The terrain checks also execute the original helper routines through two documented memory-only far-call relocations. The connected opening session covers only the documented paths; complete campaign orchestration remains unfinished.

To leave town, follow the central road north through column13,row0. You arrive at column10,row39 of the next area. Walk north off the entrance and back south to return. Continue to the next area's cave mouth at column29,row3 and use the down-stairs command to enter the first generated dungeon level; its up-staircase returns you. Further story interactions remain blocked.


Heal Minor Wounds, Detect Objects, Light, Magic Arrow, Phase Door and Shield are now available from the learned spell controls, including original overdraw confirmation and resumable pending states. The healing engine matches 72 complete original casts, including nearby enemy turns, Constitution overdraw/death and scheduler/calendar updates. See [casting integration and evidence](analysis/BROWSER_CASTING.md); browser appearance remains unverified.

Shield now matches 96 complete native casts and six full area/cache transitions with active effects. Its five-layer limit, Constitution overdraw, native pixel-inversion animation, duration/expiry and ordinary-turn behavior are connected. See [Shield evidence](analysis/SHIELD_EXPIRY.md). Other spells, later areas, both complete campaigns, broader inventory actions and disk saving remain unfinished.

Detect Objects now prepays its original 300-unit action cost, stops on interruption, animates 12 native ring frames without gameplay RNG, and reveals floor-content cells. Its engine matches 72 complete native casts, plus 64 reveal and 36 animation cases. Public HTTP tests verify distant armor detection and interruption near a creature. See [detection evidence](analysis/OBJECT_DETECTION.md).

Phase Door now disappears and reappears through32 resumable native pixel-copy batches, with relocation between stages and time charged at completion. All three playable areas pass public casting checks. See [Phase Door evidence](analysis/PHASE_DOOR.md). Browser appearance remains unverified.

All six starter spells now have playable cast controls. Magic Arrow targets map tiles, animates the original directional icon, then applies recovered damage, kill/learning and time behavior. Original asset decoding, timed frames, retries/cancellation and a live Kobold kill pass public HTTP checks. See [Magic Arrow evidence](analysis/MAGIC_ARROW.md).

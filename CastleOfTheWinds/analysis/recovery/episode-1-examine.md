# Episode I Examine recovery

Source: original CASTLE1.EXE SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0. Native segment data read through existing native_episode_one.py, Capstone16; no execution or capture.

- 1038:04a4 actions19/1a call1048:062a/0674. Target input1058:0066; cancellation15 uses existing generic abort message207, cursor restoration,032a=0,0830=ffff, release0098.
- Begin062a hides cursor only if4136=0, appends text15c, installs3d74->4eac cursor,032a=1a, recenters via1058:0252.
- Resolve0674 computes10a0:14ce line of sight before checking viewport. Bounds use X>=3d84 && X<4dde and Y>=4be8 && Y<3cf6 (exclusive right/bottom unlike EntityGraphicsRules). Outside beeps and remains in selection; do not complete or charge time.
- In bounds releases capture and0098=0. Map slot=ce2+3*(64*y+x). If tile flag2: append15d when line of sight true,38c otherwise, then terrain description; object type/trap/story text and floor items follow.
- Terrain category10a0:2210 = code10a0[10f+4*tile]. Category0b uses3f0 when mapflag10 set, otherwise444+2*(object[4]&7f). Nonzero other category uses374+2*category. Otherwise10a0:21a8 uses code10a0[10d+4*tile]&7f and3ec; fallback10a0:21ce uses(code10a0[10e+4*tile]&3f), or DS4037+tile for category30, then3b4. Special38d text when DS0096=0 maps tile67->273,69->274,6a->2c7,6c/6e->406.
- Floor container1048:0948 iterates count+24, five-byte slots+2b;1078:0808 mode0 names each item in order. Shared naming already exists; do not reimplement.
- Object[6] story text is emitted when(object[5]&fc)==2c.
- Actor visibility uses1058:1628. If no terrain prefix emitted use15d when LOS true,38b otherwise. Health descriptor index uses signed16(5*currentHP)/maximumHP into DS0474. Species name1090:30a4(mode1);1060:5150 special names367/368 select format6e instead67; native1060:4d72 formats ordered pieces.
- No terrain/items/visible actor ->1ca. Restore3d72->4eac,032a=0; show cursor if4136=0. Parent queued-input tail remains necessary.
- Compare messages as ordered gameplay, DS gameplay, records/order/allocator, RNG draws/count (expected none for own routine). Test boundary/refusal keeps modal state; original live clock must not enter preparation. Cover all shipped terrain categories and51 species, floor items/custom names, hidden/revealed traps, story text, actor visibility, HP descriptors, simultaneous terrain/items/actor, cancel and queued caller. Reserve held-out inputs before implementing.

This instruction map was recorded before implementation; verification scope is described below.

The eight source-state indices are reserved in episode-1-examine-protocol.json before managed implementation. They remain unexecuted. Development native comparisons may vary valid states independently; no seed, target or fixture admission belongs in production.

## Candidate implementation and comparison

Shared LevelWorld.Examine uses the original description and text tables, EntityGraphicsRules/VisibilityRules and ItemNameRecovery. It preserves the exclusive viewport bounds, leaves outside targets pending, emits terrain/items/story/creature messages in native order, and does not spend time or randomness itself. OpeningGameSession derives pending selection from native032a (no extra persisted state), blocks unrelated commands and saving, and exposes begin/target/cancel through HTTP. The browser shares the existing Disarm pointer/keyboard target controls, with a separate Examine button and endpoint. No production evidence reads or seed/hash/position admissions were added.

Development comparisons cover136 terrain codes, revealed/hidden traps, original floor items, story text, all51 shipped creature species, HP descriptions, see/detect/map prefixes, bounds, cancellation and queued39 durations0/1/50. Pre-registered trace indices31/59/83/107/139/167/193/227 remain unchanged:24 target resolutions and8 cancellations match native/managed gameplay DS, every logical record, allocator, ordered messages and RNG. The shared description rule did not change after that run. These bounded states are not campaign evidence.

The native driver calls actual1038:04a4 actions19/1a/15. It reuses the existing1058:0066 semantic target-input boundary; existing1058:0252 cursor positioning remains a host boundary. Inspection of0252 and01c2 confirms writes only to stack scratch plus cursor API calls, not gameplay DS/heap. MessageBeep104 is now observed and returned through its actual Win16 ABI; the out-of-bounds caller ignores its return. No native function body or gameplay comparison range was replaced. The original DS[:6000]/logical-record boundary is unchanged.

Prepared HTTP comparisons pass for cancellation and completion, pending movement/save/sort refusal, invalid target rollback and fresh-process save load. Sort Pack also matches actual native/public queued19 opening Examine, followed by cancellation and save. Queued1a host input, generic queued15 modal ownership and repeat control remain shared-dispatcher limitations; the ledger remains stub. DOM controls exercise pointer and keyboard targeting, failure recovery, modal command/save/load guards and cancellation, without claiming visual browser verification. Full committed canonical validation remains pending.

## Clean committed verification

214c74c59181fbf6c8e367d03f12fdb0c05e05af passes canonical all517.223s/1100s (558.856s wall): managed262.932/native654.775 worker-seconds. Every worker/prerequisite/public/distribution phase exits0, native failures/errors/unexpected skips are empty, source/assemblies unchanged and tree clean at both endpoints. Prepared HTTP ending/save/restart stream stays50705 bytes SHA256 b9ed62bd5c4c90049ca01b62cc24e6ee90378e753942dde6d322ab72d06a20ab. Original frozen12 remains the sole consumed-reservation skip, never replayed.

The shared queued1a/15/repeat ownership limits remain, so no general status or campaign promotion. A fresh IAB attempt finds no backend, and the separate Playwright browser_tabs connection reports Transport closed. DOM/HTTP success does not establish visual-browser correctness.

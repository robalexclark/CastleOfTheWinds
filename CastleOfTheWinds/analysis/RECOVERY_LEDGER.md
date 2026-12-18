# Recovery ledger

Generated from analysis/recovery/episode-*-ledger.json. Do not edit counts by hand.

## Episode 1

general: 166, captured-only: 33, stub: 12, not-started: 0

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e1-calendar | 1058:0bb0 | WorldScheduler | stub | 1058:0bb0 calendar callback inventory and ordering across all reachable mixed world/player/timed-effect queue combinations; reserved due-creature strata, 48 mixed expiry callback/queue-promotion comparisons, and the new four-case two-due-actor order matrix cover only selected combinations.; 1038:04a4 save-restored queued actions outside movement codes1-10 and43-50, and mode/continuation interactions for those aliases; queued movement now has a held-out direct native-constructor matrix over12 reserved seed/build/floor/difficulty strata and96 actions:33 advance the clock with zero mismatches, but the matrix exercises no actor RNG and is not a clean-start campaign route. A separate regression has one full native/managed source-state differential across all sixteen movement codes, including both adjacent Evil Warrior encounters; it is still one source state, not held-out combination coverage. A regression now routes349 existing native player-kill and dungeon-melee states across creature record kinds1 and10 through the queued movement dispatcher, covering27 dungeon species, varied hit outcomes, floor loot and effect cleanup; these are existing captures, not held-out inputs. Delayed-time action0x39 retains its separate native-produced-state limit; queued movement now resumes native level-up spell prompts from recorded choices across 192 additional existing level-up captures, with full gameplay state, heap, messages and RNG matching after Release rebuild; this corpus is regression evidence, not held-out coverage. Spell continuation0x29 retains its separate native-produced-state limit; recover remaining reachable values and native continuations before admitting them to LevelWorld.DispatchQueuedTime.; Validate ordinary native-produced saved0x32c=0x29 through1000:0ab7 ->1038:04a4 ->10a8:0332 target resolution. The previous six-starter managed comparison incorrectly recast through00e4 and is withdrawn. Prepared original-writer/MENU74 comparisons now establish outside-pointer queue drain without mana/time debit; this does not establish an ordinary producer or arbitrary host pointer ownership.; 1058:0bbf near-wrap continuation for remaining custom sleeping handler branches and complete held-out wake-gate coverage. Default-handler sleepers and Manticore species55 with bit9 set whose wake gate cannot draw RNG event-step with next-action synchronization; default flag80 sleepers bypass the wake roll, then match their due action and later roster activity with six ordered draws; RNG-eligible default sleepers, Hrungnir species74 (mode1 forwards to the default AI), Thief, Giant Bat and Manticore execute every native50-unit callback until activity, wake or target; default and Hrungnir no-wake sleepers can synchronize at event deadlines; Glob sleepers use the recovered custom wake gate on every native callback. The reserved seed5 default sleeper fails once, succeeds next, then matches through its due attack with six ordered draws; the adjacent, visible Manticore bit9 case matches before a due Goblin attack with two ordered draws; an independent seed wakes Manticore on the first wrapped tick and matches its due tailspikes with14 ordered draws; a reserved Glob seed fails once, wakes on the next callback and matches its due attack with six ordered draws; Thief sleepers match both a first-callback wake and a reserved failed-then-success wake followed by purse theft; one Giant Bat sleeper case matches both wake rolls, its bite path, flit gate and six ordered draws; a wounded Troll sleeper heals before its failed/successful wake rolls, then attacks with five ordered draws. A reserved in-range blocked-sight default sleeper matches no wake draw before its due Goblin action (draws100:61 and3:0); separate no-activity blocked-sight Giant Bat and Hrungnir sleepers match the native0x00000fee clock/deadline rebase with no wake draws. Other terrain/range combinations, extended failure sequences, other custom sleeper combinations, and no-activity full-loop native comparisons across broader states remain open.; 1000:1e96 phase2 target-mode transition closes the active merchant via1088:0ab6, queues a return direction1-8 through1040:113e, then native1038:04a4 dispatches that movement; managed LevelWorld now closes the merchant and dispatches the queued movement through OpeningGameSession.MoveCore, but native differential coverage of combined phase2 callback, movement and target prompt remains pending.; 1040:0f6b cursor-target semantics for queued player door actions0x0b/0x16: a native1038:04a4/managed session differential now covers open and close with semantic tile coordinates, successful saved Open/Close confirmations now also have two strict prepared-floor20 native/managed/HTTP comparisons with original screen-coordinate conversion and fresh-process persistence; Firefox160 actual saved Open/Close map-click confirmations also pass; broader map-object/category combinations remain unverified.; 1058:0bbf nonterminating near-wrap target when the target is 0xffffffff and the 50-unit progression has even parity; the native loop cannot reach its stop condition. The managed path refuses atomically when no actor deadline can terminate it.; A reserved pre-target near-wrap Glob state compares the awake no-due callback and successive due callbacks through scheduler completion, with full state and30 ordered RNG draws matching. It covers one species36 state only; other Glob states and custom handlers remain unverified.; A reserved awake Thief near-wrap state matches the native no-due gate followed by successful item theft, including complete state, inventory, messages and three ordered RNG draws. Other thief cooldown, escape and inventory combinations remain open.; A reserved awake Manticore near-wrap state matches the due tailspike branch, full gameplay state, actor counter, messages and12 ordered RNG draws. The documented DS:4142 presentation latch is the sole allowed data difference; other Manticore state combinations remain open.; A reserved wounded Gruesome Troll near-wrap state matches native timer arming, periodic healing at clocks52 and102, due attack, full gameplay state and three ordered RNG draws. A scheduler self-check covers exact +50 low-word orbit deadlines and parity-unreachable timers; native differential coverage of those timer-edge states and broader Troll states remains open.; A reserved sleeping default actor wakes on the first wrapped tick and continues through its due action with native/managed state and five ordered RNG draws matching. A second reserved case verifies the0x0200 wake-suppression flag, final next-action synchronization and roster ordering before a due Goblin attack at clock102; managed self-check verifies synchronization at the distant target. Native no-activity full-loop validation exceeds the harness instruction budget; wake-roll branches and custom sleeping handlers remain guarded.; 10a8:01e0 case5 ->10a8:0e90 Shield animation with 1058:0bb0 creature callbacks: a prepared whole-input Evil Warrior case matches the complete animation, subsequent due attack, gameplay state, heap and ordered RNG at durations50 and100. Other creature, interrupt, prepayment and animation-clock combinations remain unverified.; 1038:04a4 nonmovement repeat at07e1 still requires its potentially unbounded caller continuation around1058:0ff6. Successful declared-host queued0d..14/1b pointer movement,1a examination and15 cancellation are integrated; failed1058:0066 residual-pointer provenance,1058:01c2 clipping and reentrant USER/modal ownership remain separate missing operations.; 1088:0b70 category11 dispatch: recover kind23 at13f0; kind22 at13c6 now uses the shared destination transition; unknown map-index/LocalLock aliases remain explicit. Ordinary generated kinds1..21 are implemented. Kind11 destination/cache transitions retain their own preflight. Phase2 death inventory-host teardown at1000:1e96 is not established by the phase1 trap comparisons. Do not replace these operations with floor admissions. |
| e1-creatures | 1090:07a4 | EntityHandlerRules | stub | 1090:07a4 due/wake/range/sight/time combinations across all custom handler dispatch paths. The reserved32-case matrix varies RNG and combat state on Glob, Gruesome Troll, Giant Bat and Manticore; it does not close these remaining combinations. |
| e1-melee | 1090:224c | EntityMeleeActions | stub | Complete 1090:21b4/224c differential coverage across all shipped and synthetic valid hit/miss inputs, non-default producer arms, all damage/health arithmetic limits, resistance states and held-out creature states. Direct native/managed invocation compares all96 shipped descriptors from all51 templates, three state/input variants for each of the36 effect indices with hit and miss asserted per index, and selected arithmetic boundaries. Each shipped descriptor also matches in two generated valid creature/player states (192 comparisons) spanning template creation health limits, player health/defense, resistance, difficulty, position and RNG seed. A separately reserved32-case held-out melee matrix across32 species/descriptor pairs passes with86 native RNG draws; broader descriptor/state combinations remain unverified. |
| e1-timed-effects | 1080:070a | TimedDamageQueue | stub | Complete differential coverage for every native-generated Episode I timed-effect producer and mixed queue combination; owned0618 selectors and native epilogues are integrated, while other unresolved070a callbacks and supplied scheduled-selector provenance remain separate missing operations. |
| e1-timed-effect-record-validation | 1080:0618 | TimedDamageQueue unsupported record validation | stub | 1080:0618/070a callbacks beyond recovered type32/weight57/recovery100/120 and105 indices0/12/14/27/30, resistance70/71/72/73/93, type90/native epilogues and owned105/10/17 selectors and105/25 Teleport, including provenance of supplied-content selector rows. Other queue-mutating or floor-changing callbacks need their specific outer ownership. Unowned selectors remain refused. |
| e1-player-expiry | 1080:02e4 | PlayerExpiryQueue | stub | Producers for remaining player-effect records and level-transition expiry cases.; 10b0:1efc dangling nonzero memory handle has no recovered safe null-GLOBALLOCK fallback. Present malformed disk payload/read-failure cleanup at10b0:2b25..2b3f remains separate from the recovered OPENFILE=-1 constructor fallback; invalid storage still refuses atomically. |
| e1-world-expiry | 1080:02e4 | WorldEffectQueue | stub | 1080:070a remaining non-no-op callback cases and valid world-queue producer tuples beyond recovered types 0x23-0x2d, 0x39-0x3c, 0x3e, 0x40, 0x46-0x49, 0x5c, 0x5d, 0x78, producer-backed 0x7c tuple (0,0), and producer reachability for callback0x7d. |
| e1-item-record-admission | 1068:1522 | Episode I item-use dispatch | captured-only | 1068:1522 property dispatch beyond recovered synchronous kind1/2 immediate32/57/100/103/114/120/101/115/1..7/10..14/25/26/35..45/56/60..64/70..73/110..113 and nonmodal105 target producers plus recovered01e0 recovery indices0/12/14/27/30 and detection1/8/9 and levitation11 and Shield5/resistance18..22 and Phase Door4/Teleport25 plus shared immediate/player-queued104 learning and106 Life Drain and immediate126 Rune/143 queued-time and144 native no-op producers and kind5 A5/A6/91; other operation integrations remain partial, including105 queued callback contexts,other timed callback ownership and remaining timed callback families. CurePoison/Water/healing/mana/fear synchronous production admissions are replaced by descriptor-driven dispatch, not general entry completion.; Native1028:073e scans(item10 low nibble)*10 bytes from12 without a container special case; when that exceeds a logical item allocation, original DS-heap alias semantics remain unrecovered and refuse explicitly before use. No general original Use-menu lifecycle is claimed for that range.; 1068:163a–16ab cooldown order is recovered for the shared ordered descriptor interpreter, including supplied equipment producers100/114; still-unintegrated active operations retain their shared callback guard: deadline>=clock branches164a/1651 to169e message0323 and then continues16d5 (not necessarily whole-command refusal); an expired deadline refreshes at1653–166a before dispatch. This differs intentionally from1028:073e menu disabling only when deadline>clock. No general arbitrary timed-record Use claim is made.; 1068:1692 scheduled item producer callbacks outside shared poison32, weight57 and scalar1..7/10..14/25/26/56/64/110..113, resistance35..39/60..63/70..73, contextual58/92/93/95, targeted105 and Create Traps105/index32, Life Drain106 and proven E1 native no-ops and interactive/queue-mutating expiry composition; allocation warning USERMESSAGEBOX4b6/titleb8/style10 blocking continuation remains partial despite tested post-OK retry/history/queue/tail semantics.; 1078:0a94/0a97 custom-name pointer outside ItemStore logical allocations or scan past its allocation requires original DS-heap alias storage; valid NUL-terminated logical kind1..16 mode0 name strings are recovered, including wand knowledge/truncation and the staff custom-name early return.; WorldEffectQueue2470/228a world-callback animation still uses the synchronous CPU batch runner; shared clock-source/deadline arithmetic is correct but rendered-frame scheduler continuation is not recovered. This packet recovers ordered-item2470 continuation only, not all scheduler animations.; Public comparison trace covers native2470/228a particle-batch clock reads only; async1010:0a38/10a8:1cb4 detection and projectile/Phase presentation polling lifecycles are not proved by an empty particle trace. Missing/evicted/session-changed or unused clock inputs must refuse comparison; no manufactured100cs replacement or ignored suffix.; 1088:1aee failed-resource/window lifetime and actual Win16 activation/ownership remain unmodelled. Successful A6/91 publication before later descriptors and pending1030:019c/1058:1398 modal boundaries now compare under a declared successful active-text host; this does not establish an arbitrary1522/USER lifecycle.; Native10a8:0000 explicit spell indices outside the shipped36-record table (other than FFFF automatic selection) require original DS alias storage; shared immediate104 rejects that unresolved operation atomically.; 1068:0066 disposal of shared custom-name handles and 10b0:2286 subsequent serialization require the original DS heap ownership and reuse behavior; consumed items sharing a name currently refuse. |
| e1-effect-1 | 1080:070a | Effect callback case 0x01 | general |  |
| e1-effect-2 | 1080:070a | Effect callback case 0x02 | general |  |
| e1-effect-3 | 1080:070a | Effect callback case 0x03 | general |  |
| e1-effect-4 | 1080:070a | Effect callback case 0x04 | general |  |
| e1-effect-5 | 1080:070a | Effect callback case 0x05 | general |  |
| e1-effect-6 | 1080:070a | Effect callback case 0x06 | general |  |
| e1-effect-7 | 1080:070a | Effect callback case 0x07 | general |  |
| e1-effect-8 | 1080:070a | Effect callback case 0x08 | general |  |
| e1-effect-9 | 1080:070a | Effect callback case 0x09 | general |  |
| e1-effect-10 | 1080:070a | Effect callback case 0x0a | general |  |
| e1-effect-11 | 1080:070a | Effect callback case 0x0b | general |  |
| e1-effect-12 | 1080:070a | Effect callback case 0x0c | general |  |
| e1-effect-13 | 1080:070a | Effect callback case 0x0d | captured-only | Inventory held-out 1068:134c/1422 gear, slot and curse strata that produce type 0x0d, then verify both native modes through public equip/unequip. |
| e1-effect-14 | 1080:070a | Effect callback case 0x0e | captured-only | 1068:134c/1422 type0x0e producer in authored or imported item records remains unidentified; the inspected supplied equipment factory tables contain no0x0e row. Existing raw callback append/remove comparisons do not establish a supplied gear producer or scheduled tuple. Recover its actual producer/data format before claiming public reachability. |
| e1-effect-15 | 1080:070a | Effect callback case 0x0f | general |  |
| e1-effect-16 | 1080:070a | Effect callback case 0x10 | general |  |
| e1-effect-17 | 1080:070a | Effect callback case 0x11 | general |  |
| e1-effect-18 | 1080:070a | Effect callback case 0x12 | general |  |
| e1-effect-19 | 1080:070a | Effect callback case 0x13 | general |  |
| e1-effect-20 | 1080:070a | Effect callback case 0x14 | general |  |
| e1-effect-21 | 1080:070a | Effect callback case 0x15 | general |  |
| e1-effect-22 | 1080:070a | Effect callback case 0x16 | general |  |
| e1-effect-23 | 1080:070a | Effect callback case 0x17 | general |  |
| e1-effect-24 | 1080:070a | Effect callback case 0x18 | general |  |
| e1-effect-25 | 1080:070a | Effect callback case 0x19 | captured-only | 1068:134c/1422 native weapon-special immediate0x19 producer integration across independent gear/slot/curse strata remains unvalidated. Direct callback modes are compared, but the unchanged fixed128 factory matrix did not produce this special. Scheduled equipment production is not established by the original tables inspected. |
| e1-effect-26 | 1080:070a | Effect callback case 0x1a | captured-only | 1068:134c/1422 native weapon-special immediate0x1a producer integration across independent gear/slot/curse strata remains unvalidated. Direct callback modes are compared, but the unchanged fixed128 factory matrix did not produce this special. Scheduled equipment production is not established by the original tables inspected. |
| e1-effect-27 | 1080:070a | Effect callback case 0x1b | general |  |
| e1-effect-28 | 1080:070a | Effect callback case 0x1c | general |  |
| e1-effect-29 | 1080:070a | Effect callback case 0x1d | general |  |
| e1-effect-30 | 1080:070a | Effect callback case 0x1e | general |  |
| e1-effect-31 | 1080:070a | Effect callback case 0x1f | general |  |
| e1-effect-32 | 1080:070a | Effect callback case 0x20 | general |  |
| e1-effect-33 | 1080:070a | Effect callback case 0x21 | general |  |
| e1-effect-34 | 1080:070a | Effect callback case 0x22 | general |  |
| e1-effect-35 | 1080:070a | Effect callback case 0x23 | general |  |
| e1-effect-36 | 1080:070a | Effect callback case 0x24 | general |  |
| e1-effect-37 | 1080:070a | Effect callback case 0x25 | general |  |
| e1-effect-38 | 1080:070a | Effect callback case 0x26 | general |  |
| e1-effect-39 | 1080:070a | Effect callback case 0x27 | general |  |
| e1-effect-40 | 1080:070a | Effect callback case 0x28 | general |  |
| e1-effect-41 | 1080:070a | Effect callback case 0x29 | general |  |
| e1-effect-42 | 1080:070a | Effect callback case 0x2a | general |  |
| e1-effect-43 | 1080:070a | Effect callback case 0x2b | general |  |
| e1-effect-44 | 1080:070a | Effect callback case 0x2c | general |  |
| e1-effect-45 | 1080:070a | Effect callback case 0x2d | general |  |
| e1-effect-46 | 1080:070a | Effect callback case 0x2e | general |  |
| e1-effect-47 | 1080:070a | Effect callback case 0x2f | general |  |
| e1-effect-48 | 1080:070a | Effect callback case 0x30 | general |  |
| e1-effect-49 | 1080:070a | Effect callback case 0x31 | general |  |
| e1-effect-50 | 1080:070a | Effect callback case 0x32 | general |  |
| e1-effect-51 | 1080:070a | Effect callback case 0x33 | general |  |
| e1-effect-52 | 1080:070a | Effect callback case 0x34 | general |  |
| e1-effect-53 | 1080:070a | Effect callback case 0x35 | general |  |
| e1-effect-54 | 1080:070a | Effect callback case 0x36 | general |  |
| e1-effect-55 | 1080:070a | Effect callback case 0x37 | general |  |
| e1-effect-56 | 1080:070a | Effect callback case 0x38 | captured-only | 1068:134c/1422 independently reserved gear, slot and curse validation for immediate0x38 producer combinations remains incomplete. Original fixed-table protection uses equip/remove flags3, not queue insertion; the128-case development matrix covers42 supplied defense variants but is not strict held-out validation. |
| e1-effect-57 | 1080:070a | Effect callback case 0x39 | general |  |
| e1-effect-58 | 1080:070a | Effect callback case 0x3a | general |  |
| e1-effect-59 | 1080:070a | Effect callback case 0x3b | general |  |
| e1-effect-60 | 1080:070a | Effect callback case 0x3c | general |  |
| e1-effect-61 | 1080:070a | Effect callback case 0x3d | general |  |
| e1-effect-62 | 1080:070a | Effect callback case 0x3e (levitation resistance) | general |  |
| e1-effect-63 | 1080:070a | Effect callback case 0x3f | general |  |
| e1-effect-64 | 1080:070a | Effect callback case 0x40 | general |  |
| e1-effect-65 | 1080:070a | Effect callback case 0x41 | general |  |
| e1-effect-66 | 1080:070a | Effect callback case 0x42 | general |  |
| e1-effect-67 | 1080:070a | Effect callback case 0x43 | general |  |
| e1-effect-68 | 1080:070a | Effect callback case 0x44 | general |  |
| e1-effect-69 | 1080:070a | Effect callback case 0x45 | general |  |
| e1-effect-70 | 1080:070a | Effect callback case 0x46 | general |  |
| e1-effect-71 | 1080:070a | Effect callback case 0x47 | general |  |
| e1-effect-72 | 1080:070a | Effect callback case 0x48 | general |  |
| e1-effect-73 | 1080:070a | Effect callback case 0x49 | general |  |
| e1-effect-74 | 1080:070a | Effect callback case 0x4a | general |  |
| e1-effect-75 | 1080:070a | Effect callback case 0x4b | general |  |
| e1-effect-76 | 1080:070a | Effect callback case 0x4c | general |  |
| e1-effect-77 | 1080:070a | Effect callback case 0x4d | general |  |
| e1-effect-78 | 1080:070a | Effect callback case 0x4e | general |  |
| e1-effect-79 | 1080:070a | Effect callback case 0x4f | general |  |
| e1-effect-80 | 1080:070a | Effect callback case 0x50 | general |  |
| e1-effect-81 | 1080:070a | Effect callback case 0x51 | general |  |
| e1-effect-82 | 1080:070a | Effect callback case 0x52 | general |  |
| e1-effect-83 | 1080:070a | Effect callback case 0x53 | general |  |
| e1-effect-84 | 1080:070a | Effect callback case 0x54 | general |  |
| e1-effect-85 | 1080:070a | Effect callback case 0x55 | general |  |
| e1-effect-86 | 1080:070a | Effect callback case 0x56 | general |  |
| e1-effect-87 | 1080:070a | Effect callback case 0x57 | general |  |
| e1-effect-88 | 1080:070a | Effect callback case 0x58 | general |  |
| e1-effect-89 | 1080:070a | Effect callback case 0x59 | general |  |
| e1-effect-90 | 1080:070a | Effect callback case 0x5a | general |  |
| e1-effect-91 | 1080:070a | Effect callback case 0x5b | general |  |
| e1-effect-92 | 1080:070a | Effect callback case 0x5c | general |  |
| e1-effect-93 | 1080:070a | Effect callback case 0x5d | general |  |
| e1-effect-94 | 1080:070a | Effect callback case 0x5e | general |  |
| e1-effect-95 | 1080:070a | Effect callback case 0x5f | general |  |
| e1-effect-96 | 1080:070a | Effect callback case 0x60 | general |  |
| e1-effect-97 | 1080:070a | Effect callback case 0x61 | general |  |
| e1-effect-98 | 1080:070a | Effect callback case 0x62 | general |  |
| e1-effect-99 | 1080:070a | Effect callback case 0x63 | general |  |
| e1-effect-100 | 1080:070a | Effect callback case 0x64 | general |  |
| e1-effect-101 | 1080:070a | Effect callback case 0x65 | general |  |
| e1-effect-102 | 1080:070a | Effect callback case 0x66 | general |  |
| e1-effect-103 | 1080:070a | World effect callback 0x67: award experience to next level | captured-only | 1050:0714 interactive entry nested inside other unowned suspended scheduler contexts needs its owning outer native callback continuation; normal fixed/procedural cached entry now preserves103 callback/queue ownership through1058:1398 and resumes entry/caller tails once.; 1068:134c/1422 immediate equipment-record103 composition and other reachable1080:070a callers outside the recovered ordered1068:1522 immediate item interpreter require their owning modal/callback continuation; modeless1088:1aee story preceding1398 and unrepresented outer callback ownership remain unproven. |
| e1-effect-104 | 1080:070a | World effect callback 0x68: native spell learning | general |  |
| e1-effect-105 | 1080:070a | Effect callback case 0x69 | captured-only | Remaining timed/player-world10a8:01e0 producer continuations (other than recovered owned25 and recovery indices0/12/14/27/30 across world/player/timed queues), unowned/reentrant USER modal contexts, and additional property compositions. Identify/Remove Curse10/17 player/world expiry selectors are connected for Wait, movement, Run, health/mana rest, search, attack1040:021d/022f and Disarm1040:0d12; owned1050:0714 cached entry now retains acknowledgement, selector, actor catch-up and caller completion. No full general105 claim.; Owned1080:0618 timed-list selectors are connected; other0618 callback integrations and unowned nested1050:0714 scheduler contexts remain refused before mutation. Additional1000:1e96 phase0/unresolved merchant/window contexts remain unproven.; Supplied-content scheduled Identify/Remove Curse producer reachability is unproven; the bounded existing4105-item factory corpus contains38 immediate1069 descriptors and no scheduled selector descriptors. |
| e1-effect-106 | 1080:070a | World effect callback 0x6a: drain experience to current-level threshold | general |  |
| e1-effect-107 | 1080:070a | Effect callback case 0x6b | general |  |
| e1-effect-108 | 1080:070a | Effect callback case 0x6c | general |  |
| e1-effect-109 | 1080:070a | Effect callback case 0x6d | general |  |
| e1-effect-110 | 1080:070a | Effect callback case 0x6e | general |  |
| e1-effect-111 | 1080:070a | Effect callback case 0x6f | general |  |
| e1-effect-112 | 1080:070a | Effect callback case 0x70 | general |  |
| e1-effect-113 | 1080:070a | Effect callback case 0x71 | general |  |
| e1-effect-114 | 1080:070a | Effect callback case 0x72 | general |  |
| e1-effect-115 | 1080:070a | Effect callback case 0x73 | general |  |
| e1-effect-116 | 1080:070a | Effect callback case 0x74 | general |  |
| e1-effect-117 | 1080:070a | Effect callback case 0x75 | general |  |
| e1-effect-118 | 1080:070a | Effect callback case 0x76 | general |  |
| e1-effect-119 | 1080:070a | Effect callback case 0x77 | general |  |
| e1-effect-120 | 1080:070a | Effect callback case 0x78 | general |  |
| e1-effect-121 | 1080:070a | Effect callback case 0x79 | general |  |
| e1-effect-122 | 1080:070a | Effect callback case 0x7a | general |  |
| e1-effect-123 | 1080:070a | Effect callback case 0x7b | general |  |
| e1-effect-124 | 1080:070a | Effect callback case 0x7c | captured-only | 1080:070a/1098:0e20: wildcard species with group above16 indexes beyond the native group tables; recover failure semantics for invalid explicit species IDs and species without templates. Explicit species0..255 with group values17..65534 now follows the native default initializer. |
| e1-effect-125 | 1080:070a | Effect callback case 0x7d | general |  |
| e1-effect-126 | 1080:070a | Rune of Return initiation callback (0x7e) | general |  |
| e1-effect-127 | 1080:070a | Effect callback case 0x7f | captured-only | 1080:070a case 0x7f -> 1050:0494: extend the bounded cache-loading and construction comparisons across the remaining floor/cache combinations in areas0-2 to floors3-6 and areas7-9 to floors10-20, and verify their command producers.; 1080:070a/type126 -> type127 -> 1050:0494 complete producer/expiry validation across independently reserved native fixed-state constructors and actual native memory-to-disk cache spill remains incomplete for the exact reserved setup recipes; the separate24-case fixed reservation records14 independent validations,3 regression confirmations after exposed Search failures and7 unexecuted exact-setup limitations; original per-case specification statuses remain frozen, and validationOutcomes/validationReadiness carry execution results. |
| e1-effect-128 | 1080:070a | Effect callback case 0x80 | general |  |
| e1-effect-129 | 1080:070a | Effect callback case 0x81 | general |  |
| e1-effect-130 | 1080:070a | Effect callback case 0x81: conditional combat row 0x1000 | general |  |
| e1-effect-131 | 1080:070a | Effect callback case 0x82: conditional combat row 0x0800 | general |  |
| e1-effect-132 | 1080:070a | Effect callback case 0x83: conditional combat row 0x0200 | general |  |
| e1-effect-133 | 1080:070a | Effect callback case 0x84: conditional combat row 0x0001 | general |  |
| e1-effect-134 | 1080:070a | Effect callback case 0x85: conditional combat row 0x0010 | general |  |
| e1-effect-135 | 1080:070a | Effect callback case 0x87 | general |  |
| e1-effect-136 | 1080:070a | Effect callback case 0x88 | general |  |
| e1-effect-137 | 1080:070a | Effect callback case 0x89 | general |  |
| e1-effect-138 | 1080:070a | Effect callback case 0x8a | general |  |
| e1-effect-139 | 1080:070a | Effect callback case 0x8b | general |  |
| e1-effect-140 | 1080:070a | Effect callback case 0x8c | general |  |
| e1-effect-141 | 1080:070a | Effect callback case 0x8d | general |  |
| e1-effect-142 | 1080:070a | Effect callback case 0x8e | general |  |
| e1-effect-143 | 1080:070a | Effect callback case 0x8f | captured-only | 1038:04a4 repeat-loop ownership at07e1 for queued0039 with nonzero0330 remains unrecovered for nonmovement inputs. The1058:0ff6 nearby-active-object predicate is already implemented, not a missing Windows input poll. Existing shared guard refuses and rolls back the whole item command; no repeat/seed/position admission was added. Ordinary input reachability of a repeated nonmovement sleep is unproven; no-actor zero-duration repetition may not terminate natively. |
| e1-effect-144 | 1080:070a | Effect callback case 0x90 | general |  |
| e1-effect-145 | 1080:070a | Effect callback case 0x91 | captured-only | 1080:070a case0x91 outside the owned1068:1522 item interpreter: player/world/timed expiry story presenter and current-item4c28 ownership are not recovered. A supplied scheduled145 producer is not established; do not claim ordinary campaign reachability for that combination. Independent held-out caller coverage remains absent. |
| e1-effect-146 | 1080:070a | Effect callback case 0x92 | general |  |
| e1-effect-147 | 1080:070a | Effect callback case 0x93 | general |  |
| e1-effect-148 | 1080:070a | Effect callback case 0x94 | general |  |
| e1-effect-149 | 1080:070a | Effect callback case 0x95 | general |  |
| e1-effect-150 | 1080:070a | Effect callback case 0x96 | general |  |
| e1-effect-151 | 1080:070a | Effect callback case 0x97 | general |  |
| e1-effect-152 | 1080:070a | Effect callback case 0x98 | general |  |
| e1-effect-153 | 1080:070a | Effect callback case 0x99 | general |  |
| e1-effect-154 | 1080:070a | Effect callback case 0x9a | general |  |
| e1-effect-155 | 1080:070a | Effect callback case 0x9b | general |  |
| e1-effect-156 | 1080:070a | Effect callback case 0x9c | general |  |
| e1-effect-157 | 1080:070a | Effect callback case 0x9d | general |  |
| e1-effect-158 | 1080:070a | Effect callback case 0x9e | general |  |
| e1-effect-159 | 1080:070a | Effect callback case 0x9f | general |  |
| e1-effect-160 | 1080:070a | Effect callback case 0xa0 | general |  |
| e1-effect-161 | 1080:070a | Effect callback case 0xa1 | general |  |
| e1-effect-162 | 1080:070a | Effect callback case 0xa2 | general |  |
| e1-effect-163 | 1080:070a | Effect callback case 0xa3 | general |  |
| e1-effect-164 | 1080:070a | Effect callback case 0xa4 | general |  |
| e1-effect-165 | 1080:070a | Effect callback case 0xa5 | general |  |
| e1-effect-166 | 1080:070a | Effect callback case 0xa6 | general |  |
| e1-dungeon-spawn | 1098:133a | Shared scheduler creature spawning | general |  |
| e1-entity-cleanup | 1090:2a66 | Creature effect cleanup on death | stub | 1090:2a66 cleanup for every reachable effect queue, including the native type-0x90 traversal behavior and its reachability. |
| e1-thief | 1090:1140 | Smirking Sneak Thief turn and inventory | stub | 1090:2d98 item/currency theft and 1090:27de escape placement for every reachable valid inventory and map state. |
| e1-hrungnir | 1090:0cd6 | Hrungnir creature dispatch and interactions | general |  |
| e1-equipment | 1068:134c | Episode I equipment transfer | captured-only | 1068:134c/1422 compound and scheduled property records, broader enchantment/stat arithmetic combinations and occupied-slot caller choices remain unverified beyond the original17 ring/boot subtype families and separately covered cloak/helper paths; native-generated subtype/slot activation/removal itself now has whole1020:0ed0 comparisons. |
| e1-level7-town-return | 1040:0000 | Hypothesized Level7 town-return activation (not observed) | captured-only | Supplied-content command/event reachability of the two town metadata connections is not established. No native activator was observed; do not invent one. Generic1050:0494 cached town entries2/3 are now separately compared and do not require activation. Native terrain03 stair refusal and adjacent1088:0b70 message-only behavior remain unchanged. |
| e1-managed-save-continuation | 10b0:0ba6 | Managed continuation fields in native skipped save block | general |  |
| e1-dungeon-generation-clock | 1038:0a3a | DungeonLevelBuilder / original dungeon constructor seed handoff | general |  |
| e1-hrungnir-amulet-use | 1068:1522 | Kind5 immediate A5/A6/story item-use descriptors with partial window lifecycle | captured-only | 1068:1522 ordered item source phases other than1/2 require another1000:1e96 continuation.1088:1aee failed-resource/page0 or unavailable later-page repaint and Win16 resource/window allocation failure lifetimes remain missing; successful count0 word-wrap and independent text-window destruction are recovered.; 1038:04a4 nonmovement repeat producer/stop ownership remains unobserved. Synthetic repeat39 with no nearby actor retains SI indefinitely in the original; do not admit it by merely clearing0330. A standalone LevelWorld without its opening-session dispatcher still refuses the unresolved repeat caller.; 1018:0f06 unresolved container ancestry/window-table storage; broader oldphase2→phase4 caller composition remains unintegrated (known logical destruction is recovered). |
| e1-health-rest | 1038:0f62 | Rest until healed | captured-only | 1038:0f62/10ce PEEKMESSAGE behavior beyond the recovered request-scoped keyboard/mouse interruption: Win16 message ordering, physical input and other host/modal reentrancy remain unverified; browser mouse replay is semantic.; 1058:0bb0 complete scheduler callback ordering across reachable mixed world/player/timed-effect queues during rest; current direct comparisons cover empty rosters, species54 visibility/range cases, the new interrupt-after-full-heal branch and selected live floor states. |
| e1-mana-rest | 1038:10ce | Rest to full mana | captured-only | 1038:10ce PEEKMESSAGE behavior beyond the recovered request-scoped keyboard/mouse interruption: Win16 message ordering, physical input and other host/modal reentrancy remain unverified; browser mouse replay is semantic.; 1058:0bb0 complete scheduler callback ordering for mixed creature, player and timed-effect queues during long mana rest; direct comparisons currently cover three existing rest-oracle states. |
| e1-entity-relocation | 1090:18fe | EntityRelocationRules.Commit | general |  |
| e1-public-stair-transition | 1050:0494 | Episode I stair transition and destination floor resume | captured-only | 1050:0494 regeneration retains host-clock provenance and held-out limitations; other unowned suspended scheduler contexts remain incomplete. Fixed-area/story transition classes retain scoped source/destination restrictions; see e1-level-cache-transition. |
| e1-opening-cabin-event | 1088:059c | Opening cabin event type5 handler | general |  |
| e1-church-healing | 1030:0a38 | CHURCHDLGPROC healing command IDs 0xcc-0xcf | general |  |
| e1-church-attribute-restoration | 1030:0a38 | CHURCHDLGPROC attribute restoration command IDs 0xd3-0xd6 | general |  |
| e1-church-services | 1030:0a38 | CHURCHDLGPROC service commands0xd0-0xd7 | general |  |
| e1-church-modal-flow | 1030:0a38 | CHURCHDLGPROC modal input and save boundary | captured-only | 1030:0a38 -> 1030:019c/0210 whole modal caller remains without independently reserved held-out validation across service-enable state, prior selector mode and queued-return combinations. The0274-029f question branch is recovered; current development/regression comparisons do not meet the plan's held-out criterion for general status. No runtime admission is introduced by this validation limitation. |
| e1-spell-dispatch | 10a8:01e0 | Episode I spell-cast dispatcher | captured-only | 10a8:01e0 exhaustive per-index dispatch status accounting and remaining target/effect continuations; enabled learned indices now route through recovered handlers, while branch limitations below remain explicit.; 10a8:3266 dereferences the zero handle if1098:0e20 returns allocation failure; native null-handle continuation remains undefined and managed refuses atomically.; 10a8:0808 splash DS:4960 nonzero unrepresented table handles, zero-table aliases containing a nonzero actor, and alias word operands starting at0xffff require record/adjacent-segment storage recovery. A zero table handle whose live DS:0 pointer names an in-arena zero actor word follows the native empty-neighbor skip. Independent level-up prompt continuation combinations remain unverified.; 1088:0000 failure leaves CreateTraps368c output local uninitialized if the map-object table is initially full; recover caller stack provenance before admitting that eligible allocation state.; 10a8:34fa/1058:062a may select a wrapped out-of-map actor coordinate; recover1090:18fe continuation for that invalid-coordinate branch before admission.; 10a8:00e4/0332 arbitrary late-unknown operations across the complete multi-request animation/XP lifetime do not yet have a verified whole-precast checkpoint owner. Per-call atomic refusal is retained; this packet does not claim whole-command rollback generality. Successful USER/cursor/dialog host boundaries and other spell branches retain their existing limits.; 1000:019c learned casting caller phases outside1/2 require their native menu/window continuation; this is a public input/host integration boundary, not a restriction in10a8:00e4 itself. Phase2 merchant menu routing and shared target closure are recovered; other phase2 window owners remain outside this packet.; 10a8:0332 valid-pointer queued target resolution needs its owning cast continuation in the shared queued dispatcher. Browser file selection supplies an explicitly outside client pointer; original0066 rejection drains032c while preserving032a/0830 and never recasts. Existing explicit public target resolution remains separate; arbitrary load/pointer ownership is not claimed. |
| e1-animation-rng-loop | 10a8:2470 | Shared particle animation gameplay RNG loop | general |  |
| e1-player-movement-post-action-event-order | 1040:0000 | Ordinary movement cost scheduling and post-turn tile-event dispatch | general |  |
| e1-level-cache-transition | 1050:0494 | Destination cache selection, random arrival and cached-floor catch-up | captured-only | 1050:0494 procedural regeneration is connected for queued and public stairs when the companion scan writes the inherited high word; when all scanned object indices are zero, older USER stack provenance is still required. Direct and Rune callers without an explicit host clock retain an atomic refusal. Full WM_CHAR host history, wider inputs and held-out validation remain incomplete.; 1050:0714 ->1080:02e4/0332 interactive entry nested inside other unowned suspended scheduler contexts still requires the owning outer native callback continuation; these compositions retain the existing experience-pause refusal before publication.; Fixed descriptor1088:0000 exhaustion returns0x1000 without a defined output pointer; recover caller stack provenance before admitting fewer free slots than constructor descriptors/items. Original heap/OS allocation failure return0 in10d8:010e/0131 and underlying factories is not modelled by the successful managed allocator; DS0486 regeneration remains separate.; 1050:224c general descriptor population outside supplied caller contexts remains separate from the recovered data-driven1f42/206c successful path. Temporary-copy/shape allocation failure and1088:0000 event/corridor allocation exhaustion remain unrecovered; retained guards are operation coverage limits, not native callee floor-validity rules.; 10b0:2776 successful-open truncated/read-failure cleanup2b25..2b3f and partial allocation ownership remain unrecovered. Present malformed storage refuses before loading; this is separate from recovered OPENFILE=-1 absent-file fallback.; 10b0:2776 successful-open read/truncation failure cleanup at2b25..2b3f and partially allocated restoration remain unrecovered. Present malformed payloads and dangling memory handles refuse before publication; missing-file OPENFILE=-1 is the recovered constructor path, not this branch.; 1050:0494 ignores1058:04f4 failed random-arrival return on fixed maps without terrain1/2 and forwards output locals. Recover their native caller-stack provenance before connecting this failure continuation; fixed-map random entry refuses atomically, while explicit entries are recovered.; 1050:16ea no-existing-floor path reads an uninitialized caller-stack coordinate at17eb/BP-0a and forwards it through0eb2 to1136. Prior-word0/7/32767 probes with unchanged gameplay input produce distinct forwarded carve arguments; recover caller-stack/host provenance before admitting this path. Managed preflight refuses before map/object/RNG publication;48 original blank inputs remain explicit limitations, not parity.; 1050:224c factory-zero/append-failure cleanup at266c..2684 returns from the whole descriptor table, not just one item; managed successful allocator does not expose these provider outcomes. Multirow table output-local/1ef8 ownership, descriptor24 connection metadata and failed actor allocation/placement provenance remain unrecovered. All six supplied tables have one row and descriptor24=0; prepared item ownership comparison is not proof of these branches. |
| e1-container-transfer | 1020:0ed0 | Inventory transfers, whole bag-item drop and junk-store sale | captured-only | Supplied KRNL386 segment1:8ac4/370c movable-handle allocation and segment1:8cd5/373b free-list operations depend on segment1:9291 block allocation, heap initialization, compaction and allocation-failure/retry behavior; recover and validate the complete live heap before admitting dangling shared-name continuations.; 1030:23b0 ->1058:1f58 allocation-pressure/history-cleanup retry and null-allocation aliasing; 1058:1fac shared custom-name-handle ownership and10b0:2286 subsequent serialization remain unverified. Transfers conservatively refuse named currency merges into a purse when another live record may share the name, and failed-withdrawal restoration, before publication, including a purse held in the free hand. A whole source stack with no other record referencing its name at offset6 now merges; quantity cancellation and native capacity-rejected transfers remain available. Original1020:0ed0 into a held purse confirms that splitting frees the shared name while the original record retains it; the managed refusal preserves records and RNG because the live model does not track all aliases; native purse merge can free a name still referenced by its original item. Successful allocation, explicit text/Cancel and caller source-removal distinction now have original callback/whole-transfer comparisons. Ground Drop1028:07d0/0ed0 now has bounded whole-caller ordinary bag-to-ground and quantity comparisons; actor occupancy, allocation failure and checked-insertion rollback remain unestablished. Quantity Buy has bounded prepared-state whole-caller coverage, not naturally generated stock/public-route proof; container-take currently combines the independently compared quantity core with the existing transfer composition.; Native item-drop harness coverage does not yet recover1020:0ed0 actor-occupied destination handling,1028:07d0 allocation failure, or checked1068:0162 insertion failure/rollback; these fail explicitly in the development driver rather than claiming successful parity.; 1058:1700 null-slot valuation and1068:1d74 sale predicate now have direct and whole-sale comparisons. Full-purse1068:1834 now follows live logical/DS aliases within represented storage; adjacent words/heap aliases remain unresolved.1088:0534 deposit alias ordering is recovered within represented storage. Selected1068:179a coin stacking no longer requires unrelated nonnull slots. Frozen junk case07 remains historically unvalidated and was not replayed or replaced.; Native1020:0ed0 post-action1038:1000/1058:1d72 warning is recovered for shared junk and ordinary retail sale completion; non-sale caller-tail integration beyond ordinary stock→bag Buy and the separately validated direct bag/freehand7/actual-belt transfer remains unestablished by older direct-core harnesses.; Native1020:0ed0 non-sale transfer branches beyond bounded direct bag/freehand7/actual-belt transfer and equipment-conflict preflight remain partial; successful general equipment134c/1422 effects and full caller composition are not established by the recovered sale caller. Ordinary retail sale confirmation,1068:1956 knowledge,052a descriptor-counter and1070:2c6a reconditioning/discard are separately integrated and validated. Historical shop7 unidentified traces remain helper-composition coverage only and do not establish those remaining callers.; Remaining whole1020:0ed0 arbitrary object-window/fixed-slot contexts, opened-bag LIST target and callback-driven window lifecycle/selection changes are not established by the bounded direct bag/freehand7/actual-belt adapter. Native179f menu04c4 is not a whole-menu proof: the existing native drag envelope uses unsuccessful USER CreateMenu unless its separate menu envelope is enabled. Existing container-take direct compositions remain partial.; Native1020:0ed0 bag13/purse14 icon currency/quantity compositions and arbitrary object-window targets remain partial. Ordinary fixed-slot0..12 destinations and ordered removal/activation now have shared whole-caller comparisons; this does not establish the icon/currency and arbitrary-window compositions.; 1058:176a/1822 adjacent-segment denomination/container storage and borrowing past four purse slots;1068:1834 adjacent-segment source/target storage and179a denomination indices beyond the four represented slots. Layout validation can still refuse malformed/unrepresented containers before mutation; native valid capacity failure preserves earlier successful transfers. Selected179a/18f6 credits/stacks and1088:0534 live deposit clears are recovered for the compared logical/DS arena ranges. Native heap aliases and word operands beginning at0xffff remain separate unresolved storage semantics.; 1088:0ab6→1018/1020:0ed0 inventory caller ownership when phase1 retains05ae0/7: native Drop interprets merchant index directly; no resetting caller has been established. Whole-Drop native comparisons require05aeffff. Managed phase-invariance alone does not prove faithful equivalence for the retained-index envelope.; 1048:00ca(mode1) merchant-phase MessageBox ownership for dynamic inventory-warning text remains unvalidated; the new ordinary merge-warning comparisons establish gameplay-phase text/name and failed-ancestor behavior, not arbitrary window/modal equivalence.; Native1028:09dc inventory-window owner ancestry outside represented item records or with cycles remains unresolved; theft and sale refuse atomically.; 1040:17f8 ->1068:0066 frees a forced-drop item when the object table or destination is full; shared custom-name handles require native local-heap lifetime and 10b0:2286 serialization before that failure can be admitted. |
| e1-town-merchant-dispatch | 1088:0b70 | Town retail and junk-store dispatch with partial inventory trading dependencies | captured-only | 1088:0ab6 merchant descriptor indices beyond the supplied eight-entry table require native DS alias storage before a phase transition may close them.; 1030:23b0 allocation-pressure and wider transfer caller continuations remain partial; see e1-container-transfer. Native1058:1700 null-slot sale valuation is now compared directly and through whole1020:0ed0. Active-wallet deposit/transfer purse invariants remain separate.; 1018:0f06 unresolved container ancestry/window-table storage; broader oldphase2→phase4 caller composition remains unintegrated (known logical destruction is recovered).; Development sale-view adapter: native1020:1890–18d4 source selection precedes191c→1058:0bb0. General inventory-changing due-callback contexts need a pre-time selection seam; current post-response-count adapter is not proof for those contexts. Active phase2 is a caller-envelope qualification, not a scheduler-pause guarantee; all DS remains strict, with no selection/load mask.; 1088:0ab6 merchant contents alias requires adjacent-segment storage for a word beginning at DS:ffff, or unresolved logical handle storage. These cases refuse atomically; no native adjacent-segment heap model is claimed.; 1020:0bb4 ->1088:0250 default identification fee for kinds outside1..18 with a restored nonempty merchant2 target: recover the caller DX highword from native target columns/scroll/drop hit-testing. For the browser Identify button, an explicit top-left, unscrolled merchant target makes native1020:0bb4 supply DX0; cursed fixed-slot items can subsequently replace it via1068:14de. Other default-kind/quantity and native drag/scroll caller contexts remain guarded or unverified. |
| e1-bank-deposit | 1088:02b4 | Bank confirmation, recursive deposit-all currency and queued return | captured-only | 1058:1700/1088:0534 denomination aliases into native heap backing not represented by retained DS or logical records, and word operands beginning at DS:ffff crossing into adjacent segment storage. Named1700 boundary refuses atomically. Null-slot and repeated logical-handle deposit order within the represented arena is recovered; no independent held-out corpus for those newly recovered alias branches. |
| e1-inventory-window-save | 10b0:01fe | Application save format, inventory trees and logical window restoration | captured-only | Independently reserved valid-state validation of the complete1018:007a restore and10b0:06dd writer across nested inventory capacities and nonempty ground owners is not established by the development matrix.; Independent valid-state validation and arbitrary Win16 window/presenter/message lifecycles remain outside this development proof; native save ancestry for non-player-root ordinary windows is not a valid player-slot path.; 10b0:0ba6 handling of externally supplied non-phase1 streams remains unmodeled. Native writer01fe:0217..021e rejects non-phase1 before any file access, so such streams are not established original-game save outputs; pending modal/animation/running Save ownership remains separate; ordinary door/examine/disarm and active spell-target Save are recovered in its declared successful file host.; 10b0:0ba6 original GLOBALALLOC failure/disk fallback, and allocator exhaustion beyond the managed logical handle range remain unrecovered; successful memory-mode dual-descriptor streams are recovered.; 10b0:2190/2286/22e6 inventory ownership/stack/allocation failure behavior beyond managed depth255 and node32767 safety bounds is not recovered. Original 10b0:2190/22e6 serialized and restored 260, 300 and 700 nested containers with a controlled DS/SS and successful packed-allocation host, establishing that depth255 is not a native validity limit; full caller stack and allocation-failure boundaries remain unrecovered.; 1000:019c ->1038:04a4 File Save/Save As3d/3e with pending non-target cast/selector or1058:1398 spell-choice ownership remains unverified. Native01fe/0ba6 serializes032a/0830/queued actions, but the public pending-interaction Save guard is a port limitation until the complete input/continuation is compared, not an established native prohibition. |
| e1-disarm-trap | 1040:0bf2 | Disarm Trap target command and resolution | captured-only | 1040:0d12 whole Disarm caller: independently reserved held-out arithmetic, scheduler interruption and queued trap continuation coverage remains unvalidated. |
| e1-run-scroll-paint | 10a0:03aa | Synchronous window painting and terminal score/window continuation | stub | 1068:0066 terminal cleanup of shared custom-name allocations requires original local-heap ownership and handle reuse; preflight refuses before releasing world, player or merchant inventories.; 1000:0d30 phase2 default-window and phase7 painter; failed/uninitialized native1058:1e92 compatible-DC acquisition remain unrecovered contexts.; 1018:0000/1020:0000 terminal parent/child WM_DESTROY dispatch for unbound/imported inventory hosts without declared owned callbacks; known software/public host callbacks are connected.; 1008:260c/26ec physical score-file partial-transfer and publication-failure continuation; the staged store explicitly refuses post-open I/O failure.; 10a0:23a6 symbols ! and apostrophe inherit their first-stroke pen for arbitrary externally supplied DC contexts. The ordinary registered dungeon window uses a common DC with the documented default BLACK_PEN; nondefault external DC contexts are not modeled. |
| e1-sort-pack | 1068:1b7c | Sort Pack menu command and stable inventory insertion sort | stub | 1038:04a4 inherited0330 nonmovement repeat needs a faithful potentially unbounded caller continuation across host requests. Native1058:0ff6 is the recovered actor scan, not an input poll; no generic Escape stop is established. USER sent-message/modal reentrancy and failed/clipped cursor API histories remain separate from the declared virtual host. |
| e1-examine | 1048:062a | Examine target lifecycle and ordered map descriptions | stub | 1058:0066 failed GetCursorPos/ScreenToClient residual caller-stack provenance,1058:01c2 unsuccessful/clipped desktop pointer placement, and full USER message-loop ownership remain unestablished. The declared successful virtual host now supplies and retains a current pointer for queued1a and0eb2, with no captured/player-position fallback.; 1038:04a4 inherited nonmovement repeat requires its potentially unbounded caller continuation;1058:0ff6 is an actor scan and provides no Escape/input poll. Reentrant USER/modal ownership and stacked XP/blocking-selector input remain separate. Existing ordinary movement tails retain their recovered Run ownership. |
| e1-item-factory-dispatch | 1068:07c2 | Episode I item creation dispatcher and complete native kind inventory | captured-only | 1068:07c2 native allocation/lock/growth failure continuations and independent held-out validation remain unresolved; successful original20-kind dispatch, recursive mode/content and category staging semantics are recovered.; 1068:07c2 and kind-specific constructor intermediate live writes and broader native validation of staged allocations and growth across all kinds remain unrecovered.; 1068:0000/00a8 allocation failure and downstream record-growth/insertion failure continuations beyond the current successful logical allocation model. |
| e1-fountain-command | 1088:2134 | Drink command terrain-category effect dispatch and depletion | captured-only | 1088:2134 ->1088:2184 LocalLock failure continuation and1080:0000 reverse-effect queue allocation-error continuations under native memory exhaustion remain unmodeled. |
| e1-name-object | 1030:1236 | Name Object caller and naming dialog | captured-only | Supplied KRNL386 segment1:8ac4/370c movable-handle allocation and segment1:8cd5/373b free-list operations depend on segment1:9291 block allocation, heap initialization, compaction and allocation-failure/retry behavior; recover and validate the complete live heap before admitting dangling shared-name continuations.; KRNL386 1:8cb1 ->1:9355 continuation after 1:8c9e resolves a compaction-discarded source to zero remains unrecovered and refuses atomically. One prepared heap reaches nested compaction 1:8f4c/8efb; after a validated no-write scan acceleration it returns zero with DS:0006 cleared. The general continuation and native allocation-error host remain unresolved.; KRNL386 1:8be5 discarded-handle allocation with low flags outside the recovered set remains unrecovered and refuses atomically.; KRNL386 1:8b9f error-host continuation for zero-size locked reallocation or a rejected discard notification remains unrecovered and refuses atomically.; 1060:51d4 ->1058:1f58 allocation-pressure/retry and zero-result continuation, unresolved/shared custom-name heap lifetime across clones, and independent held-out whole-window validation remain missing. |
| e1-gameplay-options | 1030:2a40 | Options dialog13E checkbox initialization and commit | captured-only | 1048:020a successful description-window GetDC/DrawText0450 measurement for nonempty message history; 1000:1810 zero-font-height division failure continuation. Native child-host repaint, application INI preference persistence and independent held-out whole-window validation remain partial. |
| e1-story-review | 1030:2930 | Review Story13D and owned text-window lifecycle | captured-only | 1000:0ab7 queued nonmovement actions other than single Wait, repeated Wait, and queued stair transitions or encounters after a review-owned ending remain unverified; 1000:1dbe WinHelp context10D, original Win16 sibling destruction order and resource/window failure-host outcomes remain unverified. Directional movement, stopped stair commands and single Wait continue after the save loop under bounded caller comparison.; Independent held-out whole-window validation remains incomplete. Shared successful campaign/review modeless text transitions now preserve separate owner collections; Win16 sibling destruction ordering and failure-host paths remain separate.; 1088:1aee history writes at1b00 outside its mapped16-slot region require the DS-address alias operation. Native LoadResource/LockResource/CreateWindow failure outcomes under provider/resource exhaustion remain unvalidated; natural absent FindResource and missing-page repaint returns are recovered separately. |
| e1-character-details | 1030:1b90 | Character Details resource135 and name edit | captured-only | 1030:0e16 custom icon BMP/DIB file loading and changed-path dialog135 preview/chooser continuation are not integrated. Name-only editing preserves an existing custom flag/path/handle, or clears the default-icon path first byte and uses the existing sex-specific logical scene asset. Existing custom-icon bitmap content is not rendered in this dialog from a raw imported HICON; no default preview substitutes for it.; 1030:2bf0 nonzero attribute indices23..31 read beyond the shipped CS table allocation. Known shipped table rows and the nested Attributes modal are recovered; unrepresented CS storage refuses atomically.; 1038:04a4 nonmovement repeats and queued host-pointer commands13/14/1b remain guarded by their owning continuations. MENUbc OK/Cancel plus ordinary queuedWait40 are composed and native-compared; this is not all possible outer command/modal histories.; Actual USER allocation/activation and custom-icon preview/file picker/help lifecycle are outside the successful software dialog host; Help is excluded by the adopted public-command scope. Shared queued-input repeat/host limitations retain their existing operation guards.; 1030:1b90 modal owner message routing with existing modeless story windows remains outside the declared native host. The browser/server currently refuse story navigation until Character Details returns; this is not a claim about every Win16 sibling enablement history. |
| e1-spell-menu | 1030:27ca | Customize Spell Menu resource13b | captured-only | 1038:04a4 nonmovement repeat and unresolved queued host-pointer continuations retain their owning operation guards. Dialog Done executes the connected shared queued dispatcher, not every native command history.; 1030:27ca actual USER dialog allocation failure, listbox allocation failure and sibling-window activation/lifetime remain outside the declared successful host. Help is excluded by the adopted public-command scope.; 10a8:0580 existing shortcut values outside -1/0..35 require original DS alias storage beyond the shipped table and refuse explicitly. |

### Item factory dispatch cases

general: 0, captured-only: 20, stub: 0, not-started: 0

| Kind | Native jump target | Native callee | Status | Implementation |
| --- | --- | --- | --- | --- |
| 1 | 1068:0898 | 1070:131e | captured-only | ConsumableItemFactoryRules.Create |
| 2 | 1068:08ae | 1070:193e | captured-only | ConsumableItemFactoryRules.Create |
| 3 | 1068:08c4 | 1070:212e | captured-only | ChargedItemFactoryRules.Create |
| 4 | 1068:08da | 1070:1e1e | captured-only | ChargedItemFactoryRules.Create |
| 5 | 1068:08f0 | 1070:0000 | captured-only | EffectItemFactoryRules.Create |
| 6 | 1068:0906 | 1070:23ea | captured-only | WeaponFactoryRules.Create |
| 7 | 1068:091c | 1070:02ac | captured-only | EffectItemFactoryRules.Create |
| 8 | 1068:0932 | 1070:1c3c | captured-only | EffectItemFactoryRules.Create |
| 9 | 1068:0948 | 1070:10e4 | captured-only | EffectItemFactoryRules.Create |
| 10 | 1068:095e | 1070:07ea | captured-only | EffectItemFactoryRules.Create |
| 11 | 1068:0974 | 1070:0eda | captured-only | EffectItemFactoryRules.Create |
| 12 | 1068:098a | 1070:0900 | captured-only | EffectItemFactoryRules.Create |
| 13 | 1068:09a0 | 1070:1804 | captured-only | EffectItemFactoryRules.Create |
| 14 | 1068:09b6 | 1070:068a | captured-only | EffectItemFactoryRules.Create |
| 15 | 1068:09ce | 1070:0470 | captured-only | ContainerFactoryRules.CreateEmpty / ContainerContentRules.Populate |
| 16 | 1068:09e4 | 1070:0a58 | captured-only | ContainerFactoryRules.CreateEmpty / ContainerContentRules.Populate |
| 17 | 1068:09fa | 1070:0e92 | captured-only | FixedRecordItemFactoryRules.Create |
| 18 | 1068:0a10 | 1070:1fda | captured-only | CurrencyFactoryRules.Create/CreateRandom |
| 19 | 1068:0a26 | 1070:12d4 | captured-only | FixedRecordItemFactoryRules.Create |
| 20 | 1068:0a3c | 1070:1da2 | captured-only | Kind20ItemFactoryRules.Create |

### Fountain table slots

general: 0, captured-only: 50, stub: 0, not-started: 0

| Category | Subtype | Native table entry | Effect | Parameter | Status |
| --- | --- | --- | --- | --- | --- |
| 5 | 0 | 1088:2428 | 0 | 0 | captured-only |
| 5 | 1 | 1088:2431 | 105 | 0 | captured-only |
| 5 | 2 | 1088:243a | 105 | 12 | captured-only |
| 5 | 3 | 1088:2443 | 32 | 5 | captured-only |
| 5 | 4 | 1088:244c | 105 | 6 | captured-only |
| 5 | 5 | 1088:2455 | 105 | 8 | captured-only |
| 5 | 6 | 1088:245e | 105 | 1 | captured-only |
| 5 | 7 | 1088:2467 | 105 | 9 | captured-only |
| 5 | 8 | 1088:2470 | 105 | 14 | captured-only |
| 5 | 9 | 1088:2479 | 60 | 50 | captured-only |
| 5 | 10 | 1088:2482 | 64 | 50 | captured-only |
| 5 | 11 | 1088:248b | 32 | 15 | captured-only |
| 5 | 12 | 1088:2494 | 105 | 27 | captured-only |
| 5 | 13 | 1088:249d | 4 | 65531 | captured-only |
| 5 | 14 | 1088:24a6 | 5 | 65531 | captured-only |
| 5 | 15 | 1088:24af | 6 | 65531 | captured-only |
| 5 | 16 | 1088:24b8 | 7 | 65531 | captured-only |
| 5 | 17 | 1088:24c1 | 4 | 5 | captured-only |
| 5 | 18 | 1088:24ca | 5 | 5 | captured-only |
| 5 | 19 | 1088:24d3 | 6 | 5 | captured-only |
| 5 | 20 | 1088:24dc | 7 | 5 | captured-only |
| 5 | 21 | 1088:24e5 | 32 | 25 | captured-only |
| 5 | 22 | 1088:24ee | 105 | 30 | captured-only |
| 9 | 0 | 1088:2335 | 0 | 0 | captured-only |
| 9 | 1 | 1088:233e | 105 | 0 | captured-only |
| 9 | 2 | 1088:2347 | 124 | 0 | captured-only |
| 9 | 3 | 1088:2350 | 32 | 5 | captured-only |
| 9 | 4 | 1088:2359 | 105 | 26 | captured-only |
| 9 | 5 | 1088:2362 | 105 | 6 | captured-only |
| 9 | 6 | 1088:236b | 105 | 8 | captured-only |
| 9 | 7 | 1088:2374 | 105 | 1 | captured-only |
| 9 | 8 | 1088:237d | 105 | 9 | captured-only |
| 9 | 9 | 1088:2386 | 105 | 14 | captured-only |
| 9 | 10 | 1088:238f | 60 | 50 | captured-only |
| 9 | 11 | 1088:2398 | 64 | 50 | captured-only |
| 9 | 12 | 1088:23a1 | 104 | 65535 | captured-only |
| 9 | 13 | 1088:23aa | 32 | 15 | captured-only |
| 9 | 14 | 1088:23b3 | 105 | 27 | captured-only |
| 9 | 15 | 1088:23bc | 4 | 65526 | captured-only |
| 9 | 16 | 1088:23c5 | 5 | 65526 | captured-only |
| 9 | 17 | 1088:23ce | 6 | 65526 | captured-only |
| 9 | 18 | 1088:23d7 | 7 | 65526 | captured-only |
| 9 | 19 | 1088:23e0 | 4 | 10 | captured-only |
| 9 | 20 | 1088:23e9 | 5 | 10 | captured-only |
| 9 | 21 | 1088:23f2 | 6 | 10 | captured-only |
| 9 | 22 | 1088:23fb | 7 | 10 | captured-only |
| 9 | 23 | 1088:2404 | 32 | 25 | captured-only |
| 9 | 24 | 1088:240d | 105 | 30 | captured-only |
| 9 | 25 | 1088:2416 | 103 | 0 | captured-only |
| 9 | 26 | 1088:241f | 106 | 0 | captured-only |

### Special-room definitions and fixed callers

23 definitions, 14 shapes, 18 level-table slots. Status is placement/application coverage, not data-reader completeness.

| Definition | Native table entry | Shape | Status |
| --- | --- | --- | --- |
| 0 | 10b8:006e | 0 | captured-only |
| 1 | 10b8:0087 | 3 | captured-only |
| 2 | 10b8:00a0 | 4 | captured-only |
| 3 | 10b8:00b9 | 2 | captured-only |
| 4 | 10b8:00d2 | 5 | captured-only |
| 5 | 10b8:00eb | 7 | captured-only |
| 6 | 10b8:0104 | 9 | captured-only |
| 7 | 10b8:011d | 8 | captured-only |
| 8 | 10b8:0136 | 11 | captured-only |
| 9 | 10b8:014f | 6 | captured-only |
| 10 | 10b8:0168 | 11 | captured-only |
| 11 | 10b8:0181 | 13 | captured-only |
| 12 | 10b8:019a | 6 | captured-only |
| 13 | 10b8:01b3 | 0 | captured-only |
| 14 | 10b8:01cc | 6 | captured-only |
| 15 | 10b8:01e5 | 6 | captured-only |
| 16 | 10b8:01fe | 6 | captured-only |
| 17 | 10b8:0217 | 1 | captured-only |
| 18 | 10b8:0230 | 10 | captured-only |
| 19 | 10b8:0249 | 7 | captured-only |
| 20 | 10b8:0262 | 12 | captured-only |
| 21 | 10b8:027b | 6 | captured-only |
| 22 | 10b8:0294 | 3 | captured-only |

| Level | Table pointer | Fixed definitions |
| --- | --- | --- |
| 6 | 1050:03b3 | 18 |
| 10 | 1050:002b | 9 |
| 13 | 1050:045b | 2 |
| 15 | 1050:0423 | 22 |
| 17 | 1050:03eb | 18 |
| 20 | 1050:037b | 0 |

## Episode 2

general: 0, captured-only: 6, stub: 2, not-started: 0

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e2-scene-composition | 1088:03e0 | EpisodeTwoSceneGraphicsRecovery | captured-only | 1088:03e0 scene ordering and 1088:089e terrain/entity/item composition for arbitrary valid world states.; 1088:0e74 compatible-bitmap selection and composition where it affects scene or gameplay state. |
| e2-player-melee | 1028:0000 | Episode Two player melee and attack narration | captured-only | 1028:0000 player melee dispatch, 1028:14c2 hit resolution and 1028:1608 lethal handling for arbitrary valid actor records and native text templates. |
| e2-thief-turn | 1078:5262 | Episode Two thief action | captured-only | 1078:5262 theft dispatch and its native creature turn/movement dependencies for valid thief records on any floor. |
| e2-actor-scheduler | 1040:0bb6 | Episode Two actor scheduler | captured-only | 1040:0bb6 due-actor scheduling and native actor dispatch for all valid creature states and floor configurations. |
| e2-player-expiry | 1068:02e4 | Episode Two player expiry queue and callbacks | stub | 1068:070a player expiry callbacks and their valid producers, including Rune of Return level transitions and queued rollover on arbitrary floors. |
| e2-timed-effects | 1080:070a | Episode Two timed-damage queue callbacks | stub | Determine semantics and provenance of Episode Two timed queue callback type0x21 and any other C2-only timed effect record types. |
| e2-application-save | 1098:0e0c | EpisodeTwoApplicationSaveRecovery | captured-only | Imported active floors above Level 23, disk caches, shop stock, custom icons and inventory windows. |
| e2-projectile-target | 1020:04a4 | Episode Two projectile spell targeting | captured-only | 1020:04a4 projectile timing, blast victims beyond the Level 26 Gruesome Troll, multiple kills in a single blast and other generated-floor spells. |

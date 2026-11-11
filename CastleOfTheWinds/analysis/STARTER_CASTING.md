# Episode I starter spell casting

Source: `CASTLE1.EXE`, SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. Direct Ghidra fallback after the documented REA NE rejection; assembly is authoritative. Static exports live in `evidence/ghidra/episode-1-starter-{casting,targeting,light,animations}`.

## Entry, mana and time

`WNDPROC` menu commands 0x95..0x9e resolve signed spell indices from the ten slots at DS081c..082f and ignore -1. `10a8:00e4` is the cast entry. It reads learned mana cost as **signed byte** at `DS063e+12*index`; the six initial learned spells all cost one. Action time is a **signed word** at `DS0640+12*index`.

At 010b..012b, insufficient mana prompts `1058:1d72(4,0x3f4,0x3f5,window)`; reply 7 cancels before mutation. Otherwise 012e subtracts cost with 16-bit wrapping. If the resulting signed mana is negative, RNG(100) is compared against the **signed low word** of `mana * -20`. A successful comparison calls RNG(6)+5 and applies effect `1080:070a(0,1,4,0,amount,6)`: reverse modifier-component Constitution change. The mana status refresh request is 1, even when the subtraction wraps to a positive value.

For time >100, 0178..01a0 scales with `1058:10b8` and calls scheduler `1058:0bb0(mode1,cost)` before dispatch. Failure emits 0x27f and returns after the mana debit. Otherwise dispatch is `10a8:01e0(1,index)`. An immediate result (return0) pays remaining nonzero time through scheduler mode0. A targeting result (return1) stores remaining time at DS032e and defers that charge until target completion.

`1000:1e2e`, called with the record's word at offset10 by dispatch and target completion, is an actual no-op body; do not treat it as the scheduler.

## Six starter routes

| Index | Original name | Time | Dispatch | Result |
|---|---|---:|---|---|
|0|Heal Minor Wounds|50|`1080:070a(1,0,8,0,20,100)`|Immediate|
|1|Detect Objects|300|`10a8:0f68`|Immediate, prepaid time|
|2|Light|50|`10a8:07b4(2)` then `10a8:0caa(x,y)`|Targeted|
|3|Magic Arrow|50|`10a8:07b4(3)` then `10a8:0808(x,y,0)`|Targeted|
|4|Phase Door|50|`10a8:11bc`|Immediate|
|5|Shield|50|`10a8:0e90(1)`|Immediate|

`07b4` emits message206, switches cursor/capture, sets DS032a=0x29, DS0830=index, DS0098=6 and calls1058:0252(1). It first switches phase to1 if necessary. `0332` resolves clicked map coordinates through1058:0066, beeps and preserves pending cast on invalid coordinate; otherwise releases capture, clears0098, dispatches target effects, pays DS032e time, then clears0830=ffff/032a=0.

## Learned Detect Traps

The shipped spell row9 has name id`0x1ff`, tier2, mana-cost basis2 and action time300. `10a8:01e0(1,9)` calls `10a8:1036`, sharing the native Detect Traps scan with potion/scroll effect95. The learned-spell cast pays its scaled300 time through scheduler mode1 before dispatch, then runs the12-frame reach128 ring and trap scan. Far-trap checks use the shared gameplay RNG; browser frames resume the scan only after the last ring frame.

## Learned Neutralize Poison

The shipped spell row12 has name id`0x2a4` (“Neutralize Poison”), tier2, mana-cost basis3 and action time50. `10a8:01e0(1,12)` dispatches effect`0x78` through `1080:070a`; that calls the gated `10a8:2470` particle animation, removes every type32 entry from `DS:0504` and `DS:0506`, and emits original message900. `10a8:00e4` charges the scaled50 action after dispatch. The session exposes the learned spell and resumes the original particle batches, including their `RNG(32), RNG(32), RNG(8)` draws.

`check_neutralize_poison_cast.py` executes40 complete native casts with confirmation/overdraw, both poison lists, animation gates, message output and scheduler advancement. `NeutralizePoisonCastSelfTest` compares cast state, particle points/RNG, scaled time and every retained heap record; its session check covers learning, cast availability and deferred completion. The fixture uses synthetic type32 list records and deterministic time; GDI operations are shimmed, so native Windows rasterization and visible browser appearance are not established. Other unsupported spell indices still refuse explicitly.

## Resistance-spell dispatcher

Native `10a8:01e0` routes indices18–22 through `10a8:13a4`. All five direct dispatcher arms use the shipped50-unit action time. The handler runs palette animation `10a8:2470`, applies `1080:146c(0,1,index-18)` to resistance words at `DS:4918, 491a, 491c, 491e, 4920`, then inserts a matching type35–39 reverse callback through `1080:0000` for player level+10. Since50 is not above100, `10a8:00e4` charges scaled time through scheduler mode0 after the effect and expiry have been applied.

Only rows18–20 (“Resist Fire”, “Resist Cold” and “Resist Lightning”) are available to the native learned-spell path: their `DS:063e+12*index` bytes start at`0xff`, which the native spell-learning choices accept. Rows21/22 (“Resist Acid” and “Resist Fear”) start at`0xfe`; native learning omits them and the managed session keeps them unavailable. The fixture also executes the original direct dispatcher arms for21/22 by assigning a synthetic learned mana byte, but it does not claim those casts are playable.

`check_resistance_spell_cast.py` records40 complete native calls, including mana prompts/cancellation/overdraw, signed resistance boundaries, particle positions/palette/RNG, original messages, dynamic expiry duration and scheduler/calendar state. `ResistanceSpellCastSelfTest` replays the24 calls for learnable indices18–20 and verifies the16 synthetic direct calls for21/22 remain guarded in managed code; session checks learn and cast the three available spells through `SpellLearningRules`. The fixture controls level, mana, resistance and time and uses deterministic clock/GDI shims; Windows rasterization and live browser appearance remain unverified. Other unconnected spell indices still refuse explicitly.

## Learned Levitation

The shipped row11 is “Levitation,” with tier2, mana-cost basis2 and action time50. `10a8:01e0(1,11)` calls `10a8:116a`, which applies `1080:146c(0,1,11)` to `DS:492e`, inserts the reverse type62 callback through `1080:0000` for player level+15, then the cast wrapper charges its scaled50 action through scheduler mode0. The cast has no particle animation. Its native start and expiry messages are “You float into the air!” and “You float gently to the ground”.

`check_levitation_spell_cast.py` records32 complete `10a8:00e4` calls across mana prompts/cancellation/overdraw, signed status values, levels and scheduler advancement. `LevitationSpellCastSelfTest` compares message order, mana/RNG/time, status, current expiry, map/object state and every retained heap record, then learns index11 and verifies the session Cast route and immediate level+15 expiry. The oracle uses normal seeded RNG, inactive creatures and successful presentation shims; it does not establish Windows rendering or live HTTP/browser behavior. Other unsupported spell indices remain guarded.

## Healing

Actual `1080:0abe..0b2c` computes:

- percent = unsigned `low16(maximumHealth * 20) / 100`;
- amount = max(8,percent);
- result = min(unsigned low16(health+amount), unsigned maximumHealth).

Thus even the addition wraps before the cap; do not substitute saturating arithmetic. The branch calls animation2470(player), emits format69 with original text383, and refreshes health status0. `SpellCastingRules.HealMinorWounds` translates the arithmetic only.

## Learned Heal Medium Wounds

The shipped row14 has name id`0x28b` (“Heal Medium Wounds”), tier3, mana-cost basis3 and action time50. `10a8:01e0(1,14)` calls `1080:070a(1,0,16,0,40,100)`. The native `case100` body uses `low16(maximumHealth*40)/100`, the larger of that value and16, a low-word health addition, and the maximum-health cap; it calls the same gated `10a8:2470` animation and emits “You feel healthier!” before the wrapper charges scaled50 time.

`check_healing_cast.py --medium` executes72 complete native casts with confirmation/overdraw, health/maximum-health boundaries, animation RNG and scheduler state. `HealingCastSelfTest` replays the full data/heap snapshots and verifies the learned index14 session action and deferred completion. The native fixture uses synthetic health values and deterministic time; Windows GDI drawing and browser appearance remain outside its scope.

## Learned Heal Major Wounds

The shipped row27 is “Heal Major Wounds,” tier4, mana-cost basis5 and action time50. Native `10a8:01e0(1,27)` calls `1080:070a(1,0,24,0,60,100)`, sharing the healing callback, 100-point animation, “You feel healthier!” message and scaled50 action. Learned at level12, the native cost formula produces4 mana. Managed casting now uses the shared healing rule and supports this learned row.

`check_healing_cast.py --major` executes72 complete Episode I native casts spanning confirmation/overdraw, health and maximum-health boundaries, animation RNG and scheduler state. `HealingCastSelfTest` compares complete state and heap, then learns index27 from the native level12 choice list and finishes the session animation. Synthetic health/mana and deterministic time remain the fixture limits; Windows drawing and browser appearance were not checked.

## Learned Healing

The shipped row30 has name id`0x2a7` (“Healing”), tier5, mana-cost basis6 and action time50. `10a8:01e0(1,30)` calls `1080:070a(1,0,32,0,100,100)`. Native case100 uses `low16(maximumHealth*100)/100`, the larger of that value and32, a low-word health addition and the maximum-health cap; it shares the gated `10a8:2470` animation, “You feel healthier!” text and scaled50 action with index14.

`check_healing_cast.py --healing` executes72 complete native casts with confirmation/overdraw, health/maximum-health boundaries, animation RNG and scheduler state. `HealingCastSelfTest` compares all replay state and heap records, then learns index30 at level10 (mana cost7) and checks the session cast through animation completion. Synthetic health inputs and deterministic time are fixture boundaries; Windows GDI drawing and live browser appearance were not checked.

## Shield

`0e90` counts matching active/pending delta-expiry records with type3 and parameter -6. At count >=5 it emits message13c and still follows the caller's ordinary time/mana charging. Otherwise animation228a(player) precedes `1080:118e(0,0,6,3)`: type3 formats text36f and adds6 to defense DS4d0e. Expiry `1080:0000` inserts type3/parameterfffa/arg0=0/arg1=0 with duration **level+10** for a spell cast (duration10 for its nonspell caller). Existing delta queue rules apply. The expiry handler reverses defense by applying -6 directly, with text370.

## Light and other effects

Light's target is ray-clipped by13fe(mode0), an integer line walk stopping at terrain predicate10a0:2260; it does not stop for occupants in this mode. At a target without flag20,0caa clips a 3x3 square: terrain1->2,10->11, or predicate2236-accepted terrain adds0x1b; every square's flags OR6. Target flag20 instead invokes room illumination19ea and possibly player visibility1776. Map invalidation follows.

Detect Objects0f68 animates2096 then scans full map at stride64; for each object index, it locks the corresponding record and sets tile flag2 if record word+2 is nonzero. It invalidates map and emits message379. Phase Door11bc invokes3854(0),122c(newcoords,current), movement0780, optional flag4d1a bit1 around redraw, then3854(1); its destination-selection helper and the Magic Arrow0808/projectile path are now covered by [PHASE_DOOR.md](PHASE_DOOR.md) and [MAGIC_ARROW.md](MAGIC_ARROW.md).

## Verification and integration boundary

`check_spell_casting.py` executes original mana code00f3..0173 with the actual original RNG and multiply helper; only confirmation, attribute-effect application and status boundaries are shimmed/logged. The 8,192-case digest includes accepted/prompt/status/drain, resulting mana and RNG state: `d3eadfbb09ae1779302187e74535824b91c30596f93e62429cec36b7b0deaf06`.

It separately executes original healing arithmetic0abe..0b2c, logging/skipping animation/text/status calls; 8,192 cases match `89a97f9c83d0440af7a38d4780f7450b8647ba70d99de8d494fee261a942d42e`. C# `SpellCastingSelfTest.Run(games)` reproduces both digests and pins source slices. These are bounded arithmetic/request tests, not a complete cast oracle.

**Animations can consume gameplay RNG.** Shield228a calls RNG(32) twice per drawn point,100 points per wall-clock-driven outer iteration, when DS00b6 !=0 and phase4eb6==1 and GetDC succeeds. Omitting this helper changes subsequent gameplay RNG in that configuration. Its genuine disabled-animation path avoids those calls; preserve explicit configuration rather than pretending all animation calls are harmless. Healing2470 has the same animation/phase/GetDC gates and consumes RNG(32), RNG(32), RNG(8) for each of100 pixels per wall-clock-driven iteration. Detect2096's recovered draw path consumes no gameplay RNG; Windows rasterization remains outside these fixtures.

The arithmetic-only tests above were the first checkpoint. The current session connects all six starter spells and learned indexes8 Detect Monsters,9 Detect Traps,11 Levitation,12 Neutralize Poison,14 Heal Medium Wounds,18–20 Resist Fire/Cold/Lightning and30 Healing; rows21/22 remain unavailable as recorded above. Other unsupported spell indices still refuse until their native dispatch paths are recovered.


## Full healing engine verification (2026-10-17)

The full native call corrects the earlier attribute interpretation: overdraw effect type **6** means attribute index **2, Constitution**. Type5 is Intelligence. Native output is “You feel frailer!”, and the lasting modifier is DS4cf2. `StarterSpellMana.ConstitutionDrain` now names that request correctly; the original cost-one digests remain unchanged.

`check_spell_casting.py` also executes 8,192 cases spanning every signed cost byte, preserving cancellation, signed comparisons, 16-bit wrapping and exact gameplay RNG. Its additional digest is `d37e0edd831e0c0e1770e8a2896d63b4c17840ae9681ee56911a44785cffbfac`. Eligibility is deliberately outside this arithmetic slice; runtime rejects unlearned/disabled spell bytes.

`check_lasting_attribute_effects.py` executes complete1080:118e/15a0 for **1,536** Intelligence/Constitution base/modifier/delta/level/health cases. Real original text formatting and phase changes run. `PlayerAttributeEffects.Apply` matches component wrapping, current/maximum mana and health, original change/warning messages and both stat-depletion and derived-health death. The low-stat warning threshold is **below20**. Strength's inventory-capacity branch and other modifier flags are outside this adapter.

`check_spell_animations.py` executes the actual healing2470 and shield228a helpers for **48** deterministic-clock cases. `SpellAnimationRules.Batch/Continue` and `SpellAnimationSelfTest` match **8,400** point positions, healing palette entries, shield MoveTo/LineTo endpoints, clock-read counts, midnight rollover and final gameplay RNG. Option/phase/GetDC gates consume no RNG; failed clipping-region creation does not skip drawing. Each batch draws100 points before a clock check. Healing consumes RNG32/32/8, shield32/32. The clock helper1010:0a38 is **cdecl**: its shim returns without purging the argument, which the caller removes. GDI boundaries are successful logged imports; these tests do not prove native rasterization or real hardware timing. Detect2096's direct call graph has no RNG calls, and Detect Objects ring geometry/timing are compared by `DetectAnimationSelfTest`; Windows rasterization remains outside these fixtures.

`check_healing_cast.py` executes **72 complete native10a8:00e4 calls for each of Heal Minor Wounds, Heal Medium Wounds and Healing (indices0,14,30)** with real070a/118e effects, the original animation/RNG and scheduler/calendar. The animation clock is injected deterministically, presentation imports are shimmed, active queues/spawning are absent, and original creatures start inactive in the first48 cases. Each fixture covers confirmation cancellation, signed mana wrap, normal overdraw and five fatal Constitution-overdraw states; the two learned-heal fixtures also span health/maximum-health boundaries. Native execution continues through the healing effect and50-unit time charge even after fatal overdraw; death phase/reason remain set.

`LevelWorld` composes these recovered parts, and `OpeningGameSession` exposes the learned healing casts. `HealingCastSelfTest` compares acceptance, message order, animation points/clock reads, mana/health/attributes, death buffer, clock/calendar, RNG, object table/map and every logical heap record against all288 complete calls, plus learned index14,27 and30 session casts. The fixtures inject the animation clock and shim GDI; live browser appearance and native Windows rasterization were not checked. Other spell dispatches and later campaign systems remain unfinished.

## Learned Cold Bolt

The learned row7 uses cost3 and time50 in the native cast path. `10a8:01e0` enters the shared target selector; `10a8:0332` calls `10a8:0808(x,y,1)`. That executor uses attack type2, strength8 and spell name id`0x20a`, then follows the same hit, immunity, damage, hostility, kill and experience path exercised by Magic Arrow. `10a8:1602` selects projectile icon group230..233 for kind1. The managed Episode I route now connects this entry, cursor validation/cancel, deferred target effect and projectile presentation.

`check_cold_bolt_cast.py` captures96 complete native entry/target/cancel/effect/scheduler traces. Fixture `cold-bolt-cast-episode-1.json.gz`, SHA256 `f1432655126a6b430d4cc75e85829c7d46afe774257d5a1a32f37676b20fac1e`. It uses synthetic learned mana/time rows and presentation/API shims; the traces cover target outcomes and active-creature turns, but do not establish Windows GDI rendering or campaign spell-learning availability. The managed fixture replay compares player data and heap records, messages, time, RNG and deferred animation behavior. `OpeningColdBoltSelfTest` also checks public session learned-spell visibility, cancel, projectile frames, original resource-group resolution, retry behavior and deferred50-unit time.

## Learned Identify

Episode I spell index10 uses tier2, mana basis2, and600-unit cast time. `10a8:01e0` dispatches to `10a8:1308`, which calls the item selector mode`0x0f`, `1068:1956(3,item)`, and `1078:0808` before sending the identified name. The one-case fixture `identify-spell-cast-episode-1.json.gz` (compressed SHA256 `608f4436203311c765457192a47b690b154ba951fc15d64622984da9cb00c08e`, result SHA256 `ac6c5c607f1c61eb934b0a44021c90146d573d40a9a63096337476484f931e9a`) runs those native instructions for carried slot2's unidentified Normal Dagger. Only selector return and menu refresh are shims. `LevelWorld` reproduces its identified bit, 3-mana debit, 600 clock units and full captured data/heap state; the session exposes the item target and name. Managed casting currently admits only unidentified carried kind6 items. The learned row is seeded in the oracle; natural spell-learning reachability and native Windows dialog/rendering remain unverified.


## Learned Remove Curse

Episode I spell index17 uses native selector mode`0x19`, accepts a carried item where `(item[9] & 6) == 4`, and ORs its flags with`7`. `LevelWorld` connects the effect through the existing immediate-spell scheduler; `OpeningGameSession` exposes eligible direct carried-slot targets and sends the selected handle through the spell endpoint.

Fixture `remove-curse-spell-cast-episode-1.json.gz` runs the original cast wrapper, dispatcher, scheduler and `10a8:136c`; selector return is shimmed to carried slot2. It verifies the curse flag update, 4 mana, 600 time units and complete captured data/heap state. Compressed SHA256: `90b086704e8b3fbed5248ad51f4022d5a2883e1d5b68c41f76d09127774336a`. Native selector cancellation/rendering, nested-container targets and other item states remain unverified.


## Fire Bolt cast integration (2026-10-29)

Fire Bolt (spell index15) follows 10a8:00e4/01e0 entry, 07b4:0252 selection, 0332 completion and 0808 projectile kind3. Original instructions set attack class1 and damage12 (stack locals at 0808:08ac/08e9); 1602 selects icon group226..229. Kind3 also opens tile16 doors: flags bit2 selects terrain69 (`0x45`) or42 (`0x2a`), preserving other cell bytes, with message0x6f. `check_fire_bolt_cast.py` captures96 entry/target/cancel/scheduler cases. `check_fire_bolt_effect.py` adds192 clipping/hostility/damage cases plus102 casts across all51 recovered Episode I creature templates at1000 and1 HP; the direct effect fixture uses deterministic seed inputs and shims projectile/UI calls. The two effect fixture compressed SHA256 values are `497981cfde8ff13dc6176e8296b49310110ca0663f507fd3f2f8af9e09849d36` (192 cases) and `b53731725c57602353bd931ca66f0163fe029013f1d8e0f5f28e3591d9b8f720` (all templates). Release replay compares state, messages and complete logical heap. Presentation/rasterization and general browser/campaign behavior remain outside this evidence; other unrecovered spells remain refused.


## Lightning Bolt index16 (2026-10-29)

Native 01e0 dispatches index16 to 07b4; target handler0332 passes projectile kind2 to0808. Original 0808 kind2 loads attack class4, damage10 and text0x20b; 1602 selects icon group234..237. Nonzero projectile kind opens tile16 doors, changing the tile according to cell flag0x04. `check_spell16_cast.py` captures96 complete entry/target/cancel/projectile/scheduler calls with a synthetic learned row (cost3,time50). `check_lightning_bolt_effect.py` captures192 direct effect cases and102 traces across all51 recovered creature templates at1000/1 HP. Fixture compressed hashes: `e15ef7d78bab070dde7923ab7018a8197be028313a1847da5b13c99c75ade757`, `ccbffbe93adf4ceea702484e0b74787cf7722f9f1f28e614a2138cb102d70315`, `14e70e570ae8fb2d242d9133eec33bae33d9cd39e48868800d3f339c3bf4cecf`. Managed replay compares complete state and heap; the public session checks target cancellation, icon-group frames, deferred mana/time and retries. Synthetic mana and presentation shims remain fixture limits; learn-cost progression itself is covered by its separate native recovery.

## Cold Ball index13 cast and effect (2026-10-29)

Native 01e0 dispatches spell13 through the shared target selector, then 0332 calls 0808 with projectile kind4. The kind4 arm loads attack class2, damage16 and text0x20d for the primary tile; it then applies attack class2/damage8 to eight neighboring cells in native order and separately checks player proximity, cold resistance, damage and death reason (native subject0x210, “spell”). `check_spell13_cast.py` captures96 entry/target/cancel/scheduler traces in `spell13-cast-episode-1.json.gz` (compressed SHA256 `38d05e2352c195354c2fbb94c404a83e2aad0202bc24609d84574a4c1f8c24d4`). `check_cold_ball_effect.py` executes the original kind4 handler for16 neighbor cases,16 player splash cases and102 primary target/kill cases covering all51 recovered species; its fixture `cold-ball-effect-episode-1.json.gz` has compressed SHA256 `dcd7f49d09df91ed7435fb675773ecd8bd588d0af9d614755bf681b6b913a6cb`. The managed public session also matches target cancellation, overdraw, all9 projectile frames and deferred cost/time. Release replay compares state, messages, RNG and complete heap through both the direct effect and cast path. Controlled map/client state and projectile/input presentation shims limit the fixture; map-storage-edge splash and Windows rendering remain unsupported. Episode II Cold Ball is a separate route.

### Sleep Monster (Episode I index23)

Native `10a8:01e0` dispatches index23 through target mode to `10a8:2ffe`. The handler clips through terrain and live objects with `10a8:13fe`, checks species immunity mask`0x0200` through `1090:2c0c`, sets actor sleep state, and inserts local effect `(10,0x8c,actor,0,0)` through `1080:0000`. `check_sleep_monster_cast.py` captures96 native cast/target/cancel/scheduler states with the learned row and full logical heap; managed replay currently matches all96. The public route exposes cast, cancel, target, visibility-gated original narration and elapsed turns. Oracle setup pins only the closed-merchant UI sentinel at`0x5ae=0xffff` so the cast enters through `OpeningGameSession`; gameplay inputs are unchanged. Casts aimed at immune species`J` and target completion while another local effect is active remain atomically guarded pending native callback/queue comparisons.

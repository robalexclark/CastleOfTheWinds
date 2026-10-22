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

`LevelWorld` composes these recovered parts, and `OpeningGameSession` exposes the learned healing casts. `HealingCastSelfTest` compares acceptance, message order, animation points/clock reads, mana/health/attributes, death buffer, clock/calendar, RNG, object table/map and every logical heap record against all216 complete calls, plus learned index14 and30 session casts. The fixtures inject the animation clock and shim GDI; live browser appearance and native Windows rasterization were not checked. Other spell dispatches and later campaign systems remain unfinished.

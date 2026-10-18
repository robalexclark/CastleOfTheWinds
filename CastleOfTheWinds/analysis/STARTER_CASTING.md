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

## Healing

Actual `1080:0abe..0b2c` computes:

- percent = unsigned `low16(maximumHealth * 20) / 100`;
- amount = max(8,percent);
- result = min(unsigned low16(health+amount), unsigned maximumHealth).

Thus even the addition wraps before the cap; do not substitute saturating arithmetic. The branch calls animation2470(player), emits format69 with original text383, and refreshes health status0. `SpellCastingRules.HealMinorWounds` translates the arithmetic only.

## Shield

`0e90` counts matching active/pending delta-expiry records with type3 and parameter -6. At count >=5 it emits message13c and still follows the caller's ordinary time/mana charging. Otherwise animation228a(player) precedes `1080:118e(0,0,6,3)`: type3 formats text36f and adds6 to defense DS4d0e. Expiry `1080:0000` inserts type3/parameterfffa/arg0=0/arg1=0 with duration **level+10** for a spell cast (duration10 for its nonspell caller). Existing delta queue rules apply. The expiry handler reverses defense by applying -6 directly, with text370.

## Light and other effects

Light's target is ray-clipped by13fe(mode0), an integer line walk stopping at terrain predicate10a0:2260; it does not stop for occupants in this mode. At a target without flag20,0caa clips a 3x3 square: terrain1->2,10->11, or predicate2236-accepted terrain adds0x1b; every square's flags OR6. Target flag20 instead invokes room illumination19ea and possibly player visibility1776. Map invalidation follows.

Detect Objects0f68 animates2096 then scans full map at stride64; for each object index, it locks the corresponding record and sets tile flag2 if record word+2 is nonzero. It invalidates map and emits message379. Phase Door11bc invokes3854(0),122c(newcoords,current), movement0780, optional flag4d1a bit1 around redraw, then3854(1); its destination-selection helper still requires native verification. Magic Arrow0808/projectile handling also remains untranslated.

## Verification and integration boundary

`check_spell_casting.py` executes original mana code00f3..0173 with the actual original RNG and multiply helper; only confirmation, attribute-effect application and status boundaries are shimmed/logged. The 8,192-case digest includes accepted/prompt/status/drain, resulting mana and RNG state: `d3eadfbb09ae1779302187e74535824b91c30596f93e62429cec36b7b0deaf06`.

It separately executes original healing arithmetic0abe..0b2c, logging/skipping animation/text/status calls; 8,192 cases match `89a97f9c83d0440af7a38d4780f7450b8647ba70d99de8d494fee261a942d42e`. C# `SpellCastingSelfTest.Run(games)` reproduces both digests and pins source slices. These are bounded arithmetic/request tests, not a complete cast oracle.

**Animations can consume gameplay RNG.** Shield228a calls RNG(32) twice per drawn point,100 points per wall-clock-driven outer iteration, when DS00b6 !=0 and phase4eb6==1 and GetDC succeeds. Omitting this helper changes subsequent gameplay RNG in that configuration. Its genuine disabled-animation path avoids those calls; preserve explicit configuration rather than pretending all animation calls are harmless. Healing2470 has the same animation/phase/GetDC gates and consumes RNG(32), RNG(32), RNG(8) for each of100 pixels per wall-clock-driven iteration. Detect2096 still requires an RNG-side-effect audit before full cast parity is claimed.

The arithmetic work originally had no runtime integration. The subsequent engine integration below connects healing, overdraw, animation batches and scheduler behavior; session/HTTP/browser casting, other dispatch routes, targeting and expiry remain incomplete.


## Full healing engine verification (2026-10-17)

The full native call corrects the earlier attribute interpretation: overdraw effect type **6** means attribute index **2, Constitution**. Type5 is Intelligence. Native output is “You feel frailer!”, and the lasting modifier is DS4cf2. `StarterSpellMana.ConstitutionDrain` now names that request correctly; the original cost-one digests remain unchanged.

`check_spell_casting.py` also executes 8,192 cases spanning every signed cost byte, preserving cancellation, signed comparisons, 16-bit wrapping and exact gameplay RNG. Its additional digest is `d37e0edd831e0c0e1770e8a2896d63b4c17840ae9681ee56911a44785cffbfac`. Eligibility is deliberately outside this arithmetic slice; runtime rejects unlearned/disabled spell bytes.

`check_lasting_attribute_effects.py` executes complete1080:118e/15a0 for **1,536** Intelligence/Constitution base/modifier/delta/level/health cases. Real original text formatting and phase changes run. `PlayerAttributeEffects.Apply` matches component wrapping, current/maximum mana and health, original change/warning messages and both stat-depletion and derived-health death. The low-stat warning threshold is **below20**. Strength's inventory-capacity branch and other modifier flags are outside this adapter.

`check_spell_animations.py` executes the actual healing2470 and shield228a helpers for **48** deterministic-clock cases. `SpellAnimationRules.Batch/Continue` and `SpellAnimationSelfTest` match **8,400** point positions, healing palette entries, shield MoveTo/LineTo endpoints, clock-read counts, midnight rollover and final gameplay RNG. Option/phase/GetDC gates consume no RNG; failed clipping-region creation does not skip drawing. Each batch draws100 points before a clock check. Healing consumes RNG32/32/8, shield32/32. The clock helper1010:0a38 is **cdecl**: its shim returns without purging the argument, which the caller removes. GDI boundaries are successful logged imports; these tests do not prove native rasterization or real hardware timing. Detect2096's direct call graph has no RNG calls; its arc/timing behavior remains untranslated.

`check_healing_cast.py` executes **48 complete native10a8:00e4 calls** with real070a/118e effects, the original animation/RNG and the original scheduler/calendar. Its animation clock is injected deterministically, presentation imports are shimmed, active queues/spawning are absent, and original creatures start inactive. It covers confirmation cancellation, signed mana wrap, normal overdraw and five fatal Constitution-overdraw states. Native execution continues through the healing effect and50-unit time charge even after fatal overdraw; death phase/reason remain set.

`LevelWorld.CastHealingSpell` composes these recovered parts. `HealingCastSelfTest` compares acceptance, message order, animation points/clock reads, mana/health/attributes, death buffer, clock/calendar, RNG, object table/map and every logical heap record against all48 complete calls. The presentation callback owns gated animation batches and RNG publication. This is an internal engine entry, **not a playable browser casting endpoint**. Live animation presentation and input blocking, overdraw confirmation UI, spell selection/eligibility handling in the session, the other spells and later campaign systems remain outstanding.

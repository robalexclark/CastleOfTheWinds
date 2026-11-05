# Campaign completion ledger

## Delivery contract

Keep the existing C# engine, memory layouts, resource reader, original assets,
native harnesses and regression evidence. Complete Episode I before Episode II.
The deliverable is faithful gameplay, content, graphics and native save behavior
through the browser interface. Exact Win3.1 dialogs and GDI pixel equivalence are
excluded. No original-code execution is required by the delivered game.

## Recovery policy

- Work on complete native routines and their callee dependencies, not additional
  recorded journeys. Existing captures remain regression inputs.
- A routine is complete only when its native branches and indirect dispatch
  targets are accounted for, implementation matches native comparisons, and
  callers do not require captured-state admissions for that behavior.
- Preserve source-image identity checks. Replace world/heap/seed fingerprints
  only after the corresponding general behavior is recovered.
- Unknown operations refuse explicitly before publication of changes. Retain
  preflight checks until staged execution or complete implementation preserves
  atomic refusal; do not simply remove guards.
- Compare RNG draw order, gameplay memory, heap relationships, allocation effects,
  messages and persistence. Mask process scratch only with evidence.
- Use focused native comparisons while recovering routines and the full Release
  suite at completed milestones. Do not regenerate unrelated fixtures.

## First milestone: Episode I common turn pipeline

These are entry points for investigation, not claims of complete coverage.
Existing implementations are retained unless evidence identifies a defect.

| Native entry / role | Existing implementation | Current evidence and remaining obligation |
| --- | --- | --- |
| 1058:0bb0 calendar and scheduler | WorldScheduler, SchedulerRules | General orchestration exists. Audit every dispatched event and queue producer; prove mixed queues, rollover and actor ordering. |
| 1090:07a4 entity dispatch; 1090:0874 default AI | EntityHandlerRules, EntityTurnRules | General default plus Thief, Troll, Glob, Bat and Manticore handlers exist. Audit every native dispatcher target and downstream action; do not infer completeness from species fixtures. |
| 1090:1fd8 / 2044 / 224c attack rotation, execution and damage | EntityMeleeActions, CombatRules | Descriptor-based execution exists; special-effect and narrative support predicates remain. Enumerate original descriptor/classification cases and recover missing branches once for all callers. |
| 1080:0618 timed queue; 1080:070a effect callback | TimedDamageQueue and recovered effect rules | Timed queue currently admits callback type32 only. The native callback is a large shared dispatcher, not merely a poison routine. Trace queue producers to establish reachable callback cases before extending admission. |
| Player expiry and world-effect dispatch | PlayerExpiryQueue, WorldEffectQueue | General queue storage exists with explicit supported tuples. Map each tuple to native producers and dispatch branches; distinguish invalid records from valid unrecovered behavior. |

First implementation packet: enumerate timed-queue insertion producers and
callback cases, map them to existing effect implementations, and close the first
missing complete callback path with native branch comparisons. Do not replace
the shared effect dispatcher with a second parallel implementation.

Milestone validation uses valid native states from several generated floors and
different seeds, including asleep/due actors, attacks, overlapping effects,
expiry, death and clock rollover. Keep separate seeds for validation after
implementation; no seed-specific admissions may be added to make them pass.

## Subsequent work, in order

1. Finish common turns and combat, including death, loot and progression.
2. Complete item factories/names, inventory/equipment/shops, item use and spells.
3. Complete world construction/population, traps, transitions/caches and campaign.
4. Finish general scene composition and native save/reload across fresh processes.
5. Apply the same recovery method to Episode II, sharing only proven equivalents.

## Completion checks

Account for all reachable command and table-dispatch cases. Complete both
campaigns through normal inputs on differing seeds/builds and every difficulty;
do not prepare quest flags, statistics or inventory mid-run. Verify fresh and
imported Episode II starts, native save compatibility, cold reload, browser
controls and a published build from a clean directory. Audit remaining gameplay
guards and runtime oracle lookups. Passing fixture counts alone do not establish
completion.

# Live Shield expiry storage and scheduler (2026-10-17)

Episode I original SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. The current runtime now admits **Shield-only player expiry queues** in the scheduler. Casting Shield and carrying active queues through level transitions are now connected; see the integration follow-up below.

## Original representation

DS4e1e holds the current10-byte record: remaining delay, type, parameter, arg0, arg1. DS4ce6 holds a logical heap handle for pending records. Its header is count/capacity, followed by10-byte records. Pending delays are relative to preceding records. Current remaining0 means the current entry is inactive; old other words remain in place.

Native1080:0000 inserts a new earlier effect by swapping it into the current slot, then inserting the displaced record into the pending list. Equal-delay pending entries insert before existing equal entries. A pending list starts at capacity1, grows by4, and retains its spare bytes. The heap counter must be restored when importing native snapshots; `ItemStore` accepts that recovered counter for this purpose.

Native02e4/0332 subtract elapsed expiry units, applies all due and same-time entries, moves the next pending record into the current slot and compacts the heap list. It frees the pending heap block immediately when the last pending record becomes current, even if that current record has time left. Remaining current words and stale spare-capacity bytes are preserved. These storage details are covered by native fixtures, rather than normalized away.

`ShieldExpiryQueue` uses the existing `ExpiringEffectRules` for ordering/countdown and preserves original storage/ownership. It admits only type3, parameterfffa (-6), arg0/arg1 zero. Other callbacks are rejected before mutation. The callback subtracts6 from defense with16-bit wrapping and emits the original formatted “You feel less protected!” message. This callback does not modify its own queue, matching the rule module's existing limitation.

`WorldScheduler` now validates these queues instead of rejecting all player expiry state. The original `SchedulerEvent.PlayerExpiry` cadence calls `LevelWorld.AdvanceShieldExpiry`, keeping the source's ordering after entity turns and before regeneration/slow effects. Other active effect queues, spawning and negative temporary attribute recovery remain unsupported. Entry/exit guards now admit validated Shield-only queues, following the transition parity evidence below.

## Evidence

- `check_shield_queue.py` / `ShieldQueueSelfTest`: **255** complete native insertion/advancement operations,1..9 entries, earlier/later/equal delays, zero/partial/full advances, capacity growth, exact spare bytes, free/ownership, defense, messages and allocation counter. Native1080:0000/02e4/0332/070a/118e and real original text formatting execute; successful logical heap and UI/status boundaries are shimmed.
- `check_shield_scheduler.py` / `ShieldSchedulerSelfTest`: **72 complete native1058:0bb0 calls**,1..6 Shield effects, calendar boundaries, elapsed1..6600 and both stop modes. Current/pending records, every heap record, map/object state, defense, vitals, game/calendar time, RNG, return values and ordered messages match. Unsupported active effect types reject before mutation.
- Existing world scheduler boundary coverage now distinguishes an unresolved synthetic expiry handle from supported Shield storage; both invalid and unsupported states still preserve data/ownership. Zero-time calls remain a no-op.

Those initial scheduler/storage checks are supplemented by the connected cast and transition evidence below. Other spell types, both full campaigns, broader item actions and disk saving remain unfinished.


## Complete casting and playable integration

`check_shield_cast.py` / `ShieldCastSelfTest` compare **96 complete native10a8:00e4(index5) casts** with0..7 existing layers, normal/insufficient/wrapped mana, accept/cancel, Constitution overdraw/nine death cases, calendar boundaries, shield animation/RNG, original messages, defense, current/pending expiry, every logical heap record/allocation counter and real scheduler/calendar. The last32 states include an active nearby Kobold/Goblin/Giant Rat; original movement/melee follows the cast. Other effect types/spawning are absent, the animation clock is injected and presentation imports are shimmed.

`LevelWorld.BeginImmediateSpell` shares original debit/overdraw/time ordering between healing and Shield. Shield counts current/pending matching type3/-6 records; at count>=5 it emits original13c “Nothing happens...” and still charges mana/time, without animation, bonus or insertion. Otherwise the gated animation runs first, defense adds6 with16-bit wrapping, original36f protection text is emitted and expiry duration is low16(level+10). Fatal overdraw still completes Shield and the time charge, preserving death phase/reason. The original scheduler then owns expiry and nearby enemy actions.

`check_shield_transitions.py` and the extended `ItemStoreSelfTest` match **six complete native entry/departure/cache-revisit states** carrying three active global Shield records and18 defense. The player queue is outside the cached world-local effect block and remains owned. Artificial clock intervals in those fixtures do not run the scheduler; no artificial catch-up of player expiry is added. The guards admit only supported queue state and continue rejecting unsupported effects before mutation.

The session advertises learned spells0 and5 as castable and carries the spell index through resumable confirmation/animation. Healing batches consume300 RNG draws; Shield batches consume200. Shield's original `SetROP2(6)` is destination inversion: [Microsoft's binary raster operation enumeration](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wmf/781a06bd-af9b-48b7-8e7d-d922de0f9c26) specifies R2_NOT=0x0006 and inverse screen color. The browser uses opaque white with Canvas difference compositing for those single-pixel operations, then restores the context. Existing ellipse clipping and rendering/timing limitations in `BROWSER_CASTING.md` still apply; no native GDI-versus-Canvas raster equivalence is claimed.

`OpeningShieldSelfTest` checks the real session: first-batch200 RNG draws, deferred bonus/time, five stacks, capped overdraw without animation/heap changes, north-area return/cache persistence, and full expiry/heap release through ordinary movement. `check_play_controls.cjs` checks the actual Shield button/index route and difference-compositing call with a DOM/Canvas test double. `check_shield_http.py` verifies five public casts, cap charging, cancellation without mutation, area0->1->0, five original expiry messages after231 alternating movement steps in that run, and successful recast after expiry. Healing HTTP regression and dead-character action guards also pass. Browser appearance remains unverified; full magic/campaigns/inventory/saving remain incomplete.

# Detect Objects integration (2026-10-17)

Episode I source SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. Detect Objects is now connected through the learned-spell button, common cast/confirmation/frame API, runtime scheduler, original ring animation geometry and floor-content reveal. Other unsupported spell indices remain guarded.

## Original behavior

Native10a8:00e4 reads spell1's learned signed mana cost and time300. Mana debit/Constitution overdraw happens first. Unlike healing/Shield, time>100 is paid **before dispatch** through the original speed ratio and scheduler mode1 (stop on activity). An unsuccessful scheduler result emits original27f, “You are interrupted!”, and returns with the mana/time already spent. No animation or detection follows. Fatal overdraw can take this interruption path too. A successful prepayment dispatches with remaining time0, so there is no second time charge at completion.

Native0f68 calls2096(128, player center), scans height/width at the original64-cell stride and sets tile flag2 only when a nonzero map-object index resolves to a record whose word+2 (floor contents) is nonzero. It does not change terrain, reveal the whole map, or detect a creature merely because it occupies a cell. Final notification is original379, “You sense objects”.

`ObjectDetectionRules.Reveal` preserves this distinction, including empty dimensions, row padding and pre-existing flags. `LevelWorld.BeginDetectSpell` uses the existing common debit/overdraw continuation, prepays native300-unit scaled time, obeys the scheduler result, and runs the reveal only after the animation continuation.

## Animation and timing

Native2096 with reach128 has **12 frames**, each with an absolute target14 centiseconds after the preceding target. Frames0..7 draw radii16..128; frames4..11 erase radii16..128, four frames behind. There are16 original full-circle ARC calls. The original SETROP2 mode6 is destination inversion, as for Shield, and there is no32x32 character clip. Neither2096 nor its actual1cb4 busy-wait helper consumes gameplay RNG.

When a frame's clock sample is before its target,1cb4 samples a fresh start and busy-waits for the low-word remaining duration. Midnight/hour rollover follows the original hour comparison. `ObjectDetectionRules.AnimationWait/Waiting` reproduce those clock samples/deadlines under the native deterministic clock fixtures. The browser paints expansion/erasure arcs with white/difference compositing. The async frame endpoint waits for that frame's clock deadline outside the session lock, then advances one frame. Snapshot reads and retries do not advance animation or gameplay RNG; all game actions remain blocked while pending. World time was already paid and stays fixed throughout the12 frames.

Modern task scheduling, request/painting costs and Canvas antialiasing differ from Win16 GDI hardware. Native arc arguments and timing arithmetic are verified; exact historical rasterization and wall-clock scheduling are not claimed. Resuming after a canvas redraw does not reconstruct all earlier ring pixels; the final scene redraw clears the transient effect, as the original final invalidation does.

## Evidence

- `check_object_detection.py` / `ObjectDetectionSelfTest`: **64 complete native0f68 reveals** with animation explicitly disabled, synthetic terrain/flags/object-presence patterns, widths/heights0..64, untouched padding, original message and no game-clock/RNG changes. Synthetic nonzero contents are presence markers, not ownership claims. Invalid managed bounds reject before mutation.
- `check_detect_animation.py` / `DetectAnimationSelfTest`: **36 complete native2096/1cb4 cases**, **528** ARC argument sets and **135** busy waits, clock increments1/10/14/25cs, midnight/noon and option/phase/GetDC gates. Every native clock-read count and requested wait duration matches. GDI imports log rather than rasterize.
- `check_detect_cast.py` / `DetectCastSelfTest`: **72 complete native cast calls** matching accept/cancel, signed mana wrap, Constitution loss/five fatal states, prepaid stop-on-activity scheduler, interruption, animation geometry/zero RNG consumption, reveal, calendar, map/object state and every heap record. The last24 states contain an active nearby original Kobold/Goblin/Giant Rat. Animation-clock samples are deterministic; presentation imports are shimmed.
- `OpeningDetectSelfTest`: actual session advertises learned detection, pays mana/time before animation, emits12 ring frames across midnight, blocks movement, leaves RNG/world time unchanged during frames and safely retries final acknowledgement.
- `check_play_controls.cjs`: actual client code routes detection, draws expansion/erasure arcs without the character clip, and refreshes the live scene when prepaid casting is interrupted. DOM/Canvas test-double coverage is not browser appearance proof.
- `check_detect_http.py`: actual endpoints produce12 frames/16 arcs, spend300 units once, preserve retries, reveal the distant native armor pile without changing its terrain/object index, and interrupt a later cast near a creature after50 units. One measured animation took1.676s. The level-one proximity radius is DS4d20=1, established by recovered initialization; the test uses that distance rather than assuming radius3.

Healing/Shield HTTP regressions and full Release self-tests pass. Browser rendering remains unverified; prior attempts found no in-app browser backend and a closed fallback transport. Remaining spells, later areas/campaigns, broader inventory actions and disk saving are unfinished.

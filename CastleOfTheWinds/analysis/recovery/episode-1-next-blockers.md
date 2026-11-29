# Episode I: next recovery priorities

Reviewed against `7def3dae` on 2026-11-28. This is an ordering of open work,
not a claim that a campaign has completed. Preserve existing guards until their
named native operations are recovered and compared.

1. **Shared-name lifetime in ordinary inventory operations** —
   `e1-container-transfer` and `e1-name-object`: native `1020:0ed0`,
   `1058:1fac`, and KRNL386 `8ac4/370c`, `8cd5/373b`, `9291`. An observed
   original split/merge sequence leaves a shared name handle dangling; later
   allocation can reuse it (decision log, 2026-11-28). Recover the relevant
   allocator and ownership lifetime before removing the atomic refusals. The
   observed sequence establishes reachability, not general heap behavior.
2. **Floor transitions and scheduled callbacks** —
   `e1-level-cache-transition` and `e1-effect-127`: native `1050:0494/0714`
   and `1080:070a`. Ordinary stairs and rune effects reach these operations;
   unresolved host-stack provenance, nested continuations, descriptor
   exhaustion and remaining rune producer ranges must be assessed separately.
   Prioritize a limitation only after confirming its particular branch is
   reachable from supplied content or a real session.
3. **Player commands and timed effects** — `e1-spell-dispatch`,
   `e1-timed-effects`, and `e1-effect-143`: native `10a8:01e0`, `1080:070a`,
   and `1038:04a4`. Enumerate reachable producers and close actual command or
   queue mismatches before extending hypothetical host-failure cases. In
   particular, ordinary reachability of the nonmovement sleep repeat remains
   unproven; do not remove its guard on that assumption.

The recent world-queue scalar additions cover prepared descriptors, not a
demonstrated ordinary producer. In the inspected native spell sources,
`10a8:2ffe`, `10a8:313e` and `10a8:33d2` enqueue creature callbacks
`0x8c`, `0x8d` and `0x8e`; the managed `LevelWorld` has corresponding
producers. This is a bounded source review, not an exhaustive producer audit.
Do not prioritize further synthetic scalar callbacks over the reachable
shared-name lifetime problem or the ending and save integration above.

`1050:0694` selects fixed constructors by metadata type. A prepared metadata
alias ran natively, but an experimental managed change threw a position error;
the setup has not established valid entry coordinates or supplied-content
reachability. The experiment was reverted; validate the input and reachability
before treating it as a gameplay defect.

The frozen Firefox attempt exhausted its 14,400-second budget without an
ending; it is not running and must not be resumed or reset. Its final browser
interaction failed before a gameplay command. The helper now waits for visible,
enabled controls, although the precise cause of that failure is unproven. A
matching death is parity evidence, not an ending. Preserve the attempt and the
frozen reservation; the complete new-character ending remains a separate
acceptance requirement. See the 2026-11-29 decision-log entries for the result.

# Integration status

The port is incomplete. Episode I general gameplay recovery precedes Episode II.

Baseline `0a6ef27` (`baseline-20261108.2`): Release build, zero
warnings/errors; the all suite passed 232 managed groups and 109 native-driver
tests in 426.169 seconds. The default suite passed 230 groups in 60.727 seconds.
This validates existing regressions and reserved prepared-start turns, not
general campaign behavior. See `analysis/recovery/baseline.json`.

The live machine-readable ledger is in `analysis/recovery/`; its summary is
[generated](analysis/RECOVERY_LEDGER.md). The initial slice covers Episode I
calendar, creature, melee and timed-effect dispatch. No entry is yet general.

The approved defaults and evidence freeze are in
[Recovery decisions](analysis/RECOVERY_DECISIONS.md).
Captured admissions, production oracles, save limitations and campaign gaps
remain unresolved. Suite classification, generated summaries and initial Release gates are implemented.
Phase 0 remains incomplete: semantic admission review, full guard accounting and
hard-coded captured-state lookup accounting remain pending. Embedded resource
reads are observable, and Release builds reject unregistered direct read sites. See
[recovery controls](analysis/recovery/README.md) for suite commands and gate limits.

State-input native/managed turn drivers now compare ordered RNG draws, messages,
globals and logical heap state without generating captures. Existing default-handler
regressions and independent 32-turn continuations pass. Held-out multi-floor
validation, custom-handler completeness and presentation-shim independence remain
unproven; no ledger entry is promoted to general. Existing Episode II renderer
lookup debt is recorded separately; its behavior is unchanged.

Historical evidence and limitations remain in
[the status archive](INTEGRATION_STATUS_ARCHIVE.md) and
[the earlier ledger](analysis/RECOVERY_LEDGER_ARCHIVE.md).

# Integration status

The port is incomplete. Episode I general gameplay recovery precedes Episode II.

Baseline `bf2cb01b946c5eec60dab42620a93aa8cd11889b`
(`baseline-20261108.4`): Release build, zero warnings/errors; the all suite
passed 232 groups in 276.356 seconds. The default suite passed 230 groups in
66.110 seconds. The default-suite budget is 90 seconds. The full-suite run
was the managed self-test runner; native-driver batches were not run. These
results validate existing regressions and reserved prepared-start turns, not
general campaign behavior. See `analysis/recovery/baseline.json`.

The live machine-readable ledger is in `analysis/recovery/`; its summary is
[generated](analysis/RECOVERY_LEDGER.md). The initial slice covers Episode I
calendar, creature, melee and timed-effect dispatch. No entry is yet general.

The approved defaults and evidence freeze are in
[Recovery decisions](analysis/RECOVERY_DECISIONS.md).
Captured admissions, production oracles, save limitations and campaign gaps
remain unresolved. Suite classification, generated summaries and initial Release gates are implemented.
Phase 0 is in progress: the clean checkpoint is tagged; Release and all/default
suite baselines are recorded; test categories and a 90-second default budget
are established; historical status is archived; and the ledger/decision log
are live. The syntactic admission ratchet passed, but semantic production
admission review, full guard accounting and hard-coded captured-state lookup
accounting remain pending. Embedded resource reads are observable, and Release
builds reject unregistered direct read sites. See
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

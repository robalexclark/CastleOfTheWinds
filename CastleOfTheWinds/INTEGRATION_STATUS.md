# Integration status

The port is incomplete. Episode I general gameplay recovery precedes Episode II.

Baseline `15500d1b31cc29bef333344973a8e568994bdf69`
(`baseline-20261109`): Release build, zero warnings/errors; the all suite
passed 37 recovery-gate tests, 3 effect-dispatch tests, 232 managed groups and
166 native turn-driver tests in 475.15 seconds wall clock (465.95 seconds in
the validator's budgeted interval). The default suite passed 230
groups in 70.51 seconds under its 90.06-second budget. These results validate
existing regressions and reserved prepared-start turns, not general campaign
behavior. See `analysis/recovery/baseline.json`.

The live machine-readable ledger is in `analysis/recovery/`; its summary is
[generated](analysis/RECOVERY_LEDGER.md). The initial slice covers Episode I
calendar, creature, melee and timed-effect dispatch. No entry is yet general.

The approved defaults and evidence freeze are in
[Recovery decisions](analysis/RECOVERY_DECISIONS.md).
Captured admissions, production oracles, save limitations and campaign gaps
remain unresolved. Suite classification, generated summaries and initial Release gates are implemented.
Phase 0 is in progress: the clean checkpoint is tagged; Release, all, default
and native turn-driver baselines are recorded; contract/regression/evidence
categories and a 90.06-second default budget are established; historical
status is archived; and the ledger/decision log are live. The syntactic
admission ratchet passed, but semantic production admission review, full guard
accounting and hard-coded captured-state lookup accounting remain pending.
Embedded resource reads are observable, and Release builds reject unregistered
direct read sites. See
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

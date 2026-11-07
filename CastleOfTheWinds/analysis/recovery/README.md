# Recovery controls

Run `python3 CastleOfTheWinds/analysis/validate_recovery.py` from the repository
root for the default contract/regression suite. `--suite all` runs every group;
`contract`, `regression` and `evidence` can run independently. Legacy
`dotnet run --project CastleOfTheWinds -c Release -- --self-test` still runs all.
Budget enforcement belongs to the validation entry point; direct self-tests
remain useful for diagnosis. Reports go to ignored Release build output.

Categories are declared at each invocation in `Recovery/SelfTest.cs`:

- Contract: source/resource validity, malformed input, API boundaries and core
  inventory/time/input invariants.
- Regression: recovered-rule comparisons and integrated session/save scenarios.
- Evidence: the two large Episode II generated-room and generated-movement
  explorations over captured route frontiers. These run at milestones; they
  cannot establish general gameplay. Native fixture generation is never part
  of any suite.

The fresh Episode II movement/story sequence is one regression group because
its second test consumes the first test's session. All original invocations
remain present, ordered and selected once in the full suite.

Release builds validate ledger schema, owning-test registration, evidence
references and the generated summary. Regenerate only the summary with
`python3 CastleOfTheWinds/analysis/check_recovery_ledger.py --write-summary`.

The admission baseline is a mechanical candidate inventory, not an approved
operation-specific exception list. It prevents growth of existing syntactic
patterns while semantic review continues. Do not regenerate it to make a new
admission pass. The checker includes production helpers in Recovery and embedded
resources in the project file. Comments containing evidence attribution are
excluded. This is a syntactic gate; arbitrary disguises still require source
review and runtime fixture-access detection.

Every new explicit NotSupportedException refusal must reference a ledger ID,
including files outside the initial slice. Existing guard migration currently
covers the three files in `guard-scope.json`.
Full production guard accounting, operation-specific exceptions with enforceable
expiry, and runtime lookup detection remain Phase 0/milestone work. The current
controls must not be described as satisfying those requirements already.

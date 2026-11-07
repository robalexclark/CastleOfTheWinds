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

## Turn comparison drivers

`dotnet CastleOfTheWinds/bin/Release/net10.0/CastleOfTheWinds.dll --turn-driver`
and `CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/turn_driver.py`
accept one JSON request per line and emit one JSON response per line. Managed
execution reads only the original executable; native execution uses the reusable
NE relocation/emulator setup and never imports capture-producing setup scripts.

The shared request contains `state.data` (a 64K data segment as hex),
`state.records` (decimal logical handles mapped to hex records),
`state.nextHandle`, and `input`. Operation `turn` takes unsigned-word `elapsed`
and Boolean `stop`; operation `random` takes an unsigned-word `bound`.
The optional operation defaults to `turn`.

Responses contain state, the native result word, ordered messages, and ordered
RNG draws with `before`, `bound`, `after` and `value`. Managed unrecovered
operations return `unsupported` and the actual post-refusal state, allowing
atomicity failures to be detected. Invalid batch rows return explicit errors;
subsequent rows remain usable. RNG observation is thread-local and restored after
each managed step. It is absent from ordinary gameplay unless explicitly enabled.

Run `CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/test_turn_driver.py`
after a Release build. It compares existing default-creature inputs, independent
32-turn continuations, RNG arithmetic boundaries, health-based attack turns with
attacker health from 1 through 32767 (including queue allocation/growth/release),
and legacy opening setup.
An audit hook rejects native evidence writes during these checks. These inputs
are development regressions, not the reserved held-out corpus.

### Initial comparison ranges and limitations

- Gameplay: compare every byte in DS `[0x0000, 0x6000)`, the native result,
  messages, and the complete ordered RNG stream. The original on-disk Episode I
  data segment is `0x4ebe` bytes; the comparison also includes its runtime global
  region through `0x5fff`. No differences inside this range are masked.
- Structural: compare every logical handle, complete record payload, record
  count, and next allocation handle exactly. Include the retained free map-object
  buffer using the same representation as the existing managed replay tests.
- Incidental: exclude raw DS `[0x6000, 0x10000)` from byte comparison. The harness
  places logical-handle indirection at `0x6000+`, local allocation backing at
  `0x7000+`, and its call stack at `0xe000+`. All retained record payloads in that
  range are compared separately, not discarded. Physical placement and stale
  stack bytes differ between the emulator and the logical managed heap.

This exclusion does not prove address independence for unrecovered routines.
Any operation whose raw addresses affect gameplay must extend the state contract
or retain those bytes, rather than broaden this exclusion. The inherited native
presentation shims and visibility/input predicate still need their own gameplay
independence audit; known branches outside the shims fail explicitly. The current
checks establish agreement only for the inputs exercised.

# Recovery controls

Run `python3 CastleOfTheWinds/analysis/validate_recovery.py` from the repository
root for the default contract/regression suite. `--suite all` runs every group;
`contract`, `regression` and `evidence` can run independently. Legacy
`dotnet run --project CastleOfTheWinds -c Release -- --self-test` still runs all.
The validation entry point also checks the effect inventory against the supplied
Episode I executable. Budget enforcement belongs to that entry point and includes the native
comparison for `evidence` and `all`; direct self-tests remain useful for diagnosis. Reports go to ignored Release build output.

Categories are declared at each invocation in `Recovery/SelfTest.cs`:

- Contract: source/resource validity, malformed input, API boundaries and core
  inventory/time/input invariants.
- Regression: recovered-rule comparisons and integrated session/save scenarios.
- Evidence: the two large Episode II generated-room and generated-movement
  explorations over captured route frontiers, plus the Episode I native/managed
  turn comparison. These run at milestones; they cannot establish general
  gameplay. Native fixture generation is never part of any suite. The native
  comparison requires the existing `analysis/venv` with Unicorn.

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
excluded. This syntactic gate is supplemented by the compiled-call boundary
and runtime resource observation below; semantic admission review remains required.

Every new explicit NotSupportedException refusal must reference a ledger ID,
including files outside the initial slice. Existing guard migration currently
covers the files in `guard-scope.json`. Player and world expiry are distinct
Episode I ledger dependencies based on the scheduler's two `1080:02e4` calls.
The shared player-expiry queue's guards cite Episode I and Episode II entries
as appropriate; its shared preflight cites both.
The generated-item dispatcher and six factory helpers are also whole-file guard
scopes. Their entry e1-item-factory-dispatch enumerates all twenty native kind
slots and callees, verified from original1068:07c2 bytes and relocation chains.
Its source hashes reject stale scoped review metadata. This does not declare
any factory case general or complete the whole Episode I semantic audit.
Creature dispatch and death-effect cleanup are also scoped. For the large
`LevelWorld` class, the guard checker covers the named queued-action, Hrungnir,
thief, creature-movement, Rune-destination, player-expiry and timed-damage
method ranges; it rejects missing or ambiguous range boundaries. It also covers
`RequireNoSpellChoice`, fountain-summon placement, bump combat, Hrungnir story
callbacks and the rest-interruption creature scan; other `LevelWorld` methods
remain unaudited.
`SchedulerTurnRules` and `ExperienceRules` are included as whole-file guard
scopes.
For enforced unrecovered-operation guards, each referenced entry must have an
owner and a named missing operation and must not be marked general. A general
entry may instead own an exact source statement in `nativeRestrictions`, with
its original entry point and a reason for the recovered restriction. This covers
native modal input restrictions without labelling recovered behavior missing.
The check recognizes
whitespace and line breaks between `throw`, `new` and `NotSupportedException`;
other refusal forms still require semantic audit.
Full production guard accounting and operation-specific exception review remain
Phase 0/milestone work. The current controls must not be described as satisfying
those requirements already.

The current Episode I turn path and direct callback files are also listed under
`admissionFreeFiles` in `guard-scope.json`. The admission checker rejects any
known fingerprint, seed, move-position, fixture or evidence-path candidate in
those files. This syntactic gate currently reports zero candidates; semantic
source review and fixture-lookup runtime detection are still required.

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
A turn may include `input.spellChoices`, a list of eligible spell indices. The native driver bypasses only the Windows `DialogBox` presentation at the recovered 1058:14ac boundary and enters the original 10a8:0000 spell learner with the scripted choice; managed execution applies the same choice through `ExperienceProgress` and resumes the scheduler continuation. This exercises gameplay learning and calendar continuation, not native window messages or dialog rendering.
The optional operation defaults to `turn`.

`level-enter` compares native `1050:0494` with atomic managed entry using unsigned
`input.level` and `input.entry` (0–5, or65535 for random arrival). Constructor
clock input is pinned by default and accepts `localDateTime`. Remaining
regeneration and callback limitations still refuse explicitly.
Native-only `item-factory` generates original records in memory for differential
inputs; it does not create fixtures. `item-use` optionally completes a `target`
or cancels with `cancel: true`; `cancel: false` leaves target selection pending.

Responses contain state, the native result word, ordered messages, and ordered
RNG draws with `before`, `bound`, `after` and `value`, plus `evidenceReads` naming
every attempted embedded-evidence read during the managed step. Differential
checks require this list to be empty. Managed unrecovered
operations return `unsupported` and the actual post-refusal state, allowing
atomicity failures to be detected. Invalid batch rows return explicit errors;
subsequent rows remain usable. RNG observation follows the async execution context and is restored after
each managed step. It is absent from ordinary gameplay unless explicitly enabled.
The native response also counts original visibility (`1058:1628`), actor refresh
(`10a0:1418`), tile invalidation (`10a0:1326`), status refresh (`1048:057e`)
and sound (`1000:1e2e`) entries. These execute native instructions; their
window rectangle and invalidation API calls remain shims.
The driver refuses `10a8:1e5c` spell-menu refresh rather than skipping its
write to DS:081a. `1000:1e46` input draining is still skipped because the step
interface models no pending native window messages; this assumption does not
cover interactive Windows input.

The native driver also accepts `operation: "construct-dungeon"` with `input`
containing unsigned `seed`, procedural `floor` and `difficulty` 0–3. It runs
the native constructor from the existing prepared second-area setup and returns
the full local and global snapshot with `provenance: "prepared-development-setup"`.
Optional `attributes` and `purchases` select the native character attributes
and zero to four scripted shop purchases (defaults preserve the old setup).
It rejects reserved seeds and builds, as well as fixed-area floors. This does not create fixtures,
construct a fresh character, or establish a held-out trajectory; the setup's
existing presentation and allocator shims still apply.
The development differential also advances generated floors 3–5 at all four
difficulties, using non-reserved seeds and builds and no scripted purchases,
for up to 32 turns each after setting player position, phase, calendar and
effect queues. A trajectory stops when the player dies.
Those adjustments and the prepared journey mean these are not clean starts.

Run `CastleOfTheWinds/analysis/venv/bin/python CastleOfTheWinds/analysis/test_turn_driver.py`
after a Release build. It compares existing default-creature inputs, independent
32-turn continuations, RNG arithmetic boundaries, health-based attack turns with
attacker health from 1 through 32767 (including queue allocation/growth/release),
varied RNG states across two existing creature scenarios, existing native-created
floor 3–5 scheduler states at difficulties 0–3, independent 32-turn
continuations on those floors, and legacy opening setup.
An audit hook rejects native evidence writes during these checks. These inputs
are development regressions, not the reserved held-out corpus.
The opening, item-store, fixed-area, farm-story and second-area setup scripts
no longer write their captures when imported with `runpy`; direct execution
still writes and remains frozen. Tests run the second-area and dungeon setup
under the write guard. This setup follows an existing prepared journey and is
not yet the clean-start state generator needed for the reserved matrix.

`episode-1-held-out-reservation.json` reserves the 32 seeds, three floors,
three builds and four difficulty values for the planned 1,152 trajectories.
The reservation was made after existing recovery work; its prior provenance
still needs auditing, and no native states have been generated for it. Do not
use these combinations for rule development. Preserve every failing case and
classify it as a gameplay mismatch, expected native outcome, harness defect or
named validation limitation. Once inspected, a case is a consumed regression;
it must not be counted again as an untouched held-out success. Do not retire,
replace or rotate cases to obtain a passing corpus. The separate frozen
12-case clean-start reservation remains consumed and is not replayed by the
canonical native suite.
Release validation rejects reserved seed values appearing as numeric literals
in current C# sources and development Python scripts. This bounded check does
not inspect old commits, computed values, captures, or other source formats.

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
presentation shims and remaining input predicates still need their own gameplay
independence audit; known branches outside the shims fail explicitly. The current
checks establish agreement only for the inputs exercised.


## Runtime evidence boundary

The existing three Episode II scene-resource reads pass through
`RecoveryEvidenceAccess.Open`. An optional thread-local observer records attempts
before resource lookup, including missing resources. Turn comparisons install and
restore this observer around each step. A contract test exercises the real legacy
scene reader to prove that a lookup is detected. Ordinary rendering retains its
existing behavior when no observer is installed.

Release builds also inspect compiled method references. Only the original
`NeImage(string)` filesystem input, the evidence access point itself, and the
three pre-existing scene-reader sites may perform direct reads. Calls from game
code into excluded self-test helpers are rejected. The check examines compiled
call targets, so source aliases and line formatting do not bypass it. Its negative
probes are inspected without executing file/resource reads. The build check can
run without supplied game files using `--check-recovery-boundary`.

The scene-site migration is recorded in `admission-baseline.json`, links to
`e2-scene-composition`, and expires when that operation is general or Episode II
completion is required. This records existing debt, not permission to introduce
another oracle or captured admission. The Episode II ledger currently covers
this debt only; it is not an inventory of Episode II dispatch coverage.

This boundary covers current embedded-resource reads and direct calls to the
checked file/resource APIs. Hard-coded captured-state tables and indirect or
reflective access still require semantic review; zero observed reads alone does
not establish general gameplay. No fixture lookup is allowed in a milestone
turn trace, even when its legacy scene site is registered for ongoing recovery.

The short-record detection expansion now has a reviewed row for each of its
previously missed comparisons. Each row links the exact source statement to an
owned captured-only operation and milestone expiry. The build check rejects
missing owners, general-status entries with remaining rows, invalid expiry,
and stale statements. When removing an admission, remove its reviewed row and
update that expansion's count in the same commit. The initial broader inventory
is still unreviewed; this review does not establish full guard coverage.

The separate `episode-1-item-admissions.json` records reviewed comparison
statements in the Episode I opening session, invisibility rule and Cure Poison
helper. The scan covers direct/sliced `SequenceEqual`, delegated
`MatchesExceptKnowledgeBit(item, ...)` calls and variable-index byte comparisons
against `expected`. Each existing statement needs an owned captured-only ledger
entry and item-milestone expiry; missing, stale and unowned rows fail the build.
This closes observed syntactic bypasses, not arbitrary semantic ones. Scalar
price/property restrictions, other files, aliases and alternative comparison
forms still require review. The seven recorded statements are debt, not new
permission or a count of all production admissions.


## Episode I effect dispatch inventory

`python3 CastleOfTheWinds/analysis/audit_effect_dispatch.py` verifies the
structural inventory against the supplied Episode I executable. The inventory
is generated with `--write` from the original `1080:070a` jump table; it is
not a gameplay capture. The original instructions dispatch effect values 1–166
through 166 16-bit targets and send zero and values above 166 to `1080:10e0`.
Source identity, instruction bytes, table checksum and target bounds are checked.

The table reports raw targets only. It does not assert that a case is reachable,
general, or even reviewed. Three creature-expiry cases are linked to incomplete
ledger entries; all other case classifications and producer mappings remain open.
`python3 CastleOfTheWinds/analysis/test_effect_dispatch.py` checks selected native
targets, source identity rejection and stale-inventory detection.

Town-cache differential Tier C ranges: only `DS:4df4–4df5` and `DS:4dfc–4dfd`
are excluded as process-local bitmap identities, alongside the existing
`DS:4140–4143` GDI latches. Original `10a0:212a` stores `USER::LOADBITMAP`
results in `DS:4dee[index*2]`; `10a0:20f2` deletes and clears those entries.
They are Windows bitmap handles, not logical gameplay handles. Viewport bounds,
map/actors, effects, messages, caches and ordered RNG remain compared.

Identify uses the original selector mode15 eligibility and equipment/belt/bag/ground
order. `POST /api/games/{id}/spells/cast` with index10 and no handle opens the
selection; `POST /api/games/{id}/spells/identify` takes `castId` and nullable
`handle` (null cancels). Staff2 opens the same selection through ordinary item
use. Cancellation preserves the native resource charges. Browser interaction
needs a connected browser host; HTTP verification is recorded separately.


## Recorded same-character continuation

`record_public_campaign.py RUN continue --seconds 7200` declares the single
additional window after the original time limit expires. It requires the existing
checkpoint and verifies its hash, then appends the start, deadline and checkpoint
identity to the same journal. The original manifest and consumed command/reload
counters remain unchanged. A second window, corrupt checkpoint or duration above
two hours refuses. This is an explicit continuation of the same character, not a
new seed/build or a reset of the exhausted attempt.

The `maxCommands` cap counts state-changing create/command/save/reload requests.
Read-only state/scene observations remain journaled and subject to the same
wall-clock window, but do not consume gameplay-command capacity. A regression
keeps the command limit enforced after arbitrarily many observations.

After measuring an exhausted command allowance, `increase_command_budget(total)`
can append one explicit total increase (at most20,000), only during the existing
continuation window and with the current checkpoint hash verified. The old limit,
consumed total and new limit are recorded; no count, deadline, profile or reload
limit is reset. A second amendment refuses.

After that window expires, `revise_procedure(seconds, reason)` permits one
separately named, explained revised-procedure window (at most7200seconds) against
the same verified checkpoint. The original continuation remains once-only; all
expired outcomes, global consumed-command counts, amendments and reload limits
remain in force. No new character or seed is created. The acceptance controller
now uses desired level `max(minimumLevel,2,ceil(floor/3))` and at most256 hunt
iterations per pass. This is a scheduling heuristic, not a native descent rule.
Exhaustion is recorded as `training-budget-exhausted`; page15/save/winner remain
the required acceptance result.

## Bounded parallel validation

The canonical validator builds once, records exact managed/native test IDs and
Release binary hashes, then uses a shared limit of two heavy worker jobs. Native
workers each own their managed stdio process; no native engine or trace state is
shared between threads. Stateful managed groups remain atomic. Missing, duplicate
or unexpectedly absent IDs fail validation; the consumed reservation remains an
explicit skip. Public/persistence/distribution checks run only after their producers
and heavy jobs finish. Reports retain the existing after-build budget boundary
and separately report total wall time and observed sampled process-tree memory.
These measurements are not a guarantee of peak memory or a portable speedup.

Development builds expose `--self-test-list --suite all` and exact
`--self-test --suite all --groups-file <JSON array of IDs>` selection. These entry
points are excluded from published game builds. Canonical `--suite all` retains
all registered groups and native methods; individual selection is diagnostic,
not a full-gate result.

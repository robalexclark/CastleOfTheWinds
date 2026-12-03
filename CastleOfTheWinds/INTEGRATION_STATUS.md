# Integration status

The faithful browser port is incomplete. Complete Episode I before Episode II.
The [generated recovery ledger](analysis/RECOVERY_LEDGER.md) records operation
coverage; its counts are not a percentage completion estimate for the game.

## Current retreat rehearsal (2026-12-03)

The copied earned area20 retreat has reached recovery town7 alive at39/39 HP,
20/20 MP and420 XP, up from410 XP. The final area8->7 connector passed through
ordinary Firefox movement buttons, followed by save download and fresh-process
browser reload. A normal browser move then returned the character to area8,
with another earned save downloaded. The earlier area20 retreat and isolated
repairs used ordinary browser controls and public commands with native
comparison; this does not claim an uninterrupted full-browser campaign.

Durable evidence under `~/.local/state/cotw/`:

- `retreat-route-z_jywh2b/journal.jsonl` and `castle1.sav`: ordinary browser
  arrival in town7 from the earned area8 checkpoint.
- `town-browser-reload-resume.log`: town reload,420 XP retention and ordinary
  browser departure to area8. Town save:
  `area19-browser-escape-yb6zfd1c/castle1.sav`; resumed progression save:
  `area19-browser-escape-yb6zfd1c/tmpmmxiq9as/castle1.sav`.
- `area12-recovered-retreat.log` and `area8-town-retreat.log`: public/native
  retreat through areas12..8 to town7, preserving intermediate earned saves.
- `area15-browser-mana-rest.log`: ordinary mana-rest control,3->5 mana at39 HP,
  download and fresh-process reload.

Controller changes retain lower-floor checkpoints beside the deepest save;
restrict bag-potion transfers under attack; share escape-position history
through routes, secret search and blocker handling; put low-health recovery
before generic Cold Bolt; restrict retreat spell targets to the next step;
and retain viable townward stair alternatives ranked by creature clearance
when no clear route exists. Planned dungeon retreats now try low-mana rest
when clear of nearby and ranged threats, once per position after interruption,
without delaying arrival at a target. The area2 connector behavior is retained.

The area12 native mana-rest comparison exceeded its previous100-million-
instruction limit. An isolated200-million-instruction reproduction passed
native/managed/public comparison:10->39 HP,0->20 MP,66245 RNG draws. Its full
input is retained at `area20-native-retreat-c3kn4__t/native-request.json`, with
`area12-long-mana-probe.log` and the recovered earned save. Only the native
mana-rest emulator allowance is now200 million; other operations retain their
previous allowance. This does not change gameplay or registered acceptance
command, reload or wall-time budgets. The original limit failure remains in
`area13-mana-retreat.log`.

Focused progression/controller/gate checks pass355 tests; recorder/browser
bridge checks pass81 tests; both native mana-rest regression groups pass.
`git diff --check` passes. The agreed full gate passed on isolated source
`51f506e202f03d5c766956727568a02c7d6388d7` in812.609 seconds:654 included
native tests,250 managed groups, bounded public chapters, prepared public
ending/fresh-process replay, temple, real-browser ending and clean distribution.
The171 native exclusions are unchanged and cover the remainder of the825-test
inventory; this is not evidence for those excluded cases. Source and assemblies
remained unchanged. Evidence is at
`~/.local/state/cotw/validation-51f506e2/verified-gate.json`.

The separate B/D0 acceptance attempt on frozen source51f506e2 stopped as
`campaign-readiness-stop` in area17:3757 intents,5 reloads,673.184 active seconds,
one character and no ending. The256-step hunter exhausted its local loop while
level2 remained below target3. The final observation was20 HP,0 MP; the retained
best area17 checkpoint has20 HP,8 MP and12 XP. D1-D3 remain unstarted.
Its frozen protocol is `~/.local/state/cotw/candidate-51f506e2/frozen-protocol.json`;
its journal, saves and counters are under `candidate-51f506e2/B/D0/` in that
same durable state directory. Profile B, the fixed clock,20000 intents,40 loads,
14400 active seconds, the existing2026-12-05 phase deadline and sequential
B/D0..D3 gates are retained. Previous budget-exhausted attempts remain failures;
this run does not reset or continue them. This candidate remains a failed attempt; it must not be resumed or relabelled
as a passing attempt. Episode I campaign completion, full new-character browser play,
final audit and Episode II remain incomplete.

## Follow-up controller diagnosis

A copy of the failed run's recorded area17 checkpoint reproduced the same visible
stall at (11,21),20 HP,0 MP and17 XP. The hunter repeated its loop without a
command for over100 iterations after an interrupted mana rest. Its fallback
reachability check included creatures already excluded by the hunter, and omitted
the hunter's hazard-clearance positions. It could therefore report a reachable
target while no permitted route existed, then repeat without advancing the game.

The working fix passes filtered targets and clearance to that shared helper,
requests recovery when those targets are blocked, and honors an explicit training
recovery request even at full HP. Regression checks cover the filtered-target
mismatch, an immediate recovery result instead of256 iterations, and full-health
townward recovery. The short replay no longer spins, but dies attempting to pass
a Gruesome Troll after mana is exhausted; the fatal action matches native behavior
(6 RNG draws). Escape timing/routing remains the next rehearsal blocker. No new
acceptance has been registered for these working changes.

Focused progression/controller/gate checks pass359 tests; recorder/browser
checks pass81 tests. The failed case report, journal and manifest hashes were
reverified and retained in `candidate-51f506e2/B/D0/failure-seal.json`.

Durable evidence: `~/.local/state/cotw/area17-training-stop-repro.log`,
`area17-filtered-training-recovery-case51.log`, and
`training-filtered-recovery-tests-green.log`. The original acceptance report and
journal under `candidate-51f506e2/B/D0/` remain unchanged. The full gate recorded
above applies to51f506e2, not these later working changes.

The subsequent early-recovery probe found that the hunter could request recovery
at8 HP,2 MP when the Troll regained its lost damage. The route then spent both
Phase Door casts and returned beside the Troll. The working controller now requests
recovery on a damage reset at half health or less, before spending the remaining
escape reserve. A planned retreat step that increases distance from nearby melee
creatures is allowed to run before automatic spell recovery, provided it does not
require opening a door or remain under a known ranged threat.

The replaced ordinary move, (14,14)->(15,13), preserves the last mana and matches
native/managed/public state (0 RNG draws). The same button press, save download
and fresh-process browser reload passed; evidence is in
`area17-step-away-native.log` and `area17-browser-step-away.log` under the durable
state directory. The full bounded rehearsal gained12->17 XP and left area17 alive.
Its continued area16 route died under Bandit fire (native match,9 RNG draws);
`area16-early-withdrawal-continue.log` retains that outcome. Thus the Troll escape
is verified, while complete recovery from this particular level2 save remains
unproven. A separate later-state probe reached area14 at full HP/mana; it is not
being substituted for success of the full rehearsal.

Focused checks now pass361 tests and81 recorder/browser tests. No new full gate
or acceptance has run for these later changes. The next rehearsal blocker is the
area16 ranged encounter after the recovery-item detour. Earlier outcomes and the
failed51f506e2 acceptance remain unchanged.

## Verified source and validation scope

Clean isolated source `fd9f0acf95371a3a9b9535cecc31f983d728fe40` passes
canonical `--suite all`: 1151.546/1800s, total 1200.629s. Both native shards
completed without failures or unexpected skips; public HTTP, persistence, temple
and clean-distribution phases pass. Source and assemblies were unchanged. The
source-bound report is archived outside the repo under
`/home/robin/.local/state/cotw/validation-reports/fd9f0acf95371a3a9b9535cecc31f983d728fe40.json`.
The later commits change acceptance documentation and browser control text only.

Owned world/player expiry and fast/slow timed lists share recovered Teleport and
delayed recovery callbacks, retaining original RNG, healing arithmetic, poison
removal, queue compaction and paint invalidation. Episode II's narrower timed-list
contract and unowned-caller guards remain. No generality-count promotion follows
from this caller packet; supplied producer reachability remains separately scoped.

Prepared player/slow/fast Teleport callbacks survive disk save and fresh-process
load, execute ordinary HTTP Wait with native/managed/public parity, and survive
another save/restart after consumption. These checks are included in this canonical
run. Original10b0:2e8c clears the world-queue parameter low bit except for type144;
world105/25 restores as105/24. Its separate alias control is not executed or counted
as restored Teleport. No runtime save artifact is committed.

The first delayed-recovery canonical93df65b6 was red on three stale native tests
that expected recovered scheduled healing to refuse. Their exact inputs remain
native positives; unowned Review History remains the strict rollback control.
Both the failed report and corrected green report are retained by source commit.

Real Firefox160 prepared-ending verification also passes: file picker -> visible
Use -> page15 -> Done -> downloaded50816-byte save -> A Total Winner. A fresh
application process loads that download through the browser and preserves player,
inventory, current effect/story fields and16 inactive-floor payloads. The optional
[repeatable browser check](analysis/check_browser_ending.py) takes5.059s; it is
component evidence and does not complete a new-character browser campaign.

Native category11 default kinds0/24..127 follow the recovered common prelude/
return through direct and queued movement callers.22/23 remain guarded. The
prepared differential matrix does not establish supplied-producer reachability.

## Campaign acceptance boundary

The frozen v3 A/D0 case failed at its original40/40 cumulative loads without an
ending:5927 intents,1932.002 active seconds, one character. Its failed phases,
native comparisons and explicit postmortem report seal remain recorded in
[the protocol](analysis/recovery/episode-1-acceptance-v3.json). No automatic retry,
seed/profile rotation, cap extension or counter reset is authorized. Historical
ending proofs do not clear this failed case or prove a full new-character browser
campaign. The v3 higher-difficulty cases remain unexecuted.

[The proposed B sequence](analysis/recovery/episode-1-next-campaign-proposal.md)
was approved and B/D0 ran once; its failure stopped the sequence. The frozen
clean-start reservation was not replayed.

Approved B/D0 was executed once on de8e5b64: the controller stopped at area2
with critical health and no route to an up stair. Result `campaign-blocked`,
346 intents, one reload, no ending. B/D1–D3 remain unexecuted under the approved
stop-on-failure rule. The journal, report and approved protocol are retained at
`/home/robin/.local/state/cotw/readiness-v3-terminal-death/B/D0/`.

The separately registered same-profile training-route attempt on `a34e7dee`
ended `budget-exceeded` after 14,400 active seconds, 8,794 intents and 28
reloads. Its deepest checkpoint was area 3, level 1, with 9 experience; no
ending or fresh-process ending proof was produced. Its retained report is
`/home/robin/.local/state/cotw/acceptance-training-replan/B/D0/final-report.json`,
SHA-256 `78c4ae81aa56c54c53317e939c35a204b63b9200bf5fa8d454de372d9c2d420a`.
The result is a failed acceptance attempt, not evidence of a native gameplay
mismatch. B/D1–D3 remain unexecuted and the consumed reservation was not replayed.

## Remaining completion boundaries

Native1038:04a4 inherited0330 nonmovement repeat ownership, unowned1050:0714
modal/callback continuations, remaining070a callers/producers and physical
10b0:2776 partial-I/O restoration remain specific ledger gaps. Preserve their
guards. Level7 activation remains an unobserved hypothesis; do not fabricate it.

Episode I still needs the required completed campaigns, full new-character browser
campaign and final admission/runtime-fixture audit. Episode II retains captured
runtime paths and follows Episode I completion. No full-port completion is claimed.

[Archived status](INTEGRATION_STATUS_ARCHIVE.md) preserves prior snapshots;
[the decision log](analysis/recovery/decision-log.md) records exact packet evidence.

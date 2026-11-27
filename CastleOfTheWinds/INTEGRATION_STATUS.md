# Integration status

The faithful browser port is incomplete. Complete Episode I before Episode II.
The [generated recovery ledger](analysis/RECOVERY_LEDGER.md) records operation
coverage; its counts are not a percentage completion estimate for the game.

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

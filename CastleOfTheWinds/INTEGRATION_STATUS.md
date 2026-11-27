# Integration status

The faithful browser port is incomplete. Complete Episode I before Episode II.
The [generated recovery ledger](analysis/RECOVERY_LEDGER.md) records operation
coverage; its counts are not a percentage completion estimate for the game.

## Verified source and validation scope

Clean isolated runtime source `702327aec6c8c258328dcbc42a10866fd68a866a` passes
canonical `--suite all`:1160.748/1800s, total1206.285s. Managed251.363/native1402.110
are summed worker-seconds, not separate wall times. Source is clean at both
endpoints, source/assemblies unchanged, zero integrity errors. Public HTTP,
persistence and clean-distribution phases pass. The full source-bound report is
archived outside the repo under `/home/robin/.local/state/cotw/validation-reports/`.

Owned world/player expiry and fast/slow timed lists now share the original1f96
Teleport callback, preserving relocation, queue order and paint/display flags.
Unowned callers still refuse explicitly; this does not establish every105 caller
or scheduled producer. Episode II's narrower timed-list contract is unchanged.

The subsequent test-only persistence addition passes Release12.58s, focused managed
continuation checks0.372s, enforcement7.182s and HTTP/native restart checks5.427s.
Three prepared player/slow/fast callbacks survive disk save and fresh-process load,
execute ordinary HTTP Wait with native/managed/public parity, then survive another
save/process restart after consumption. These tests are integrated into the public
check harness but postdate the canonical source above. No runtime save is committed.

Original10b0:2e8c clears the world-queue parameter low bit except for type144.
Prepared world105/25 therefore restores as105/24. Its separate alias control is
not executed or counted as restored Teleport. Producer reachability remains unproven;
the save-format behavior is preserved, not replaced by a captured admission.

Pending canonical verification: shared delayed recovery100/120 and105 recovery
indices now execute across owned player/timed callers with original animation RNG,
poison removal and tile invalidation. Focused native, managed core and enforcement
checks pass. Canonical93df65b6 was red on three stale native test methods that
still expected now-recovered scheduled healing to refuse. Their original inputs
are retained as native positives; Review History remains the atomic-refusal
control. Corrected methods pass2.789s; canonical rerun is pending. No coverage-count
promotion or campaign completion is claimed.

## Campaign acceptance boundary

The frozen v3 A/D0 case failed at its original40/40 cumulative loads without an
ending:5927 intents,1932.002 active seconds, one character. Its failed phases,
native comparisons and explicit postmortem report seal remain recorded in
[the protocol](analysis/recovery/episode-1-acceptance-v3.json). No automatic retry,
seed/profile rotation, cap extension or counter reset is authorized. Historical
ending proofs do not clear this failed case or prove a full new-character browser
campaign. The v3 higher-difficulty cases remain unexecuted.

[The proposed B sequence](analysis/recovery/episode-1-next-campaign-proposal.md)
awaits explicit approval. It releases no case by itself. Neither B nor the frozen
clean-start reservation has been executed as part of the current recovery packets.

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

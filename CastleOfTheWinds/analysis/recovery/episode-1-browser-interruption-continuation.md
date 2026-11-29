# Episode I browser interruption recovery

Registration before execution, 2026-11-28. This is a proposed recovery of the
existing `browser-B/D0` character after the agent terminated its server and
browser. The original phase remains `harness-interrupted`; this document does
not turn it into a pass or erase its journal. The first recovery phase ran and
was paused for the ancestor-load harness limitation described below.

Use the sealed parent at
`/home/robin/.local/state/cotw/browser-acceptance-b0/sealed-parent.json`
(SHA-256 `fb458ed84d355d878a80d44d9cc49d0d2f412f30029a0f8090a0c65e3b1c7f65`).
Import its last recorded save, SHA-256
`b2e4f75fa7558e7e38f80fae44a189ad85e2b17d2c56bc9507c1dec5b96f456d`,
through the browser's normal Load control and record that load against the
original cumulative limits. This is crash recovery, not a death reload; the
recorded movement after that save is lost and remains in the failed journal.
The original deepest save remains preserved for the registered death rule.

Keep the original profile, fixed clock, difficulty 0, policy and limits:
20,000 recorded intents, 40 loads and 14,400 active seconds, including the
parent's 5,934 intents, four loads and 5,966.947 seconds. Do not create a new
character, change profile or clock, select another seed, reset a counter,
replay the frozen reservation or discard failures. Record every action and
classify a death against native before a death reload. Stop on an unsupported
operation, mismatch, unclassified death or exhausted limit.

Before any game request, freeze an isolated clean candidate commit, its
Release DLL and helper hashes against a passing canonical aggregate. Bind the
supplied original executable as a canonical external file and retain the actual
server command and source path. The development step-config endpoint reports
the loaded game-byte hash and assembly path; the bridge checks those against the
frozen files before import. The assembly disk hash and path do not independently
prove its in-memory bytes. Use a
fresh child run directory and the existing sealed-parent verifier. The existing
`analysis/browser_campaign_bridge.py` accepts `--protocol-board`, `--case-id`
and `--base` for that import; it never creates a replacement character. Test browser
startup, checkpoint import, cumulative budget accounting and interruption
cleanup without issuing gameplay commands. Record any harness failure as a
failure; never silently retry it. Do not treat an offline import as a campaign.

The completion requirement remains page 15, the ending save flow, winner text,
save length and SHA-256, and a fresh-process reload. Report the interruption
and this recovery alongside any completion; it is not an uninterrupted run.
Difficulties 1–3 remain gated on the difficulty-0 ending and persistence proof.

A later, separately validated candidate may use the development bridge to import a
verified save from the immutable ancestor chain without loading it. After a
classified death, load that imported deepest save using the browser file control;
the load consumes the original cumulative budget. The import itself neither
changes the active checkpoint nor performs a game request.

## Registered next continuation

Continue the same character from the sealed paused recovery phase at
`/home/robin/.local/state/cotw/browser-recovery-9559/sealed-parent.json`
(SHA-256 `b8a2512a9ae39a3c9cbe44f60f40141d2ec993f91b8d8483eb491c0e12172396`).
Its checkpoint has SHA-256
`3ab0a3a241ad4c3781c728dabb2757bd02298eec9b315f7aaf49174cb3596fcb`.
Carry forward one creation, 5,949 intents, five loads and 6,205.924 active
seconds; the original cumulative limits and fixed profile remain unchanged.
Load the checkpoint through Firefox after the receiving candidate passes its
full aggregate. Import the verified original deepest ancestor for use only
after a native-classified death; importing does not itself load or change play.
The first interruption and this paused recovery remain incomplete outcomes.

## Progression checkpoint amendment

After the classified Manticore death, use the same character's recorded
`001454-84a5753d2d878997.sav` checkpoint (SHA-256
`84a5753d2d8789979042505a0be735e3dba180224272e7fbb111ab82aa5ec531`)
from area9 at character level2, retaining its explored area10. The previous
deepest save led back to area20 at character level1 and is not the progression
checkpoint for this continuation. Keep all prior deaths, one creation, 7,033
intents, seven loads, 8,324.021 active seconds, the fixed clock and original
limits. The restart itself consumes another load. Train toward the existing
depth-scaled target and choose future deepest safe saves with progression,
not merely the greatest dungeon depth. No seed or character is replaced.

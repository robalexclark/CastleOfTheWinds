# Integration status

The faithful browser port is incomplete. Episode I comes before Episode II. The
[machine-readable ledgers](analysis/recovery/) and their
[generated summary](analysis/RECOVERY_LEDGER.md) track recovered operations;
their entry count is not a percentage of the finished game.

Episode I currently has 163 general entries out of 195: 150 of 166 effect
cases and 13 of 29 other entries. Calendar, creature, melee, item and spell
integration still have named gaps. The Episode II ledger contains six initial
entries, none general; it is not a complete inventory of that episode.
The native and managed step drivers now compare Rune expiry from area16 into
floor9 through memory cache, disk cache and fixed-floor construction on a miss.
Other selector ranges and full learned-spell cast ordering remain open, so this
does not promote a ledger entry.

The prepared Episode I ending works through public HTTP: the amulet requests
page 15, then the save prompt and winner text, with a fresh-process save
round trip. No complete new-character campaign has reached that ending through
the public interface. Campaigns at difficulties 1–3 are outstanding. The
published build boots from supplied game files, but its current Episode II
scene check expects an explicit refusal.
One fixed difficulty-0 recorded public run reached generated area3, returned to
town for armor and a hammer, then retreated and healed after an unfavorable
floor3 fight. It has not reached character level2 or the ending; its journal
and saves remain outside the repository.

The committed-tree aggregate passed at 444.021 seconds against a 593.94-second
budget on `0cb26dea`. Its report records the source commit and clean-tree flag.
It validates recovered components and the prepared ending; it does not
establish campaign completion.

The syntactic admission ratchet passes. The [recovery controls](analysis/recovery/README.md)
explicitly say that semantic production admission review, full guard accounting
and runtime fixture-lookup review remain incomplete. Do not interpret a ratchet
pass as zero outstanding restrictions.
Episode II still routes through captured data/heap fingerprints and seed checks;
three development-build scene oracle read sites remain. The clean published
build disables those reads and explicitly refuses its unrecovered scene path.

The baseline and historical details remain in [the status archive](INTEGRATION_STATUS_ARCHIVE.md)
and [earlier ledger](analysis/RECOVERY_LEDGER_ARCHIVE.md). New decisions belong
in `analysis/recovery/decision-log.md`; completed evidence belongs in the
ledger references, not in this page.

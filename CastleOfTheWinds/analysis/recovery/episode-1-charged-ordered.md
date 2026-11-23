# Episode I charged descriptor dispatch

Source: original CASTLE1.EXE SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0. Existing SHA-bound1068:1522 listing plus original1070:2c00..2c67 instructions read through the existing segment loader/Capstone. No new capture or runtime oracle was generated.

1522 obtains the selected fixed-slot or belt item, captures header10 lower-nibble descriptor count, and chooses cost from its KIND. Usable flag04 gates execution. If charged flag20 is set, word14&fffc==0 marks record09 known and skips all descriptors; otherwise word14 loses4 before any callback. It calls1070:2c00 and menu/window refresh before walking the original count of live ten-byte descriptors. Neither a second descriptor nor a factory effect tuple is an admission condition.

1070:2c00 returns immediately for kinds other than3/4. For kind3 it loads the dword at code1070:22d9+14*subtype; kind4 uses1f7f+14*subtype. SUB/SBB subtracts that dword from record+2/+4, including unsigned wrap. Existing ChargedItemUseRules already knows this table debit for factory records; the missing integration is the shared ordered path and observable timing.

Each descriptor reads active1000, cooldown4000 and scheduled8000 flags from its current bytes. Immediate callbacks receive4c28=source handle, which is cleared afterward. Shared1956(mode2) learning follows when header8&c0==40; consumption follows header8 bit10, independently of kind. Time is advanced or stored in032e depending on pending032a. Native member/caption/UI calls may affect future selection mappings; those gameplay fields remain strict.

Current production has two paths: ordered generic consumables/kind5, and an exact two-effect charged profile. The generic path already has the packed-charge branch but intentionally does not debit3/4 value because those kinds cannot enter it. Before routing charged records through it, recover publication of charge/value before callback suspension and source self-modification, generic family knowledge, all inherited original effect producers, source consumption and caller tail. Reuse the existing descriptor loop and atomic rollback; do not merely broaden TryRead or add another profile.

Eight charged-property cases are reserved in the adjacent protocol before managed changes. They have not run. They supplement existing factory, low-bit/value-debit, target/Identify, detection and restored-capacity regressions. This is a next recovery packet, not completed charged-item generality.

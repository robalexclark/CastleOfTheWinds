# Episode I terminal formatter stack-pointer roles

Scope: successful date formatting through original `1008:18b8` or `1008:1b94`, reached from `1000:0b72` WM_PAINT. Original Episode I executable SHA-256: `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`.

Only DS words `[0x0ccc,0x0cce)` and `[0x0cd0,0x0cd2)` are Tier C. They are the current and base pointers into the native caller's temporary stack buffer, not gameplay identities. The managed implementation has no corresponding native stack allocation. Raw native and managed AFTER data remain available; comparison projects copies of these two words only after verifying native Base equals the observed destination and Current equals Base plus Latin-1 text length plus one. The logical destination is `terminal-date-output` with position length plus one.

DS count `0x0cce..0x0ccf`, flags `0x0cd2`, untouched `0x0cd3`, all other data, records, cache ownership, messages, ordered RNG, score bytes and window behavior remain strict. Failed BeginPaint has no formatter and no projection. This exception does not apply to other operations or Episode II.

Instruction basis: `1010:07e6` initializes the dedicated sprintf stream at `07f0..0805`; `1010:1a69..1a91` advances its pointer/count; `081a..0828` writes the trailing NUL. Successful output of N bytes leaves Current=P+N+1, Remaining=0x7ffe-N, Base=P and flags=0x42; byte cd3 is untouched. The death and winner caller buffers are BP-relative (`BP-0x148`, `BP-0x14a`). Failed BeginPaint skips this work. The separate FILE table spans `0x0a30..0x0ac8` in eight-byte steps (`1010:1b11..1b3b`, `15b0..15fc`, `2704..2722`); DS0900 bounds it at0ac8. It cannot alias the dedicated stream at0ccc. Direct code references to these stream fields occur in sprintf; indirect stream writes use its explicitly passed pointer.

The original window procedure still runs `1008:35b8` on live phase4 after either BeginPaint outcome. Thus gameplay cleanup and score publication are compared rather than excluded with the presentation pointers. GDI cache availability/busy fields remain strict. Tests are parameterized development branches, not held-out or campaign evidence.

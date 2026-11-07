# Recovery decision log

- 2026-11-07: Approved the general-behavior recovery revision. Existing captures remain regressions; no new evidence was generated. Release baseline at source commit `4e6f933bcf2cb3903dd20ea8c0d9cc842aef1586`: 0 warnings, 0 errors, 231 managed self-test groups plus 28 native driver tests, 240.029 seconds total against the 254.08-second all-suite budget. Default-suite budget is 76.09 seconds; the recorded 60.87-second measurement predates this run.
- 2026-11-07: Named the remaining `1090:0cd6` mode-2 non-unique-actor operation: descriptor construction (`1090:30a4`), item insertion (`1060:4d72`), and world-effect enqueue (`1048:00ca`). The unique Hrungnir story modes remain recovered. No route was removed or broadened based on the captured trace.

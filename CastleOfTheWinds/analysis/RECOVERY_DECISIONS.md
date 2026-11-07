# Recovery decisions

## 2026-11-07: general gameplay recovery

The approved revision supersedes the earlier campaign ledger roadmap.
Complete Episode I before Episode II using existing recovered rules and assets.
Ghidra and Unicorn remain development tools only.

- Freeze new fixtures and capture scripts until the machine-readable ledger and first turn milestone are underway. Existing captures remain regressions.
- Stage B proves character creation, town, dungeon, return, shop and save/reload. Placeholders may replace presentation only.
- Default contract/regression suite budget: measured baseline plus 25 percent. Full evidence validation remains a milestone requirement.
- Begin with local build/test gates; do not create a remote or hosted runner.
- Reserve 32 held-out seeds crossed with three floors, three builds and every native difficulty, with at least 32 turns per live trajectory. Inspecting a failure promotes it to regression; reserve replacements before further rule changes.
- Mandatory saves: load original saves and round-trip managed saves across fresh processes, preserving floors, inventory, effects, story and progression. Original loading of managed saves remains a stretch target.
- No new world-hash, seed, move-number or captured-position admissions. Existing admissions require operation-specific ledger entries and milestone expiry.
- Compare gameplay and ordered RNG draws exactly. Structural differences need written justification; incidental exclusions require specific ranges and evidence.
- Preserve atomic refusal for unrecovered operations. Never remove guards merely to admit another captured state.
- Report behavior coverage, admissions, held-out results, clean-start progress, save loading and runtime. No overall completion estimate before the turn milestone.

## Current phase

Phase 0 is in progress. Baseline source commit 9ca357633264ecd67e28356230878d10adb1b345 is tagged baseline-20261107: Release build has zero warnings/errors; full suite exited 0 with 925 PASS groups in 203.26 seconds. Suite classification, admission review and build-gate integration remain pending. No new native evidence was generated.

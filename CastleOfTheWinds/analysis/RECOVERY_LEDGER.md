# Recovery ledger

Generated from analysis/recovery/episode-*-ledger.json. Do not edit counts by hand.

## Episode 1

general: 0, captured-only: 0, stub: 4, not-started: 0

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e1-calendar | 1058:0bb0 | WorldScheduler | stub | 1058:0bb0 calendar event dispatch: complete callback dependency accounting and mixed-queue ordering. |
| e1-creatures | 1090:07a4 | EntityHandlerRules | stub | 1090:07a4 creature handler dispatch: account for every target and downstream action. |
| e1-melee | 1090:224c | EntityMeleeActions | stub | 1090:224c special attack effect dispatch and 1090:21b4 attack narration cases. |
| e1-timed-effects | 1080:070a | TimedDamageQueue | stub | 1080:070a timed-effect callback dispatch and indirect producers of 1080:03e0 queue entries. |

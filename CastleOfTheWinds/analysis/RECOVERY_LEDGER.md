# Recovery ledger

Generated from analysis/recovery/episode-*-ledger.json. Do not edit counts by hand.

## Episode 1

general: 0, captured-only: 1, stub: 6, not-started: 0

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e1-calendar | 1058:0bb0 | WorldScheduler | stub | 1058:0bb0 calendar event dispatch: complete callback dependency accounting and mixed-queue ordering. |
| e1-creatures | 1090:07a4 | EntityHandlerRules | stub | 1090:07a4 creature handler dispatch: account for every target and downstream action. |
| e1-melee | 1090:224c | EntityMeleeActions | stub | 1090:224c special attack effect dispatch and 1090:21b4 attack narration cases. |
| e1-timed-effects | 1080:070a | TimedDamageQueue | stub | 1080:03e0 queue producers and 1080:0618 tick/1080:070a mode-0 callbacks for fast/slow entries reachable during ordinary turns. |
| e1-player-expiry | 1080:02e4 | PlayerExpiryQueue | stub | 1080:070a mode-1 player expiry callback cases and their producers, including level-transition expiry. |
| e1-world-expiry | 1080:02e4 | WorldEffectQueue | stub | 1080:070a mode-1 entity/world callback cases and all valid parameter tuples produced for the world queue. |
| e1-item-record-admission | 1068:1522 | Episode I item-use dispatch | captured-only | 1068:1522 item-use dispatch and 1080:070a effect handling for valid items based on recovered item properties, including factory-generated variants. |

## Episode 2

general: 0, captured-only: 1, stub: 0, not-started: 0

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e2-scene-composition | 1088:03e0 | EpisodeTwoSceneGraphicsRecovery | captured-only | 1088:03e0 scene ordering and 1088:089e terrain/entity/item composition for arbitrary valid world states.; 1088:0e74 compatible-bitmap selection and composition where it affects scene or gameplay state. |

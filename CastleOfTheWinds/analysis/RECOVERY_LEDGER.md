# Recovery ledger

Generated from analysis/recovery/episode-*-ledger.json. Do not edit counts by hand.

## Episode 1

general: 0, captured-only: 1, stub: 13, not-started: 0

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e1-calendar | 1058:0bb0 | WorldScheduler | stub | 1058:0bb0 calendar event dispatch: complete callback dependency accounting and mixed-queue ordering.; 1000:019c and 1038:04a4 queued action dispatch and delayed scheduling for all reachable action cases. |
| e1-creatures | 1090:07a4 | EntityHandlerRules | stub | 1090:07a4 creature handler dispatch: account for every target and downstream action. |
| e1-melee | 1090:224c | EntityMeleeActions | stub | 1090:21b4 hit/miss dispatch and 1090:224c non-default damage/effect arms still need general branch validation across descriptor and arithmetic limits. |
| e1-timed-effects | 1080:070a | TimedDamageQueue | stub | 1080:03e0 queue producers and 1080:0618 tick/1080:070a mode-0 callbacks for fast/slow entries reachable during ordinary turns. |
| e1-player-expiry | 1080:02e4 | PlayerExpiryQueue | stub | 1080:070a mode-1 player expiry callback cases and their producers, including level-transition expiry.; 1080:070a case 0x7f Rune of Return transition and atomic turn handling when its native destination is not yet supported. |
| e1-world-expiry | 1080:02e4 | WorldEffectQueue | stub | 1080:070a mode-1 entity/world callback cases and all valid parameter tuples produced for the world queue. |
| e1-item-record-admission | 1068:1522 | Episode I item-use dispatch | captured-only | 1068:1522 item-use dispatch and 1080:070a effect handling for valid items based on recovered item properties, including factory-generated variants. |
| e1-effect-140 | 1080:070a | Effect callback case 0x8c | stub | 1080:070a case 0x8c for every valid argument, mode and native producer context, including visibility and message behavior. |
| e1-effect-141 | 1080:070a | Effect callback case 0x8d | stub | 1080:070a case 0x8d for every valid argument, mode and native producer context, including visibility and message behavior. |
| e1-effect-142 | 1080:070a | Effect callback case 0x8e | stub | 1080:070a case 0x8e for every valid argument, mode and native producer context, including visibility and message behavior. |
| e1-spawn | 1098:133a | Turn-driven creature spawning | stub | 1098:133a placement and 1098:12a6 creation with scheduler-driven 1058:0eb6 spawn conditions across every valid floor type. |
| e1-entity-cleanup | 1090:2a66 | Creature effect cleanup on death | stub | 1090:2a66 cleanup for every reachable effect queue, including the native type-0x90 traversal behavior and its reachability. |
| e1-thief | 1090:1140 | Smirking Sneak Thief turn and inventory | stub | 1090:1140 theft, purse and cooldown ownership branches and 1090:27de escape placement for every reachable valid thief and player inventory state. |
| e1-hrungnir | 1090:0cd6 | Hrungnir creature dispatch and interactions | stub | 1090:0cd6 mode 2 for a non-unique actor: recover the 1090:30a4 descriptor builder, 1060:4d72 item insertion, and 1048:00ca world-effect enqueue as one general drop operation. |

## Episode 2

general: 0, captured-only: 4, stub: 1, not-started: 0

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e2-scene-composition | 1088:03e0 | EpisodeTwoSceneGraphicsRecovery | captured-only | 1088:03e0 scene ordering and 1088:089e terrain/entity/item composition for arbitrary valid world states.; 1088:0e74 compatible-bitmap selection and composition where it affects scene or gameplay state. |
| e2-player-melee | 1028:0000 | Episode Two player melee and attack narration | captured-only | 1028:0000 player melee dispatch, 1028:14c2 hit resolution and 1028:1608 lethal handling for arbitrary valid actor records and native text templates. |
| e2-thief-turn | 1078:5262 | Episode Two thief action | captured-only | 1078:5262 theft dispatch and its native creature turn/movement dependencies for valid thief records on any floor. |
| e2-actor-scheduler | 1040:0bb6 | Episode Two actor scheduler | captured-only | 1040:0bb6 due-actor scheduling and native actor dispatch for all valid creature states and floor configurations. |
| e2-player-expiry | 1068:02e4 | Episode Two player expiry queue and callbacks | stub | 1068:070a player expiry callbacks and their valid producers, including Rune of Return level transitions and queued rollover on arbitrary floors. |

# Recovery ledger

Generated from analysis/recovery/episode-*-ledger.json. Do not edit counts by hand.

## Episode 1

general: 0, captured-only: 1, stub: 13, not-started: 163

| ID | Native entry | Routine | Status | Missing operations |
| --- | --- | --- | --- | --- |
| e1-calendar | 1058:0bb0 | WorldScheduler | stub | 1058:0bb0 calendar event dispatch: complete callback dependency accounting and mixed-queue ordering.; 1000:019c and 1038:04a4 queued action dispatch and delayed scheduling for all reachable action cases. |
| e1-creatures | 1090:07a4 | EntityHandlerRules | stub | 1090:07a4 creature handler dispatch: account for every target and downstream action. |
| e1-melee | 1090:224c | EntityMeleeActions | stub | 1090:21b4 hit/miss dispatch and 1090:224c non-default damage/effect arms still need general branch validation across descriptor and arithmetic limits. |
| e1-timed-effects | 1080:070a | TimedDamageQueue | stub | 1080:03e0 queue producers and 1080:0618 tick/1080:070a mode-0 callbacks for fast/slow entries reachable during ordinary turns. |
| e1-player-expiry | 1080:02e4 | PlayerExpiryQueue | stub | 1080:070a mode-1 player expiry callback cases and their producers, including level-transition expiry.; 1080:070a case 0x7f Rune of Return transition and atomic turn handling when its native destination is not yet supported. |
| e1-world-expiry | 1080:02e4 | WorldEffectQueue | stub | 1080:070a mode-1 entity/world callback cases and all valid parameter tuples produced for the world queue. |
| e1-item-record-admission | 1068:1522 | Episode I item-use dispatch | captured-only | 1068:1522 item-use dispatch and 1080:070a effect handling for valid items based on recovered item properties, including factory-generated variants. |
| e1-effect-1 | 1080:070a | Effect callback case 0x01 | not-started | 1080:070a case 0x01 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-2 | 1080:070a | Effect callback case 0x02 | not-started | 1080:070a case 0x02 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-3 | 1080:070a | Effect callback case 0x03 | not-started | 1080:070a case 0x03 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-4 | 1080:070a | Effect callback case 0x04 | not-started | 1080:070a case 0x04 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-5 | 1080:070a | Effect callback case 0x05 | not-started | 1080:070a case 0x05 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-6 | 1080:070a | Effect callback case 0x06 | not-started | 1080:070a case 0x06 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-7 | 1080:070a | Effect callback case 0x07 | not-started | 1080:070a case 0x07 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-8 | 1080:070a | Effect callback case 0x08 | not-started | 1080:070a case 0x08 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-9 | 1080:070a | Effect callback case 0x09 | not-started | 1080:070a case 0x09 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-10 | 1080:070a | Effect callback case 0x0a | not-started | 1080:070a case 0x0a -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-11 | 1080:070a | Effect callback case 0x0b | not-started | 1080:070a case 0x0b -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-12 | 1080:070a | Effect callback case 0x0c | not-started | 1080:070a case 0x0c -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-13 | 1080:070a | Effect callback case 0x0d | not-started | 1080:070a case 0x0d -> 1080:08a2: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-14 | 1080:070a | Effect callback case 0x0e | not-started | 1080:070a case 0x0e -> 1080:08d4: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-15 | 1080:070a | Effect callback case 0x0f | not-started | 1080:070a case 0x0f -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-16 | 1080:070a | Effect callback case 0x10 | not-started | 1080:070a case 0x10 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-17 | 1080:070a | Effect callback case 0x11 | not-started | 1080:070a case 0x11 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-18 | 1080:070a | Effect callback case 0x12 | not-started | 1080:070a case 0x12 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-19 | 1080:070a | Effect callback case 0x13 | not-started | 1080:070a case 0x13 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-20 | 1080:070a | Effect callback case 0x14 | not-started | 1080:070a case 0x14 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-21 | 1080:070a | Effect callback case 0x15 | not-started | 1080:070a case 0x15 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-22 | 1080:070a | Effect callback case 0x16 | not-started | 1080:070a case 0x16 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-23 | 1080:070a | Effect callback case 0x17 | not-started | 1080:070a case 0x17 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-24 | 1080:070a | Effect callback case 0x18 | not-started | 1080:070a case 0x18 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-25 | 1080:070a | Effect callback case 0x19 | not-started | 1080:070a case 0x19 -> 1080:08f4: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-26 | 1080:070a | Effect callback case 0x1a | not-started | 1080:070a case 0x1a -> 1080:093a: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-27 | 1080:070a | Effect callback case 0x1b | not-started | 1080:070a case 0x1b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-28 | 1080:070a | Effect callback case 0x1c | not-started | 1080:070a case 0x1c -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-29 | 1080:070a | Effect callback case 0x1d | not-started | 1080:070a case 0x1d -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-30 | 1080:070a | Effect callback case 0x1e | not-started | 1080:070a case 0x1e -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-31 | 1080:070a | Effect callback case 0x1f | not-started | 1080:070a case 0x1f -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-32 | 1080:070a | Effect callback case 0x20 | not-started | 1080:070a case 0x20 -> 1080:0950: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-33 | 1080:070a | Effect callback case 0x21 | not-started | 1080:070a case 0x21 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-34 | 1080:070a | Effect callback case 0x22 | not-started | 1080:070a case 0x22 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-35 | 1080:070a | Effect callback case 0x23 | not-started | 1080:070a case 0x23 -> 1080:0970: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-36 | 1080:070a | Effect callback case 0x24 | not-started | 1080:070a case 0x24 -> 1080:0976: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-37 | 1080:070a | Effect callback case 0x25 | not-started | 1080:070a case 0x25 -> 1080:097c: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-38 | 1080:070a | Effect callback case 0x26 | not-started | 1080:070a case 0x26 -> 1080:0982: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-39 | 1080:070a | Effect callback case 0x27 | not-started | 1080:070a case 0x27 -> 1080:0988: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-40 | 1080:070a | Effect callback case 0x28 | not-started | 1080:070a case 0x28 -> 1080:098e: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-41 | 1080:070a | Effect callback case 0x29 | not-started | 1080:070a case 0x29 -> 1080:0994: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-42 | 1080:070a | Effect callback case 0x2a | not-started | 1080:070a case 0x2a -> 1080:099a: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-43 | 1080:070a | Effect callback case 0x2b | not-started | 1080:070a case 0x2b -> 1080:09a0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-44 | 1080:070a | Effect callback case 0x2c | not-started | 1080:070a case 0x2c -> 1080:09a6: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-45 | 1080:070a | Effect callback case 0x2d | not-started | 1080:070a case 0x2d -> 1080:09ac: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-46 | 1080:070a | Effect callback case 0x2e | not-started | 1080:070a case 0x2e -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-47 | 1080:070a | Effect callback case 0x2f | not-started | 1080:070a case 0x2f -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-48 | 1080:070a | Effect callback case 0x30 | not-started | 1080:070a case 0x30 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-49 | 1080:070a | Effect callback case 0x31 | not-started | 1080:070a case 0x31 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-50 | 1080:070a | Effect callback case 0x32 | not-started | 1080:070a case 0x32 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-51 | 1080:070a | Effect callback case 0x33 | not-started | 1080:070a case 0x33 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-52 | 1080:070a | Effect callback case 0x34 | not-started | 1080:070a case 0x34 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-53 | 1080:070a | Effect callback case 0x35 | not-started | 1080:070a case 0x35 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-54 | 1080:070a | Effect callback case 0x36 | not-started | 1080:070a case 0x36 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-55 | 1080:070a | Effect callback case 0x37 | not-started | 1080:070a case 0x37 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-56 | 1080:070a | Effect callback case 0x38 | not-started | 1080:070a case 0x38 -> 1080:0882: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-57 | 1080:070a | Effect callback case 0x39 | not-started | 1080:070a case 0x39 -> 1080:09b2: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-58 | 1080:070a | Effect callback case 0x3a | not-started | 1080:070a case 0x3a -> 1080:09f4: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-59 | 1080:070a | Effect callback case 0x3b | not-started | 1080:070a case 0x3b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-60 | 1080:070a | Effect callback case 0x3c | not-started | 1080:070a case 0x3c -> 1080:0a00: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-61 | 1080:070a | Effect callback case 0x3d | not-started | 1080:070a case 0x3d -> 1080:0a1a: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-62 | 1080:070a | Effect callback case 0x3e | not-started | 1080:070a case 0x3e -> 1080:0a20: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-63 | 1080:070a | Effect callback case 0x3f | not-started | 1080:070a case 0x3f -> 1080:0a26: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-64 | 1080:070a | Effect callback case 0x40 | not-started | 1080:070a case 0x40 -> 1080:0a00: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-65 | 1080:070a | Effect callback case 0x41 | not-started | 1080:070a case 0x41 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-66 | 1080:070a | Effect callback case 0x42 | not-started | 1080:070a case 0x42 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-67 | 1080:070a | Effect callback case 0x43 | not-started | 1080:070a case 0x43 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-68 | 1080:070a | Effect callback case 0x44 | not-started | 1080:070a case 0x44 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-69 | 1080:070a | Effect callback case 0x45 | not-started | 1080:070a case 0x45 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-70 | 1080:070a | Effect callback case 0x46 | not-started | 1080:070a case 0x46 -> 1080:0a2c: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-71 | 1080:070a | Effect callback case 0x47 | not-started | 1080:070a case 0x47 -> 1080:0a32: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-72 | 1080:070a | Effect callback case 0x48 | not-started | 1080:070a case 0x48 -> 1080:0a38: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-73 | 1080:070a | Effect callback case 0x49 | not-started | 1080:070a case 0x49 -> 1080:0a3e: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-74 | 1080:070a | Effect callback case 0x4a | not-started | 1080:070a case 0x4a -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-75 | 1080:070a | Effect callback case 0x4b | not-started | 1080:070a case 0x4b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-76 | 1080:070a | Effect callback case 0x4c | not-started | 1080:070a case 0x4c -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-77 | 1080:070a | Effect callback case 0x4d | not-started | 1080:070a case 0x4d -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-78 | 1080:070a | Effect callback case 0x4e | not-started | 1080:070a case 0x4e -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-79 | 1080:070a | Effect callback case 0x4f | not-started | 1080:070a case 0x4f -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-80 | 1080:070a | Effect callback case 0x50 | not-started | 1080:070a case 0x50 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-81 | 1080:070a | Effect callback case 0x51 | not-started | 1080:070a case 0x51 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-82 | 1080:070a | Effect callback case 0x52 | not-started | 1080:070a case 0x52 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-83 | 1080:070a | Effect callback case 0x53 | not-started | 1080:070a case 0x53 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-84 | 1080:070a | Effect callback case 0x54 | not-started | 1080:070a case 0x54 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-85 | 1080:070a | Effect callback case 0x55 | not-started | 1080:070a case 0x55 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-86 | 1080:070a | Effect callback case 0x56 | not-started | 1080:070a case 0x56 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-87 | 1080:070a | Effect callback case 0x57 | not-started | 1080:070a case 0x57 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-88 | 1080:070a | Effect callback case 0x58 | not-started | 1080:070a case 0x58 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-89 | 1080:070a | Effect callback case 0x59 | not-started | 1080:070a case 0x59 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-90 | 1080:070a | Effect callback case 0x5a | not-started | 1080:070a case 0x5a -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-91 | 1080:070a | Effect callback case 0x5b | not-started | 1080:070a case 0x5b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-92 | 1080:070a | Effect callback case 0x5c | not-started | 1080:070a case 0x5c -> 1080:0a4a: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-93 | 1080:070a | Effect callback case 0x5d | not-started | 1080:070a case 0x5d -> 1080:0a52: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-94 | 1080:070a | Effect callback case 0x5e | not-started | 1080:070a case 0x5e -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-95 | 1080:070a | Effect callback case 0x5f | not-started | 1080:070a case 0x5f -> 1080:0ab6: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-96 | 1080:070a | Effect callback case 0x60 | not-started | 1080:070a case 0x60 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-97 | 1080:070a | Effect callback case 0x61 | not-started | 1080:070a case 0x61 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-98 | 1080:070a | Effect callback case 0x62 | not-started | 1080:070a case 0x62 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-99 | 1080:070a | Effect callback case 0x63 | not-started | 1080:070a case 0x63 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-100 | 1080:070a | Effect callback case 0x64 | not-started | 1080:070a case 0x64 -> 1080:0abe: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-101 | 1080:070a | Effect callback case 0x65 | not-started | 1080:070a case 0x65 -> 1080:0b30: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-102 | 1080:070a | Effect callback case 0x66 | not-started | 1080:070a case 0x66 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-103 | 1080:070a | Effect callback case 0x67 | not-started | 1080:070a case 0x67 -> 1080:0b5a: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-104 | 1080:070a | Effect callback case 0x68 | not-started | 1080:070a case 0x68 -> 1080:0b72: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-105 | 1080:070a | Effect callback case 0x69 | not-started | 1080:070a case 0x69 -> 1080:0b7e: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-106 | 1080:070a | Effect callback case 0x6a | not-started | 1080:070a case 0x6a -> 1080:0b8c: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-107 | 1080:070a | Effect callback case 0x6b | not-started | 1080:070a case 0x6b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-108 | 1080:070a | Effect callback case 0x6c | not-started | 1080:070a case 0x6c -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-109 | 1080:070a | Effect callback case 0x6d | not-started | 1080:070a case 0x6d -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-110 | 1080:070a | Effect callback case 0x6e | not-started | 1080:070a case 0x6e -> 1080:0bae: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-111 | 1080:070a | Effect callback case 0x6f | not-started | 1080:070a case 0x6f -> 1080:0bae: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-112 | 1080:070a | Effect callback case 0x70 | not-started | 1080:070a case 0x70 -> 1080:0bae: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-113 | 1080:070a | Effect callback case 0x71 | not-started | 1080:070a case 0x71 -> 1080:0bae: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-114 | 1080:070a | Effect callback case 0x72 | not-started | 1080:070a case 0x72 -> 1080:0bee: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-115 | 1080:070a | Effect callback case 0x73 | not-started | 1080:070a case 0x73 -> 1080:0c82: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-116 | 1080:070a | Effect callback case 0x74 | not-started | 1080:070a case 0x74 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-117 | 1080:070a | Effect callback case 0x75 | not-started | 1080:070a case 0x75 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-118 | 1080:070a | Effect callback case 0x76 | not-started | 1080:070a case 0x76 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-119 | 1080:070a | Effect callback case 0x77 | not-started | 1080:070a case 0x77 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-120 | 1080:070a | Effect callback case 0x78 | not-started | 1080:070a case 0x78 -> 1080:0cb2: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-121 | 1080:070a | Effect callback case 0x79 | not-started | 1080:070a case 0x79 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-122 | 1080:070a | Effect callback case 0x7a | not-started | 1080:070a case 0x7a -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-123 | 1080:070a | Effect callback case 0x7b | not-started | 1080:070a case 0x7b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-124 | 1080:070a | Effect callback case 0x7c | not-started | 1080:070a case 0x7c -> 1080:0cfa: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-125 | 1080:070a | Effect callback case 0x7d | not-started | 1080:070a case 0x7d -> 1080:0d08: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-126 | 1080:070a | Effect callback case 0x7e | not-started | 1080:070a case 0x7e -> 1080:0d12: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-127 | 1080:070a | Effect callback case 0x7f | not-started | 1080:070a case 0x7f -> 1080:0d62: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-128 | 1080:070a | Effect callback case 0x80 | not-started | 1080:070a case 0x80 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-129 | 1080:070a | Effect callback case 0x81 | not-started | 1080:070a case 0x81 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-130 | 1080:070a | Effect callback case 0x82 | not-started | 1080:070a case 0x82 -> 1080:0e72: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-131 | 1080:070a | Effect callback case 0x83 | not-started | 1080:070a case 0x83 -> 1080:0e84: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-132 | 1080:070a | Effect callback case 0x84 | not-started | 1080:070a case 0x84 -> 1080:0e96: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-133 | 1080:070a | Effect callback case 0x85 | not-started | 1080:070a case 0x85 -> 1080:0ea8: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-134 | 1080:070a | Effect callback case 0x86 | not-started | 1080:070a case 0x86 -> 1080:0eba: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-135 | 1080:070a | Effect callback case 0x87 | not-started | 1080:070a case 0x87 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-136 | 1080:070a | Effect callback case 0x88 | not-started | 1080:070a case 0x88 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-137 | 1080:070a | Effect callback case 0x89 | not-started | 1080:070a case 0x89 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-138 | 1080:070a | Effect callback case 0x8a | not-started | 1080:070a case 0x8a -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-139 | 1080:070a | Effect callback case 0x8b | not-started | 1080:070a case 0x8b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-140 | 1080:070a | Effect callback case 0x8c | stub | 1080:070a case 0x8c for every valid argument, mode and native producer context, including visibility and message behavior. |
| e1-effect-141 | 1080:070a | Effect callback case 0x8d | stub | 1080:070a case 0x8d for every valid argument, mode and native producer context, including visibility and message behavior. |
| e1-effect-142 | 1080:070a | Effect callback case 0x8e | stub | 1080:070a case 0x8e for every valid argument, mode and native producer context, including visibility and message behavior. |
| e1-effect-143 | 1080:070a | Effect callback case 0x8f | not-started | 1080:070a case 0x8f -> 1080:1010: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-144 | 1080:070a | Effect callback case 0x90 | not-started | 1080:070a case 0x90 -> 1080:102c: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-145 | 1080:070a | Effect callback case 0x91 | not-started | 1080:070a case 0x91 -> 1080:103e: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-146 | 1080:070a | Effect callback case 0x92 | not-started | 1080:070a case 0x92 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-147 | 1080:070a | Effect callback case 0x93 | not-started | 1080:070a case 0x93 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-148 | 1080:070a | Effect callback case 0x94 | not-started | 1080:070a case 0x94 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-149 | 1080:070a | Effect callback case 0x95 | not-started | 1080:070a case 0x95 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-150 | 1080:070a | Effect callback case 0x96 | not-started | 1080:070a case 0x96 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-151 | 1080:070a | Effect callback case 0x97 | not-started | 1080:070a case 0x97 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-152 | 1080:070a | Effect callback case 0x98 | not-started | 1080:070a case 0x98 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-153 | 1080:070a | Effect callback case 0x99 | not-started | 1080:070a case 0x99 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-154 | 1080:070a | Effect callback case 0x9a | not-started | 1080:070a case 0x9a -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-155 | 1080:070a | Effect callback case 0x9b | not-started | 1080:070a case 0x9b -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-156 | 1080:070a | Effect callback case 0x9c | not-started | 1080:070a case 0x9c -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-157 | 1080:070a | Effect callback case 0x9d | not-started | 1080:070a case 0x9d -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-158 | 1080:070a | Effect callback case 0x9e | not-started | 1080:070a case 0x9e -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-159 | 1080:070a | Effect callback case 0x9f | not-started | 1080:070a case 0x9f -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-160 | 1080:070a | Effect callback case 0xa0 | not-started | 1080:070a case 0xa0 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-161 | 1080:070a | Effect callback case 0xa1 | not-started | 1080:070a case 0xa1 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-162 | 1080:070a | Effect callback case 0xa2 | not-started | 1080:070a case 0xa2 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-163 | 1080:070a | Effect callback case 0xa3 | not-started | 1080:070a case 0xa3 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-164 | 1080:070a | Effect callback case 0xa4 | not-started | 1080:070a case 0xa4 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-165 | 1080:070a | Effect callback case 0xa5 | not-started | 1080:070a case 0xa5 -> 1080:10e0: recover callback behavior and valid argument, mode and producer combinations. |
| e1-effect-166 | 1080:070a | Effect callback case 0xa6 | not-started | 1080:070a case 0xa6 -> 1080:10a8: recover callback behavior and valid argument, mode and producer combinations. |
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

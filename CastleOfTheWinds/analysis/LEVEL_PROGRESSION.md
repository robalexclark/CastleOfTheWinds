# Level gains and spell-choice boundaries

Sections are ordered by recovery stage. Earlier "still required" paragraphs describe the state before later sections; the final section records current integration status.

Source: supplied episode-one CASTLE1.EXE SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`; exports in `episode-1-kill-progression`. Assembly determines byte signedness and32-bit threshold behavior where decompiler signatures are incomplete.

## Health, mana and level

1058:1398 first consumes RNG(5)+4 for health gain, then RNG(4)+2 for mana gain. Constitution is the signed byte4cee: above56 it adds `(constitution-56)/4`, below32 it adds `(constitution-32)/4`, using division toward zero. Health gain is at least1. Intelligence is signed byte4ced: above64 it adds `(intelligence-64)/3`, below32 it adds `(intelligence-32)/4`; mana gain is at least1.

Current and maximum health both increase by health gain, preserving the existing wound deficit. Maximum mana increases by mana gain and current mana becomes that new maximum. The level word4d04 increments. Each16-bit write wraps as native arithmetic does. `ExperienceRules.GainLevelStatistics` implements this stage, including the two source RNG calls.

`check_level_gain.py` executes the original1398 prefix for4096 raw-stat/RNG fixtures, covering signed attributes, branch thresholds and wrapped health/mana. `ExperienceSelfTest` matches all10 stat bytes and final RNG, digest `e53e01b9de99727930735d8ccd6eb8be9a1da4274e39c2c9326a69264601adc8`. Status/text presentation is skipped before continuing into the original spell gate.

## Spell-choice gate

The actual148c gate compares spell byte2 against the low byte of signed `(level>>1)`. It scans only the first32 of the36 spell records, stopping immediately at the first record above that tier. Within the scanned prefix, a cost byte4 offf triggers a choice; disabledfe and already learned entries do not.

`StartingSpellRules.HasLevelUpChoice` matches4096 original gate decisions, including synthetic tier-order breaks, all-known prefixes, unknown records31/32 and disabled markers. There are3053 offers; digest `5ab16ef75826de5f640edd449dc9068930b4560cf3bb23da32891780ff01bdc5`. Unknown entries only in the final four records do not trigger this gate. This is distinct from the separate full-table cost refresh.

## Learned costs

10a8:3914 scans all36 records. It preserves costfe/ff. Otherwise it calculates signed base-cost byte3 times3 divided by2, subtracts signed low-byte level divided by4, wraps the difference to a signed byte, and clamps to at least1. Both divisions truncate toward zero. The final1e5c callback rebuilds menus.

`StartingSpellRules.RefreshLearnedCosts` matches4096 original3914 executions over complete432-byte tables, digest `6c62deaa0782db7d814757f7cf08e31c03b4fad3296efc5303c23c17e483d3dd`. Only the menu callback is skipped. All other record bytes and unknown/disabled entries remain unchanged.

## Integration still required

The three arithmetic/decision stages are recovered and native-tested. They are not yet a complete runtime level-up: spell-choice dialog behavior, learning/slot updates, menu refresh, progression message and resuming the interrupted kill/XP flow still need connection and native replays. `PlayerMeleeActions` continues to preflight and reject kills that require level-up before mutating state. The occupied gameplay gate remains closed; no full progression UI or completed campaign is claimed.

## General spell learning and dialog population

Source exports in `episode-1-spell-learning` now cover LEARNSPELLDLGPROC,10a8:066c and0000. `SpellLearningRules.Choices` implements066c: the dialog scans the first32 records in order, stops at the first above-tier record, includes unknownff entries, and promotes tier0 to1. This last rule differs from the1398 offer gate. The dialog's selected row is resolved against unknown records, and ultimately invokes0000 with the source spell index.

`SpellLearningRules.Learn` implements0000 independently of dialog filtering. An explicit index0..35 learns an unknown record without a tier check; the dialog caller must validate its choices. Choice-1 automatically searches only the first32 records and silently does nothing if none is unknown, even when final-four records remain unknown. Repeated or disabled choices emit209 without mutation. New learning computes the same source cost used by3914, inserts into the first free of ten shortcut slots when possible, requests a menu rebuild only when a slot was inserted, and emits the2a learning message. A full shortcut list does not prevent the spell itself becoming learned.

The initial strict level1/six-spell API now delegates its successful mutation to this shared rule; all previous initial-choice/connected-session regressions still pass. Later-level eligibility remains a distinct caller responsibility.

The bag now connects the native kind2/subtype1 Scroll of Spell Learning (effect104) to this same explicit-index rule. Admission checks the original subtype1 record layout, first32 spell index, disabled-spell boundary and price from the indexed source row. The native `1068:1522` fixture compares the complete spell table and shortcut list for one seeded item use; session coverage also checks repeated known spells, item/time costs and altered-record refusal. The Windows menu refresh remains shimmed.

`check_spell_learning.py` executes actual066c and0000 for4096 varied raw tables, levels, known/disabled states, automatic/explicit selections and shortcut capacities. Listbox operations log actual offered indices; menu rebuilding and presentation are shimmed. C# matches every432-byte table,20-byte shortcut list, learning/warning text ID/name argument and menu callback count: digest `549c9f5753b49a70c2947298793e0aad0f3b7824990955c82712f1b304d4630e`. The choice-index digest is `cf74db683ccef2bdc278a15232e23132fe1f50fde2da8f586461e6ebc026e0c5`. There are151 successful learns with all shortcut slots full.

These tests recover filtering and learning mutation, not an interactive modern dialog. The session still needs a pending-choice UI/API and continuation of the interrupted kill/experience loop, with exact1398 status/message/cost-refresh ordering. Level-up kills remain preflight-rejected until that connection and complete native replay are in place. Full campaigns and spell casting remain unfinished.

## Complete experience-award orchestration

`ExperienceRules.Award` now composes1320 and1398 around a synchronous presentation/choice callback. It adds the32-bit experience amount, applies the initial signed level29 guard, repeatedly raises the level while the current signed experience reaches the source threshold, requests status0/status1 and the level message, offers/learns an eligible spell, refreshes learned costs/menu, then checks the next threshold. Best-experience updates occur after the entire level/choice loop. The native level29 guard occurs before entering the loop; it is not silently added to every iteration.

The callback receives typed `ExperienceRequest` values for status refreshes, the level message, eligible choices, the learning message and menu refreshes. Choice results are validated against the offered indices. This models the original synchronous dialog boundary; it is not yet a web dialog or an asynchronous session continuation.

`check_experience_flow.py` executes actual1320/1398, real RNG/stat gains, actual0000 learning and actual3914 refresh. At the dialog-creation boundary it supplies a scripted eligible choice and redirects into the original learner with a native return frame, resuming1398 afterward. Status/menu/text-presentation calls are logged. Across1024 experience awards there are1558 level gains and1331 spell selections, including repeated level gains, no-choice levels, level29 starts and full shortcut lists.

`ExperienceFlowSelfTest` matches every resulting health/mana/level/current-best experience byte, all432 spell bytes, all20 shortcut bytes, RNG and the exact callback order. Digest `e2388c7fbdccde498eddc92d57d28cd378d643fb000b18d45b06a228e52034ed` matches native. The full regression suite passes.

Runtime kills still use the no-level-up preflight until the session has a real pending-choice UI and a continuation that resumes the surrounding kill/list/loot cleanup and scheduler at the correct point. The new complete core flow provides that continuation's reference behavior; no interactive level-up, playable occupied area or complete campaign is claimed.

## Resumable spell-choice boundary

`ExperienceProgress` now retains a pending award while input is awaited. Construction adds experience and advances through level gains until the original spell-dialog boundary. At that point HP/mana/level and current experience have advanced, while the spell has not been learned, post-choice cost/menu refresh has not run and best-experience finalization still waits. `Choose` validates the pending index before mutation, learns it, finishes1398 and continues to the next threshold or choice. Completion updates best experience only after all choices finish.

The offered index list is read-only. Invalid indices and submissions after completion throw before changing data or sending notifications. `ExperienceRules.Award` now drives this same resumable implementation synchronously for its existing callback interface, so there are not two independently maintained progression loops.

The native experience-flow oracle now hashes all1331 states immediately before scripted dialog selection, including stats/current-best experience, spells, shortcuts and RNG. C# matches checkpoint digest `acd49348472eceb5150bb449c114230c7a287d20a66241dc4c8361b28e51422a` while retaining the unchanged final-state/callback-order digest. Additional tests pause at level2, reject an invalid choice without any mutation/notification, complete a valid choice and reject a duplicate without reapplying the award.

This is a core continuation, not yet a session/API/browser dialog. Runtime kills still retain their level-up guard until their pending cleanup and scheduler continuation can own this object and expose the choice to the player. These tests do not establish interactive UI, cross-process persistence or full encounter completion.

## Runtime kill continuation connected

`LevelWorld` now owns an `ExperienceProgress` and the interrupted kill's completion callback. A lethal bump applies its wound/killing narrative and starts the award. If a spell choice is pending, the victim remains referenced by its map object and active list, its loot remains attached, and best experience still waits. `ChooseLevelUpSpell` resumes learning and any further level gains; only when the award completes does it emit the source death text, transfer loot, remove/free the creature and clear the map reference. The prior blanket no-level-up kill rejection is removed.

`ProgressionTextRecovery` resolves source19 (`Welcome to Level %d`) and2a (`You learn the spell of %i`) with the same numeric/name arguments as the original formatter. Progression and combat strings stay in native order. Creature turns, further bumps, transitions and ordinary session commands are blocked while a choice is pending. Invalid choice submissions preserve all raw data and ownership.

`check_player_bump.py --level-up` now executes full native kills initialized immediately below the next experience threshold. It uses actual1320/1398/0000/3914 and resumes125a/149e/15e4 after a scripted eligible dialog choice. The96 fixtures contain28 kills and28 pause checkpoints. C# compares the paused and final complete map/table, every heap record (including the still-owned victim and loot), health/mana/level/experience, every spell/shortcut byte, RNG and every exact combat/level/learning/death string. All existing nonlethal/killing/movement fixtures still pass.

The pending continuation is internal runtime behavior. The session/API/browser still needs to expose its choices and resume the surrounding player action/scheduler after cleanup. Active effect cleanup and floor-loot merging remain separate preflight boundaries. Occupied gameplay remains disabled; no interactive level-up or full encounter completion is claimed yet.

## Session API and client choice dialog

The session snapshot now includes nullable `spellChoice` with the pending level and original spell indices/names. `POST /api/games/{id}/spells/learn` accepts `{index}`; missing/null indices, absent pending choices and invalid/stale choices are rejected, and missing sessions return404. Story-modal input guards also apply. A valid choice resumes the owned `LevelWorld` continuation, synchronizes health/mana calendar state and returns the updated snapshot; learned-spell display now scans known spell records rather than only the ten shortcuts, preserving full-slot learning behavior.

The client supplies a separate modal choice section, using source dialog type5/id0133 labels `Learn Spell`, `Available Spells:` and `OK`. It renders source names with textContent, preserves selection on rerender/request errors, restores pending choices with session attachment, submits with OK/Enter, traps Tab between list and button, and blocks other game requests while pending. The game section is inert until selection completes. Original Help behavior and visual fidelity are not established by this implementation.

`check_play_controls.cjs` uses a DOM test double to verify modal controls, request payload, failure preservation, resume, keyboard flow and return to game focus. `check_opening_http.py` verifies the new response schema, no-pending/missing-index/missing-session errors, unchanged session state after rejected submissions and the story-modal409 guard. It ran against a separate latest-build local server on5091, leaving existing5080 sessions intact. Full native core self-tests and Release build pass.

The live session reaches occupied combat in area2, and its movement dispatcher invokes the pending-choice continuation before advancing scheduler time. The client and API expose and resume eligible choices. A public API replay reached generated area3 at14/14 health and5/5 mana, then killed a Goblin with Magic Arrow. Targeting the next creature returned HTTP409, `This spell target needs additional creature behavior`, so that run stopped at the player-attack boundary and did not reach a natural level-up choice. A successful pending-choice HTTP/browser replay remains unverified; native continuation and client mocked-response tests are separate evidence. Persistence and both completed campaigns are still required.

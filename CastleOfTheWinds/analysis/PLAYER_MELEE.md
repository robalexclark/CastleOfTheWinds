# Player bump attack recovery

Source: supplied CASTLE1.EXE SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. Newly exported source routines are in `episode-1-player-melee`.

## Hit and raw weapon damage

1040:1372 uses a separate player hit formula, not1090:21b4 creature accuracy. Its signed16-bit threshold is `((playerLevel4d04 - speciesDefense +9)*5 - creatureSignedPenalty26) + conditionalHitBonuses + playerHitModifier4d10 + (1-pricingLevel4c60)*difficulty00a6`. Species defense is CS19:00bf+species*18. Nonpositive wrapped thresholds become1; there is no upper100 clamp. It consumes RNG(100) and compares the roll strictly below that threshold.

When byte4d26 enables weapon bonuses, four6-byte entries at4d70 contribute their byte2 hit bonus if the row's mask word intersects the species word at CS19:00cb+species*18. Byte3 is the corresponding damage bonus. The kobold/goblin/rat defense words are3/2/1 and the trait words8/8/0 respectively.

1040:140c starts raw damage at word0092 dice count plus word0094 flat bonus. It consumes RNG(word0090) once per die, adds player damage modifier4d12 and matching conditional damage bonuses, and clamps nonpositive signed16-bit results to1. This is before149e immunity, target resistance, wounds, killing, experience and drops. A zero-sided die still advances the source RNG.

`CombatRules.CheckPlayerHit` and `RollPlayerDamage` implement these rules. `check_player_combat_rolls.py` runs actual1372 and140c with real defense/trait helpers and gameplay RNG for4096 varied cases. It checks the149e boundary arguments before intercepting damage application. C# matches the native hit, post-hit RNG, raw damage and post-damage RNG digest `ec280ba6e461459469ded2e189a77af6c43f9c26e6efedf44c046fce67a2f26e`. Fixtures vary levels, difficulty, signed penalties/modifiers, dice, bonus enablement and all four rows. The full self-test suite passes.

## Remaining connected path

125a clears entity flag08, handles special weapon cases, performs the player hit check, invokes creature mode3 initialization when needed, mutates hostility/activation flags and subtracts10 from the creature's signed byte26 penalty. On hit it calls140c and149e. On miss,340a selects a narrative and consumes gameplay RNG;3148 likewise consumes gameplay RNG when describing hit/killing damage. Reproducing only the hit and damage rolls is therefore insufficient for the full bump-attack RNG sequence.

149e applies source immunity1c7a and resistance1d44 before health subtraction. Lethal hits can award experience through1058:1320 and remove the creature via15e4, including loot transfer, list removal, effect cleanup and freeing. These routines are exported but not yet connected to a C# player melee adapter. Native narrative selection/RNG, mode3 effects, target modifiers and complete kill/loot/XP ownership replays are the next required integration work. Occupied gameplay remains disabled until both player attacks and encounter scheduling/presentation are connected.

## Attack narrative selection and text

`PlayerAttackNarrativeRules.Choose` now implements1090:340a miss and3148 hit/kill message selection. Each call first consumes RNG(2), falling back to1f for a miss or1e for a hit if zero. Otherwise it scans35 miss records at CS19:3292 or40 hit records at3341, each5 bytes: text ID word, supported flags byte, required creature-traits word. A row is eligible when all requested flags are supported and all its required traits are present in the species word at CS19:00cd+species*18. This differs from the00cb traits used by conditional weapon bonuses.

The requested flags are the weapon class byte from CS16:0460+weaponSubtype*13, or2 when unarmed. Hit text additionally requires80 for a kill or10/20/40 for signed damage below5/below13/otherwise. A nonempty eligible set consumes another RNG(count), even if only one row is eligible. Narrative choice therefore changes later gameplay RNG and cannot be replaced with host randomness or omitted.

`PlayerAttackTextRecovery.Read` recovers the one-argument creature templates used here. The original mode0 creature-name lookup supplies the text argument; `%t%i` prefixes source text376/377 for leading `The ` or internal `the `, except the original named-enemy predicates suppress that determiner. Narratives without a creature token, such as127, retain their original wording. Other format tokens are rejected rather than guessed.

`check_player_attack_narratives.py` executes original340a/3148, the real weapon-class helper, gameplay RNG and1060 formatter. Only the final display call is intercepted to capture its exact byte string. Across8192 fixtures covering all51 valid species,18 weapon subtypes and unarmed, it selects75 source messages. C# matches text IDs, final RNG states and all formatted output bytes: digest `0a22e5f57837d5e953ed33b8498db986a00b154499fb8ccc4bd3ca79353d0e29`. `PlayerCombatRollSelfTest` retains this native comparison alongside the4096 hit/raw-damage cases; the full suite passes.

Narrative rules are not yet invoked by a complete runtime player bump adapter. Next work remains mode3/hostility mutation,149e target modifiers and wounds, and lethal kill/XP/drop cleanup before exposing player attacks through the live session. Text-byte parity does not establish browser rendering or full encounter parity.

## Target modifiers and connected nonlethal bump attacks

`CreatureDamageRules.IsImmune/Modify` now reproduce1090:1c7a/1d44 using the source species words00c7/00c9/00cb. Native immunity and damage resistance are separate decisions. Halving takes priority over vulnerability. Vulnerability for selected elemental types shifts the raw16-bit damage left2 with wrapping, then divides the wrapped unsigned value by3. It is not an unbounded multiplication by4/3. Unsupported attack types outside the recovered0..36 range are rejected.

`check_creature_damage_modifiers.py` runs the actual functions and source trait helpers with no shims for every51 valid species,37 attack types and damage values0/1/3/100/32768/65535. `CreatureDamageSelfTest` matches all11322 cases, including348 immune cases and204 halving cases, digest `b779ba065278316d8b25748ff03d6f8a45a4945cbebf5075a2fdebcf31b1c731`.

`PlayerMeleeActions.Run`, reached through internal `LevelWorld.BumpEntity`, now composes the actual nonlethal default-species bump path: source hit/damage rolls, mode3 group hostility and sight checks, target flags/penalty, target damage modifiers, wounds and original narrative text/RNG. Mode3's2fbe alerts same-group/same-species visible actors and writes their remembered player coordinates; wildcard and linked-group variants are distinguished. The linked-group branch and special weapon17 remain unsupported. The level20 story reaction remains outside this bounded adapter.

`check_player_bump.py` executes full original125a and its actual hit/miss, mode3, wound and narrative routines on the three second-area creature types with the original starting Dagger. Ninety-six native before/after fixtures vary initial anger and signed target penalty/RNG; health1000 prevents kills. The C# integration compares complete map/table, every owned heap record (including other alerted creatures), RNG, relevant global state and each exact narrative string. Only presentation is shimmed in the native run. The full self-test suite passes.

Lethal player attacks remain unfinished: the adapter now computes their outcome without committing RNG, flags, health or ownership and rejects before mutation. A regression forces a guaranteed lethal hit and checks complete data/owned-record preservation. This is an explicit temporary integration boundary; the adapter is not exposed through live input until kill/XP/drop cleanup and encounter scheduling are connected. Player global action time belongs to the surrounding dispatcher/scheduler and is not claimed by the125a replay.

## Connected kills, experience and simple loot transfer

The default-species adapter now handles lethal ordinary attacks through internal `LevelWorld.BumpEntity`. It emits the source killing narrative, awards source experience, emits the original creature-death message, transfers creature inventory to the map object, removes the creature from the active list, frees its record and clears the map object's creature reference. An empty map object remains in place at this native125a boundary. The native list compacts its active entries but leaves the old tail bytes untouched; C# preserves those bytes and the list allocation/capacity. Loot roots retain their original container bytes and handles when transferred to an empty floor slot.

`check_player_bump.py --lethal` executes actual125a/149e/15e4, mode2 death text, experience addition and native ownership/list cleanup. Its96 fixtures produce28 kills, including9 goblin loot drops. The shared C# integration test matches every raw heap record, the complete map/object table, exact narrative strings, RNG, experience/current-best totals and remaining actors. Native screen/status/message-ID presentation is shimmed, while the attack, kill and ownership bodies execute.

`ExperienceRules` implements the wrapped16-bit kill award1090:2d0a,32-bit next-level threshold1058:12a4 and1320 current/best experience addition when no level-up is due. Threshold calculation starts with16-bit products/additions but shifts a32-bit result by the source level byte. Experience addition wraps32 bits; current-best comparisons are signed32-bit as in native assembly. `check_experience.py` and `ExperienceSelfTest` match4096 native cases, digest `a6ff039c3f899907a59382abe66fbde7e9bf75cd3437c887e197efbaff96fc63`, including carry/wrap, negative signed totals, thresholds beyond31 shifts and the level29 cap.

Kills requiring a level-up, active effect cleanup or merging existing floor contents remain explicit unsupported boundaries. They are detected before committing RNG, hostility, wounds or ownership. The rejection regression now forces a guaranteed lethal hit immediately before the next experience threshold and verifies full data/record preservation. The earlier blanket rejection of all player kills has been replaced by these specific remaining boundaries.

Still required: actual1398 level gains/spell choice, existing-loot merge, active-effect cleanup, session scheduler/player action time, dynamic rendering/input and complete encounter/transition replays. Player kills are native-matching internal runtime behavior; the occupied gameplay exit remains closed until those integrations are ready.

Level-gain stats/RNG, the actual32-record spell-choice trigger and the36-record learned-cost refresh are now recovered and independently native-tested; see `LEVEL_PROGRESSION.md`. The spell-choice interaction and resuming the interrupted kill/experience flow remain unconnected, so the existing preflight guard still applies.

Level-up kills now pause/resume through `LevelWorld` using the native-tested `ExperienceProgress`, with28 complete native kill/dialog/learning/cleanup replays and exact pending ownership checks. The earlier no-level-up kill guard is removed. See `LEVEL_PROGRESSION.md` for current boundaries: choice API/UI and surrounding scheduler continuation remain unfinished; effect cleanup and existing-loot merging are still preflight-rejected.

Current integration (2026-10-17): the earlier recovery boundaries above are superseded by connected fixed-area2 session input, scheduler continuation, live scenes, enemy/player text and death action guards. The public exit is enabled and real HTTP encounter playthroughs pass. Item pickup, magic/effects, later encounters, full end-game UI and saves remain unfinished. See `ENCOUNTER_DISPATCH.md` and `INTEGRATION_STATUS.md`.

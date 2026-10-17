# Second-area construction and encounters

Source: supplied episode-one CASTLE1.EXE, SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`. Native exports are in `episode-1-entity-creation` and `episode-1-entity-builders`. Assembly controls provisional decompiler signatures.

## Constructor inputs

Level2 is type3, dimensions48x40, entry0 at(24,39), spawn-base metadata0. Constructor10d8:0000 copies0xa00 terrain bytes from CS28:01ce without setting ordinary tile flags; its single fixed object record at0bf6 overlays the southern exit. Counts at0bce/0bd0 select one item and four creatures. Item records start0bd2, creature records0be6.

- Ordinary armor: request(level1,subtype1,kind7,mode1), floor position(18,19), inserted into an ordinary object-owned container. It is not given the merchant identification flag.
- Kobold: species7/group1 at(19,19), base health2 plus RNG(6), no loot.
- Goblin: species6/group1 at(29,4), health4, optional coin loot.
- Two Giant Rats: species51/group10 at(35,24) and(34,25), health2, no loot.

The three fixed species use the default1090:0874 mode0 initializer, which performs no additional mutation. Other species, randomized species selection and other loot categories remain outside `EntityCreationRules`.

## Creation and placement

1098:0000 reads template pointers from CS20:0a96. Allocation length is34+4*attack-count byte18. Fifty-one non-placeholder templates are recovered; all native allocations/copies match `EntityDataRecovery`.

1098:0e20 sets self handle at28, clock at14, and current/maximum health at2/4. Each health die adds RNG(6), not RNG(6)+1. Loot code6 rolls RNG(4); zero suppresses loot unless caller group16. Successful loot creates an unbounded ordinary container, then a fixed-denomination coin item, then unchecked append/totals. Quantity generation1070:1fda clamps level to6, uses denomination thresholds and bounds, applies the wrapped16-bit discount factor, and enforces at least one piece. The currency factory's4,096 native cases cover all four denominations and scaling/RNG.

1098:12a6 mode2 clears activation bit0 of byte10, sets origin Y22 toff, then invokes1090:18fe. Placement assigns an object slot and entity coordinates/direction, and advances the entity clock. Crucially, time factor is entity byte7 and divisor is speed byte6; swapping them produces wrong kobold/rat clocks. Entity-list registration1228 allocates capacity1 and grows capacity by2; four actors produce count4/capacity5 in a14-byte list.

`SecondAreaBuilder` composes the recovered static inputs, existing plain armor/contribution/append rules, new creation/coin rules, existing relocation/time rules and native list layout. It is construction code, not an enabled gameplay transition.

## Evidence

- `entity-templates-oracle-episode-1.json`: all51 native template allocations/copies.
- `currency-factory-oracle-episode-1.json`:4,096 native allocated coin records and RNG results.
- `entity-creation-oracle-episode-1.json`:4,096 native goblin/kobold/rat creations, health, optional loot containers/coins, totals, handles and RNG. Includes3055 root-only and1041 three-record allocations.
- `second-area-oracle-episode-1.json`: actual0494 entry into level2, full constructor/items/spawns/list, player position/visibility and initial story. Setup follows the documented farm story and cache revisit, then sets RNG12345678.
- `second-area-constructor-state.json`: complete constructor boundary before native player placement, retaining all data ranges and owned records. C# full-state digest `c2584fc202bc6d7fcf38da96bb1d5c67de2f82357f36b7bfaae88cea012eecd5` matches map, six objects, armor, four creature/loot records, list, handles and RNG. Later loader digest is separate; C# does not yet claim that full occupied-area integration.

Successful logical heap and UI/resource shims are explicit. Full Windows execution, allocation-failure dialogs, live AI/combat, pickup and dynamic/fog rendering are not established by these construction comparisons.

## Next integration work

The fixed second area is now connected through public session movement, raw-world scheduling/AI, ordinary player and creature melee, original combat text, death reason/action guards, loot drops and resumable level-up choices. Area0/1/2 cache transitions retain creatures/items and apply native return healing and clock synchronization. Live fog/item/actor scenes are published through the session API and refreshed by the client. The northern exit is enabled; these are live creatures rather than static overlays.

A public HTTP playthrough cleared all four creatures in92 actions with11 bump attacks and five damaging turns. A separate low-constitution character, walking near enemies without attacking, died to a Kobold in24 actions; subsequent movement/equipment/merchant actions rejected without changing the snapshot. These counts depend on source RNG/time and are observations, not fixed expectations. Tests accept a completed encounter or normal death and check the resulting contracts. Spell-choice continuation is independently native-tested; neither HTTP run reached a natural level-up. Browser appearance remains unverified because the IAB backend is unavailable.

Get/G now collects supported equipment and coin piles, with96 complete native pickup comparisons and live pickup/equip/cache-revisit verification. See `FLOOR_PICKUP.md`.

Next work: container pickup, dropping/other item actions, casting/effects, later generated levels, other creature handlers, full end-game UI and disk saves. See `LIVE_GRAPHICS.md`, `LIVE_SCHEDULER.md`, `PLAYER_MELEE.md`, `LEVEL_PROGRESSION.md` and `OCCUPIED_LEVEL_STORAGE.md` for bounded native evidence.

The first area's isolated terrain154 is no longer a gap: the player-step oracle now covers all256 byte values, and live HTTP checks verify entering(43,29) and its original elapsed time. Its definition byte is80, so it is passable. The source renderer's unusual appearance remains unchanged.

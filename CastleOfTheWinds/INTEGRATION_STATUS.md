# Integration status

The faithful browser port is incomplete. Both episodes still require earned campaign evidence.
The [generated recovery ledger](analysis/RECOVERY_LEDGER.md) records operation
coverage; its counts are not a percentage completion estimate for the game.

### Intentional fix for a missing Level 5 trapdoor landing

On `fresh-spider-hall4.sav.gz`, moves `444455444333233` trigger a retained
kind-22 trapdoor at (29,10). At 1993-08-07 14:22:09 CASTLE2 used the empty
fifth connection on Level 5 and put the player at (0,0) in solid rock.
The C# port uses normal unoccupied floor placement for that missing entry.
This changes the position, nearby visibility and random state. The Level 3
fall still uses its original Level 4 connection. The new regression checks
that the Level 5 landing is floor after saving and reloading. CASTLE2
reopened the managed save at (43,27), 11 HP, tick 3476.

### Episode II fresh stair and trapdoor saves

A fresh 60/60/60/50 character reached Level 6 in Firefox on the Linux x64
package from `e63c5dad`. The Level 6 save is `fresh-trapdoor6.sav.gz`.
Subsequent tests used later builds. They do not establish a single-build win.

* A Level 4 descent now stores the departing floor before generating Level 5.
  The explicit in-place constructor replay still has its original heap and map.
  All 60 second values at 1993-08-07 14:22 UTC passed the HTTP round trip
  from `fresh-wolf-stairs4.sav.gz`. The nine previously rejected arrival maps
  matched CASTLE2. The return at second 09 also matched after a reload.
* On Level 6, `4544444444` falls to Level 7. Casting Resist Acid first
  changes the fall to Level 9 at tick 6001. Both branches passed movement,
  save, reload and scene checks at all 60 seconds. Loading a modified copy
  with the triggering bit cleared fails as expected.
* Firefox on `55d11968` reopened the Level 9 landing at (20,32) with 11 HP.
  CASTLE2 loaded the same 20,266 bytes, preserved as `fresh-trapdoor9.sav.gz`.
  The uncompressed SHA-256 is
  `e8b68daca2cf21237a8b547936a7d91ed3f00e1fe08a66f5674d86fd2a8d441e`.
  At second 09 the subsequent Level 10 descent matched the native map and
  random state and the managed loader accepted the resulting save.

### Keep exit and imported connector

Both Éira and Shade matched the original keep departure after closing page 25. The Firefox ending saves remained byte-identical. The older pending-exit save remains covered separately. The detached gate on `98e0591c` failed ApplicationSaveSelfTest because a town movement copy missed the imported connector cache handle. Both connector paths now write the handle to the world passed to the transition. The focused save test passed.

### Episode II Éira reaches pages 25 and 26

The cross-build diagnostic reached the Jarl and King Lifthransir through packaged Firefox. A 116-move regression from Level 2 checks the map trace and day rollover while resistance and poison effects are active. The original expires three Acid resistance effects on step nine. Timed damage precedes daily healing. The keep approach ends at (28,23), tick 184522 with 40 HP and 10 mana.

Firefox displayed page 25 and restarted at (28,23), tick 184584. The queued east step now finishes on closing page 25 as in CASTLE2. Older keep saves with a pending exit still consume it on the next input. The shade visit displayed page 26 and the final restart matched CASTLE2 at (3,5), tick 188707, RNG `8f40316b`, including actor targets and deadlines. Éira retained one Helm of Storms, level 6 and 1018 XP. The 147374-byte save has SHA-256 `f380d3e42d2a7600e7b82fcb15b10b551c0d9025bfe11a29c3181b4a05db3306`. Local evidence is in `fresh-c05590ce/single605/helm-ending1139.json`. Both Linux package stages passed. This does not establish a single-build campaign or an earned Episode I import.

### Episode II Level 3 stair rendering

CASTLE2 draws the empty down stair with flags 6 using a white background and symbol 5. The published scene also needed the actor overlay on terrain 60 with flags 38. The regression verifies both the route and exact stair draws. Both package stages passed. The cross-build Firefox restart on Level 2 retained the Helm, 40 HP and 10 mana at (9,14), tick 180926. Save SHA-256 `5e6a7d0484d6200629c51101aad28f464ff99d32a3717833ec53d1429ec05144`.

### Episode II Helm return to Level 9

Follower 101 retains its travel delay and remembers the arrival stair at (21,45). The new save regression caught a deadline 33 ticks early despite matching maps and RNG. Packaged Firefox restarted at tick 177319 with the Helm, 35 HP, 4 mana and 1018 XP. Save SHA-256 `fb4e64a79b10a8a294afa9b30bbe085a4e2ba29752cb6973230f805833090828`. Equipped routes and both packaging stages passed. This cross-build diagnostic continues toward the Jarl.

### Episode II Helm return through Level 12

Entering Level 12, dragon 53 now pursues its remembered target. Later, the overdue Cave Bear with flags 0x010e checks sight before moving. Both saved-route regressions failed before the fixes. The 18-action route `7pprrp6prpp5667789` matched CASTLE2 into Level 11. Packaged Firefox restarted at (49,48), tick 176342 with the Helm, 40 HP, 7 mana and 1018 XP. Save SHA-256 `5273f2068ee06950da2a59967657f495677d22308323201e0693c54e8368c52c`. Equipped routes and both package stages passed. This remains a cross-build diagnostic.

### Episode II Helm return through Level 16

On Level 16 dragon 57 now clears the remembered row when blocked and pursues its last visible target after Phase Door. The twelve-action regression first diverged on action eleven. The corrected route `phhrp667rrp67pr79` matched CASTLE2 through Level 15. Packaged Firefox restarted at (8,55), tick 174252 with the Helm, 40 HP, 6 mana and 1018 XP. Save SHA-256 `707ac1b0f5eec7a2a98826d1bae2fd26184e8561ecf03fd75b5cf90ba447ba5b`. Equipped routes and both packaging stages passed. This cross-build diagnostic continues toward the Jarl.

### Episode II Helm return to Level 18

Éira reached Level 19 with the Helm via six further Firefox restarts. During the next two Phase Door casts, dragons 42 and 51 needed to pursue the last visible position. CASTLE2 cleared the blocked target row at 1078:3964. The four-action regression `pp49` checks the map sequence and the following Tunnel Wight’s saved deadline and target. Resetting that deadline on Level 18 previously advanced its turn by 38 ticks. All 21 actor positions, targets and deadlines matched CASTLE2 after the packaged restart at (11,6), tick 170784, 40 HP, 4 mana and 1018 XP. Save SHA-256 `1313ff6ae142c17e13400ae723cc9b8c3ff9d5e29672b4b9e6ee55c396023c02`. Equipped routes and both package stages passed. The cross-build return to the Jarl remains in progress.

### Episode II Helm return to Level 25

On Level 26 the Ice Devil can retain its target column after clearing the row. It also synchronizes its deadline on turns when it is already ahead of the world clock. The two regressions cover a Phase Door rejection and a later map divergence on the exit stair. Both exits matched CASTLE2 after the fix. The 24-action route `hrpphp5454hpprh443hrrp79` reached (24,2) at tick 168585. Packaged Firefox retained the Helm, 40 HP, 3 mana and 1018 XP after restart. All 16 actor positions and deadlines matched CASTLE2. Save SHA-256 `c98916b9f600b0117f10a962c27c56bf69ecdb8349f30d6c34e4b0dcd51bbe44`. Equipped routes and both packaging stages passed. This is cross-build diagnostic evidence.

### Episode II Helm return to Level 26

Éira defeated Surtur after 83 actions from the gate restart. CASTLE2 and packaged Firefox agreed at page 24, tick 166250, 1018 XP. Two steps west and pickup yielded one Helm of Storms after restart (save SHA-256 `04104ce7849ac63b66ff111ac2d4188df049be8355b94d412255d79f8ebd525f`). The route and hashes are in `fresh-c05590ce/single605/surtur-helm1084.json` under the local state directory.

After 21 more actions, an Ice Devil shared the Level 26 stair at (6,23). Healing there now ends at -1 HP as in CASTLE2. Phase Door lets the devil pursue its remembered target. After `phrhrhr` the Firefox restart matched the native map, RNG and all 23 actor positions and deadlines at tick 167556. Éira retained the Helm at (7,29), 37 HP and 6 mana. Save SHA-256 `dc507085f4bc757f238a30357c2a3ae0495e6963238219f84d9608cc3fba29ce`. Equipped routes and both packaging stages passed. This cross-build diagnostic still needs the journey to the Jarl.

### Episode II Frost Giant retaliation

On Level 27 the second Lightning Bolt struck a Frost Giant blocking the shot at Surtur. The giant now returns an iceball as in CASTLE2. The six-action regression and packaged Firefox restart reached (35,41) at tick 162589 with 4 HP, 134 mana and RNG `4945e403`. Save SHA-256 `308bd9032afb38f7f8a0653de35b852feec9a6333e1824c855bddb0a972fc2d3`. Both package stages and nine focused groups passed. This cross-build diagnostic leaves the campaign open.

### Episode II Surtur gate restart

From the 50-mana checkpoint, 50 more Resist Acid casts reached 150 mana in CASTLE2 and Firefox, SHA-256 `55e23f62c7c2720cb9727ae4832a8476c7382542c441543cf050e1fad22147c7`. The gate restart regression checks 35 turns including a save and reload after nine Lightning Bolts. Previously five demons retained a 21-tick offset. The first west step then diverged. The corrected Firefox save matches all 30 original actor deadlines and positions. Nine focused groups and both package stages passed. At (26,36), tick 162331, the character has 37 HP and 142 mana. Surtur has 203 HP and no gates. Save SHA-256 `fd3021ca06d482759bdafd1509e365de826d34d81d392e91809e4a07339ca5cc`. This diagnostic spans builds.

### Episode II character level 6 and Surtur gates

After `hhhhhhrrr` from the Wizard Teleport save, Firefox resumed at tick 156249, 30 HP and 18 mana. From this save `2rp2mmmmmm3m2466pmmrmrm` defeated the Ancient Blue Dragon. Here m is Cold Bolt. The targets were (15 through 20,15), (20,15), (22,17), (21,16), (19,14) and (18,13). CASTLE2 matched all 22 preceding maps and RNG states, then reached the spell choice at 674 XP, 18/40 HP and 21/21 mana. Firefox learned Lightning Bolt and restarted. CASTLE2 loaded the download, SHA-256 `0f2823cbd81c96f3ccf755cb296d0124e91af9153140ab90190880a06b8d5afe`. The native trace stopped at the choice.

Three heals and 16 Resist Acid casts produced 40 HP and 50 mana in both games. Save SHA-256 `d9f8e0e3a5965a8fa7a39c836cddacafcd72bbffb7380356901189f79d3ac862`. In `pprrrpmmhmhm`, m now means Lightning Bolt aimed south at rows 39, 37, 35 and 33. The first gate synchronized an earlier Wizard in CASTLE2. Missing this changed the map on the third bolt. The regression checks both gates and all twelve maps. Nine focused groups and both Firefox package stages passed. Firefox restarted at (31,32), tick 158802, 9 HP and 39 mana. CASTLE2 loaded the save with matching map, RNG `ee3a182e` and Surtur at (31,33) with 226 HP. SHA-256 `0196b5c3ad3e824f63d9922fcafa5958685e8586f053917f1a1252aa82fe8ad4`. This cross-build diagnostic is unfinished.

### Episode II Very Old Green Dragon defeated and Wizard Teleport

After escaping, `rrrrrrhhhh` restored 33 HP and 14 mana. From there `3p6r` and five Cold Bolts aimed west at columns 14 through 18 on row 27 killed the dragon. Firefox and CASTLE2 agreed on the 90 XP award, 564 XP total, 17 HP and 5 mana at tick 155249. Save SHA-256 `f0349f59224c8dfacf59cf192e697a6a3d9ab7b4716e9bbbe120d6553537d80e`.

During `hhrrhrrrrrr`, the eighth action returned HTTP 409 because a healthy Wizard selected Teleport. CASTLE2 drew the spell from seven options and relocated the Wizard to (46,56). The saved actor position, deadline and counter matched for that turn and the following three. Nine focused groups and both packaged Firefox checks passed. Firefox restarted at (22,27), tick 155799, 20/34 HP and 18/19 mana. CASTLE2 loaded the download with matching map and RNG `f0e7c319`. SHA-256 `f4dabe2e6ebc20994a7fbf482124b07b00d7e171a83e67b4da5688722aa54a71`. This cross-build diagnostic is 46 XP short of character level 6.

### Episode II poison gas at day rollover

From the full-health dragon approach, cast four Cold Bolts at (18,27) and Phase Door. The first poison breath coincides with day rollover. C# previously regenerated before applying hourly damage, producing 33 instead of 34 HP. The regression checks 34, 34, 34, 32 and 30 HP against CASTLE2. Nine focused groups and both packaged Firefox stages passed. Firefox restarted at (16,36), tick 154341, 30/34 HP, 6/19 mana and 474 XP. CASTLE2 loaded the download with matching map and RNG `886b00de`. SHA-256 `46786d9931cdf05d0b93eaf1b7528ce8f332022b7b2ae5b28472b29a526a8753`. The dragon still has 36 HP. This remains a cross-build diagnostic.

### Episode II Very Old Green Dragon melee

From the Wizard approach, two Cold Bolts aimed at (18,27) followed by an east strike previously returned HTTP 409. The Level 27 dragon uses the existing four-attack descriptor shared by species 45 and 51. CASTLE2 deflected the strike, then delivered a bite and two claws before seven acid expiries. The regression checks this ordered exchange, cumulative maps, HP and RNG. Nine focused groups and both packaged Firefox stages passed. Firefox restarted at tick 154241 with 4 HP and 11 mana. CASTLE2 loaded the download with matching map and RNG `66cdcfa4`. SHA-256 `921d85683ba23596097f66a3901636a0526188ea101065e4fca9a9ae61455e98`. This diagnostic branch did not defeat the dragon.

### Episode II Level 27 Wizard deadline

After five recovery casts, `rrppppp3` rejected a Wizard whose next action was two ticks away. Both active Wizards synchronized to the current clock in CASTLE2. The regression includes the five casts and checks the maps and final RNG. Nine focused groups and both packaged Firefox stages passed.

From the recovered save, `ppprpppr2p33` matched CASTLE2 on every map and RNG state. Firefox restarted at (15,27), tick 154091, 474 XP, 34/34 HP and 15/19 mana. CASTLE2 loaded the download with matching map and RNG `767334d2`. SHA-256 `5ec621cb7349348a5c52c646f0bfa1be376a3cddef24124a6eb1a97840a989d6`. This cross-build diagnostic faces a Very Old Green Dragon at (18,27).

### Episode II Level 27 mana recovery

From the Level 27 return save, species 120 reaches (8,1), clears its target row and retains column 8. The second Resist Acid cast previously stopped with HTTP 409. The five-cast regression checks mana from 10 to 18, cumulative maps and final RNG. Nine focused groups and both packaged Firefox stages passed. Firefox restarted at (4,37), tick 153554, 34/34 HP, 18/19 mana and 474 XP. CASTLE2 loaded the download with matching map and RNG `18eccf5d`. SHA-256 `ba29fe63c31bf3e0973b7effa33b6eaf3195a01ff54d9bcc3aac0839c783fce4`. This remains a cross-build diagnostic.

### Episode II Level 24 pursuit and return to Level 27

From Level 23, `ppppp46x` led to the Horned Devil attack at (18,38). Level 24 fixture SHA-256 `c4667b22284b36f41239e34b18ab31e88ac2ad9518a7f72ec43e59cf4d30d516` before compression. After Phase Door, species 3 cleared its remembered row but retained column 18. The next heal returned HTTP 409 until the scheduler accepted this original target state. The recovery and descent regressions check the cumulative maps and final RNG. Nine focused groups and both packaged Firefox checks passed.

The following legs matched CASTLE2 maps and RNG at each command. Firefox restarted each download and CASTLE2 loaded it with the same map and RNG. This cross-build diagnostic still has 474 XP.

| Commands | Level | HP | Mana | Tick | Save SHA-256 |
| --- | --- | --- | --- | --- | --- |
| `ph4prp122r2x` | 25 | 27 | 3 | 152751 | `fb52980c81566baf4fc3f20957f116f753a27e59cbf235df3069c2533c9c561e` |
| `hrrrr67x` | 26 | 30 | 10 | 153088 | `6d48141f109fde8b84caf90c4e037f817df31c0351fcc0ac6274aca8fb891ded` |
| `ph444x` | 27 | 34 | 8 | 153304 | `ac3f1f9dd714546f86d7eab37a9972441d2680ec37219267682a297b3e2ee9c9` |

### Episode II melee feedback and Level 23 arrival

The Level 18 and 21 melee regressions failed when resistance expiry appeared before combat. Both now check the full CASTLE2 sequence, also reproduced in packaged Firefox. Nine focused groups and both Firefox package stages passed.

From Level 22, `p3php2hprpprrpx` matched all 15 CASTLE2 maps and RNG states. Firefox restarted on Level 23 at (3,49), tick 151940, 474 XP, 34/34 HP and 8/19 mana. CASTLE2 loaded the download with matching map and RNG `8178c851`. SHA-256 `3e5e26e9067a15e30a2ab567d11ba9e1bb2b08024a88f5b36bcbc5f0517852d5`. This remains a cross-build diagnostic.

### Episode II Level 21 pursuit and Level 22 arrival

From the full-health shared stair fixture, `rph45p3p8rp7` now reproduces the Necromancer taking the vertical detour, synchronized wandering deadlines for species 118 and 120, and melee with the Eerie Ghost on the stairs. CASTLE2 and C# agree on all twelve maps and RNG states, 19 HP and reduced dexterity. Both acid expiry messages follow the exchange in Firefox and CASTLE2.

The separate descent `rph56p3r33ppx` matched all thirteen maps and RNG states. The Very Old Blue Dragon lashed and trampled the character. Firefox restarted at Level 22 (16,7), tick 151253, 474 XP, 20/34 HP and 11/19 mana. CASTLE2 loaded the download with matching map and RNG `e435a7b8`. SHA-256 `d567065dbde17018e5842ff8693347198afb8ac0e8e649ee3221e4df12140d13`. Nine focused groups and both packaged Firefox checks passed. This is a cross-build diagnostic.

### Episode II Level 21 shared stair

From Level 19, `p6x` and `323prprpx` reached Level 21 at (21,8), tick 150729, 474 XP, 34/34 HP and 12/19 mana. Both Firefox downloads restarted and loaded in CASTLE2 with matching maps and RNG. The Level 21 fixture has uncompressed SHA-256 `d18f2df3f70960569ba8c12643bae18db96695526ada73ba5d0790dc65ae29d7`.

A Wolf-Man shares the arrival stair. Three Resist Acid casts initially skipped its attacks in C#. After allowing melee on subsequent turns, health matched CASTLE2 at 28, 22 and 14, including the middle double claw. Nine focused groups and both Firefox package checks passed. Firefox restarted at tick 150879 and CASTLE2 loaded the download with matching map and RNG `faa89f8e`. SHA-256 `111ee1d89efa31b0e02e4f86c95eedf6ab68479440f6db0a19c81c4d1cc71ae9`.

This remains a cross-build diagnostic. From the full-health fixture `rph45p3p8rp7x` first differs on move five in Necromancer movement. Discard the managed-only Level 22 result.

### Episode II Level 18 descent timing

From the 474 XP arrival, `rpp7rprrp66666x` diverged on step 12 because species 120 kept a future deadline on a turn with no action due. Applying the existing synchronization rule to Level 18 restored CASTLE2 map and RNG agreement across all 15 commands. Nine focused groups and both packaged Firefox checks passed. Firefox restarted on Level 19 at (45,45), tick 150255, 34/34 HP, 12/19 mana and 474 XP. CASTLE2 loaded the download with matching map and RNG `b94aaa36`. SHA-256 `28a340924a0c1a92cd2d1b6d23848d33d3e6383048365e2e1bece3f48113dd6e`. This cross-build diagnostic follows the full gate on `3ec2b565`.

### Episode II Level 18 Necromancer summons

From the 474 XP Level 18 arrival below, Phase Door, southeast, Resist Acid, Phase Door, three Cold Bolts at (32,35) and west reproduce the two summons, two Necromancer hits, two Wizard hits and the subsequent enemy Phase Door. Synchronizing the caster deadline after roster restart restores the second Necromancer hit. Acid resistance expiry follows both Wizard hits in Firefox and CASTLE2. Other spell selections remain unverified.

Nine focused groups and both packaged Firefox checks passed. Firefox restarted at (33,35), tick 150031, 11/34 HP and 2/19 mana. CASTLE2 loaded the download with matching map and RNG `954cca04`. SHA-256 `33cc83950e399a173b3fed2c451a109a60286c3a36fbd54e870092d11a60dab7`. This is a cross-build diagnostic.

### Episode II Level 18 Necromancer melee and exposed terrain

From the Hill Giant save, `33rrrp18x` reached Level 18 at (37,22), tick 149652, 474 XP, 34/34 HP and 8/19 mana. Firefox restarted and CASTLE2 loaded the download with matching map and RNG `07e169f7`. Save SHA-256 `c605c62668f3fb500936630b607b57d60dd8ba7d44b4f29b78fa4ae88660cfec`. This diagnostic spans builds.

Two branches reproduced HTTP 409. The regression for `p4rp7` checks the missed attack and Necromancer retaliation leaving 28 HP. On `rp6pprp6` terrain 33 with flags 34 at (34,52) now draws brush 0x9200 and icon 11. Both Firefox saves reopened in CASTLE2 with matching maps and random states. Nine focused groups and both Firefox package stages passed.

On a separate branch after `p4rp` and two Cold Bolts at (32,35), CASTLE2 casts Summon Monster and Summon Undead while the managed Necromancer attacks twice. Discard the subsequent managed 539 XP result. Continue from 474 XP.

### Episode II Level 17 Hill Giant

From the Level 17 stair, `ppp46` returned HTTP 409 on melee. The regression now matches the dodge and counterattack leaving 24 HP. Firefox restarted at (29,14) and CASTLE2 matched the map and RNG `48d87a01`. Nine focused groups and both Firefox package stages passed.

From the same stair, `rrprrrrrrppm88h8mmmmhhhhh` aimed Cold Bolt at (28,17). The Giant fell with a mighty crash, earning 40 XP at 1 HP. The regression checks the native death message shared by melee and projectile kills. All 25 maps and random states matched CASTLE2. Firefox restarted at (29,18), tick 149307, 474 XP, 34/34 HP and 3/19 mana. CASTLE2 reopened the save with matching map and RNG `64f51452`. Save SHA-256 `8335e565eddad02a92c3bc1122d0fd9d81be6f412322af5d860d1849d1e35c65`. This diagnostic spans builds.

### Episode II Level 16 Huge Lizard and Level 17 descent

From the Level 16 stair, three west commands returned HTTP 409 on the first melee attempt. The regression checks the Huge Lizard bite, miss, slash and retaliation. Firefox restarted at (29,29) with 18 HP and CASTLE2 matched the map and RNG `3ae25256`. Nine focused groups and both Firefox package stages passed.

On a separate branch, `mrrmm3rpph6rrr6x` aimed each Cold Bolt at (28,29) and earned 10 XP. All 16 maps and random states matched CASTLE2. Firefox restarted on Level 17 at (16,38), tick 148057, 434 XP, 34/34 HP and 6/19 mana. CASTLE2 reopened the download with matching map and RNG `8f51a200`. Save SHA-256 `1a08257364271947e8126e8816dd21e1c013f60541bb92b7288a7f0d7476fe6c`. This diagnostic spans builds.

### Episode II Level 15 Cave Bear and Level 16 descent

From the 413 XP save, `668p77777p6pr6x` reached Level 15. Two Phase Doors and an east attack returned HTTP 409. The fresh Level 15 handler now accepts the Cave Bear record. The regression checks the dodge, bite and 10 HP loss. Firefox restarted at (2,35) with 24 HP and CASTLE2 matched the map and RNG `65b156ca`. Nine focused groups and both Firefox package stages passed.

From the same Level 15 stair, `rprrmmm3x` aimed Cold Bolt at (6,52), (7,53) and (7,54). The Giant Scorpion died for 11 XP. All nine maps and random states matched CASTLE2. Firefox restarted on Level 16 at (30,29), tick 147341, 424 XP, 34/34 HP and 3/19 mana. CASTLE2 reopened the download with matching map and RNG `db1d9ca9`. Save SHA-256 `1b0c81c74513a6874b58e89513e00b71c9011f38f99211865d94d6d130ed3d81`. This diagnostic spans builds.

### Episode II Level 14 Magma Elemental

From the Level 14 stair, `p55rp77` failed with HTTP 409 on melee. The fresh Level 14 handler now admits the same Magma Elemental record as Level 13. The regression checks the dodge and counterattack leaving 17 HP. Firefox restarted at (27,18) and CASTLE2 matched the map and RNG `c6863791`. Both Firefox package stages and nine focused groups passed.

From the same stair, `prr55rrrrrpmrrmmmmmmmrrhhhh` with each Cold Bolt aimed at (27,18) earned 55 XP. Éira survived with 5 HP and healed to full. All 27 maps and random states matched CASTLE2. Firefox restarted at (34,18), tick 146384, 413 XP, 34/34 HP and 5/19 mana. CASTLE2 reopened the save with matching map and RNG `b94ce0c8`. Save SHA-256 `d60a30d60c2e83f5f36ab3fbdab47a2572725996662839f045cf71b8d1dcf46d`. This diagnostic spans builds.

### Episode II Level 13 Slime and Level 14 descent

Four east commands from the Level 13 save returned HTTP 409 on the second command. Admitting the melee and counterattack exposed a fourth-command mismatch. CASTLE2 clears the temporary hit modifier on the Slime’s turn. The regression checks both immune hits, the subsequent miss, acid responses, maps and saved RNG. Firefox reopened at (37,10) with 34 HP and CASTLE2 matched the map and RNG `e9cac1d6`. Nine focused groups and both Firefox package stages passed.

On a separate branch, three Cold Bolts at (36,14), three Resist Acid casts and one Cold Bolt at (38,10) defeated the Young Red Dragon and Slime for 30 XP. Moving east and descending completed nine actions with matching native maps and random states. Firefox restarted on Level 14 at (37,2), tick 145076, 358 XP, 34/34 HP and 5/19 mana. CASTLE2 loaded the download with matching map and RNG `7e231a91`. Save SHA-256 `7cff910009408e14bad819faaca349f2688f0a4bfd773319419a1cf99dd330bd`. This diagnostic spans builds.

### Episode II Level 12 encounters and Level 13 descent

From the Level 12 save below, `php3` now resolves Goblin Fighter melee (26 HP). On `rrrrp3p5ppp` the Sneak Thief tries the purse instead of hitting twice. The balance stays at 2420 and the scene draws icon 335 on terrain 72 at (26,47). On `rrpp5p5ppr5p` both Two Headed Giant attacks hit (16 HP). Each route reproduced HTTP 409 before the fixes. Nine focused groups and both Firefox package stages passed.

The separate descent `rrpp5prpprpp3rpx` matched all native maps and random states. Firefox restarted on Level 13 at (36,10), tick 144668, 328 XP, 34/34 HP and 7/19 mana. All four Firefox downloads reopened in CASTLE2 with matching map, clock, position and RNG. Level 13 save SHA-256 `3dde4a32e326f9c8695993e25559acbffb43e67708bcf813fcc3f0c71465da51`. This diagnostic spans builds.

### Episode II Level 11 Huge Ogre and White Wolf

The fresh Level 11 melee handler rejected both targets with HTTP 409. From the stair, `4r555` now matches the Huge Ogre hit, deflection and missed counterattack. From the later 328 XP save, `prrp6` matches the White Wolf miss and two points of bite damage. Firefox reopened both branches and CASTLE2 matched their maps and random states (`7d7e0b5c` and `915988b3`). Nine focused groups and both Firefox package stages passed.

Separately, `mmrrmmrrrhh` with Cold Bolt aimed at (48,10) killed the Ogre for 14 XP. From that save, `prp2p777rp7px` reached Level 12. Both traces matched CASTLE2 on every map and random state. Firefox restarted at (9,15), tick 143931, 328 XP, 34/34 HP and 4/19 mana. CASTLE2 loaded the download with matching map and RNG `a5760dbd`. Save SHA-256 `6b426b6a03ca276e5b5b1bed0fce6e50e05c6b766186129222475cb37d8a5fb3`. This diagnostic spans builds.

### Episode II Level 10 Animated Bronze Statue and Level 11 descent

Two Cold Bolts at (32,5) killed a Giant Red Ant for 7 XP. Four southeast actions then returned HTTP 409 on the second melee attempt against the Animated Bronze Statue. The regression covers the fresh Level 10 statue with flags `0x0187`, the hit, the Eerie Ghost’s strength drain and the counterattack. Firefox restarted at 12/34 HP and CASTLE2 reopened the save with matching map and RNG `cd8785fa`. Nine focused groups and both Firefox package stages passed.

On a separate branch, the same two shots followed by `rrpp4666x` matched all eleven native maps and random states. Firefox restarted on Level 11 at (48,7), tick 142857, 314 XP, 34/34 HP and 5/19 mana. CASTLE2 loaded the download with matching map and RNG `c620140b`. Save SHA-256 `3de45c544809f1fc457b1cd39d6383b5eb459707352131536d03d74ef251c27b`. This diagnostic spans builds.

### Episode II Level 8 Hill Giant and Level 10 descent

The Level 8 branch `88887prrp7pp6pp` diverged on move 14 and returned HTTP 409 on move 15. CASTLE2 updated the awake Hill Giant’s target between turns, pursued (13,45) after Phase Door and cleared only the remembered row. The regression checks all 15 maps and the final saved RNG. Firefox restarted at (11,32) with 34 HP and 9 mana. CASTLE2 reopened the download with matching map and RNG `02ab03d5`. Nine focused groups and both Firefox package stages passed.

From the separate Level 9 save, `ppp7x` matched all five native maps and random states. Firefox restarted on Level 10 at (32,2), tick 142412, 307 XP, 34/34 HP and 7/19 mana. CASTLE2 reopened the download with matching map and RNG `e5fb61df`. Save SHA-256 `cd460e299361ab380b628a5c31698d047634b40e75cb11050aa320aac8401383`. This diagnostic spans builds.

### Episode II Level 8 eastern encounters and Level 9 descent

Two branches from (54,52) returned HTTP 409. On `pp7` the Huge Ogre was treated as an obstacle. CASTLE2 recorded a miss and a counterattack leaving 26 HP. On `rp8` the Pale Wraith moved into wall terrain at (59,53) after draining mana. The regression checks icon 372 there. Both saves reopened in Firefox and CASTLE2 with matching maps and random states. Nine focused groups and both Linux Firefox package stages passed.

From the same start, all 19 maps and random states on `88887prrp77p7pp688x` matched CASTLE2. Firefox restarted on Level 9 at (39,53), tick 142204, 307 XP, 34/34 HP and 10/19 mana. CASTLE2 loaded the download with matching map and RNG `fdf63d12`. Save SHA-256 `b442c024574a50423315d993787e42824b36b5605e06432f724cd6834bb23bcd`. The separate Hill Giant branch is covered above.

### Episode II Level 7 stair departure

From the Detect Traps save, Firefox reached Level 7 via `6rppx`. Moving northeast returned HTTP 409 because species 23 retained a target column with its row cleared. The fresh Level 7 handler now accepts this state. The regression follows `2ppx` through Level 8. All four maps and random states matched CASTLE2 during comparison. Both Firefox package stages and nine focused groups passed. Firefox restarted at (54,52), tick 141506, 307 XP, 34/34 HP and 11/19 mana. CASTLE2 reopened the download with matching map and RNG `e1ea2d50`. Save SHA-256 `e31ff4b319955c90a6dcd95431cec41f51afd28af81887dbcf5f0c72f807106b`. This diagnostic spans builds.

### Episode II Level 6 Detect Traps cast

The learned two-mana cast returned HTTP 409. Advancing all 300 ticks together also misplaced creatures. Six 50-tick steps followed by detection reproduced CASTLE2’s three Acid expiry messages, trap notice, map and RNG `b24927cc`. The nine focused groups passed. Firefox cast the spell in the Linux package and restarted at (33,25), tick 141140, 307 XP, 34/34 HP and 13/19 mana. CASTLE2 loaded the downloaded save with the same map and RNG. Save SHA-256 `f8ba0c1e55999424143a0ea25b9a2c20dfcf6b826b8e213d23f68ac791557bf2`. This cross-build diagnostic does not cover the one-mana cost or lethal interruptions.

### Episode II character level 5 and Detect Traps

From the Carrion Creeper save, a Cold Bolt at (39,19) followed by northeast melee returned HTTP 409. Fresh Level 6 now accepts the observed Berserker record. The regression checks the miss and both retaliatory hits. Both Firefox package stages, nine focused groups and the managed melee group passed.

On a separate branch, `m6r6mmm66hmm2` aimed Cold Bolt northeast twice the distance for the first shot and one tile thereafter. At 1 HP and zero mana the final swing earned 30 XP. The native trace stopped at the spell prompt with 307 XP, character level 5, 9/34 HP and 19/19 mana. Firefox learned Detect Traps and CASTLE2 read 307 XP from the save. The native trace did not exercise the choice itself. After four heals Firefox reopened with Detect Traps at (33,25), tick 140840, 34/34 HP and 15/19 mana. CASTLE2 loaded this save with matching map and RNG e8accaa2. Save SHA-256 `fc66a3489586cc6120bb0da9b2fc7f44ceb40b9801a80bfcac57450be04d4a2d`. This diagnostic spans builds.

### Episode II Level 6 Young Adult White Dragon and Carrion Creeper

From the recovered Ogre save, `p77r77` returned HTTP 409 on the first strike. Fresh Level 6 now admits the existing Young Adult White Dragon attack record. Firefox and CASTLE2 reopened after the two exchanges at 5 HP with matching map and RNG 5134bef7. The managed melee group, nine focused groups and both Firefox package stages passed.

A separate branch `p7p2mmmrhrhrhrrrr` with Cold Bolts northeast destroyed the Carrion Creeper for 16 XP. All 17 maps and RNG states matched CASTLE2. Firefox reopened at (37,21), tick 140074, 26/26 HP, 11/15 mana and 277 XP. CASTLE2 loaded the browser save with matching map and RNG aac3c969. Save SHA-256 `15b7fe09cfa752a6dd11af8d5b65643903df0ef929f379abaece045b50e68998`. This diagnostic spans builds.

### Episode II Level 6 Huge Ogres

After the second Walking Corpse, `555` returned HTTP 409 on the first strike. Fresh Level 6 now accepts the observed Huge Ogre attack record and wounded flags. With m denoting Cold Bolt south, `hhhm5hmhhhm5` killed one Ogre and exposed a second HTTP 409 when another Ogre entered terrain 42 at (40,32). The regression checks the kill, XP and Ogre icon there. Both Firefox package stages, nine focused groups and three managed groups passed.

After `h1rphrrrr`, Firefox reopened at (34,37), tick 139266, 26/26 HP, 8/15 mana and 261 XP. All 21 maps and RNG states across combat and recovery matched CASTLE2. CASTLE2 loaded the browser save with matching map and RNG 74d1a4da. Save SHA-256 `539b94ed5639635ca352c603ddbd9dfe7e48256e725e65a49f3fc8545eade4cd`. This diagnostic spans builds.

### Episode II Level 6 Phase Door landing and second Walking Corpse

From the first Walking Corpse victory, `hhrrrrrpp` reached (42,31) with a matching map but the scene returned HTTP 409. Fresh Level 6 now renders terrain 42 with flags 2. The regression checks resource 28 at (40,32). Both managed scene groups, nine focused groups and both packaged Firefox stages passed.

Two Cold Bolts southwest destroyed the second Walking Corpse. All 11 maps and RNG states matched CASTLE2. Firefox reopened at (42,31), tick 138237, 21/26 HP, 14/15 mana and 247 XP. CASTLE2 loaded the save with matching map and RNG 26d6cd26. Save SHA-256 `aed69fb7d10880e8a4b63c8ae344728831066e994a4bcef4eab2e97e9e9e50fa`. This diagnostic spans builds.

### Episode II Level 6 Walking Corpse melee

From the Level 6 arrival save, `pp444` rejected the displayed Walking Corpse on the first strike and the wounded creature on the next strike without scene rendering. The fresh Level 6 rule now recognizes those flags on the existing attack record. Three hits earned 7 XP. Firefox reopened at (25,37), tick 137687, 18/26 HP, 12/15 mana and 240 XP. CASTLE2 loaded the browser save with matching map and RNG 62eeb965. Save SHA-256 `b7c4fb459a5f8796e1ad0b621ed07a215c5c707a5095be446b5210207e7bfd36`. Both Firefox package stages, nine focused groups and the managed melee group passed. This diagnostic spans builds.

### Episode II Level 7 Gray Wolf, Evil Warrior and Level 6 return

From the recovered dragon save, `5p34` returned HTTP 409 on Gray Wolf melee. The existing wolf record is now accepted on fresh Level 7. The regression checks the leg hit before two resistance expirations and the kill after three Cold Bolts southeast. Packaged Firefox reopened at 208 XP, 17/26 HP and 8/15 mana. Both Firefox package stages, nine focused groups and the managed melee group passed.

With m denoting Cold Bolt east, `hhrrrrmhhh3hhh3h3m3m` defeated the Evil Warrior for another 25 XP at 4 HP. After `rhhrhrrrrrr3349`, Firefox reopened on Level 6 at (11,33), tick 137437, 26/26 HP, 14/15 mana and 233 XP. All 42 maps and RNG states matched CASTLE2 across these three segments. CASTLE2 reopened the last save with matching map and RNG ef7e6e79. Save SHA-256 `af641e0a6778ef08d02a9253ab9ede30cb30ffc2dc55d327fbffc99c959a61cb`. This diagnostic spans builds.

### Episode II Level 7 Young Blue Dragon

From Level 7 arrival, `43333pp4prprprprrrrrr111` approached the dragon. Two north attacks exposed HTTP 409 and then incorrect message order. Fresh Level 7 now accepts the existing Young Blue Dragon record and reports combat and retaliation before resistance expiry. CASTLE2 and packaged Firefox both ended this branch with 4/26 HP and 16/15 mana.

Three Cold Bolts north from the same approach killed the dragon for 20 XP. After `hhhrrrr`, Firefox reopened at (57,35), tick 135463, 26/26 HP, 15/15 mana and 197 XP. All 34 maps and RNG states matched CASTLE2, which loaded the save with matching map and RNG 2b649c33. Save SHA-256 `ce9c3e2821f3c9bcfc781c6f8de82e81c5b22370cc4ef3d01558ef002ed3323c`. Both Firefox package stages, nine focused groups and the managed melee group passed. This diagnostic spans builds.

### Episode II Level 8 thief and ascent to Level 7

From the Level 8 arrival below, `php2r` exposed terrain 29 at (24,6). C# rejected the scene and processed an ordinary hit where CASTLE2 stole coins. The fresh Level 8 thief now uses the theft and escape handler. A second branch, `pph11`, exposed rejected melee against the same thief. Both five-turn regressions match native maps and RNG. Both browser saves reopened in CASTLE2 with denomination counts (0,2,24,0), down from (0,3,26,0). Both Firefox package stages, nine focused groups and the managed melee and Level 14 movement groups passed.

Firefox continued from the first branch via `6p76rprp5p9` and reopened on Level 7 at (14,53), tick 133952, 26/26 HP, 4/15 mana and 177 XP. CASTLE2 loaded the save with matching map and RNG 0513c364. Save SHA-256 `3712dca55783a0099d0130af21f6f5ef03c8b33dbf70ab2fdfd3ba7c47c7c0cd`. This diagnostic spans builds.

### Episode II Level 9 Gray Wolf melee and ascent to Level 8

After the Walking Corpse, `p778h8` returned HTTP 409 on Gray Wolf melee. Fresh Level 9 now accepts the same wolf descriptor as Levels 6 and 8. The regression checks the attack, bite and Tunnel Wight drain. Firefox reopened at 21/26 HP and CASTLE2 confirmed current attributes 37/60/54/38, map and RNG 7bc9b76d. The managed melee group, nine focused groups and both Firefox package stages passed.

A separate route from the Walking Corpse save, `hpprrpprprp4p6ppprpp59`, avoided the drain. All 22 maps and RNG states matched CASTLE2. Firefox reopened on Level 8 at (12,11), tick 133278, 20/26 HP, 5/15 mana and 177 XP. CASTLE2 loaded the browser save with matching map and RNG fbcca70e. Save SHA-256 `e3b21a5b6a8e41466ad4869d55b165c90d01bfe02a2517d5206287e2239ac9d3`. These diagnostics span builds.

### Episode II Level 9 Walking Corpse melee

From the Huge Ogre save, `h6p6rp89` reached Level 9. The third south command returned HTTP 409. Fresh Level 9 now accepts the existing Walking Corpse attack record. Five south commands destroyed the corpse and earned 7 XP. Firefox reopened at (29,6), tick 132262, 23/26 HP, 8/15 mana and 177 XP. CASTLE2 loaded the save with matching map and RNG eec518a3. Save SHA-256 `b0289316f53171555c58dc9794d3652ee815ca157e786a9cff88f52c60c0d83f`. Both Firefox package stages, the managed melee group and nine focused groups passed. This diagnostic spans builds.

### Episode II Level 10 Huge Ogre melee

After the Bandit fight, `hrhrrrrr77777` returned HTTP 409 on the first swing against a Huge Ogre. Fresh Level 10 melee now accepts the observed species 19 single attack. The chest hit and three Cold Bolts aimed west earned 14 XP. All 16 maps and RNG states matched CASTLE2. Firefox reopened at (47,50), tick 131738, 16/26 HP, 9/15 mana and 170 XP. CASTLE2 loaded the browser save with matching map and RNG 673e33eb. Save SHA-256 `0eaff02124fd0d0e5de8f4700acfef56d7f67b17aa5c3196356218943c89151a`. The managed melee group, nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Level 10 thief pursuit and Bandit combat

After the theft below, `4prp` left the thief at (10,9) instead of (8,11) despite matching RNG. The Level 10 thief now tries the vertical detour first when pursuing a remembered target. Continuing with `rrp777` exposed HTTP 409 on Bandit melee. Fresh Level 10 now accepts the Level 7 Bandit descriptor including the seen flag. The Bandit hit for two damage, then died after three Cold Bolts aimed west. All 19 maps and RNG states from Level 10 arrival matched CASTLE2.

Firefox reopened at (51,50), tick 131022, 18/26 HP, 5/15 mana and 156 XP. CASTLE2 loaded the browser save with matching map and RNG f0811ffa. Save SHA-256 `e6fa82a55a2429828cf85a5c81ee8cbb26b666df54cef65208320c1991835805`. Both Firefox package stages, nine focused groups and the managed melee and Level 14 movement groups passed. This diagnostic spans builds.

### Episode II Level 10 Smirking Sneak Thief escape

From the Level 10 arrival below, `rrp7hr` returned HTTP 409 on the final spell after a theft. Fresh Level 10 thief escapes now use the generated dungeon destination search already used on Level 7. The regression checks six maps, messages and the wallet change from 2841 to 2630. CASTLE2 showed denomination counts (1,4,28,0) becoming (0,3,26,0). Firefox reopened at (31,29), tick 130435, 26/26 HP, 8/15 mana and 146 XP. CASTLE2 reopened the browser save with the same coins, thief at (6,5), matching map and RNG 74baf976. Save SHA-256 `3548487a6ef756152bc858d6819c2cab40e242199004fcdd574f3930244678e3`. The Level 14 movement group, nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Level 11 Dust Elemental and recovery to Level 10

After the seven Rat-Man exchanges below, alternating northwest melee and Cold Bolt twice killed the Rat-Man for 10 XP. Moving `1121` then returned HTTP 409 at the Dust Elemental. The fresh Level 11 route now accepts the existing species 115 attack descriptor. The extended regression checks all 19 maps, the kill, XP, dodge and retaliation down to 5 HP. Both Firefox package stages, nine focused groups and the managed melee group passed.

From 5 HP, `pprphrhprh11rp4r49` reached Level 10. All 22 maps and RNG states from the Rat-Man kill onward matched CASTLE2. Firefox reopened at (40,21), tick 130156, 26/26 HP, 4/15 mana and 146 XP. CASTLE2 loaded the save with matching map and RNG a6f0dc64. Save SHA-256 `2dd85d8fbcfe8435d3e47da9d93859ec29942e811933a98ecf829e70f87ed56a`. This diagnostic spans builds.

### Episode II Level 11 Rat-Man melee

After the Level 13 Viper, Éira climbed via `111111119` and `7pp687rp6pp1rp5559`. From that Level 11 save, `55p18` returned HTTP 409 on the first Rat-Man attack. The fresh campaign now accepts the same attack descriptor used on Level 7. The regression follows `55p18888888` through seven exchanges, including both shield messages and three damage. Packaged Firefox reopened at (42,39), tick 129024, 23/26 HP, 6/15 mana and 136 XP. CASTLE2 reopened the save with matching map and RNG ccfa0fa4. Save SHA-256 `d42ab224f341017464ea84e2ef20d87e2fdff77cae3be25e6f0f6696af819b1a`. The managed melee group and nine focused groups passed. This diagnostic spans builds.

### Episode II Level 13 Viper melee

From the Level 13 arrival save, moving south into a Viper returned HTTP 409. The fresh campaign now accepts the existing Viper descriptor on Level 13. The managed check rejects an altered descriptor. The route regression checks both native maps, the missed first exchange, the lethal second swing and the increase from 131 to 136 XP. Packaged Firefox reopened at (33,26), tick 127598, 26/26 HP and 9/15 mana. CASTLE2 loaded the save with matching map and RNG e9d66c18. Save SHA-256 `7eb59ff5d7cf2e45cd817eb7f4485c9df3575de7f96f3420b8bf7eb194e044dd`. A separate two-Cold-Bolt branch earned the same XP at 22 HP and 5 mana. The managed melee group, nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II return to Level 17

On `ph666p8r89pp4rpprprp9` from the Level 19 save below, the Level 17 stair handler rejected species 118 with a cleared target row and retained column. The fixed route matches all 21 native maps and RNG states. Firefox reopened at (38,17), tick 125452, 16/26 HP, 2/15 mana and 131 XP after a Tunnel Wight reduced maximum health. CASTLE2 loaded the browser save with matching map and RNG ed30e8b5. Save SHA-256 `cdef065f5ef972820c3f2b89009ac746528c04454b506f7202a7f4a9bc6e9607`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Level 17 movement and Level 16 stair follower

On `hrphr678r6`, CASTLE2 reset the waiting species 118 deadline to tick 125758. Keeping the later deadline left the creature one column behind at tick 125864. Continuing with `89p` exposed another difference. The species 83 follower must retain its travel delay and arrival target on Level 16. Both regressions failed before their respective fixes. All 13 action maps and RNG states now match CASTLE2.

Firefox reopened before Phase Door at (43,2), tick 125920, 26/26 HP, 5/15 mana and 131 XP. Save SHA-256 `9306799b6ba225c197be1d4d997a701a58de9fc7c330b425d2074fb486b1c9aa`. CASTLE2 loaded the follower with deadline 125974 and target (43,2), then matched the uninterrupted Phase Door map and RNG c9c75fa8. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II return from Level 16 to Level 13

On `pp67prp`, species 112 took the wrong alternative around a blocked remembered target. It moved onto an existing record at (43,4), masking the mismatch until object 34 was needed at (23,53). Trying vertical alternatives first matches CASTLE2. The seven-action regression failed before the fix and passed afterward.

From the corrected Level 16 save, `pp67prp667777779rrp9` reached Level 14. From that Firefox save, `rppp22p33332333rrrp2349` reached Level 13. All 20 and 23 maps and RNG states matched their native traces. Firefox and CASTLE2 reopened the Level 15, 14 and 13 saves. The last checkpoint is (33,26), tick 127498, 26/26 HP, 9/15 mana and 131 XP. Save SHA-256 `769830ed76b0ea5acf2db0a5ae5bc254f6742025469ea1b78ef0213ff11aea66`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds. Two Level 14 branches now match native maps and RNG. On `rpppp` the renderer draws resource 11 for terrain 33 at (15,34). On `rrp4p23r` species 112 moves with a retained column after clearing its target row. Firefox reopened both saves at 26 HP.

### Episode II Level 19 visible wall occupant

On `prh66` from the Level 19 save below, the scene request returned HTTP 409. CASTLE2 placed species 75 on terrain 0 with flags 2 at (14,13). The regression checks icon 344 at that position, five native maps and the final RNG. Packaged Firefox reopened at (14,11), tick 124772, 9/26 HP and 3/15 mana. Nine focused groups and both Firefox package stages passed. This is a diagnostic branch.

### Episode II return to Level 19

On `hp224429` the Level 20 Animated Marble Statue moved into sight and hit in the same scheduled turn. The Level 19 stair handler then needed to accept a cleared target row with a retained column for species 118. The regression checks eight native maps and the fatal Very Old White Dragon attack. Packaged Firefox confirmed −5 HP at tick 124353.

On `rp4hp5669` from the Level 20 save below, all nine maps matched CASTLE2. Firefox reopened at (10,4), tick 124461, 27/30 HP, 3/15 mana and 131 XP. CASTLE2 loaded the Firefox save with matching map and RNG 56a4f515. Save SHA-256 `5a1bf0074a5c14304be7d0f70c942b705e25df695b90a6be5836b5baca267868`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Level 22 dragon sight and return to Level 21

Species 45 recalculated sight mid-turn and moved to (21,10) instead of (19,10). Retaining the initial sight check corrected maps 14 and 15. All 21 maps and RNG states now match on `3p6pp11rrp77rprp67789` from the Level 22 save below. Firefox reopened at (28,23), tick 123633, 30/30 HP, 6/15 mana, 131 XP. Save SHA-256 `96e4fd22d11581e941a2becb3672ce7df9a56c1f90ed66c49a1a67b32dafb98b`. Nine focused groups and both Firefox package stages passed.

The Level 21 stair follower (species 74) now retains its travel delay and arrival target. CASTLE2 loaded the corrected Firefox save with deadline 0x1e31f and target (28,23). The new regression checks the first Phase Door after arrival. All 27 maps and RNG states matched uninterrupted native play through the additional `p221p9` to Level 20. Firefox reopened there at (40,12), tick 123951, 26/30 HP, 4/15 mana, 131 XP. Save SHA-256 `1634d2fd82c5644e41398c03fb2cd21309fa33f2010f328c8ef6a0bb38c9ac11`. Nine focused groups and both Firefox package stages passed. This remains a cross-build diagnostic.

### Episode II return to Level 22

From the Level 25 save below, `3294p44444455966p6p9` reached Level 22 with all 20 action maps matching CASTLE2. Firefox reopened at (45,43), tick 122466, 30/30 HP, 4/15 mana and 131 XP. CASTLE2 loaded the Firefox save with matching map and RNG f86e357d. Save SHA-256 `dbca2595be99709d5e2c5fa065ae4288272467aaba0dcd69165cfe4cb9397bb8`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds. Casting Resist Acid immediately on Level 23 previously returned HTTP 409 on the scene request. CASTLE2 placed a Very Old Red Dragon on terrain 42 at (25,52). The regression checks icon 321 at that location and the native map and RNG. Packaged Firefox reopened at tick 122243.

### Episode II return to Level 25

From the Level 26 save below, `22222p4pppp55pp555pp39` reached (24,2) on Level 25 at tick 121612. All 22 action maps matched CASTLE2. Firefox reopened at 30/30 HP, 7/15 mana and 131 XP. CASTLE2 loaded the save with matching map and RNG 810c3612. Save SHA-256 `6f0b5077b51b13144fd1c96709f7006ea74e3240af4feac2e0fc235b11b4ce34`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds. On the separate Level 26 branch `2pp`, species 118 at (14,28) remained asleep in CASTLE2. Accepting its 0x010e flags in the existing wake check resolved HTTP 409. The three action maps and RNG matched, and Firefox reopened at (8,25), tick 120643.

### Episode II fresh Level 27 Frost Giant turns and return upstairs

The fresh campaign now uses the same Frost Giant descriptor as the imported Level 27 handler. Three regressions cover waking and throwing an iceball, remaining asleep and waiting for a future turn. Firefox reopened after the iceball at (31,40), tick 120530, 18/30 HP. The longer sequence `456rppp666pp` previously returned HTTP 409 at (33,40). CASTLE2 cleared the Frost Giant’s remembered row while retaining column 33. The fourth regression checks all twelve maps. Packaged Firefox reproduced the two Water Elemental hits at tick 120716, ending at −11 HP.

On another branch two Resist Acid spells, three Phase Doors and the stairs at (8,1) returned Éira to Level 26. All six maps matched CASTLE2. Firefox reopened at (6,23), tick 120456, 131 XP, 30/30 HP and 16/15 mana. Native play also gave 16/15 mana. CASTLE2 loaded the Firefox save with matching map and RNG. Save SHA-256 `b46bce03674a165664221d70f28a0743016dfeb38b0e4d158e77ddf651ce3982`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Ancient Blue Dragon breath timing

At tick 119894 two attacks were due in one scheduled turn. CASTLE2 reduced the breath counter from four to three and made no breath roll. C# rolled again after the first attack, replacing lash and trample with lightning and ending at −75 HP. The regression and packaged Firefox now match the original messages and −34 HP.

On a separate branch Éira used Phase Door after the first Cold Bolt. All eight action maps matched CASTLE2. Firefox and CASTLE2 reopened the save at (22,14), tick 120044, 30/30 HP, 15/15 mana and 131 XP. Save SHA-256 `121d96036d9b5c58d6626f120cbe169f5df79df91fe3063de5379b0fef9cf6d7`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Wizard choosing Phase Door in melee

A healthy Level 27 Wizard selected Phase Door after blocking a swing. The selector previously returned HTTP 409. Landing on an existing map record at (23,23) also left a stale handle for the discarded origin. Relocation now releases it through the same path as ordinary movement. The regression checks eight action maps, messages, clock, HP and RNG.

Firefox reopened at 12/30 HP, tick 119144. Save SHA-256 `6c8a8f9fbd2b2d152e1b5be765ac4397c2e674226e6e1543accbfd8f461b698a`. After two heals and two Resist Acid casts Éira had 29/30 HP and 15/15 mana. CASTLE2 loaded both saves with the same maps and RNG as uninterrupted native play. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Level 27 Wizard after Phase Door

After three Phase Doors the Wizard reached (34,19). CASTLE2 cleared its target row but kept column 34. The next player action, Cold Bolt against a Very Old Green Dragon, previously failed with HTTP 409. The regression checks all seven maps, attack messages and final RNG. Firefox reopened at 10/30 HP. Phase Door and two heals then reached (28,27), tick 118719, 26/30 HP and 7/15 mana. CASTLE2 loaded the Firefox save with the same map and RNG as the uninterrupted native trace. Save SHA-256 `db25a6d84598dbf31057364414c90b1819c418d7c57d96051f255029a5ecee08`. Nine focused groups and both Firefox package stages passed. This is a cross-build diagnostic.

### Episode II Adult Blue Dragon pursuit and melee

On Level 27 the dragon wandered north after Magic Arrow instead of pursuing northeast. A southwest melee attack also returned HTTP 409. The two fixture checks cover pursuit and the missed blow at tick 118169 with 2/21 HP. Packaged Firefox reopened that branch at 76 XP.

Starting from the Bronze Statue save, the first 40 action maps matched CASTLE2. Another Magic Arrow earned level 4 at 131 XP. After learning Cold Bolt, Firefox reopened at (39,11), tick 118219, 12/30 HP and 15/15 mana. CASTLE2 loaded the browser save with matching map and RNG. Save SHA-256 `d53bd1b01a462a5a90b330c50d1f30bfc435170897aa53669f1a2d3f99b3f359`. Nine focused groups and both Firefox package stages passed. This diagnostic spans builds.

### Episode II Abyss Fiend melee and lightning breath

Two Level 27 actions previously returned HTTP 409. From the Bronze Statue save, CASTLE2 and packaged Firefox agree on a missed Abyss Fiend attack followed by a burn. Firefox reopened at (35,15), tick 116594, 10/21 HP, 76 XP. Save SHA-256 `24af8a01be35549ae78a4b7b90647fe0099c7331cd3a3a515f8bb942e92a5787`. On a separate branch the Adult Blue Dragon breathed lightning after Phase Door, dealing 21 damage and killing Éira at −10 HP. The regression checks the native map and message. Nine focused groups and both package stages passed. These are cross-build diagnostics.

### Episode II Wizard summon and Animated Bronze Statue

A Level 27 Wizard selecting Summon Monster from multiple spells previously returned HTTP 409. The shared summon routine now reproduces the native summon and subsequent Fire Bolt. Firefox confirmed death at −8/21 HP and tick 115831. On a separate branch, eight Magic Arrows defeated an Animated Bronze Statue. All 21 map steps and final RNG cbc8c492 matched CASTLE2. Firefox reopened with 76 XP, 21 HP and 1 mana at (34,17), tick 116444. The save matched the continuous API replay (SHA-256 `fee625e8597694382a969c4ba63dcad2dd2815a87e00281042876879b01d7553`). Nine focused groups and both package stages passed. These are cross-build diagnostics.

### Episode II Shield and Ice Devil on Level 27

After restarting, Firefox cast Shield and Phase Door, reopened with armor 28 and returned to Level 27. CASTLE2 showed Surtur back at 250 HP. From the stair at (8,1), attacking east previously returned HTTP 409. Firefox now matches the Ice Devil killing Éira at −9/21 HP. The alternate Phase Door route reopened at (15,14), tick 115544, 21 HP and 4 mana (SHA-256 `789984cf249834a6cd4e02f44c3a7dea591a7bbc17d43f99d114e93fc89ced5d`). Nine focused groups and both package stages passed. These are cross-build diagnostics.

### Episode II escape and earned Shield

After escaping Surtur, Éira returned to Level 26. CASTLE2 showed the Level 27 Very Old White Dragon following the last known position, and a blocked Level 26 dragon clearing its target row. Four route regressions cover pursuit, retreat and two disarm attempts. Nine focused groups and both Firefox package stages passed.

Firefox disarms at (51,59), (43,29) and (41,32) raised XP from 40 to 44, 48 and 51. CASTLE2 reached its spell-choice dialog with character level 3, 21/21 HP, 12/12 mana, 51 XP and RNG 9b62dcea. Native tracing stopped at the dialog. Firefox selected Shield and reopened at (42,31), tick 114969. Save SHA-256 `7ba39d8edd9acd81522c745c7de75ee20501c30824279bcc73d82032b5f4f8c8`. The API save matched byte for byte. This remains a cross-build diagnostic.

### Episode II first Surtur hit and Water Elemental counterattack

From the second Level 27 landing, Éira reached (33,46) and fired Magic Arrow five tiles south. CASTLE2 and Firefox showed page 23 and two gate summons. The browser save after closing the story matched an uninterrupted API replay (SHA-256 `5907991b5f1cb8b5fc97b78d370f14d894254e169ae15d6a38e904a7fb08329d`). Surtur had 247 HP after reload. From that save a northwest melee attempt previously returned HTTP 409. Firefox now matches the native Water Elemental dodge and lethal counterattack at −4 HP. Phase Door instead reopened at (25,44), tick 111119, 13 HP and 4 mana. Nine focused groups and both package stages passed. No victory is claimed.

### Episode II second descent to Level 27

On Level 24, species 20 retained column 25 after clearing its target row. Healing and Phase Door previously stopped with HTTP 409. Both native regression routes now pass, along with nine focused groups and both package stages. Firefox reopened the healed branch at 13 HP and separately descended through Levels 25–27. Every descent matched the native map steps and final RNG, and each Firefox save matched its continuous API replay. Level 27 reopened at (4,37), tick 110294, 12 HP, 6 mana and 40 XP. Save SHA-256 `d9d19a5d9f67170a736acabe88d94315cf2537ef9158eedf57a014d7897f8da6`. Surtur still has 250 HP. This cross-build diagnostic does not establish a campaign victory.

### Episode II Level 22 pursuit and Level 23 descent

Packaged Firefox reopened Levels 21 and 22. After two Phase Door casts on Level 22, species 45 pursued the last known position in CASTLE2. C# now follows that target and accepts the remaining column after the target row clears. Three regression routes cover pursuit, arrival and the Level 23 descent. The browser reopened at (3,49), tick 109219, 13 HP and 3 mana. The save matched the uninterrupted API replay (SHA-256 `3e4b6cc3e9c7da18b63826e408e464d9c0d749010b85877af3f04c6041f8f882`). Nine focused groups and both package stages passed. These are cross-build diagnostics.

### Episode II Level 20 pursuit

The 19-west descent below now matches CASTLE2. Species 52 moved east toward its remembered target instead of consuming a random direction. All nine map snapshots and the final RNG 9984dc03 match. Packaged Firefox reopened at (20,6), tick 107993, 13 HP and 4 mana. The save matched the uninterrupted API replay (SHA-256 `e5da9f6a58ec963afcc0f9931754c80bb9e01dd1d1bdcd2f53f750c3194786e4`). Nine focused groups and both package stages passed. This is a cross-build diagnostic.

### Episode II Level 19 landing

CASTLE2 moved species 118 toward its remembered target during descent. The Bull-Man shared the stair without attacking until the following turn. Packaged Firefox reproduced the lethal Resist Acid branch (−1 HP, saving disabled) and four Phase Door casts to (47,29), tick 107918, 13 HP and 2 mana. The latter reopened after restart and matched the continuous API save (SHA-256 `78c28065479ce6641ffec100de461f0301de8d6241923b4406d552be50b00319`). Nine focused groups and both package stages passed. This is cross-build diagnostic evidence. From 19-west, 77pp7668x matches through eight steps but the Level 20 arrival map and RNG diverge at tick 107993 (native 9984dc03, managed 4fd00894).

### Episode II Levels 15–18

Published Firefox resumed Éira through Levels 15–18 across builds. On Level 17, species 83 cleared its target row but retained column 24 in CASTLE2. Two Phase Door casts previously returned HTTP 409. The regression now matches both native maps and RNG, and Firefox reopened at (12,46), tick 107143. The stair route reopened at (54,35), tick 107293. Requesting the scene each step reproduced the Firefox save byte for byte. Omitting scene requests changed one byte. Nine focused groups and both package stages passed. These runs remain diagnostic.

### Episode II Level 14 descent

The Level 13 Slime hit Éira on the east step and she resisted the acid in CASTLE2. The managed route previously returned HTTP 409. Both map steps now match, and packaged Firefox saved and reopened Level 14 at (37,2), tick 104643, 5 HP and 4 mana. Save SHA-256 `7ffc539010e053abcf727348066943ce5b79a95425eeb8f9f0656f40ea3ddd3a`. Nine focused groups and package checks passed. This is diagnostic evidence only.

### Episode II Level 13 landing

CASTLE2 and packaged Firefox both reproduced the Young Red Dragon attacking on the arrival stair. Éira died at −2 HP at tick 104543. An extra Resist Acid cast before descent changed the timing and she survived at 5 HP at tick 104593. The surviving save matched the API bytes (SHA-256 `84c2993243dc4082004b692aaea95e96bce3155e000d3dd59e45dc9a9bcd1d24`) and reopened in a fresh process. Nine focused groups and both package stages passed. This remains a cross-build diagnostic.

### Episode II Young Red Dragon and Level 12

From fresh-equipped10-west the south, southeast, south route used
to refuse the final attack. CASTLE2 and Firefox now agree on the
miss, lash and trample at tick 103493. Firefox showed the Young Red
Dragon death text at -1 HP, disabled saving and left the input intact.
Nine focused groups and both packaged Firefox stages passed.

On the surviving route from the Level 11 download below, Firefox
restarted at (21,25) on Level 12 with 13 HP, 3 mana and 40 XP.
CASTLE2 with saved order and RNG reached the same map at tick
104093, RNG 8a8836be, and loaded the download. Cross-build
diagnostic SHA-256
`44391d6972d351350fccd8cf1b7ec1bad514200896c67c3a89a3cb857c79f9ad`.

### Episode II Level 10 descent after Phase Door

From the Level 8 download below Firefox reached Level 9 at (39,53)
and Level 10 at (32,2). The latter is fresh-equipped10-west, SHA-256
`807d38bdc9145416c5f075df233ff2989193087253d9bc41f788f293f25587da`
before compression. A spell turn allocated map record 25 (handle
621a). Checking only the incoming heap dropped the new record, so
the stair check rejected the floor until a reload. Generated floors
now retain the new records too. The regression checks all six maps
and final RNG against CASTLE2 with the saved roster and RNG restored.

Firefox descended without an intervening save and restarted on Level 11
at (48,7), tick 103668, 13 HP and 6 mana. CASTLE2 loaded the same map.
Nine focused groups and both packaged Firefox stages passed.
Cross-build diagnostic Level 11 download SHA-256
`9a163a50e4d2ebe545df22cd8c70d9b53e3c612698ba54c71e7141a3daa8990f`.

### Episode II Level 7 stair timing and thief escape

The earlier Level 7 download below (fresh-equipped7-wolf) has a Gray
Wolf due on the player's stair. Healing there leaves 9 HP after two
claws. Repeating the descent from fresh-equipped6-south now preserves
the follower's travel delay and remembered position. In that case
healing immediately leaves 13 HP. CASTLE2 confirms both timelines.
Nine added routes also cover lethal Evil Warrior melee, the Eerie
Ghost's attribute loss, Sneak Thief pursuit and escape, and both
approaches to the northern descent. Comparisons restore C2O1 and C2R1.

Firefox restarted on the corrected landing and took the southern stairs
to Level 8 at (11,37), tick 102943, 11 HP, 9 mana and 40 XP. CASTLE2
loaded the Level 8 and separate thief-escape downloads with matching
maps. C# restored 2841 copper in both after the loss of 311 copper.
Nine focused groups and both packaged Firefox stages passed.
Cross-build diagnostic download SHA-256 values follow.

- Corrected Level 7 arrival `fbbe5ea43d78bb044f1b3e9559f62e3d9880856413e49f5ccb3490954f92a575`
- Level 8 `28861b6430ce54fd7c8dc8bf6f51fc74f23b5813dd8b2b35de0b859d0711740b`

### Episode II Level 6 Hill Giant and descent to Level 7

The Level 6 download below is the fresh-equipped6-south fixture.
The Hill Giant at (10,50) retains column 10 after clearing its target
row. Accepting this state resolves the Phase Door refusal. Walking
northeast, east and southeast now attacks the adjacent Hill Giant.
The miss and retaliatory boulder leave 9 HP. Five release routes
check maps and RNG against CASTLE2 with C2O1 and C2R1 restored.

Firefox restarted after a second swing at (8,48), tick 102318.
On the separate west stair route a Gray Wolf bite left 10 HP. Firefox
restarted on Level 7 at (62,45), tick 102443, 40 XP and 14 mana.
CASTLE2 loaded both downloads with matching maps. Nine focused groups
and both packaged Firefox stages passed. The Level 7 cross-build
diagnostic download has SHA-256
`df3251819f79593b4d8b909682bd62976e3e63388c7f20c027ac1307d54fd12d`.

### Episode II Level 5 after learning Magic Arrow

From the Level 5 download below, Firefox cast Resist Acid twice and
killed the Huge Lizard with four arrows, reaching 40 XP. The resulting
fresh-equipped5-lizard fixture has uncompressed SHA-256
`f6897fd1b276ca47def26777c61597f8d0d2a8fad9952472b8502516f2c93c0b`.

Two release regressions reproduce the former HTTP 409 responses. The
ten-action route reveals terrain 61 with flags 55 at (31,8). The
28-action route uses the Brown Bear's existing attack descriptor on
Level 5. Éira misses and the bite leaves 7 HP. Both map sequences
and final RNG match CASTLE2 with saved C2O1 order and C2R1 restored.
Nine focused groups and both packaged Firefox stages passed.

A separate route around the bear reached Level 6 (6,49), tick 102168,
13 HP and 14 mana. Firefox restarted and CASTLE2 loaded all three
downloads with matching terminal maps. The Level 6 cross-build
diagnostic download has SHA-256
`12c3cd8112d85895a2d8df12f649d7764316843c34e29acf41efc2ad6cba8b8a`.

### Episode II Level 4 pursuit after the second descent

On Level 4 the default movement handler now accepts a cleared target row
with an in-bounds remembered column, as on Level 3. Species 95 reached
(44,47) after the third arrow. The Berserker reached (8,17) after the
heal-first escape. Both previously stopped their next turn. The release
check also exercises the fatal three-step east route, where terrain 66
with flags 38 needs the same painter after death.

CASTLE2 ignored the saved creature order on ordinary load. Restoring C2O1
and C2R1 for the comparison matched all five arrow maps and RNG states.
Firefox killed the Giant Trapdoor Spider and restarted with 30 XP and
3 HP. Healing before Phase Door then casting Resist Acid matched the
native map at tick 100518. Escaping first, casting Resist Acid, healing
twice and taking the south stairs reached Level 5 at (59,17), tick
100718, 13 HP, 2 mana and RNG 8dbdca42. CASTLE2 loaded that download.
Nine focused groups and both packaged Firefox stages passed.
Cross-build diagnostic download SHA-256 values follow.

- Spider defeated `117201ef982ff4d54c7b9e17f64ff248ccc94bff7c5a44f5aac29106524b5218`
- Level 5 `b1cfb10f6e48f2bb882049b95ad30b53d3be6391a94c467be8ca445682b24533`

### Episode II second descent from the keep

The cached Level 3 spare map handle 615a referred to a live container
after reload. Discarding the serialized pointer on descent from Level 2
lets species 98 move from (42,25) to (43,25) without reusing the container.
The release regression checks CASTLE2's arrival map and RNG at tick 99918
and three Magic Arrow hits against the Slime. Nine focused groups and
both packaged Firefox stages passed.

Firefox restarted after the kill at 20 XP, 13/13 HP and 8/7 mana.
CASTLE2 loaded that download at tick 100068. Moving east and descending
in both games gave the same Level 4 map, position (8,17), tick 100118
and RNG e7152001. The three shots were played in Firefox only.
Cross-build diagnostic download SHA-256 values follow.

- Level 3 after combat `c0f30e8ebd63df785f944a499ef30b50f97e7e0a803747101f9c1a3518530c6c`
- Level 4 after restart `7f2562f9b42d1a96e50c6bc4950c11a2d331d22b6057efc57ac30afd01659e38`

### Episode II Magic Arrow with queued effects

Firefox visited the town shops in order, paid 416 copper for Magic Arrow
(3152 left), restarted and returned to the keep at (12,23). Reading the book
at tick 99518 previously returned HTTP 409. The Level 2 book now uses the
same action clock as equipment. Five Acid Resistance effects expired and
Firefox restored the empty bag and castable spell after restart. CASTLE2
loaded the resulting download at tick 99618 with RNG c3a03e83 and spell
slots 0, 4, 3 (previously 0, 4). This checks loading, not native execution
of the purchase or reading action. Both packaged Firefox stages and nine
focused groups passed. Cross-build diagnostic download SHA-256
`e491b7c95ed98e191c112d1c8a057c50bdd4ac2aaf2bca9d75d6087126507388`.

### Episode II return to town

Starting from the Level 2 download below, Firefox crossed the keep
in 12 moves, restarted on Level 1 at (12,0), then took 39 southeast
steps to town. CASTLE2 matched all 51 maps and random states. Firefox
and CASTLE2 restored Level 0 at (20,0), tick 95318, 13/13 HP, 11/7 mana,
RNG 12456d98. The release check replays both legs from fresh-equipped3-return
and verifies the town reload including 3568 copper. Nine focused groups passed.
Cross-build diagnostic download SHA-256
`5168218229ce9bee92a4c32503d865bb3e0d58e7a7359d76cbfd53e353316eea`.
This return predates Surtur's defeat and earns no ending credit.

### Episode II Level 3 Giant Red Ant

The rp1 branch from fresh-equipped3-return previously refused the melee
command. The existing Giant Red Ant record check now covers this fresh
Level 3 encounter. CASTLE2 and Firefox agree on the miss and bite (7 HP)
and the longer rp1h11 branch (1 HP). CASTLE2 loaded both browser downloads
with matching maps and RNG. The ant retained 15 HP after the miss and
11 HP after the hit. Nine focused groups and Linux package validation passed.

### Episode II return to Level 2

The fresh-equipped3-return fixture is the Level 3 download below.
CASTLE2 retained a valid target column after clearing the row for
species 14, 98, 104 and 106. Fresh Level 3 now accepts that state for
creatures using the default handler. The scene renderer also accepts
the observed occupied terrain combinations, including the hidden
Carrion Creeper. Eight routes check native map traces and final RNG.
Nine focused groups and Linux package validation passed. The separate
rp1 melee branch is covered by the subsequent Giant Red Ant fix.

Firefox restored both alternate Level 3 scenes and the 12-action ascent.
The Level 2 download was byte-identical across the last rendering fix.
CASTLE2 restored (9,14), tick 94043, 13/13 HP, 11/7 mana, RNG 12456d98.
Cross-build diagnostic download SHA-256
`329e63542fda3b85bbc549c497cbea7cb4284330d087279e3cd601116b8562be`.

### Episode II return from Level 4 to Level 3

The fresh-equipped4-return fixture is the Level 4 download below. The
seven-action Phase Door branch exposed terrain 65 and 66 with flags 38.
Scene composition returned HTTP 409 until both were accepted by the
existing executable renderer. Firefox and CASTLE2 restored that branch
at (46,53), tick 92918. The separate 21-action ascent matches all
CASTLE2 map frames and random states. Nine focused groups and Linux
package validation passed.

Firefox and CASTLE2 restored Level 3 at (36,26), tick 93518, 13/13 HP,
11/7 mana and RNG 8290f03a. Cross-build download SHA-256
`53d941ac4f29bcf26751af769f323332b84aadaad52ab9b7cf38ebd59d72d209`.

### Episode II return from Level 5 to Level 4

From the Level 5 download below, casting Phase Door twice failed when
species 100 reached the old player position (27,43). CASTLE2 cleared
the target row and retained column 27. The existing movement routine now
handles that state. The two-cast reproduction and all 17 actions through
the stairs match native map traces and final random states. Nine focused
groups and the Linux package passed.

Firefox and CASTLE2 restored Level 4 at (49,28), tick 92593, 13/13 HP,
3/7 mana and RNG bb95a176. Cross-build download SHA-256
`72b14c7cbfce82b8cf4eb894387d0258d9871cc3fac40ead6fc02ddb043b68fe`.

### Episode II return from Level 6 to Level 5

The fresh-equipped6-return fixture is the Level 6 download below. The
sixth action landed at (12,48) near a sleeping Cave Bear. C# skipped its
wake roll and subsequently missed a target update between movement turns.
The six-action reproduction, twelve-action healing branch and thirteen-action
ascent now match CASTLE2 map traces and final RNG. Nine focused groups and
Linux package validation passed.

Firefox and CASTLE2 restored Level 5 at (27,43), tick 91943, 11/13 HP,
3/7 mana and RNG 2610e949. Cross-build download SHA-256
`e01e48753d67e6285d96d64ef012070cd0718643e7d33194136adfee13a854e8`.

### Episode II long return to Level 6

The Level 7 download is fresh-equipped7-return (uncompressed SHA-256
`eaa65a8681e0264d7486651b2ec7db00de43d491cdc42bf1ef02775ceab60806`).
After 128 days away, C# restored the correct random state but left four
creatures asleep. CASTLE2 segment 14 at 27be–27cf wakes species 19 and
sets their target to species 136 at (46,32). The next event removes that
target. The cache now advances this timer before scheduling the floor.

The 14-action ascent and subsequent Manticore bite match CASTLE2 maps,
health and final RNG. Firefox and CASTLE2 restored (31,30), tick 91468,
13/13 HP, 0/7 mana, RNG 0533bd8a, and reproduced the bite after reload.
Cross-build Level 6 download SHA-256
`0ffcc989b2e79ef63cc2e08527e4a26a227e4ab79db9d3047054b1ededdcaf62`.
Nine focused groups and Linux package validation passed. Intermediate
timer stages and mixed event queues still need independent coverage.

### Episode II return from Level 13 to Level 7

From the corrected Level 13 download, all 58 actions through Level 8
matched CASTLE2 maps and random states. Firefox restarted on each floor
and CASTLE2 loaded each download with matching map, position, resources,
clock and RNG. The fresh-equipped8-return fixture has uncompressed SHA-256
`61d013464d2340911a53d14b6c3ab573820ebb670305d924decbdb5e26cb4a79`.

At (2,40) the Dust Elemental shares the stair. Casting Resist Acid left
9 HP in C# while CASTLE2 applied two attacks for -6 HP. Firefox now
shows the two hits and death, including terrain 31 with flags 34.
Walking east first instead reached Level 7 in seven actions matching
the native maps and final RNG 01b46000. Firefox and CASTLE2 restored
(14,53), tick 90868, 2/13 HP and 1/7 mana. Cross-build download SHA-256
`eaa65a8681e0264d7486651b2ec7db00de43d491cdc42bf1ef02775ceab60806`.
Nine focused groups and Linux package validation passed.

### Episode II ascent from Level 14

Firefox restarted on Levels 17 through 14. The fresh-equipped14-return
fixture is the Level 14 download (uncompressed SHA-256
`45f68a499f325a9e62afa514b8c409e1479b50355c94064ae037ec437b0d2a6f`).
On Level 13 the active species 5 at (44,40) lacked a target and C#
refused its turn. Species 35 wandered instead of pursuing (37,10),
consuming an extra random draw. This also affected the route that reached
Level 9 before the fix. Exclude those earlier Level 13–9 downloads.

Three replays match CASTLE2 across arrival and the subsequent move.
Nine focused groups and Linux package validation passed. Firefox and
CASTLE2 restored both corrected routes, including the poisoned turn at
tick 88443. Continue the cross-build diagnostic on the unpoisoned branch
at (33,26), tick 88393, 13/13 HP, 5/7 mana, RNG 6abfd69b, download SHA-256
`87979632ac799d9e10fdfaab5bbf802356e57a00f725d7844a5fd4f2be38704e`.

### Episode II return to Level 18

Firefox reached Level 19 via Level 20. The fresh-equipped19-return download
has uncompressed SHA-256
`4ffa7df2d1a5685649cccc636672557132b0c1261653bf40f0af33304878fc73`.
Three native replays showed species 77, 101 and 0 moving with a cleared
target row and retained column where C# refused their turns.

At tick 86896 the first 43 actions matched, but C# skipped the Level 18
species 132 wake roll on stair arrival. This left the adjacent Very Old
Blue Dragon asleep. Discard the pre-fix survival at that tick. Firefox now
shows both native attacks, death at -8 HP and the rendered floor with
terrain 42 (flags 2) at (23,45). The separate 40-action route from the same
Level 19 download matches all CASTLE2 map frames and final RNG fa9ba59f.
Firefox restarted at (11,6), tick 86618, 13/13 HP and 15/7 mana. CASTLE2
loaded the same download with matching map, clock, resources and RNG.
Cross-build diagnostic SHA-256
`7becbfc6c0790925f52379c1ba4ead528e537cd7380197019c5081657247e505`.
Nine focused groups and Linux package validation passed.

### Episode II ascent through Level 22

Firefox restarted on Levels 23 and 22. The latter download is the
fresh-equipped22-return fixture (uncompressed SHA-256
`46ab8e0ea9f0c336c8309bb5027efc25a5bdca8395fcabe7d47bc0be28a7c51f`).
The fourth Phase Door in r7pppp returned HTTP 409 for species 75 at
(35,46). CASTLE2 retained column 35 after clearing the remembered row
and moved the creature to (36,47). The existing movement routine now
handles that state on fresh Level 22. Both the six-step reproduction
and twelve-step stair route match all native map frames and final RNG.

Nine focused checks and Linux package validation passed. Firefox and
CASTLE2 restored the Level 21 download at (28,23), tick 84443, 13/13 HP,
4/7 mana, with native RNG a8f280e0. Cross-build diagnostic SHA-256
`0f0752f7d71046d86a72146ff7a0023c753003c345e05b7721c9e8532b398eae`.

### Episode II ascent to Level 24

At tick 83143 on Level 25, a second heal or a walk to the stairs failed
scene composition. CASTLE2 revealed terrain 42 with flags 2 at (51,42).
The existing renderer now accepts that combination on this fresh floor.
The regression checks eight consecutive map hashes and scene requests.
All nine focused groups and the Linux package checks passed.

From the first heal, Firefox took the stairs to Level 24. A fresh process
and CASTLE2 restored (29,29), 12/13 HP and 4/7 mana at tick 83168.
CASTLE2 also matched its independent stair replay map and RNG 76a4ea63.
Cross-build diagnostic download SHA-256
`0c0b6fa4b744fc97728a29c8718bcf552b7f9eefd7fe7acef7b63b82c3e4eddb`.

### Episode II return from Level 27

Two Phase Door casts landed at (8,42) and (4,37). Ascending then failed
with HTTP 409 at the Level 26 Wizard (43,49). Allowing its cleared target
row and retained column through the existing movement routine reproduced
CASTLE2’s map and RNG 5589b762. Nine focused checks and Linux package
validation passed. Firefox and CASTLE2 both restored (45,51) at clock
82893 with 13/13 health and 5/7 mana from the Firefox download
(SHA-256 `0cc568a2082b556204d5d71aec4689fee1c881a988fb7d8db9ebf23ba247ff81`).
This continues the cross-build diagnostic.

### Episode II Level 27 trap reward

The 35 movement requests from fresh-equipped27 match CASTLE2's per-step maps,
final RNG and 5/6 health. Firefox stopped at a blocked move at (2,23).
After reloading that download, the character returned to (4,34), disarmed
the acid trap immediately south and learned Phase Door. A fresh process
restored level 2, 10 XP, 13/13 health and 7/7 mana at clock 82768.
CASTLE2 loaded the same download at that position, clock, health and mana
(SHA-256 `35178cc62ac5d4f4fa7e5b4d1a1f146e2b13c1913bbec62bc5708524504fccd9`).
This cross-build diagnostic passed nine focused release checks. The native
movement comparison ends before disarming.

## Level 27 northern corridor

Reversing after three north steps triggers the acid spray twice. CASTLE2
advances inactive Surtur’s clock on the fatal step at tick 81443. On the
longer path a search at (6,26) reveals the secret door. The Wizard at
(11,27) evades the attack and hits twice, ending the 17-command trace
at −2 HP, tick 82393. Both regressions check the original map frames
and terminal messages from the same unchanged arrival save.

## Equipped Level 27 opening

CASTLE2 places Surtur at (33,51) with 250 HP and a Vampire on the player’s
arrival stair at (4,37). The inactive Frost Giant at (30,38) now advances
its clock. The north and south traces match through the acid spray and
arrow trap respectively. Trying to ascend twice provokes a Vampire touch
that leaves 1/1 HP. The third attempt is fatal at tick 81493. The four
regressions start from the same Level 27 Firefox save.

## Equipped Level 27 arrival

Six round trips through Level 25 let the character reach the Level 26
stair at (45,51), tick 81318, RNG 9526cf9b. The Hill Giant misses with a
boulder. Species 38 pursues its remembered target and the Vampire drains
maximum health to 6. The native harness stopped on the sixth stair command,
so the comparison used three four-command CASTLE2 segments and a final
26-command segment loaded from intermediate C# saves. The uninterrupted
C# route matches all 38 map frames and the final health and RNG.

Firefox restarted the published Linux x64 build on the stair and again
on Level 27 at (4,37), tick 81343, 6/6 HP, 1/5 mana. CASTLE2 loaded both
downloads. Continue the cross-build diagnostic from Level 27, RNG c9693593,
SHA-256 `c28eda14c62194a3c12cb9a73d9cc50bd5c8dd6b908ca6936fd519611f2e8bf8`.

## Equipped Level 26 opening

The Level 26 arrival below now advances distant inactive actors and
synchronizes the Necromancers on turn five. CASTLE2 traces cover the
lightning glyph and fatal pool (8 commands), the Abyss Fiend (18), and
the Vampire guarding the stair (26). Its touch reduces maximum health
from 11 to 8 before the Hill Giant lands the fatal boulder. All three
regressions compare every map frame and the terminal combat or trap text.

## Equipped Level 26 arrival

The second search at (33,53) reveals the Level 25 door. All 59 frames
match CASTLE2 through (50,43), tick 80318, RNG 0f33f37c. The same published
Firefox package restarted there and on Level 26 at (51,62), tick 80343,
11 HP, 1 mana. CASTLE2 loaded both downloads. Continue the cross-build
diagnostic from Level 26, RNG 45e82657, SHA-256
`3069925e552af981ebaf2367b56e777d7ff546be279c41f5acb133167cedd85c`.

## Equipped Level 25 arrival

The northern Level 24 route matches all 38 CASTLE2 frames through (48,7),
tick 77643, RNG eb76e6be. The southern route now resolves the Cave Bear
miss and fatal bite at (45,40), tick 76993, exactly 0 HP. Both cases use
the same Firefox arrival.

Before the southern combat fix, Firefox restarted the published Linux x64
build on the northern stair and again at (5,59) on Level 25, tick 77668,
9 HP, 1 mana. CASTLE2 loaded both downloads. Continue the cross-build
diagnostic from Level 25, RNG 3cd7fabd, SHA-256
`ef31c72a54ef80e26d8a83f5c70e5b234d16cd6f0db49e455df5f1cf5e4f2831`.

## Equipped Level 24 arrival

The Level 23 southern route crosses the room threshold at (47,41). The
scene now renders revealed terrain 61 and the fatal Fire Elemental branch.
With seven searches, species 39 follows its remembered target on turn 37
and clears the row on arrival at (35,48). All 51 frames match CASTLE2
through (23,54), tick 76668, RNG cc7f1042.

Firefox restarted the published Linux x64 build on the stair and on Level
24 at (45,30), tick 76693, 9 HP, 1 mana. CASTLE2 loaded both downloads.
Continue the cross-build diagnostic from Level 24, RNG dc6f31aa, SHA-256
`f53a581467c56af1c0493e52e9d98b2abf679ff19bc2c6af45b754f6328c1895`.

## Equipped Level 23 arrival

Six east-west pairs on the western Level 22 route allow passage through
the southern corridor. The second search reveals a door at (52,39).
All 83 map frames match CASTLE2 through (56,36), tick 71318, RNG 043481c5.
Firefox restarted the published Linux x64 build there and again on Level 23
at (54,28), tick 71343, 9 HP, 0 mana. CASTLE2 loaded both downloads.
Continue the cross-build diagnostic from Level 23, RNG dddba44c, SHA-256
`5bcea507814fa0e3bf7a8a0b6d3a9b79ba232fff9ceb3990f91e598242142832`.

## Alternate Level 22 landing

Returning upstairs and crossing to the eastern stair bypasses the Horned
Devil. CASTLE2 and the port match all 29 map frames through (4,22), tick
68068, 9 HP, RNG beb7cd3f. Firefox restarted the published build there and
CASTLE2 loaded the download with the same map and RNG. Continue from SHA-256
`d888aeabe72652b20473f09da259729ab89744dab0a4e72bd87dadcf88974b94`.
After 4333, species 74 has reached its remembered target and cleared only
the row. The Old White Dragon still has both coordinates and pursues that
target on turn five. The 24-command eastern corridor regression matches
every CASTLE2 map frame through the Ancient Green Dragon attack at (28,22),
tick 68668, −8 HP. The Ancient Green Dragon now follows its remembered target on turn 36
of the five-pair east-west detour. All 58 frames match through the Spectre
hit at (35,41), exactly 0 HP at tick 69518.

## Equipped Level 22 opening

The Firefox arrival below has a Horned Devil immediately east and an active
Necromancer at (48,61). The latter now takes its overdue turn and synchronizes
when its next turn is still pending. On the southeast route CASTLE2 burns
the player down to 3 HP on step one and −15 on step five. Attacking east
from the stair instead provokes a fatal bite, lash and claw sequence at tick
67393. Both regressions check the map trace and combat text.

## Equipped Level 22 arrival

After healing and searching 18 times at (28,13), Slow expires on the way
west. At tick 66768 CASTLE2 synchronizes the pursuing Necromancer to the
world clock. Keeping its later deadline displaced it on command 43 and
changed which creature reached the door. The corrected run matches all 61
map frames, including the smashed door and species 112 crossing it.

The published Linux x64 Firefox build restarted at (28,23), tick 67318,
RNG c5911786, then again on Level 22 at (16,7), tick 67343, 9 HP, 0 mana.
CASTLE2 loaded both downloads. Continue this cross-build diagnostic from
the corrected Level 22 download, RNG f428e353, SHA-256
`da7e3bc148c8f1715ec86d3d7fee01b35d42eb2e4fb29caaf1e73d84dc8a3824`.
The earlier build landed at (9,52) and had a divergent Level 21 map.

## Returning to cached Level 21

After healing, ascending and immediately descending, CASTLE2 advances an
overdue species 118 actor from (6,43) to (7,44). The stair handler now runs
the existing turn for that active, untargeted record on Level 21. The three
map frames match CASTLE2. Firefox on the published Linux x64 build restarted
from the download at (21,8), 9 HP, 0 mana, tick 49936. CASTLE2 loaded the
same map and RNG 73e3031f. The download SHA-256 is
`74227725462f6840edf898457f36986979908c4d571ccd0dd162d632804b2d75`.

## Level 20 return through the secret door

Healing on Level 21 and returning upstairs exposes an Ancient White Dragon
at (44,4). Its species 52 attack record matches the Level 21 and 27 form.
The 13-command CASTLE2 replay now resolves the miss, lash, trample, bite
and claw sequence at (44,5) with −45 HP at tick 51245. The regression
checks every map frame from the Level 21 Firefox download.

## Level 21 Necromancer melee

From the Firefox arrival below, healing and approaching the western room
reproduced 18 CASTLE2 map frames before C# rejected the attack. The existing
Necromancer record check now accepts Level 21. The regression checks all 19
frames, the miss and both Water Elemental hits at (16,15), tick 50604,
−33 HP. This fatal branch leaves the arrival save available for route work.

## Equipped Level 21 arrival

The western detour reaches the slowing gas at (20,34) after 74 commands.
The next 26 steps cross poison gas, a scything blade, a glyph and falling
rocks. CASTLE2 matches the map trace and 37-tick steps through (40,12),
both directly and after reloading at the slowing gas. The published Linux
x64 Firefox package restarted on the stair and again on Level 21. CASTLE2
loaded the Level 21 download at (21,8), tick 49787, 1 HP, 1 mana and RNG
dcc46c92. The download SHA-256 is
`c2b5a22876ffc3ac71e2efea1a8d3b2ac3de92277e997e7406295bfa2028286c`.
The separate command-only descent generated a different landing. Continue
the cross-build diagnostic from the Firefox download.

## Western Stone Giant pursuit

The western Level 20 room now renders a Stone Giant on terrain 33 with
flags 46. The follower retains its travel delay and remembers the Level 19
arrival square. Its defence modifier lasts until its next due turn. CASTLE2
loaded the save after the first missed swing and matched uninterrupted play
on the following exchange at tick 43451 (−3 HP). The regression checks the
19-action map trace and the last hit both directly and after reload.
Returning downstairs also retains the travel delay. All 48 maps match
CASTLE2 through the fatal boulder at (5,13), tick 44101.

## Level 20 eastern passage

The Firefox landing fixture covers two secret doors and a lightning glyph at
(34,11). CASTLE2 and the port match all 27 map snapshots, both hit messages,
6 HP, tick 46851 and RNG 10b34180. This passage ends at (35,11).

## Equipped Level 20 arrival

Drawing the Hill Giant west allows the same character to search successfully
at (25,58). CASTLE2 matches the approach and the 19 steps beyond the door.
The falling rocks at (33,58) miss and leave cleared terrain without an empty
trap object. Firefox on the Linux x64 package saved and restarted at (46,53),
then descended and restarted again at (20,6). CASTLE2 loaded that Level 20
download with 6 HP, 1 mana, tick 41526 and RNG ae96226c. Its SHA-256 is
`23ae628c779ac209145103e290fadab64a9105b52a32667221b48089d0a6c6db`.
This is the cross-build diagnostic. An earlier command-only descent generated
a different landing, so use the Firefox download for subsequent comparisons.

## Level 19 Hill Giant

The southern room previously allowed an uninterrupted door search because the
Hill Giant never woke. The direct approach now matches CASTLE2 across 66
actions. A boulder leaves 2 HP and the next attack interrupts Search at −8 HP.
The retreat and return trace also matches through the fatal counterattack at
tick 40051. Neither route establishes a safe passage to the stairs.

## Level 19 northern corridor

The southern Spectre encounter at (21,56) resolves both misses and preserves
11 HP at tick 38426. The combat text uses the original creature name and
message resources.

Two pursuers retain a previous column after clearing their target row. The
Firefox landing save now replays 72 steps to (17,19), then eight eastward
commands through the Abyss Wraith attack. CASTLE2 matches every map snapshot
and loaded the resulting save with 11 HP, −6 mana, tick 39626 and RNG
4b516a70. The negative mana is the original outcome of the drain.

## Equipped Level 19 arrival

After twelve searches and opening the western door, terrain 42 at (23,45)
becomes visible. All nine steps through the room to (18,51) now render and
match the CASTLE2 map trace. Published Linux x64 Firefox saved and restarted
on the stair, descended, then saved and restarted again on Level 19 at
(45,45), tick 37601, with 11 HP, 1 mana and 7 XP. CASTLE2 loaded that
download at the same position and tick (RNG 9b151a4e). Its SHA-256 is
`887adb160e89f505c3d7856b614f255f8f6e1cd867b25b5243e742959a327e24`.
This continues the cross-build diagnostic character.

## Level 18 secret door

Distant movement no longer interrupts a fresh Level 18 search. The western
branch finds the door at (24,46) in one search, matching CASTLE2 through tick
30701 and RNG 236bc899. Searching at the northern landing still interrupts
after 50 ticks with a nearby creature. Opening the door brings a Stone Giant into the doorway. CASTLE2 loaded
the resulting save and reproduced the dodge and fatal boulder hit at tick
30801 (−10 HP). The regression checks both maps and the combat messages.
After reload, searching once more before opening lets a Bull-Man reach the
door instead. Both turns match CASTLE2 maps and messages, leaving 9 HP and
then −5 HP at ticks 31401 and 31451.

## Level 18 southern passage

The Eerie Ghost retains its travel delay both upstairs and downstairs. From
the northern landing, the 68-action regression circles both followers and
steps on the hidden mana glyph at (49,42). All map snapshots match CASTLE2.
With zero mana it reports the glyph alone, retaining 11 HP at tick 29501
with RNG a0c6ef7f. This checks the passage, not a Level 19 arrival.
The southern branch encounters a Dust Elemental at (31,49). CASTLE2 and the
port agree on the missed swing and two fatal hits at tick 30151 (−1 HP).
The regression compares every map snapshot through the lethal turn.

## Level 18 occupied stairs and return to Level 17

The equipped northern route now preserves the Evil Warrior's travel delay,
arrival square and pursuit after clearing its target row. After up, down, up,
seven steps east reach (45,17) at tick 28001 with 11 HP and RNG 5abe855e.
The regression checks the CASTLE2 map trace as well as the final state.
Attempting to descend instead attacks the Warrior on the stairs. The next
attempt is fatal at −1 HP both directly and after reload. CASTLE2 reproduced
that retaliation from the published Firefox download (SHA-256
`53f1b1ebc6ace7f5aaee45a54dabe692b8e44a293d75525e62823e8237d16815`).
The southern occupied stair also resolves the Spiked Devil's fatal retaliation.
Circling the Warrior upstairs and returning through the northern stair reaches
(37,19) with 11 HP at tick 28301. The 21 actions match the CASTLE2 map trace
and final RNG 511e0b97. Firefox reproduced the route on the Linux x64 package
and reloaded the download in a fresh process (SHA-256
`66d1c54a0ca47ddc9736c5fc7a61330cc4ff59ada2782fd0360e65b4417d4962`).
These are diagnostic branches of the same character.

## Equipped alternate Level 18 landing

From the same Level 17 save, the northern route reaches (38,17)
at tick 27726. All 38 maps and RNG states match CASTLE2. Packaged
Firefox restarted there and after descending to (37,22), tick 27751,
11/11 HP, 0/5 mana, 7 XP. CASTLE2 loaded both saves with RNG b8aaf1c1
and d488f183. Level 18 SHA-256
`ea7d2cc2c950499631273d005717c9a82074f622cc278ab2fa6527140e00bb25`.

The first movement checks an inactive creature at (4,14). Five north
commands end at -6 HP against the Evil Warrior and Eerie Ghost.
Five south commands leave 3 HP, strength 56 and dexterity 48.
Both paths are checked against CASTLE2. Neither reaches Level 19.
This remains a cross-build diagnostic.

## Equipped Level 17 crossing and Level 18 Cave Bear

The nine moves from `fresh-equipped17.sav.gz` to (24,38) match CASTLE2.
Packaged Firefox restarted at tick 26976, descended and restarted at
(5,59), tick 27001 with 11/11 HP, 0/5 mana and 7 XP. CASTLE2 loaded
both saves with RNG 129c7ced and fdabc217. Level 18 SHA-256
`a91fc1f4c936abd79b6e599862a0bd791c6d793898b83fde6111e2072d9ab4e7`.

On Level 18, the first turn previously refused distant creatures.
Species 5 without a target synchronizes its next turn to the current
clock when it is not due. Without that adjustment the ninth map
diverged and the first Cave Bear bite killed Éira. The regression
checks all 21 maps and the last three HP values of 5, 1 and -8.
This branch ends at tick 27551 in both games. The browser campaign
remains a cross-build diagnostic.

## Equipped northern Level 16 crossing

The second north step from `fresh-equipped16-north.sav.gz` previously
refused a Cave Bear turn at (21,51). All nine maps and random states
to the stairs now match CASTLE2. Packaged Firefox restarted at (15,27),
tick 26726, descended and restarted on Level 17 at (16,38), tick 26751,
11/11 HP, 0/5 mana and 7 XP. CASTLE2 loaded both saves with RNG
58727966 and 01956c9b. Level 17 SHA-256
`7e5415b99307ca256a794a7657e2d4b9ba317a2cca39812c888d8dd7ada5fe9c`.
This remains a cross-build diagnostic.

## Equipped northern Level 15 escape

The Animated Iron Statue and Young Adult Green Dragon each have a fatal
branch in the Level 15 regression. Both creatures retain the column
when they reach a remembered target and clear its row. Heal Minor Wounds
at (38,30) lets Éira pass the dragon. All 61 maps and RNG states on
that route matched CASTLE2. The Linux regression checks all three paths.

Packaged Firefox restarted at (55,17), tick 26451, then descended and
restarted on Level 16 at (21,36), tick 26476, 11/11 HP, 0/5 mana
and 7 XP. CASTLE2 loaded both downloads with RNG 32f82736 and 89c6b928.
Level 16 SHA-256 `d044bdc2a3870fc57cc6033cd5295b482847580312de099e4de2b0917f46344e`.
This remains a cross-build diagnostic.

## Equipped Level 16 encounters

From `fresh-equipped16.sav.gz`, the hidden glyph at (40,9) deals
six damage. Attacking the Young Adult White Dragon instead leaves
2 HP at (43,6). A third route previously survived a fatal Dust
Elemental hit because the dragon moved randomly on turn 31 instead
of pursuing its last known target. The regression compares all three
map sequences with CASTLE2, checks both surviving saves and requires
the fatal branch to end at -1 HP at tick 27151.

## Equipped Level 15 to Level 16

A northern search at (20,44) is interrupted when a door is smashed
open. The scene previously refused the revealed broken door at (21,45).
On the southern route the second search finds the secret door. Both
branches match CASTLE2 maps and saved RNG. Packaged Firefox restarted
at (8,55), tick 26326, descended and restarted at (61,14), tick 26351,
11/11 HP, 1/5 mana and 7 XP. CASTLE2 loaded both saves with RNG
c43bc9b1 and a212fb40. Level 16 SHA-256
`451b602eb704ef4f9f16c7ef241f8d4a1de9ebb4b6ad5d0be948b5f908965917`.
This remains a cross-build diagnostic.

## Equipped Level 13 to Level 15

One east move and Descend led to (37,2) on Level 14 at tick 22651.
Firefox restarted there. CASTLE2 loaded the download stored in
`fresh-equipped14.sav.gz`. The first step consumes a mana glyph and
leaves 1/5 mana. Search at (45,2) reveals a secret door. The scene at
(29,5) exposes terrain 31 with flags 34. The Linux regression checks
the two messages, every scene, all 64 maps and the final saved RNG.

Packaged Firefox restarted at (1,6), tick 24851, then descended and
restarted at (7,46) on Level 15, tick 24876, 11/11 HP, 1/5 mana and
7 XP. CASTLE2 loaded both downloads with RNG 5592955a and 45038ccc.
Level 15 SHA-256 `7bc5797696f01cc9e596714bb55314100b5c3bb3816a612bf7b2b52183e099ff`.
This remains a cross-build diagnostic.

## Equipped Level 12 to Level 13

The southeast step to (22,46) reveals the room in CASTLE2. Movement
previously rejected the empty threshold, then the scene refused four
tiles of terrain 72 with flags 38. The Linux regression checks every
scene request and compares all 40 maps with the original game.

Packaged Firefox restarted at (40,45), tick 22576, and descended to
(36,10) on Level 13, tick 22601, 11/11 HP, 2/5 mana and 7 XP.
CASTLE2 loaded both saves with RNG 54b42cce and 3ede9d4c. Level 13
SHA-256 `2898025e0fe06cdab69b869af160b552c7d287026b80bab040caca88c199d202`.
This remains a cross-build diagnostic.

## Equipped Level 11 to Level 12

From `fresh-equipped11.sav.gz`, three northeast steps and Heal Minor
Wounds let Éira escape the Adult Red Dragon. On turn eight the dragon
pursues its last known target. A random move there previously changed
the thief encounter and cost 311 copper. The 42 maps and random states
now match CASTLE2. The Linux regression checks the maps, final RNG and
unchanged balance of 3,568 copper.

Packaged Firefox restarted at (49,48), tick 21526, then descended and
restarted at (21,25), tick 21551, 10/11 HP, 2/5 mana and 7 XP.
CASTLE2 loaded both saves with RNG 48e358cc and 9b442280. Level 12
SHA-256 `fcf2cb1485532616c4030fad776f43fdcef69ed0b556cb070b2a4e308498ffb1`.
This remains a cross-build diagnostic.

## Equipped Level 10 to Level 11

From `fresh-equipped10.sav.gz`, attacking east lets the Eerie Ghost
reduce dexterity to 45 and strength to 56 before the Young Red Dragon
kills the character. The regression checks current and base attributes.
On the escape branches the dragon pursues the last seen position on
turn five. A random step here made an arrow at (42,20) miss instead
of dealing three damage. All 29 moves to the arrow and 74 moves to
the southern stairs now match CASTLE2 maps and RNG at every turn.
The Linux regression checks each map and both final RNG values.

Packaged Firefox restarted at (44,44), tick 20376, descended and
restarted on Level 11 at (12,59), tick 20401, 11/11 HP, 3/5 mana
and 7 XP. CASTLE2 loaded both saves with RNG 15f625b8 and 9f65959b.
Level 11 SHA-256 `925a5968b9b5de39342381810a2c6836cc74a5d5520767b04c9d689d9942f601`.
This remains a cross-build diagnostic.

## Equipped alternate Level 9 crossing to Level 10

From the same Level 8 northern landing, 73 moves lead to (12,11)
at tick 17601. Firefox descended to (51,44) on Level 9, then took
32 moves to (21,45), tick 18426. The Linux regression checks each
map against CASTLE2 and both saved RNG values c344844e and 2465d5c4.
The Level 9 landing is stored as `fresh-equipped9-west.sav.gz`.

Packaged Firefox restarted at all four stops including Level 10 at
(32,2), tick 18451, 11/11 HP, 3/5 mana and 7 XP. CASTLE2 loaded
all four downloads. Level 10 SHA-256
`ac4d9df8a60f048c7d7c057ee516f8f4f0336ba9d226e7f0e70a4ec422ea7006`.
This remains a cross-build diagnostic.

## Equipped Level 9 landing

From `fresh-equipped9.sav.gz`, the package regression checks three
fatal branches against CASTLE2. Two east commands end at -1 HP after
the Gruesome Troll's second hit. Southeast then east ends at -6 HP
after the Slime's acid attack. South, southeast and east misses the
Air Elemental before two Troll hits end the fight at -1 HP. All three
paths previously stopped with HTTP 409. The checks cover scene requests,
messages, coordinates, clock, signed health and final map.

## Equipped northern Level 8 route to Level 9

Firefox took the northern Level 7 route from the same landing, passed
the falling rocks and restarted on the stairs at (13,14), tick 15751.
CASTLE2 replayed those moves with the same map and RNG 78eb5308.
The descent produced `fresh-equipped8-north.sav.gz` at (54,52).

Turn two previously refused a Cave Bear at (26,35). Turn 35 exposed
terrain 31 with flags 34 and blocked scene rendering. The Linux regression
checks all 52 western route maps against CASTLE2, requests every scene
and checks the final saved RNG 06c2b14d. Packaged Firefox restarted at
(2,40), tick 17101, descended and restarted at (52,1) on Level 9,
tick 17126, 11/11 HP, 3/5 mana and 7 XP. CASTLE2 loaded both downloads.
Level 9 SHA-256 `3bd98a4c5c4e1998c4cfef1aa3fe68df6a0cb39bcf88b165455143fc189d2613`.
This is a cross-build diagnostic.

## Equipped Level 8 arrow trap and Carrion Creeper

The Level 8 download below is the uncompressed content of
`fresh-equipped8.sav.gz`. The arrow trap at (53,33) deals five damage
at tick 15901. The trap stays on the map. West of the trap, the player
recovers one HP before hitting a Carrion Creeper at (44,38). Four of its
six strikes hit and the character dies at (45,38), tick 16251. The
regression compares both maps and combat messages with CASTLE2 and
checks the random state saved after the arrow. Neither encounter
should return HTTP 409. This branch ends before the Level 9 stairs.
Reloading the post-arrow save and casting Heal Minor Wounds delays
death until tick 16401. CASTLE2 and the managed regression agree on
the second attack, final map and signed health of -1.

## Equipped Level 7 to Level 8

From `fresh-equipped7.sav.gz`, the northern route reached a falling-rock
trap at (27,32) and returned HTTP 409. CASTLE2 clears the spent object
from the tile even on a miss. The Linux regression checks the message,
8 HP, tick 15301, full map and saved random state against that trace.

On the southern route Firefox used Heal Minor Wounds and reached the
stairs at (14,53). The Level 8 download restarted at (48,19), tick 15526,
with 11/11 HP, 2/5 mana and 7 XP. Its SHA-256 is
`102c38d2ce2b08e5e9c87d5a14f3eaef75805d287e91dabe6537c9a22b7c8c61`.
This remains a cross-build diagnostic.

## Equipped Level 6 to Level 7

From `fresh-equipped6.sav.gz`, two north inputs end in a fatal Gray
Wolf bite at tick 13901. The other branch uses three northeast steps,
eleven north and two northeast. The Linux package regression covers the
bite and checks all 16 escape maps against CASTLE2, including the distant
Hill Giant turns previously refused by the scheduler.

Firefox restarted at (11,33), tick 14226, then descended and restarted
on Level 7 at (62,45), tick 14251 with 7 XP, 6/11 HP and 3/5 mana.
CASTLE2 loaded both downloads with RNG 595319b7 and 533a4c7a respectively.
Level 7 save SHA-256 `4c3ccdb51042af439cf90f2fb9e5d7a6673679989fe86ba68c87cdf71f0f970e`.
This continues the equipped diagnostic across builds.

## Equipped Level 5 to Level 6

From `fresh-equipped5.sav.gz` the southwest branch ends in two Shadow
hits. On the western route the Shadow and species 31 retain the target
column after clearing its row. Heal Minor Wounds between attacks let
Éira destroy the Walking Corpse and earn 7 XP. CASTLE2 uses the undead
destruction message for this opponent. The Linux regression checks
both branches and compares the stair map and RNG with native play.

Firefox restarted at (27,43), tick 13801, then descended and restarted
on Level 6 at (6,49), tick 13826, 6/11 HP and 3/5 mana. CASTLE2 loaded
both downloads with RNG 16520e1d and f44dbbd4 respectively. Level 6
save SHA-256 `f23897c73eb5ee355af63fe9ec2d1638666e5fae01fdf41c8a194f31871e41f8`.
This continues the equipped diagnostic across builds.

## Equipped Level 4 and Level 5 after the town trip

Firefox moved east from the healed save and descended to (8,17) on
Level 4 at tick 11776. CASTLE2 loaded the download, but C# rejected
the fifth floor in the cache table. The loader now accepts a contiguous
town return through the highest visited floor. The Linux package check
uses `fresh-equipped4.sav.gz` and rejects a missing Level 1 corridor.

Attacking east ended in two Dust Elemental hits and -10 HP in CASTLE2.
Taking three north, four east, four south, one southwest and eleven south
instead reached (11,30) at tick 12351. The elemental kept its previous
target column after clearing its row. The package check compares both
branches and the stair map and RNG. Firefox saved and restarted there,
descended and restarted again at (59,17) on Level 5. CASTLE2 loaded
that download at tick 12376 with 9/11 HP, 4/5 mana and RNG e41380a5.
Save SHA-256 `04ea9b589f08e43601e3c32a21c4714140b68e331864cd2fc55a9812846323fd`.
This remains a diagnostic across builds.

## Reading the purchased healing book

The market sets the identification bit on the book. The item matcher now
accepts that bit while retaining the tier, price and effect checks. The
Level 2 Use command reads the selected bag book after reload. The Linux
release check covers consumption, learning and persistence, plus the fatal
alternative of reading after descending. CASTLE2 gives the adjacent Slime
two attacks during the 100 ticks spent reading, leaving Éira at -4 HP.

On the safe branch Firefox read Heal Minor Wounds at tick 11651, saved,
restarted and descended. After the Slime hit, casting restored 6/11 HP
to 11/11. Firefox restarted again at (11,5), tick 11726 with 4/5 mana.
CASTLE2 loaded the download with RNG da6fd86f and map SHA-256
`38083a49d64cf2c5aca1c5c1bbbd2486505908c4b03bcd95284ad5fed278f7c7`,
matching the original read, descend and cast sequence.

## Fresh Level 3 market return

Firefox on the Linux package climbed from the original Éira Level 3
download, returned to town and sold the equipped amulet for 12,000 copper.
Buying Heal Minor Wounds, leather armor, an iron helmet, a long sword and
a medium iron shield left 3,568 copper. All four equipment pieces were
equipped normally. The healing book stayed in the bag with no Use button.

At tick 11551 the browser download matched the public command replay
byte for byte (`fresh-market-return.sav.gz`, uncompressed SHA-256
`2e2d531832ea831d2ba178828491a577421e33cb9ad29ae29b7c288d9491dad9`).
The loader now accepts the complete four-floor return. The descent saves
and clears Level 2 before restoring Level 3 even with archway slots 1 and 2.
The package check reloads between descent, ascent and another descent.

Firefox restarted on both sides of the stairs. CASTLE2 loaded the second
download at (11,5), 6/11 HP, tick 11576, RNG d7544954 with the same map
as descending in CASTLE2 from the first download. This diagnostic starts
from an earlier build and does not prove a single-build campaign.

## Fresh Level 3 Slime and Resist Acid

The initial Level 3 Firefox download is preserved as `fresh-road3.sav.gz`.
East and two unarmed attacks south end in death at tick 3076. Casting
Resist Acid after the east step instead leaves Éira at 9 HP. Three south
attacks leave 6, 6 and 4 HP. The last hit reports Slime immunity.
The Linux release check covers both routes and the protected save RNG.
Firefox restarted the protected save at (12,5), tick 3176. CASTLE2 loaded
the same download with the native map digest and RNG 9cadd27d. Both show
7/5 mana after casting, as observed in the original. This is a diagnostic
from the same character before the Level 4 descent.

## Fresh Episode II occupied Level 5 landing

A Goblin shares the up stair at (16,45). CASTLE2 attacks it on Climb Up.
Firefox saved after that hit at tick 4126. A second climb after restart
ended in death at 0 HP, tick 4176. The stair connection remains untested
while occupied. Unconnected stairs still fail without changing the save.

On a separate replay, Climb Up, three south and three north moves killed
the Goblin. Firefox saved and restarted with 1 XP and 3/11 HP at (16,47).
CASTLE2 loaded both downloads with the native route maps and random
states (103e1b05 at tick 4126 and 1452d691 at tick 4326). Two more
north attacks reproduced the Goblin Fighter hits at ticks 4376 and
4426, ending in death. These are diagnostic branches from the same save.

## Fresh Episode II Level 5 northwest scene

From the landing, eight west, fourteen north, two east and one southeast
move expose species 54 at (12,23) on terrain 97, flags 7. The executable
renderer rejected this overlay at tick 4701. The fallback then reported
unrelated terrain 60. The package regression checks icon 335 over bitmap
29 on both passes, including the mirrored move to (12,24) and death.
After two more east moves Firefox saved and restarted at (13,32).
CASTLE2 loaded that download with 4/11 HP, tick 4751, RNG e381e655 and
the same map digest as the native route. Southeast then ended this
diagnostic in a Young White Dragon death at tick 4801.

## Fresh Episode II Level 5 Giant Bat

From the landing, 19 east moves reach (35,45). A further east input is
blocked without advancing time. Seven north inputs finish at (35,40).
The second attack on the Giant Bat previously returned HTTP 409 for
flags 0x0187. CASTLE2 records the wounded bat at 3/5 HP with byte 26
set to 0xf6 before the Wolf-Man ends the run. The package regression
checks both combat messages and maps, plus the pre-death save RNG.
Firefox confirmed 2/11 HP at tick 4726 and death at -3/11 HP at tick
4776 after omitting the blocked input. This diagnostic ends in death.

## Fresh Episode II Level 5 western route

From the Level 5 landing, eight west, ten north and seven east moves
end in death at (14,35). CASTLE2 first diverged at tick 4601 when a
Gray Wolf chose (21,35) instead of (19,37). Species 104 also tries
the vertical alternative first at tick 4651. The Linux release check
compares the map and RNG before combat and the map, messages, clock
and HP after attacking the Young White Dragon, previously HTTP 409.
Firefox confirmed the death at tick 4726 with -3/11 HP. This branch
ends here and has no post-death save.

## Fresh Episode II Level 5 eastern route

From the same Level 5 landing, ten east and four north moves reach a
Gray Wolf at (26,41). The last move previously returned HTTP 409.
The Linux release regression compares the attack and Pale Wraith response
with CASTLE2, including all five messages, map digest and random state.
Firefox reloaded its download at (26,42), tick 4451, 1/11 HP and 3/5 mana.
CASTLE2 loaded that save with the same map and RNG `7091be58`.
This diagnostic does not establish survival to Level 6.

## Fresh Episode II Level 5 Goblin

The Level 5 Firefox download is preserved in `analysis/fixtures/fresh-road5.sav.gz`.
After three south moves and two interrupted searches, species 47 now pursues
the remembered target at (24,29). Wandering to (24,27) consumed an extra
random draw and left the player with 1 HP instead of 3 after attacking north.
Turning north twice immediately after the three moves also reproduces the
original Goblin miss at tick 4226 with 4 HP, previously refused with HTTP 409.

The Linux package check covers both branches. Firefox `--fresh-road5`
saved and reloaded the search branch. CASTLE2 independently loaded that
download at (16,48), tick 4301, 3/11 HP, 5/5 mana, RNG a2eefe48.
Save SHA-256 `02a55df6d0c3a08f686c9e0b94ac3f2718d53c74d04d64af7060f3f218f91214`.
This continues the diagnostic across builds. Single-build campaign proof remains open.

## Level 5 after a Level 4 reload

The earlier death remains recorded below. On a later Linux package
Firefox `--fresh-stairs4` reloads the Level 4 road checkpoint. It turns
northeast, crosses the bridge and saves at (36,26) with 5 HP. The map
and both actor paint passes now cover the mirrored creature on tile 99/6.

**Intentional safety difference.** The down-stair symbol at (36,26)
has no Level 4 connection. CASTLE2 entered invalid level 56 at (0,0).
The C# regression requires HTTP 409 and byte-identical saves before and
after the refusal. The recorded exits to Level 5 are (30,20) and (12,9).

The second Firefox segment uses the first download, turns west and
takes the passage to (30,20). Species 47 follows its remembered target
instead of wandering at tick 4026. Species 3 retains its target column
after clearing the row. The regression checks the CASTLE2 map and RNG
at tick 4051. Both Firefox saves reloaded in fresh processes.

A further browser descent reached Level 5 at (16,45), tick 4076, 3/11 HP,
5/5 mana and zero XP. Firefox and CASTLE2 both loaded the download with
SHA-256 `88b6b34dfd2c63b69fd2d1113cbde2c42d517029bd6d23e5a62eb61e0d66df3c`.
This is a continuation across builds. Single-build campaign proof is open.

## Fresh Episode II Level 4 road

Firefox 162 created Éira with 60/60/60/50 on the Linux x64 package.
She descended to Level 3 at (11,5), took the east stairs to Level 4 at
(39,52) and saved at (44,48), tick 3151. The uncompressed
`fresh-north4.sav.gz` has SHA-256
`3f57f4b155b23cf1b4c971ba49759d94740085c8fd74c337815ba092886e297e`.

The first run lost scene updates on the northwest road. The Giant Red
Ant reduced HP from 11 to 4 at tick 3351. The Evil Warrior killed Éira
at tick 3551 with -4 HP. CASTLE2 reproduced both attacks and all 16 maps.
The renderer now accepts actor draws on terrain 4/6 and the mirrored
species 98 draws on 98/6 and 3/6. The package check compares both paint
passes and the sequence of map hashes. Firefox `--fresh-north4` replayed
the download through death without a scene error. This campaign ended
in a loss. The Episode I protocol remains frozen at `5cbe4a08`.

## Episode II replay from Level 27 to Level 3

`--landing27-to-3` chains Firefox downloads on the published Linux build.
The run resumed from the gas527 download after a message timing assertion.
The secret door check now waits for the action to finish. The corrected
dragon pursuit changes the return map and random state on Level 26.
CASTLE2 confirmed both from the pre-stair save. The older `--return-helm`
and `--helm-keep` checkpoints remain separate historical regressions.

On Level 19 the Eerie Ghost retains its target column after clearing
the row. The Phase Door regression checks the resulting native map,
clock, position and random state. All 23 ascents from Level 26 to Level 3
passed fresh-process reloads. CASTLE2 loaded the 137294-byte Level 3
download with Surtur defeated, one Helm, 60/60/60/50, 1243 XP, 36/36 HP,
9/25 mana and tick 163995. Its SHA-256 is
`044412576986b2ec32cf593f12c15668e865c974d422159af7d443c734271387`.

Phase Door from `shade-return603.sav.gz` now renders at (16,22), tick
164045. CASTLE2 1088:089e gives 61/39 the exposed glyph recipe with
object selector 22 and 25/6 the grey fill. A controlled 1088:03e0
probe on 10/34 with facing 6 shows two mirrored bitmap draws.
The regression checks both C# composites, the glyph and fill, plus
the native map and random state. Pixel equality remains unverified.
The alternate path `2rrp` reaches (17,22) at tick 164170. CASTLE2
paints terrain 19/46 with white and icon 5. The regression checks
that pair on the down stairs at (31,19) with object index 68 and
compares the map and random state after the cast.
After `r11rrrpp` the native map and RNG match at tick 164482. A controlled
CASTLE2 probe with terrain 8/6 and facing 4 shows two reversed bitmap
draws. The scene regression checks both green fills and mirrored icons
at (12,19).
The stair approach `2rp2hhp77` leaves 20 HP opposite the Manticore
with flags 0x0187. CASTLE2 and Release agree on the pre-attack map
and RNG. One more west attack hits, then five of six tailspikes hit
and kill Shade at exactly zero HP, tick 164445. The regression checks
the combat text, death reason and final map.
Casting Sleep instead keeps the Manticore inactive on two failed attacks.
CASTLE2 and Release agree on both White Wolf attacks, then the hit
that wakes the Manticore and the fatal tailspike at tick 164595.
The regression checks the message, HP, clock and map on each turn.
The surviving route uses `2rp8rhp9`. Phase Door lands on the stairs,
avoiding the Manticore. The published renderer now accepts the same
Level 3 actor tiles 10/34 and 8/6 that the development renderer checks.
Firefox 162 passed `--return3-to-ending` on the self-contained Linux
package. It downloaded and reloaded Level 2, Level 1, town, the keep
and the page 26 ending in fresh processes. The Jarl and shade text
checks passed. CASTLE2 loaded the final Firefox download at (3,5),
tick 170670, with story flags 24–26 set, one Helm, Surtur defeated,
60/60/60/50, character level 6, 1243 XP, 36/36 HP and 10/25 mana.

The uncompressed `shade-ending603.sav.gz` is 141844 bytes with SHA-256
`3d88318e4751ff34dd0043868b7825d4299b70aa4f146ef7b3da24965fcb599c`.
The longer `--landing27-to-ending` starts from the earned Level 27
landing. A single-build replay from character creation remains separate.

## Earned fresh Episode II ending in Firefox

The published Linux x64 build passed `--helm-keep` in Firefox 162.
It loaded the earned Level 2 download, visited the Jarl, restarted
from the page 25 download and returned to the shade. CASTLE2 consumes
the queued east step on leaving the keep. Restoring Level 2 resets
actor deadlines before the entry turn. The White Wolf steps south
once and Shade walks around it. The first visit advances the restored
shade event without repeating page 3. The next visit shows page 26.

The browser checked the throne and Helm text, closed the story, saved
and reloaded in a fresh process. CASTLE2 loaded that download with
pages 24–26 seen, Surtur defeated, one Helm, unchanged base attributes
60/60/60/50, character level 7, 1253 XP, 32/44 HP and 29/29 mana.
Position (3,5), tick 172120, RNG bytes `b2bbcc44` and the map match
native movement from the Level 1 approach. The uncompressed
`shade-ending726.sav.gz` is 140962 bytes with SHA-256
`346f20918e15341f094eab42dbe30859f2acfd309708841b5f26c1c20e49b08a`.

This completes the ending segment of the earned fresh campaign across
successive published builds. A full replay on one release build and
the earned Episode I import remain separate checks.

## Returning to the Jarl with the Helm

Firefox `--helm-keep` on the self-contained Linux build starts with
the verified Level 2 download. The Huge Ogre follows Shade through
the corridor. Queued Resist Acid effects expire during the walk through
Level 1 and town. The Level 1, town and keep downloads each reloaded in
a fresh process. The town fixture records continuous travel across the
month boundary. An extra save and reload just before that boundary
changed byte 1577 from 29 to 27, consistent with a shorter allocated
effect queue. CASTLE2 and C# agree on the active count after expiry.

The keep showed page 25. CASTLE2 loaded the resulting save at (27,23),
tick 168720, with pages 24 and 25 seen, page 26 unseen, Surtur defeated,
one Helm, character level 7 and 1253 XP. The 141018 uncompressed bytes
of `shade-keep625.sav.gz` have SHA-256
`5ba22214e18d80333ed9047fc9bde4ecc05af9d0d544b84208d62bf6c46e55aa`.
The Jarl directs Shade back to her grandfather on Level 2. This is
still an intermediate save. The final visit is recorded above.

## Returning with the Helm through Level 2

The published Linux build with the Level 3 changes in `df868749`
passed Firefox `--return-helm` from Level 26 through Level 2, including
24 fresh-process reloads. The Goblin Fighter kill earned character
level 7 and Shade learned Heal Medium Wounds. The Level 3 and 2
downloads matched the committed fixtures byte for byte.
CASTLE2 loaded Level 2 at (9,14), tick 165770, with 1253 XP,
28/44 HP, 29/29 mana, one Helm and Surtur defeated.
The 137882 uncompressed bytes of `shade-helm602.sav.gz` have SHA-256
`89014d4f3a41a10f16d9e0622ca05e1244d3b145c79e12e265e0f35e3d1092a4`.

## Returning with the Helm through Level 5

Firefox `--return-helm` on the Linux package from `516ff480` completed
21 ascents from Level 26. Each download reloaded in a fresh process.
A westward attack on Level 8 killed a Wild Dog and raised XP to 1246.
CASTLE2 loaded the Level 5 download at (39,5), tick 164195, with
39/39 HP, 7/25 mana, the defeat flag and one Helm of Storms.
The 135623 uncompressed bytes of `shade-helm605.sav.gz` have SHA-256
`4d51d595ca47069491523cdea95a7ea4f0f454f690f1fd515fff97a550cd7198`.

Subsequent diagnostic play reached Level 3 via `4p88p6p5p6p9` and
`6p119`. The Level 5 and 3 regressions exercise species 101, 96,
99 and 95 after losing sight of Shade. Firefox subsequently verified the Level 3 fixture.

## Returning with the Helm through Level 15

The Level 20 route reached the western stairs. The failure occurred
on entry to Level 19 when an overdue species 118 turn was rejected.
The same condition occurs on one Level 16 arrival. The release checks
compare both ascents with CASTLE2 for position, clock, RNG and map.

Firefox `--return-helm` continues from Level 20 through five more
ascents with a save and fresh-process reload on each floor. Shade
arrives on Level 19 with 24 HP and heals on the way to Level 18.
CASTLE2 loads the Level 15 checkpoint at (20,18), tick 161095, with
39/39 HP, 7/25 mana, 1243 XP, Surtur defeated and one Helm of Storms.
The 130809 uncompressed bytes of `shade-helm615.sav.gz` have SHA-256
`7d324361193fb106e0f17d1ee49a1c34ef84723633d51ea5fa48d80657ad4e57`.

## Returning with the Helm through Level 20

Firefox `--return-helm` chains the Level 26 download through six ascents
on the published Linux build. Each save reloads in a fresh process.
CASTLE2 loads the Level 20 save at (19,41), tick 158445, with 1243 XP,
39/39 HP, 17/25 mana, Surtur defeated and one Helm. Base attributes
remain 60/60/60/50 and current attributes are 42/41/30/31.
The uncompressed `shade-helm620.sav.gz` is 128541 bytes with SHA-256
`31f3a4066911820390de93d329bf4abd2b27c59329b1f64599fc8d02acfd6c0f`.

The Level 26 and 25 pursuit checks compare Phase Door destinations,
clock, map and RNG against CASTLE2. Fire Elementals could reject the
turn and dragons could wander after losing sight of Shade. The first
route search exhausted 49 steps on Level 20 without reaching Level 19.

## Bringing the earned Helm back to Level 26

Firefox `--helm626` starts from the earned Helm pickup. Shade moves
north twice and east once before confirming overdraw for Phase Door
and Resist Acid. Three heals restore full health. After replenishing
mana, three Phase Doors bring her next to the stairs at (12,58).
The release reloads on Level 26 at (3,25), tick 156120, with 1243 XP,
39/39 HP, 42/25 mana and exactly one Helm of Storms in the bag.
CASTLE2 confirms the defeat flag, one Helm and unchanged current
attributes 42/44/30/31. The uncompressed SHA-256 of
`shade-helm626.sav.gz` is
`ac93a54ab233e9e93d40f4dce02212ad98832f5d05631821e37551e2e9f10607`.

## Earned Surtur defeat and Helm of Storms pickup

Published Firefox `--helm627` starts with Shade's earned 48 HP Surtur
checkpoint on Level 27. After repositioning and alternating Lightning
Bolt and Magic Arrow, Surtur has 10 HP at (24,48). Shade has no mana.
Confirming overdraw on the final Lightning Bolt opens story page 24
at tick 154320. Shade survives and walks north onto the dropped Helm
of Storms. Get Items transfers exactly one Helm to her bag.

The route verifies the story, pickup, 1243 XP, 15/39 HP, −3/25 mana
and tick 154345. Firefox saves and reloads in a fresh process. Repeated
downloads match `shade-helm627.sav.gz` with uncompressed SHA-256
`a69ae5cab3a7021bbd6acd8aec315667e5b91a920f2f5ebb17daed677c5481dc`.
CASTLE2 reads defeat flag 1, no Surtur in the roster, one type 9/8
Helm and base attributes 60/60/60/50. Overdraw reduced current
Constitution from 40 to 30. Current attributes are 42/44/30/31.

This is the fresh character's boss defeat. The return to the keep and
ending remain open, as does the separate earned import campaign.

## Surtur at 48 HP and the unseen doorway on Level 27

Published Firefox `--pursuit627` starts from the volley checkpoint.
The route uses Resist Acid 58 times. Its signed mana cost raises Shade
from 7 to 123 mana despite the displayed maximum of 25. Surtur returns
to 250 HP during preparation. The next two Firefox routes land 30
Lightning Bolts in total, using Phase Door and movement to stay alive.

The first shot in `--wounded627` previously stopped scene rendering at
tick 152720. A Spiked Devil occupies (29,38) on unseen terrain 17.
CASTLE2 paints a white background and a mirrored actor without the door
symbol. The release regression checks the background and species icon
348 at that tile. The two Firefox downloads match the fixtures and
reload in fresh processes. CASTLE2 loads the second with Surtur at
(32,41), 48 HP and zero gates. Shade is still level 6 with 899 XP.

| Save | Tick | HP | Mana | Surtur HP | SHA-256 before compression |
| --- | --- | --- | --- | --- | --- |
| `shade-pursuit627.sav.gz` | 152670 | 13/39 | 66/25 | 140 | `3b8e8f58451de4fdd172667d0c05e3ac4f53c4e8d2778340734c2ffa58f2e3c1` |
| `shade-wounded627.sav.gz` | 153595 | 22/39 | 22/25 | 48 | `5f48b64a56ec126c91dc0b528b62445e1267ac7aca7cca8c75d31d8c2aeda085` |

## Pursuit and Surtur in the east corridor on Level 27

Published Firefox `--fire627` defeats the Fire Elemental for 60 XP.
From that save, `--phase627` restores mana and casts Phase Door four
times. The fourth cast previously failed with HTTP 409. CASTLE2 moves
species 16 from (50,25) to (49,24) with target bytes ff 32. Fresh
Level 27 accepts this cleared target row and the release test compares
the full map and RNG at tick 146970.

Firefox `--volley627` checks five Lightning Bolt hits on Surtur and
escapes with Phase Door. CASTLE2 reads Surtur at (51,47) with 224 HP
and zero gates from both the download and a fresh C# process's resave.
All three routes compare download bytes and visible state after restart.
Shade has 899 XP and 39/39 HP in all three. Surtur can regenerate.

| Save | Tick | Mana | SHA-256 before compression |
| --- | --- | --- | --- |
| `shade-fire627.sav.gz` | 146170 | 1/25 | `20f92c0df766c3d48fd1d02cd074eae2b149d838d8340b628d443df59f0335d3` |
| `shade-phase627.sav.gz` | 146970 | 21/25 | `782191a7c274d519cdca3d18d1e3ef7904c2610e281296f5b30890a75dca2514` |
| `shade-volley627.sav.gz` | 148170 | 7/25 | `f4b8600b0d5e1cd7afcae6093e684840f2353642a35968c3212de8b9ef67becc` |

## Keeping maximum HP through the Level 27 Vampire fight

Published Firefox `--east627` starts from the 774 XP corridor checkpoint.
After restart the westward melee previously stopped at tick 143995.
Fresh dungeon melee now processes annual recovery after actor turns.
The release regression checks CASTLE2's message order, 32/32 HP,
Dexterity 31, map and RNG at tick 144045. Firefox confirms the rollover.

From the same eastern save, `--safe627` instead fires ten Magic Arrows
in three volleys while moving east between them. Shade defeats the
Vampire without losing maximum HP. CASTLE2 reads the resulting save at
(31,12) with current attributes 42/44/40/31 and Surtur at (32,31)
with 250 HP and no gates. Both Firefox routes check the download bytes
and visible state across fresh processes.

| Save | Tick | XP | HP | Mana | SHA-256 before compression |
| --- | --- | --- | --- | --- | --- |
| `shade-east627.sav.gz` | 143545 | 774 | 39/39 | 25/25 | `dba792264804627de0bbcbd9af47a8c9bfc9d674cdbb65a6462ff555bda6dfb7` |
| `shade-safe627.sav.gz` | 144645 | 839 | 39/39 | 18/25 | `5c039169827225fc6e62757f811eff8ca41220bee8c4222d184238038b7ec37a` |

## Level 27 Vampire melee and a spell across the year boundary

Firefox `--archer627` branches from the 774 XP corridor save. Attacking
northwest at (23,19) previously returned HTTP 409. The same Vampire
record as on Level 23 now uses the existing melee handler. CASTLE2 and
the release check agree on the miss, resisted touch, 37 HP, map and RNG
at tick 143145. Ten Magic Arrows destroy the Vampire for 65 XP. Its
touches reduce maximum HP to 16, so retain the 39 HP branch for Surtur.

Two published Firefox downloads and a continuous API replay match
`shade-archer627.sav.gz` at tick 143995. The uncompressed SHA-256 is
`4e9375d582029667bbb36c1facc0926d6f6349cad480ebd99d5047ba4f539407`.
An extra save/load before melee changes serialized handles, so the
byte comparison uses the same uninterrupted sequence from the corridor.

After restart, Resist Acid crosses tick 144000. Fresh dungeon actions
now run the existing annual recovery after actor turns and expiry.
The release test checks CASTLE2's messages, 13 mana, current Dexterity
31, map and RNG at tick 144045. Firefox checks mana and the recovery
message. Imported characters still use their existing calendar rules.

## Clearing the corridor to Surtur on Level 27

Firefox `--devil627` escapes the Vampire, recovers to full health and
kills a second Spiked Devil with seven Lightning Bolts while retreating
north. Two published runs reproduce `shade-devil627.sav.gz` byte for byte.
Its uncompressed SHA-256 is
`79c29de41f550ff230b7a18a66a35d492fd660a7e2d472cf5ca7e7dc9f0317e1`.
CASTLE2 loads Shade at (20,27), tick 142795, with 774 XP, 39/39 HP,
6/25 mana and unchanged current attributes 42/44/40/29.

After restarting, Firefox confirms both remaining bolts hit Surtur
without costing Shade health. CASTLE2 reads the corresponding API
replay at tick 142895 with Surtur at (20,29), 234 HP and no gates.
The saved checkpoint precedes the volley because it spends all mana.

## Vampire pursuit after the Spiked Devil on Level 27

Published Firefox `--vampire627` takes Shade from 654 to 714 XP with
seven Lightning Bolts and one Magic Arrow. Two Phase Doors with Resist
Acid and Heal Minor Wounds between them leave her at (24,24), tick
140920, with 10/39 HP and 2/25 mana. The download matches
`shade-vampire627.sav.gz` byte for byte. Its uncompressed SHA-256 is
`b3408515734f1822e799ed977a058331d6cf9d219edafe989418f863a43cb762`.

After restart, casting Resist Acid previously returned HTTP 409. CASTLE2
moves the Vampire from (23,19) to (24,20) with target bytes ff 17.
Fresh Level 27 now accepts this cleared row for species 76. The release
test compares the whole map and RNG with CASTLE2 at tick 140970.
Firefox confirms the turn completes with 4 mana. This checkpoint is
still dangerous with a second Spiked Devil approaching.

## Surtur spends his last two gates on Level 27

Firefox `--escape627` starts from the northern checkpoint and checks both
gate messages on consecutive eastward moves. A Spiked Devil leaves Shade
at 10/39 HP. Two Phase Doors, four heals and five Resist Acid casts bring
her to (18,14) with 39/39 HP, 25/25 mana and 654 XP at tick 140295.
The test restarts the published app and compares the download byte for
byte with `shade-escape627.sav.gz`. The uncompressed SHA-256 is
`5a3f64bf1bd74eb1df9a51eb0836033c2a1a81de98bec8ca2f2368d404a47642`.

CASTLE2 loaded both checkpoints. Surtur (actor 131) moved from (22,18)
to (20,36) with 250 HP throughout both snapshots. His gate counter at
actor offset 30 fell from 2 to 0. Shade's current attributes remain
42/44/40/29. Surtur can still attack and the summoned enemies remain.

## Returning north on Level 27

Firefox `--north627` loads the Barrow Wight save and casts Resist Acid
14 times followed by 14 Phase Doors. Shade reaches (9,21) at tick 139420
with 654 XP, 39/39 HP and 21/25 mana. Two published runs produced identical
downloads and preserved the visible state across fresh processes. The API
replay matches byte for byte when it requests the scene after each cast.
CASTLE2 loads the save with base attributes 60/60/60/50 and current
attributes 42/44/40/29. Surtur remains alive with 250 HP.

The uncompressed SHA-256 of `shade-north627.sav.gz` is
`6b34117bdb261e84445467201a0e14eb7e5e2ee3373c4bfff37009287211fa48`.

## Level 6 and Lightning Bolt on Level 27

The release check casts Phase Door three times from the Blue Dragon
save. CASTLE2 moves species 4 north from (29,50) with a cleared target
row and retained column. The port now matches the map and RNG at tick
136920 instead of refusing that turn.

Firefox `--rank627` takes a different route from the same save. Shade
defeats the Abyss Wraith and learns Lightning Bolt. After restarting at
(18,52), six bolts kill the Barrow Wight. A second restart preserves the
result. CASTLE2 reads both downloads with base attributes 60/60/60/50.
The reduced current attributes reflect the undead attacks.

| Save | Tick | XP | HP | Mana | Current attributes |
| --- | --- | --- | --- | --- | --- |
| `shade-rank627.sav.gz` | 137720 | 614 | 39/39 | 25/25 | 46/44/47/33 |
| `shade-bolt627.sav.gz` | 138020 | 654 | 39/39 | 7/25 | 42/44/40/29 |

The uncompressed SHA-256 values in order are
`a9d157e8dd998c75bf1423617895662efdcd3421e98c47ef74909f7a39c8cfda`
and `5bb7293b3e7e7024ba18495efbc1bda112f918d97d3f2e79e695db72c0dc6c86`.

## Very Old Blue Dragon in the Level 27 corridor

From the Green Dragon download, eight east steps used to refuse melee
with the Very Old Blue Dragon. The release regression checks CASTLE2’s
miss, lash, trample and two acid resistance expirations in that order.
Shade has 17 HP at tick 135620, RNG bytes `03ea8ab1`.

Firefox `--blue527` instead casts Shield, steps east twice, retreats
one tile and fires Magic Arrow from (32,56). CASTLE2 and the port award
95 XP for the killing shot at tick 136320 with identical maps and RNG
bytes `ca3353e2`. After restoring mana, Firefox and CASTLE2 both load
544 XP, 35/35 HP and 21/21 mana at tick 136770. The uncompressed SHA-256
of `shade-blue527.sav.gz` is
`89390219e68d05f631c1b6c4ddc923a6d6b2c73534e7c81b603da0b26a6f3fad`.

## Very Old Green Dragon in the Level 27 corridor

Firefox `--green527` starts from `shade-gas527.sav.gz`. The renderer
previously refused the broken door at (49,57) when a dragon occupied it.
The release check verifies the door and both successive dragon icons.
Shade retreats west, casts Shield twice and fires 15 Magic Arrows.
CASTLE2 and the port both award 90 XP for the last shot at (32,56),
leaving 7 HP and 3 mana at tick 134445 with RNG bytes `fe569c17` and
map SHA-256 `dcc79a724d11a1d43f0c3bc85d38ef6611ac3dffb816f09458d778f4fce99f30`.
After healing, Firefox restarts at (31,56) with 449 XP, 35/35 HP and
20/21 mana. CASTLE2 reads the same values at tick 135395. Uncompressed
SHA-256 for `shade-green527.sav.gz` is
`a0a2531921912344b90f33afada15a2ade5a91d18b9640675fba90b4d25f40c1`.

## Level 27 secret door and slowing glyph

From the Firefox gas disarm save, three searches reveal a secret door
and end when a dragon breaks through. The release regression retreats
west to (30,56). CASTLE2 shows species 45 pursuing the remembered
(47,57) tile, then clearing its target row while retaining column 47.
Random wandering in its place changed subsequent creature turns.
After the one-use glyph slows Shade, both runs end at tick 133632 with
RNG bytes `5163cd08` and map SHA-256
`e44b996a139d368f9fd2514c219b2a591b5394e22370a879fdd5a35c14396c26`.

## Level 27 slowing gas

At (45,57) the fresh campaign previously refused the hidden gas trap.
The release regression loads `shade-earth527.sav.gz` and walks east,
west, east, east, saving and reloading between steps. CASTLE2 and the
port match all four clocks, maps, messages and RNG states. The first
crossing costs 37 ticks and the second raises the cost to 50.

Firefox `--gas527` instead searches, disarms on the second attempt and
crosses the cleared corridor in four 25-tick steps. Firefox restarts
with 359 XP. CASTLE2 reads (48,57) at tick 131620 with the same XP.
The uncompressed SHA-256 of `shade-gas527.sav.gz` is
`de0728ab080718aedf360d3a8b367100e465f56aeaa66d456e648282130baf3d`.

## Earth Elemental on the Level 27 southern corridor

Firefox `--earth527` starts from `shade-gates527.sav.gz`. Shade retreats
east between volleys of Magic Arrow. The final shot at (43,57) previously
failed when the port tried to read the Earth Elemental’s death text.
CASTLE2 and the port now report “The Earth Elemental is dead!” and award
65 XP. At tick 129070 both have 5 HP, 6 mana, RNG bytes `7550f695` and
map SHA-256 `3f345a212b0801b015aa83e21d9388e2dc06142b430280999e34b91f8eddef12`.
After healing, Firefox restarts at 35/35 HP and 20/21 mana. CASTLE2 reads
the download at (44,57), tick 129720, with 356 XP. Uncompressed SHA-256
for `shade-earth527.sav.gz` is
`f22a7ac9a6d65c653811e87fc6d60c69f5521fb57ed98aaec7ba9e5adb08d4dc`.

## Surtur’s first three gates on the Level 5 route

Firefox `--gates527` loads `shade-lure527.sav.gz` and aims Magic Arrow
at (19,15). CASTLE2 and the release API both report a hit and two gates,
with identical maps and RNG bytes `2120a6b3` at tick 126545. Surtur
regenerates to 250 HP. Firefox closes page 23, draws a third gate while
moving southeast, then escapes west and casts Phase Door. The restart
at (20,34) retains 35/35 HP, 20/21 mana and 291 XP. CASTLE2 reads the
download at tick 127470 with Surtur at (31,12) and two gates remaining.
The uncompressed SHA-256 of `shade-gates527.sav.gz` is
`d187ea0fb6463bde76956d78b70ec8a959db1579a865bbf6c4363665b0980ab1`.

## Level 27 pursuit after Surtur’s whirlwind

The release API regression `check_surtur_whirlwind` starts from the Firefox
`shade-cross527.sav.gz` download. Two Phase Door casts and northwest then
northeast steps put Shade at (15,9) with 9 HP. Sleep Monster aimed at
(15,6) hits an immune Abyss Fiend. Species 119 has reached a previous
target and cleared only its row. CASTLE2 moves it from (25,6) to (24,7)
and the port now does the same. Both finish at tick 126245 with 8 mana,
RNG bytes `9bf8507b` and identical map SHA-256. A follow-up Magic Arrow
hits Surtur in the port, but an Abyss Fiend kills Shade that turn.
With story page 23 loaded, CASTLE2 confirms the arrow, gate, burns and
two Fiend hits. The first Fiend tries the other side of the row toward
Shade before stepping back. It moves to (17,8) instead of (15,6).
Both maps now hash to
`f53fc27e7bb74056c3f23574030ce28b86bd57282a4be29258f0e7466b94b4b5`
at tick 126295, with -12 HP and 7 mana.

Firefox `--lure527` takes a different route after the whirlwind. Shade
retreats, heals twice, casts Phase Door and heals twice more. The fresh
process restores 35/35 HP, 8/21 mana and 291 XP. CASTLE2 reads the
download at (21,17), tick 126495, with Surtur at (19,15) still at 250 HP
and the nearest Abyss Fiend at (14,11). The uncompressed SHA-256 of
`shade-lure527.sav.gz` is
`ef606998714880bbd15a81b498c62be415d62781be7033ba00cf28a6d651af32`.

## Five-mana Sleep Monster

Shade’s Level 5 saves have a learned Sleep Monster cost of five. The
spell list and cast handler previously required six. The release API
check and Firefox `--sleep526` start from `shade-shield526.sav.gz` and
target the Bear-Man at (52,8). CASTLE2 and the port both put it to sleep
at tick 125720 with 19 mana remaining from 24, RNG bytes `ae5f4ca4` and
map SHA-256 `63371a0f8eb6a9a503a4ad130645bf93e7ffd148c20a57a7cf70228035c58df2`.
Firefox restores the saved state in a fresh process. This is a separate
spell check from the Level 27 crossing.

## Episode II return to Level 27 at character level 5

On the published Linux build of 3a463bb6, Firefox `--shield526` starts
from `shade-rank525.sav.gz`, casts Shield and reaches Level 26 at tick
124970 with 35 HP and 11 mana. Firefox `--cross527` resumes from that
download, passes the Very Old Red Dragon, descends and casts Heal Minor
Wounds five times. Both restarts retain Shield and 291 XP. CASTLE2 reads
both downloads at the expected clocks and XP. The second checkpoint is
at (35,5), tick 126045, 35/35 HP and 15/21 mana. Surtur remains undefeated.

| Firefox download | Uncompressed SHA-256 |
| --- | --- |
| `shade-shield526.sav.gz` | `624a03c2c630fc05e2c2602824562afff97541d9778f981739803643639d91fa` |
| `shade-cross527.sav.gz` | `c9a8a2db68aa604a4dfd6714131424a0de76d7ec8230a12a0abfc375b3415801` |

## Episode II Level 5 and Shield

Published Firefox replay `--rank525` starts at `shade-fire425.sav.gz`.
At (32,59) on Level 25, distant movement used to interrupt Search after
50 ticks. CASTLE2 and the corrected port finish all 600 ticks at 121045
with RNG bytes `b0dfc6f8` and identical map SHA-256
`7da80ec161383120e1c022eecb3bef3589b073e7c1baa3ee7586c2728d2c7aba`.
The fifth disarm attempt directly south earns four XP. Firefox learns
Shield and verifies it after restart with 35/35 HP and 21/21 mana.
CASTLE2 reads Level 5, 291 XP and tick 124045 from `shade-rank525.sav.gz`.
Uncompressed SHA-256 is
`54730c3a10707ecc425d6aafea26e9248cb9635a470a6020a03e5fc86f729679`.

## Episode II Fire Giant pursuit on Level 25

At (43,58) the Fire Giant retains its target column after clearing its row.
CASTLE2 moves it to (44,57) on the next east step. The port now accepts
this record on Shade’s fresh route. Published Firefox replay `--fire425`
starts from `shade-wraith425.sav.gz`, defeats the giant and reloads at
28/28 HP and 16/17 mana. CASTLE2 also reads Level 4, 287 XP and tick
119870 from `shade-fire425.sav.gz`. The uncompressed save SHA-256 is
`4b7f0e417580cbab9a1707785566adc582ff5bbb06dc1e3c6ccda84d44cbed55`.

## Episode II scrolls after climbing upstairs

Firefox `--wolf25` starts from Shade’s Level 25 return save, casts Sleep
Monster, downloads the save and restarts before using the Cold Ball scroll
carried from Level 27. CASTLE2 and the published build both leave the White
Wolf at 16/32 HP. It bites immediately, leaving Shade at 3/18 HP at tick
95154. The sleep timer is still queued. The release API check also tries
Cold Bolt from the same sleeping encounter, leaving the wolf at 24/32 HP.
Firefox `--earn25` takes a different approach from the same save. Shade
uses Cold Ball and Cold Bolt, casts Sleep Monster, then steps north and
back three times. The first swing misses and the second kills the wolf.
Choosing Magic Arrow completes the turn at tick 95779 with 55 XP, level 3,
10/24 HP and 13/13 mana. The packaged build reopened the download in a
fresh Firefox session. CASTLE2 also loaded it with the same map, HP, mana,
clock and random state. The original kill trace used a scripted spell choice.
The browser download is preserved in `analysis/fixtures/shade-earned25.sav.gz`
with uncompressed SHA-256
`c3355ea52e27267b7ec24038db52181ee435b0a503fce6d6a9629c649756f95b`.

Firefox `--wight25` continues from the Level 3 download. Shade fires nine
Magic Arrows in three volleys, moving east between volleys to avoid the
Tunnel Wight's attribute drain. The wight crosses terrain 33 at (12,8)
and (16,8). The first published run failed to draw those crossings.
The corrected build finished the fight and reopened the download in a
fresh process. CASTLE2 loaded the same save at (18,8), tick 96679, with
90 XP, 12/24 HP and 4/13 mana. The download is preserved in
`analysis/fixtures/shade-wight25.sav.gz` with uncompressed SHA-256
`32fb91e30fdca8b00c2d6612a53bf0b13975bc66673e3fc89d8812f845322b31`.

Firefox `--rank425` continues from 90 XP. The arrow trap at (24,9)
takes 4 HP. Phase Door reaches (31,15). Shade fires twelve Magic Arrows
while retreating from the Animated Marble Statue. CASTLE2 clears the
statue's remembered row at (36,15) while retaining column 36. The port
now accepts that pursuit on Level 25. The kill awards 52 XP and Shade
learns Heal Minor Wounds. Two Firefox runs produced identical downloads
at tick 98179, level 4, 142 XP, 14/28 HP and 17/17 mana. CASTLE2 loaded
the download at (28,15). After restart two casts restored 28/28 HP with
15/17 mana. The pre-healing save is `analysis/fixtures/shade-rank425.sav.gz`
with uncompressed SHA-256
`ef4201fc18db61a3a8ed4bf20551fdd02e55fa87b96c21d68b3daf059a77e6d0`.

Firefox `--ice425` checks a fatal branch from the same Level 4 save.
After two heals and Resist Acid, Shade moves seven squares south and
restarts at (28,22). The next south command misses the Ice Devil. The
Very Old Red Dragon and Ice Devil retaliate. CASTLE2 reproduced all six
combat messages from the Firefox download and finished at tick 98554
with −18 HP. The browser displays the Ice Devil death reason and renders
the explored terrain after death. The campaign checkpoint remains at
142 XP before entering the passage.

Firefox `--spectre425` checks the northeast route from the Level 4 save.
After slowing gas and a Magic Arrow, the Spectre occupies terrain 41 at
(49,3). CASTLE2 loaded the Firefox download at tick 98952 and moved the
Spectre to (48,4) on the next southwest step. Firefox reopened the scene
and continued the pursuit across the diagonal walls. After the second
Phase Door, the Spectre retains column 44 with its target row cleared.
CASTLE2 and the port both resolve the next southwest step at tick 100076
with −3 HP after the Ice Devil attacks. This branch earns no additional XP.

Firefox `--east425` takes the surviving branch. After the first Magic
Arrow, Shade retreats two steps and casts Phase Door before crossing
the gas trap again. The landing at (50,12) leads south to (50,30).
Two runs produced identical downloads at tick 99767 with 28/28 HP,
15/17 mana and 142 XP. Firefox and CASTLE2 both reopened the download
and stepped southwest to (49,31) at tick 99804. The Spectre remains alive.
The checkpoint is `analysis/fixtures/shade-east425.sav.gz` with uncompressed
SHA-256 `54e5f38634222ed8f0b970f48a056fe209504b3c75254f205dc82a63c8a769f5`.

Firefox `--giant425` takes three Phase Doors from the eastern corridor
and reaches the southern room. The download at (28,58), tick 107466,
has 28/28 HP, 12/17 mana and 142 XP. On restart, four east/west pairs
bring the Fire Giant into melee range. A boulder hits for 8 HP. The
last west step attacks the giant occupying (28,58). Shade misses and
takes 15 damage. CASTLE2 replayed the download to tick 107800 at
(29,58) with 5 HP. The pre-combat download is preserved in
`analysis/fixtures/shade-giant425.sav.gz` with uncompressed SHA-256
`5c4321b8b69d20140bd3957c8ddebc65130b05b1840a0b088201bc6a7be225c6`.

Firefox `--wraith425` heads east before the giant throws. The slowing
effect expires at tick 116420. Shade shoots the Abyss Wraith three times
and retreats west. At (42,58) the wraith clears its target row but keeps
column 42. CASTLE2 advances it west to (41,58) on the next step.
Nine more Magic Arrows earn 70 XP. The wraith drains mana and reduces
intelligence to 56. Three Resist Acid casts restore 6 mana. Firefox and
CASTLE2 reopened the download at (33,58), tick 117595, with 212 XP,
28/28 HP and 6/17 mana. The checkpoint is
`analysis/fixtures/shade-wraith425.sav.gz` with uncompressed SHA-256
`d9252c785f491ae2571be1f04cd149de6050facef481c9491eadb0ac83a32667`.

## Fresh Episode II spellbook route to Level 27

Firefox `--passspell26` loads the Level 26 download, crosses the west
door and spends 15 northeast/southwest pairs recovering while slowed.
Two Phase Door casts land at (16,34) and (8,27). Three west and two
northwest moves reach the stairs. The published game reopened
`shade-learned27.sav.gz` at (12,58), tick 68671, with 6/18 HP, 1/9
mana and 14 XP. The original CASTLE2 load routines under emulation
read the same clock and position, with Surtur at (15,6). This is
a fresh character landing only. The fight and ending remain open.
The HTTP regression `eastspell27` matches the first CASTLE2 step east
to (13,58) at tick 68708, including the map and saved RNG. A vampire
at (36,10) previously blocked the turn when its action came due.

Firefox `--flight27` steps northeast, casts Phase Door to (13,47) and
moves north three times. Species 78 and 82 retain a target column
after clearing the row. CASTLE2 traces from the post-cast save cover
the pursuit. Firefox reopened the published download at (13,44)
with 6/18 HP and 0/9 mana. CASTLE2 loaded it at tick 68932 with
the same RNG bytes `f9f77d42`.

Firefox `--ridge27` continues with health rest. CASTLE2 also ends
rest at tick 75632 with 18/18 HP, 1/9 mana and dexterity 43. Three
south/north pairs and Phase Door reach (20,36). The published build
reproduced the saved checkpoint byte for byte.

From this download `--firepath27` walks eleven steps north through
a mana glyph, flames and acid. CASTLE2 clears the spent fire trap's
object index when no item remains. The release regression compares
each turn's messages, map, clock, health, mana, position and saved RNG.
Firefox reopened at (20,25) with 16/18 HP and no mana. CASTLE2 loaded
the download at tick 76336 with RNG bytes `8180f3cd`.

## Fresh Episode II Cold Bolt scroll and disarms

Firefox `--bolt27` takes the scroll at (20,36), aims three squares
north and reopens with an empty bag and unchanged mana. CASTLE2
10:1538 queues 150 ticks under slowing gas, then 04:04a4 scales
the action again to 225. CASTLE2 reopened the download at tick
76154 with RNG bytes `1dcfd2e4`.

On a separate branch `--train27` keeps the scroll. Disarming the
mana glyph, fire and acid traps raises XP from 14 to 24. Firefox
reopens (20,31) at tick 86304 with 18/18 HP and 0/9 mana. Slowing
gas has expired. The release test checks a 100-tick shot from this
save against CASTLE2. Carrying the scroll straight to Surtur instead
leads to a resisted bolt and five lethal retaliation hits at tick
78264. These checks cover the Level 27 scroll, not every spell item.

## Fresh Episode II return from Level 27

Firefox `--upward27` starts from the two-scroll pickup. Two alternating
pairs of Resist Acid and Resist Fear restore eight mana, as in CASTLE2.
Three searches and four disarm attempts clear the fire trap at (36,14)
and raise XP to 27. After 49 north/south pairs, one north step and
Phase Door, Shade climbs to Level 26 at (52,5) with 18 HP and 7 mana.

`--pursuit26` casts Phase Door six times, collects a cloak and reaches
the stairs at (44,19). The eight-turn native movement trace checks the
Bear-Man and Abyss Wraith after they clear the remembered target row.
The Firefox pickup branch saves at tick 94579 with 8 HP and 1 mana.

`--back25` ascends into a Tunnel Wight and confirms Phase Door overdraw
on the second cast. Both the wight and a distant Ice Devil can retain
a target column without a row. CASTLE2 loads the Firefox download at
(6,4), tick 94704, RNG bytes `013e2791`, with strength reduced to 59.
All three Firefox downloads reopened in new processes. The intermediate
Firefox saves reproduced byte for byte across package reruns. Scratch
API runs with different reload points produced different save bytes.

## Fresh Episode II northwest passage

Firefox `--westball27` leaves (20,31) with Cold Bolt, collects Cold
Ball at (19,15) and restarts at tick 86754 with both scrolls. A shot
northwest consumes Cold Ball. The release check also carries both
scrolls to (6,13) and targets the Abyss Fiend at (7,11). CASTLE2
halves the cold damage. Two retaliation hits leave Shade with 6 HP
at tick 87179. The published Level 26 Cold Ball regression still
passes, including splash damage and level-up choices.

The separate `westfog27` trace walks past the scroll. Stepping south
onto sleeping gas queues 600 ticks after the 25-tick move. The Abyss
Fiend kills Shade during that wait. All 32 turns match CASTLE2.

## Fresh Episode II first Surtur encounter

The direct approach ends in death to an Animated Marble Statue.
The 13-turn CASTLE2 trace in `shade-statue27.json.gz` exposed a
distant Ice Devil retaining a future deadline when CASTLE2 synchronized
it to the current tick. The refreshed ridge and firepath downloads each
changed one deadline byte. The published Firefox build reproduced both.

From firepath, `--near27` walks 17 east/west pairs, four east and four
north, then confirms Phase Door overdraw. Firefox reopened at (14,11)
with 18/18 HP and -1/9 mana. `--engage27` walks north and northeast,
attacks north and closes Surtur's introduction. The downloaded save
opens in CASTLE2 at (15,9), tick 78114, RNG bytes `74a7ff39`.
Surtur still has 250 HP. The next north attack misses and lightning
kills Shade at tick 78189 with -6 HP. Firefox now renders the spent
fire trap on the death screen and retains the combat messages. This
is a lethal branch from a fresh campaign checkpoint, not a victory.

## Episode II spellbook route to Level 26

An Ice Devil freezes Shade and a Dark Wraith drains mana. At tick
66004 the wraith reaches its remembered target (29,23), clears the
row and retains the column. The Ice Devil later pursues its remembered
target after losing sight of Shade. The 20 actions in
`shade-eastspell25.json.gz` match CASTLE2 to the stairs at (42,26).
Firefox `--eastspell25` descended and reopened `shade-learned26.sav.gz`
at (34,37), tick 66337, with 2/18 HP and 14 XP.

## Episode II spellbook route to Level 25

The second southwest move from (14,17) triggers a dart at (12,19).
Shade loses one HP and recovers it before reaching (7,31). All 14
moves in `shade-trapspell24.json.gz` match CASTLE2 with slowing gas
still active. Firefox `--trapspell24` descended and reopened
`shade-learned25.sav.gz` at (22,28), tick 65560, with 18/18 HP and 14 XP.

## Episode II spellbook route to Level 24

From `shade-learned23.sav.gz`, northwest triggers slowing gas at (21,20).
CASTLE2 charges 37 ticks immediately, then another 37 for the next
northwest step. The two maps, messages and random states match
`shade-trapspell23.json.gz`. Firefox `--trapspell23` descended from
(20,19) and reopened `shade-learned24.sav.gz` on Level 24 at (14,17),
tick 65005, with 18/18 HP, 14 XP, Phase Door and Sleep Monster.

## Episode II spellbook route to Level 23

On the second north move from (21,22), the Cave Bear at (6,2)
moves south at tick 64519. The 14 turns in `shade-northspell22.json.gz`
match CASTLE2 through the stairs at (27,10), including both door costs,
the map and the saved random state after each turn. Firefox
`--northspell22` descended and reopened `shade-learned23.sav.gz`
at (22,21), tick 64894, with 18/18 HP, 14 XP, Phase Door and Sleep Monster.

## Episode II spellbook route to Level 22

CASTLE2 sprays Shade with acid at (25,46) on turn 25 of
`shade-diagtrap21.json.gz`. The HTTP replay checks the fatal -6 HP,
the acid trap death reason and the final map at tick 58094.

Firefox `--disarm21` follows the first 24 turns from `shade-learned21.sav.gz`,
then searches and disarms the acid trap. The reward raises Shade to
character level 2 with 11 XP. After choosing Phase Door, Shade finds
the trap at (20,51) and disarms it on the sixth try. The downloaded
`shade-disarmed21.sav.gz` reopens with 17/18 HP and 14 XP.

Firefox `--passspell21` walks southwest and back nine times and casts
Phase Door five times to reach (23,59). Six east moves lead to the
stairs. The published game descended to Level 22 and reopened
`shade-learned22.sav.gz` at (21,22), tick 64469, with 18/18 HP,
4/9 mana and 14 XP. The disarms and descent are browser evidence.
The native comparison covers the acid trap branch.

## Episode II Level 21 western supplies

Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --loot21` from the
Level 21 landing fixture. The 131 CASTLE2 actions in `shade-loot21.json.gz`
reveal doors at (10,25) and (5,30). The HTTP replay checks the Large Bag,
leather armor and two scrolls on the ground. Firefox on the Linux x64
package at 928acbbf saved at (3,35), tick 62269, with 11 HP and 4 mana
and restored the visible state in a fresh process. No items were taken
on this branch. Both scrolls have type 2, subtype 10 and effect 0x107e.
These are Runes of Return. This detour does not reach Level 22.

The `--rune21` browser check continues from that route. Firefox picks up
and reads the second scroll, saves the active rune at tick 62369, restarts,
searches and returns to Level 2 at (12,24). A second restart restores
11 HP and 4 mana. CASTLE2 segment 10 offset 1538 slot 15 followed by Search
advances the creatures until interruption at tick 62619, then applies
the elapsed time to the rune. Walking north then south instead returns
at tick 62419. The release HTTP checks compare both saved random states
and arrival maps against CASTLE2. This covers the fresh dungeon route
with no existing player timer. Overlapping timers, imported campaigns
and expiry during other actions such as combat remain unverified.

## Episode II Level 21 Fireball scroll

At (23,23) the fresh character can take a Fireball scroll. CASTLE2
segment 10 offset 0x1538 starts targeting without spending mana. The
release checks compare the direct hit at (24,24) and the clipped shot
toward (21,21) six steps later. The Very Old Blue Dragon takes 20 and
10 damage respectively. Both branches end in death after retaliation.

The `--fireball21` Firefox check carries the scroll west to (3,35),
aims three tiles east and saves after the explosion. At tick 62369
the downloaded save matches the native map and random state 512121f1.
The restart restores 11 HP, 4 mana and an empty bag. This covers one
Level 21 scroll and leaves multiple simultaneous kills unsupported.

## Episode II Level 21 southern passage

In `shade-cross21.json.gz`, Shade attacks north from (42,43) at tick
59619. The Frost Giant dodges and hits Shade with an iceball. The
97-turn CASTLE2 replay ends at tick 59669. The published Linux build
reopened the `--cross21` Firefox download with 1/11 HP after restart.

The 104 actions in `shade-ice21.json.gz` detour north to evade the
Water Elemental. At tick 59269 the awake giant at (35,36) observes
Shade between movement turns. CASTLE2 then moves it east to (36,36)
at tick 59294. The HTTP replay compares each map and surviving random
state through the southwest attack at (29,47). The Ice Devil freezes
Shade at tick 59844, ending the route at -3 HP.

The first 102 turns also lead to the retreat in `shade-frost21.json.gz`.
After Shade turns northeast and then east, the Ice Devil follows the
remembered position (30,46), clearing its target row on arrival. At
tick 59994 the Frost Giant hits Shade at (39,45) with an iceball. The
111-turn replay checks the final map, -3 HP and the recorded killer.

The 124-action `shade-gate21.json.gz` replay follows a longer retreat.
At tick 60294 an Ice Devil opens a gate. CASTLE2 restarts the roster
immediately, before the remaining creatures take their turns. Finishing
the first pass before restarting moves one creature early at tick 60319.
The replay checks the map and saved random state on surviving turns,
then the attack on the summoned Ice Devil and death at -18 HP at tick 60394.

## Episode II Level 21 western passage

From the Level 21 Firefox landing, south then east attacks an Ancient
Green Dragon. On the Water Elemental route the dragon instead follows
its remembered target to (52,29) at tick 57394. Wandering here consumed
an extra random draw. The HTTP tests compare both encounters and an
84-action route through the western passage. Shade reaches (35,12) at
full health before an Air Elemental interrupts Search and kills Shade
at tick 59494. These three traces start from `shade-landing21.sav.gz`.

## Episode II passage to Level 21

At tick 56019 in `shade-red20.json.gz`, species 41 moves to its last
known target (15,15) and clears only the target row. Wandering instead
changed the later Very Old Red Dragon attack from -7 to -9 final HP.
The HTTP suite checks this nine-turn branch and the surviving 27 turns
through (35,14). Firefox `--pass20` searched from (20,15), opened the
secret door, descended and reopened the download at (53,26) at tick
57219 with 11 HP, 4 mana and 8 XP. The generated floor is preserved
in `shade-landing21.sav.gz`.

## Episode II spellbook route through Level 20

From the Firefox download after learning Sleep Monster, the 51 actions
in `shade-carryspell19.json.gz` reach (25,48) at tick 56544. Firefox
`--carryspell19` descended and reopened Level 20 at (34,46) with 4 HP.
The downloads before and after descent are `shade-learned19.sav.gz`
and `shade-learned20.sav.gz`. The original landings remain separate.

On this floor a Frost Giant wanders while an inactive Cave Bear
synchronizes its clock. The first map difference at tick 56794 came
from species 5 retaining a future deadline instead of synchronizing
to the clock at tick 56694. The direct attack in `shade-carryspell20.json.gz`
ends at -7 HP against the Young Adult Blue Dragon. The 34 moves in
`shade-evadeblue20.json.gz` draw it out of the corridor and reach
(19,41) with 5 HP at tick 57419.
Firefox `--evadeblue20` descended to Level 21 and reopened the download
at (8,38), tick 57444, with 5 HP and Sleep Monster. This landing is
`shade-learned21.sav.gz`.

## Episode II Level 20 Stone Giants

Three CASTLE2 branches share the first 24 moves of the route to Level 21.
In `shade-stone20.json.gz` Rungnir's wake check precedes the other giants.
A Stone Giant blocks Shade's attack and Rungnir's boulder leaves Shade
at -20 HP. Walking east into the room instead ends at -11 HP in
`shade-walk20.json.gz`. Both death records name Rungnir, The Stone Giant King.

The 36 actions in `shade-lure20.json.gz` include a retreat. The pursuing
Stone Giant rolls for a ranged attack at ticks 57369 and 57419. The
`--lure20` Firefox check crosses the staircase and saves on Level 20 at
(34,13), tick 57444. Firefox reopened that save with 11/11 HP after a
process restart. This branch leaves the existing Level 21 landing
and campaign evidence unchanged.

## Episode II passage to Level 20

In `shade-red19.json.gz`, the Ancient Red Dragon at (34,32) avoids the
attack and kills Shade at tick 54819. The 71 actions in `shade-pass19.json.gz`
instead travel east through (40,26), then south and west to (25,48).
Both traces use CASTLE2 messages, resources, clock and map, plus saved
random state on surviving turns. Firefox `--pass19` descended and reloaded
at (13,17) at tick 55919 with 10 HP, 4 mana and 8 XP. The downloaded
checkpoint is `shade-landing20.sav.gz`.

## Episode II Level 19 spellbook

Two CASTLE2 traces cross the open doorway at (31,20). A Horned Devil
wakes on the book square and moves during the same turn. The direct
approach in `shade-sleep19.json.gz` ends at -15 HP on turn 24.
The 28 moves in `shade-bookpath19.json.gz` reach (28,14) with 8 HP.

The published Firefox check `--bookpath19` takes the book and restarts,
then retreats to (33,23) before reading it. A second restart at tick
55219 restores Sleep Monster, an empty bag and 2/11 HP. After confirming
the overdraw and targeting (34,24), Firefox restores -2/5 mana at
tick 55269. Cancelling after confirmation also spends the mana.

CASTLE2 1090:2ffe tests bit 0x200 of the species traits before applying
sleep. Two northwest moves from the learned save put a Horned Devil
at (31,20). It is immune and burns Shade to -12 HP at tick 55319.
The HTTP check compares both resulting maps and the surviving random
state.

From the same learned save, southeast then seven south moves put Shade
beside the Ancient Red Dragon. Casting south at (34,32) sets the sleep
flag and a ten-day local effect (0x8c). Firefox reopened the download
at tick 55469 with 2 HP and -2 mana. The CASTLE2 loader under emulation
also rebound the effect to the dragon. One north move produced the same
map and random bytes 9969008e at tick 55494 in both engines.

A separate diagnostic copy shortens the effect to one day and sets the
clock two ticks before midnight. The dragon wakes after its scheduled
turn and stays in place. Overlapping local effects remain unsupported.

## Episode II Level 19 fire glyph and Spiked Devil

The 13-turn `shade-fire19.json.gz` trace crosses the fire glyph at
(8,32), loses 2 HP and reloads beyond it. In `shade-devil19.json.gz`
the Abyss Wraith retains its target column after reaching (11,39).
CASTLE2 rolls for an adjacent Spiked Devil burn before ordinary melee.
Two burns interrupt Search at (12,45), leaving 2 HP at tick 54869
and killing Shade at tick 54919. The HTTP suite compares both traces.

## Episode II glyph and passage to Level 19

Nine southwest moves trigger the glyph at (24,18). CASTLE2 records
-2 HP and synchronizes the first inactive actor at (36,8) to tick 49269.
With seven Searches before the last move, Shade takes 5 damage instead.
The HTTP traces cover both outcomes through death or the stairs at
(15,30). Firefox `--pass18` played the surviving 38 actions, descended
and reopened the download at (14,26) at tick 54069 with 7 HP, 4 mana
and 8 XP. The checkpoint is `shade-landing19.sav.gz`.

## Episode II passage to Level 18

The 16 actions in `shade-pass17.json.gz` reach the stairs at (31,19)
at tick 49019. The HTTP test checks each turn against CASTLE2. Firefox
`--pass17` descended and reloaded at (33,9) on Level 18 at tick 49044
with 11 HP, 4 mana and 8 XP. The download is `shade-landing18.sav.gz`.

## Episode II passage to Level 17

From the Level 16 landing, CASTLE2 records a lethal Spectre hit at
(40,50) on the southern route. The northern route instead takes 69
actions to the stairs at (6,15), tick 48594. Both routes are compared
in the HTTP suite. Run `analysis/check_fresh_episode_two_browser.py
PACKAGE OUTPUT --pass16` to replay the northern branch in Firefox.
The published build descended and reopened the download at (39,5) on
Level 17 at tick 48619 with 11 HP, 4 mana and 8 XP. The fixture
`shade-landing17.sav.gz` preserves that generated floor.

## Episode II passage to Level 16

From the Level 15 landing CASTLE2 schedules the Hill Giant at (28,60)
on the second southeast move. Species 14 and the White Wolf retain a
target column after clearing its row. The packaged HTTP tests compare
13 actions ending in a lethal freeze and 45 actions through the stairs
at (20,18), including map, messages, clock, resources and saved RNG on
surviving turns. Run `analysis/check_fresh_episode_two_browser.py PACKAGE
OUTPUT --pass15` to replay the surviving branch. Firefox descended and
reopened the download at (44,38) on Level 16 at tick 46844 with 9 HP,
4 mana and 8 XP. `shade-landing16.sav.gz` preserves that generated floor.

## Episode II passage to Level 15

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --pass14`
from the Firefox Level 14 landing. Searching from (20,10) avoids the
Wolf-Man and opens a route through three secret doors. All 76 actions
through (52,40) at tick 45619 are checked against CASTLE2. Firefox
descended and reopened the download at (1,1) on Level 15 at tick 45644
with 11 HP, 4 mana and 8 XP. The checkpoint `shade-landing15.sav.gz`
preserves this generated floor. Other runs can produce different floors.

## Episode II Level 14 day-boundary healing

From the Firefox Level 14 save, north twice, northwest, north and five
Search commands reproduce `shade-wolf14.json.gz`. At tick 41419 CASTLE2
resolves two Wolf-Man hits before healing one HP, leaving Shade at 2 HP.
The packaged regression checks the subsequent miss and death at tick
41519 with -4 HP. The earlier C# order left 1 HP and ended at -5 HP.

## Episode II passage to Level 14

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --pass13`
from the Level 13 landing. Shade draws the Hill Giant into the western
room, circles behind it and searches at (47,5) to reveal the secret door.
The HTTP regression checks all 174 actions against CASTLE2 through the
stairs at (50,14), tick 40744. Published Firefox then descended, saved
and restarted at tick 40769 with 11 HP, 4 mana and 8 XP. The downloaded
`shade-landing14.sav.gz` starts at (21,13). New floors vary between runs.
This checkpoint replay does not establish a fresh campaign win.

## Episode II Hill Giant pursuit on Level 13

After turn 60 of `shade-giant13.json.gz`, `shade-hill-lure13.json.gz`
records nine Searches, east, a northeast attack and 18 steps west.
At tick 35919 CASTLE2 rolls for a boulder at 1078:12c2 before pursuit.
At (41,7) the giant clears its remembered row and retains column 41.
The packaged regression compares the 89 actions through (27,7) at
tick 36294 with 5 HP, then reloads. Shade is still west of the giant.

## Episode II Hill Giant combat after reloading

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --hill-wait13`
to replay 81 actions from the Level 13 landing in Firefox and download
the save at (45,7). CASTLE2 loads the adjacent Hill Giant with flags
`0x010e`. The two northeast attacks in `shade-hill-after13.json.gz`
come from that download. After restarting, Firefox checks the boulder
hit at tick 36168 (4 HP) and lethal reply at tick 36218 (-6 HP).
This diagnostic starts from a save and ends in death.

## Episode II Level 13 waiting near the Hill Giant

After the first 60 turns of `shade-giant13.json.gz`, the 21 actions in
`shade-hill-wait13.json.gz` reproduce the original Search and movement
sequence. CASTLE2 checks sight for an inactive species 5 creature at
(49,4) and synchronizes its clock from 36076 to 36068. The next Search
advances it to 36118. The release test checks the player state, messages,
map and random stream through both turns and Dexterity 38 on reload.

## Episode II paralysis during melee

On turn 77 of `shade-roll13.json.gz`, attacking south from (18,54)
crosses a day boundary. The Gelatinous Glob queues paralysis during
the actor turn. CASTLE2 resolves the wait and records death at tick
30023 with -22 HP. The packaged HTTP test compares each turn from
the Level 13 landing, including the final messages, map and killer.

## Episode II paralysis during Search and rest

At (18,47) on the Level 13 route in `shade-search13.json.gz`, a Glob
paralyzes Shade on the third Search. CASTLE2 prints the interruption
before resolving the queued 600 ticks. Health rest instead of the last
Search produces the same messages, map and death at tick 27992 with
-45 HP. The packaged HTTP suite checks both commands from the landing.

## Episode II Level 13 Bear-Man

Two paths from the Level 13 landing use Search at different points.
The 49-turn `--bear13` replay ends in a Bear-Man counterattack at tick
28387. In the 57-turn `--trail13` replay the pursuing Bear-Man retains
column 18 after clearing its remembered row. Shade survives at (15,51)
with 6 HP and 3 mana at tick 28645. The packaged HTTP suite compares
both routes against CASTLE2 segment 4 offset 04a4.

## Episode II Level 13 Hill Giant melee

The packaged HTTP suite replays the first 60 turns of `shade-giant13`
and two alternate approaches recorded in `shade-hill-melee13.json.gz`.
Searching before stepping east allows Shade to attack the Hill Giant
at (46,6). CASTLE2 parries the first approach. On the second, Shade
lands a hit and the melee turn crosses a month boundary. Both end in
death at ticks 28981 and 30031 respectively. The port now runs the
existing dungeon calendar handlers for fresh Level 13 melee.

## Episode II Level 13 pursuit after Search

Search after five southwest moves changes the encounter timing. On the
55-turn `--pursuit13` route the Glob clears its remembered row but keeps
column 21. CASTLE2 lets it move from (21,60) to (22,59). Shade reaches
(24,58) with 5 HP and 3 mana at tick 27771. The 60-turn `--dragon13`
branch attacks an Adult Green Dragon and ends at -22 HP at tick 27994.
The packaged HTTP tests compare both traces from the Level 13 landing
with CASTLE2 segment 4 offset 04a4, including saved RNG on surviving turns.
A separate 65-turn HTTP replay, `shade-para13.json.gz`, reaches day
rollover as the Glob paralyzes Shade. Movement now processes player expiry
and the queued 600-tick wait in the same command. CASTLE2 and the port end
at tick 28817 with -40 HP. None of these routes reaches Level 14.

## Episode II southern Level 13 passage

The `--glob13` Firefox replay follows 41 commands from the Level 13 landing.
At (18,50) the player attacks the Gelatinous Glob, misses, suffers paralysis
and dies after nine hits at tick 27828. The packaged HTTP test compares
the route with CASTLE2 segment 4 offset 04a4. The same landing also tests
two consecutive Searches. The Ice Elemental sharing the stair interrupts
the second Search with a lethal attack at tick 25773. Neither diagnostic
is a campaign completion.

## Episode II passage to Level 13

With the extracted Linux package, `--pass11` replays the north corridor,
restarts and takes the alternate 42-turn path to (17,7). The packaged
HTTP regression compares each of those 42 turns with CASTLE2, including
map, messages, position, resources, clock and saved random state.
Firefox descends and reloads at tick 25599 with 1 HP and 3 mana.
The captured download `shade-pass12.sav.gz` has stairs one step south.
Run `--pass12` on that landing to descend and reload at tick 25673.
Live generation varies. These are checkpoint replays.

The resulting Firefox download `shade-landing13.sav.gz` starts at (27,16).
The dormant Hill Giant at (46,6) synchronizes its clock without moving.
Packaged tests compare northeast, southwest and Search with CASTLE2
segment 4 offset 04a4 and check the saved giant deadline and random state.

The earlier Cave Bear label for species 23 was incorrect. The original
attack text identifies the Hill Giant. Run `--giant13` to replay 61 turns
from the same landing. The pursuing Ice Elemental clears its remembered
row while retaining column 21. The Hill Giant wakes at (46,6) as Shade
reaches (45,7) and kills Shade with a boulder at tick 28006. The packaged
HTTP check compares the native map, messages, resources, position and clock
at every turn and the saved random state on each surviving turn.

## Episode II Level 11 Pale Wraith

The published Firefox `--north11` replay now continues from the corridor
download for 20 steps through the door and into a Pale Wraith fight.
The packaged HTTP test compares each step with CASTLE2 segment 4 offset
04a4, including messages, map, clock, mana and saved random state.
At tick 24710 the wraith has reduced current mana to 4 and effective
Intelligence to 59. Reload preserves those effects and effective Dexterity
33. Firefox reloads at (30,25) with 3 HP. This is a diagnostic branch.

## Episode II Level 11 melee and paralysis

The packaged HTTP regression replays six CASTLE2 segment 4 offset 04a4
fights from the same landing. Search and health rest on the shared stair
both let the thief hit Shade at tick 23426, leaving 0 HP. A Search one
step south instead ends with a Glob attack at tick 23463 and -2 HP. Trying to climb attacks the overlapping
Smirking Sneak Thief. Turning south twice at the north corridor exit fights
the pursuing thief. Moving south twice from the landing attacks a Gelatinous
Glob. Melee now consumes the queued paralysis wait before returning control.
In the Glob replay that advances the clock from 23488 to 24088 and resolves
the remaining attacks, ending at -32 HP. All six are diagnostic deaths.

## Episode II Level 10 stair landing and Smirking Sneak Thief

A second Firefox download from the Level 9 bypass landed at (42,1).
The uncompressed SHA-256 of `shade-pass10.sav.gz` is
`3368baaf721542a77c4bcacaf88c329096f142bac36697972cdcfb0dc507c482`.
Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --pass10` to move
southeast, descend and reload the new Level 11 download in a fresh process.
Shade reaches tick 23376 with 2/11 HP and 8 XP. This checkpoint replay
does not establish a full campaign. The browser download at (30,43) is
`shade-landing11.sav.gz` (uncompressed SHA-256
`8f261a5527f385c40b2d4300e24307b7b0fffcb3b382f395337fd9024e7503a7`).
On the first north or south step the dormant Frost Giant at (25,32)
advances its deadline and the pursuing Smirking Sneak Thief attempts theft.
Packaged HTTP checks compare CASTLE2 segment 4 offset 04a4 messages, map,
position, tick 23413, 3 HP and saved RNG bytes 2df4fe59 in both directions.
The second north step triggers an attribute glyph. The packaged HTTP
check verifies the three native messages, consumed glyph, map hash, saved
RNG 2522e694 and reload with base Dexterity 50 and effective Dexterity 33.
Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --north11` to follow
the 14 CASTLE2 north steps through Firefox and reload at (30,29) with
3/11 HP and 8 XP at tick 23894. This is a checkpoint replay.

Moving south on the Level 10 landing attacks the thief. The packaged HTTP
test checks the miss, purse tug and two fatal Dust Elemental attacks against
CASTLE2 segment 4 offset 04a4, including the map hash and -19 HP at tick 23377.

## Episode II Level 9 Young Adult Green Dragon and Hobgoblin

The armed Shade checkpoint reproduces two previously refused player attacks
after nine or twelve Searches followed by the recorded approach. CASTLE2
segment 4 offset 04a4 resolves both as deaths. The packaged HTTP regression
checks the evasion and deflection messages, retaliation order, unchanged
position, 75 ticks, final HP (-19 and -16), cause of death and map hashes.
After five Searches the northeast attack instead kills a Hobgoblin at
action index 33. CASTLE2 and the packaged game both leave Shade at (35,13)
with 10 HP at tick 22672. Moving northeast again restores the path, but
the Walking Corpse kills Shade one step short of the stairs.
Taking the northwest step one turn earlier on the final approach avoids
that death. Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --bypass9`
with the extracted Linux package and a new output directory. Firefox reaches
Level 10 with 8 XP and 2/11 HP at tick 23302 and reloads its download in a
fresh process. Level 10 generation uses live time. The separate four-step
southeast replay starts from the browser download in `shade-escape10.sav.gz`
(uncompressed SHA-256 `6124de936805c6d60b82f1eb87d420946e47e652ceed7578c146de62f410c09e`).
It saves and reloads at (61,54) with 3/11 HP at tick 23450.
These are diagnostic replays. The fresh browser campaign remains open.

## Episode II movement and Search at day rollover

Dungeon Search uses the player expiry queue for active timed effects.
Six controlled Level 27 HTTP checks on the packaged server compare
Levitation, Detect Monsters, Invisibility, True Sight, Blindness and Speed
expiry with CASTLE2, including the following Acid resistance expirations,
clock, health, messages, random state and full map.
Six additional Level 27 cases check a north step with one effect and no
pending queue. Speed expires after a 16-tick step. The other five steps
take 25 ticks. All six match CASTLE2 positions, counters, RNG and maps.

## Episode II Scroll of Teleport and Search

CASTLE2 selector 6 reveals the chosen area. Escape consumes the scroll
without advancing time. On Levels 6–27 the browser session keeps its
exploration mode and uses the pending target flag to block saving and
movement. This differs from the native dispatcher mode byte and allows
the next movement without reloading. Packaged Firefox checks both paths
on a controlled Level 27 save, then moves east. Search on each reloaded
save matches the native 600 ticks, health and map. Poison damage combined
with an expiry notice no longer counts as a ranged hit.

## Episode II Phase Door scrolls

Dungeon scrolls use the same relocation routine as the spell. Managed
checks cover populated Levels 3–5 including the 48 and 56 tile maps. A
controlled Level 27 Firefox case matches CASTLE2 relocation from (12, 34)
to (3, 32), both saved positions, elapsed time, RNG and map after reload.

## Episode II Levitation and Distillation of Water

Levels 3–27 use dungeon turns for Levitation potions and scrolls and
Distillation of Water. Water now accepts zero spare capacity after
inventory reload. Managed checks cover changed hours, stacking and
expiry. Controlled Level 27 Firefox tests match CASTLE2 messages, clock,
RNG and map, plus both Levitation timers alongside 33 pending entries.

## Episode II visibility potions

Blindness, True Sight and Invisibility use dungeon turns on Levels 3–27.
Managed checks cover shifted hours, repeat doses, invalid timers and
expiry. Controlled Level 27 Firefox cases match CASTLE2 silent use,
counters, queued effects, clock, RNG and map after reload. These checks
do not establish visual parity for every creature or terrain type.

## Episode II resistance potions

Fire, Cold, Lightning, Acid and Fear potions use dungeon turns on Levels
3–27, including after inventory reload. Managed checks cover shifted
hours, stacked protection and invalid timers. Controlled Level 27 Firefox
cases match CASTLE2 counters and queue entries for all five potions,
including increasing Acid resistance from 34 to 35.

## Episode II Elixir of Speed

Dungeon consumables on Levels 3–27 use the speed ratio after applying
the item. Managed checks cover three successive doses and their expiry.
Controlled Level 27 Firefox cases match CASTLE2 for a reloaded elixir
and a separate Shield scroll with the speed divisor set to 150. Both
cost 66 ticks and match the native map, RNG and queued effects.

## Episode II Shield scrolls

Shield scrolls use dungeon turns on Levels 3–27. Managed checks cover
changed hours, shorter active timers, invalid effects and native combat
through a sixth use at the five-shield limit. A controlled Level 27 Firefox
case matches CASTLE2 protection and the full saved queue of 34 entries
after Shield is inserted among existing Acid resistance effects.

## Episode II monster detection

On Levels 3–27 the potion and scroll schedule 30 and 15 units of monster
detection respectively. The potion works with its factory allocation and
with the two-effect record restored by the inventory loader. Managed tests
cover changed hours on populated Levels 3–5. Controlled Level 27 Firefox
cases check the sense counter, all 33 prior entries, the new relative delay
from CASTLE2, the message, health, clock, RNG and map after save and reload.

## Episode II object and trap detection

Both potions and both scrolls use dungeon turns on Levels 3–27. Managed
checks cover changed hours on populated Levels 3–5. Controlled Level 27
Firefox cases match CASTLE2 messages, health, clock, RNG and saved maps,
including the random rolls for distant traps.

## Episode II mapping scrolls

Map Quadrant and Map Level use dungeon turns on Levels 3–27. Managed
tests compare the full map with CASTLE2 on populated Levels 3–5 after
changing the hour, and check that an invalid hour rejects use atomically.
Packaged Firefox checks both scrolls on controlled Level 27 saves against
CASTLE2 messages, health, clock, RNG and the full map after reload.

## Episode II attribute potions

All twelve attribute potions now use dungeon turns on Levels 3–27.
Restoration accepts the four-point loss caused by a loss potion and still
rejects inconsistent effective attributes. Two controlled Level 27 Firefox
cases check Strength changes from 60 to 56 and from 56 to 60 against
CASTLE2 results, including save and reload. These use diagnostic saves.

## Episode II poison cures

The Neutralize Poison potion and scroll use the dungeon scheduler on
Levels 3–27. Managed checks cover different hours on populated floors.
Two controlled Level 27 copies replace a book with a cure. Packaged
Firefox saves show both poison entries cleared and Acid resistance
preserved, matching CASTLE2. Both saves reload with the item consumed.

## Episode II mana potions

All three strengths use the dungeon turn handler on Levels 3–27.
The strongest potion clears overdraw and restores maximum mana.
Controlled Level 27 copies check 5 to 20, 50 to 50 and −8 to 50
against CASTLE2 with a maximum of 50. Firefox checks consumption,
messages, time, map, RNG and the saved mana on reload.

## Episode II healing items

Four healing potions and two healing scrolls use the dungeon scheduler
on Levels 3–27. The managed item-use checks compare Levels 3–5 with
CASTLE2 and vary the hour. Packaged Firefox checks the Level 6 potion
followed by two Goblin hits and a controlled Level 27 book-to-potion
substitution. Both compare messages, health, clock, RNG and reloaded map.

## Episode II dungeon spellbooks

On Levels 3–27, standard books use the spell tier and the original
400 × tier² price rule. The packaged Firefox test reads the Level 27
Fire book and controlled Cold and Lightning variants, checks the native
reader clock, map and RNG, reloads each save and casts the learned spell.
The two variants change only the book index and are diagnostic cases.
On Levels 3–5, the native item-use regressions cover empty and populated
floors. Changing the hour still permits reading. An invalid hour leaves
the player and inventory unchanged.

## Episode II Cold and Lightning resistance

The dungeon scheduler accepts learned three-mana Cold and Lightning
resistance spells alongside Fire, Acid and Fear. Each counter must match
the active and queued effects. A controlled Level 26 copy uses spell costs
from CASTLE2 learning, then casts Cold and Lightning and searches across
a day boundary with reloads between turns. This is diagnostic coverage.

## Episode II Resist Fire before Level 27

Learned three-mana Resist Fire uses the dungeon spell scheduler wherever
that scheduler is available. The Level 26 marble1245 and plate1297 Firefox
checks cast over active Acid resistance, verify the queued Fire effect,
and compare mana, clock, map and RNG with CASTLE2 after save and reload.

## Episode II free hand transfers

Equipment turns now use the generated-floor scheduler through Level 27.
Active effects and unsupported scheduler events can still block a transfer.
The release checks compare hand transfers against native scheduler map,
clock and random state on Levels 9, 20 and 22 and reload both positions.
Level 21 checks a lethal Air Elemental turn during the transfer.
Equipment uses the same eligibility check as the dungeon day handler for
event 0x90. Level 7 checks cover a lethal Rat-Man attack during a hand
transfer and removing a Morning Star, saving and reloading it in the bag.
Equipment turns also process supported timed damage queues and monthly
creature healing. The Level 26 month and Level 27 day rollover checks
compare calendar and resistance bytes, clock, map and random state
with the original scheduler, then reload the resulting saves.

Where equipment turns are supported, Hold in free hand moves a bag item
to empty slot 7 without activating it. Move to bag returns it. CASTLE2
10c8 at 1097, 1144 and 190a selects 100 and 50 base ticks respectively.
The packaged Firefox test buys a potion, holds it, saves and checks the
empty bag and occupied hand in a fresh process before stowing and selling it.

## Episode II keyboard inventory

Press I on the map to focus the free hand. Tab and Shift+Tab move between
item lists. Movement keys select rows. Enter focuses the first available
control, then Tab reaches other actions. I or Escape returns to the map
from a row or button. This uses the existing actions. Right-click an item or
press Shift+Enter on a selected row to see its name, weight and bulk.
The popup stays open until dismissed for keyboard accessibility. Identified
items also display immediate armor and burden effects. Other properties
and arbitrary transfers remain outstanding.

## Episode II dungeon view

Press V or select View to scroll the dungeon with movement keys. V, Enter
or Escape recenters the map. Firefox checks that scrolling leaves the
player position and clock unchanged on the packaged build.

## Episode II running

Hold Shift and press a direction to run. Press another key or click to stop.
Running stops before closed doors, creatures and discovered traps. The
default “Stop running on special sites” option also stops after stepping
onto items or special terrain or leaving a room. The published Firefox
checks cover a four-step corridor run and verify that stopping before a
door or discovered trap costs no time.

## Episode II mouse movement

Drag from the player and release on a destination to take direct steps.
Movement stops on messages, damage, blocked or unexpected movement,
a level change or new input. Click a visible adjacent monster to attack.
Double-click the player on stairs to climb. The Linux package check
drags east in town. The Firefox controls test climbs between levels 18
and 17, interrupts a three-tile drag against the Ice Devil and attacks
by click. CASTLE2 reloads the resulting 74,632-byte save. Continuous
movement while holding the button and routing around obstacles are
outside this direct-step implementation.

## Episode II trap disarming

Press D, aim and press Enter or click the adjacent tile. Escape cancels.
Disarm initially selects an adjacent revealed trap in terrain order
34, 61, 161 and clockwise from north within each group. Firefox verifies
that the Level 9 northwest trap is skipped until Search reveals it and
that Escape cancels without advancing the clock.
CASTLE2 segment 6 at 0d36 waits 600 scaled units before rolling. A failed
roll above 94 queues a step onto the trap. The Linux release check covers
success on Level 9, forced movement into a slowing glyph on Level 11,
failure on Level 14 and a Berserker interruption on Level 16. It checks
native map hashes, RNG, clock, XP, health, messages and C# reloads.
Firefox performs the Level 9 action. A separate synthetic XP boundary
checks a level-up, spell selection and reload. These prepared cases do
not establish campaign progress or cover every triggered trap.

## Episode II doors

Press O or C, aim and press Enter, or click an adjacent door to toggle it.
CASTLE2 segment 6 at 090e, 0aaa and 0bcb sets the successful action cost
to 50 before scaling. Door turns use the stationary scheduler without
searching for traps. The packaged Level 8 check opens and closes the east
door in Firefox without moving, at ticks 10351 and 10401. HTTP tests
reload each change, including toggle, and compare saves on refusal.
On Level 26 the release check compares the shade-gate1362 save against
CASTLE2 segment 6 at 08b2, 09f8 and 0b12. Opening, closing and toggling
the door at (38,5) match all three native map hashes, RNG states, combat
messages, clocks and HP values (36, 20, 6). This prepared fixture covers
the Abyss Fiend encounter only.

## Episode II map and messages

Press X and aim with movement keys, then Enter to inspect or Escape to
cancel. Right-click also works on the scaled map and shows up to ten
entries. Look uses scene visibility on a copy of the world. The release
check compares save bytes around inspections of a pile, an unexplored
tile, an Air Elemental, a Bull-Man and a Large Snake. CASTLE2 segment 7
at 0803 and 0ae3 selects one of six injury descriptions from DS:037c
using the integer quotient of five times current HP divided by maximum HP.
Both instruction sequences matched the calculation across 906 cases.
The original loader confirmed 52/62 HP for the barely scratched Bull-Man
and 6/10 HP for the slightly injured Large Snake.

Look follows CASTLE2 segment 7 at 06dc..07bb for explored terrain,
floor contents and signs. Segment 18 at 2228, 224e and 2290 selects
the brush, bitmap and symbol indices. A concealed trap displays the
dungeon floor. The release check covers both concealed trap tiles, a
discovered pit, open and closed doors, rock and the scroll under the
Large Snake. The original loader confirmed one kind-2 item there.
A separate published check inspected 348 visible monsters in 224
saves without changing the serialized bytes.

Press M with the map focused or choose Map overview to fit the rendered
level in the viewport. This scales the existing scene without revealing
hidden terrain or spending a turn. Targeting restores normal scale.
Fast Map uses the same scene with daggers for items, frowning faces for
monsters, arrows for stairs and asterisks for features. A highlighted @
marks the player. The symbols follow the supplied Keyboard and Options
help. This browser overlay still renders the regular scene underneath,
so no speed improvement is claimed. Firefox verifies the player marker
and restoration of the normal scene. A separate check on 224 published
shade saves found no item or feature markers on unexplored tiles.

The shared Description panel shows the current message and up to 29
previous messages. Firefox checks the map dimensions, unchanged clock,
merchant feedback, message eviction and clearing on New Character.

## Episode II character details

Rename updates the 80-byte name field at save offset 256 without advancing
the clock. It accepts up to 79 printable Latin-1 characters and rejects
invalid input before writing. The packaged Firefox check walks to market
as Éira, checks the downloaded bytes and reloads in a new process.
A separate Level 3 check confirmed CASTLE2 loaded Éira at 0x41a0.

The fresh Firefox route renames the character before leaving town.
At tick 2926 the Level 2 stair comparison previously rejected the four
changed bytes at save offsets 256–259. Its comparison copy now omits
the name. Firefox reached Level 3, saved, restarted and moved at tick
2976. CASTLE2 read Éira from the 7,735-byte download with SHA-256
`1be5afeed05899344128a4b270c94a8e2121b52d91a0c182e66b0ac0ab0540af`.

The Character details panel shows current and base attributes, the
next experience threshold, armor, weight and rated capacity in grams,
bulk and capacity in cubic centimeters, overall speed and movement speed.
Game difficulty shows the saved setting with its text label and symbol.
The display is read-only. The Linux release check verifies Easy at creation
and after loading the fresh character save.
The experience threshold uses the same rule as level advancement.

The published Firefox market test checks the fresh 60/60/60/50 character
and its reload. The `--prepared-bolt9` check covers the Level 9 save
with modified strength and dexterity. CASTLE2 loaded that save with
armor 24, weight 2,900 of 30,000 g and bulk 9,150 of 1,000,000 cm³.
These checks cover the displayed values. Custom
icons and difficulty selection are outside this panel's current scope.

## Episode II Level 3 Giant Rat and Huge Lizard

Firefox 162 created a 60/60/60/50 character on the Linux x64 package
from `c05590ce` and reached (11,5) at tick 2951. The 7,760-byte
download has SHA-256
`1c401b98c2728a623bb074b57fdb50c649a7a5d0480fa9f00d611633a7208dfb`.
A fresh packaged process and CASTLE2 both loaded it. The browser
refused the second south attack at tick 3026.

The seven-action CASTLE2 trace in `check_rat_three` covers the repeated
attacks, the kill at tick 3176, and the fatal Huge Lizard bite at tick
3251. The published Firefox `--fresh-trap3` test replays this download
on the corrected build. The route ends in death and is diagnostic only.

## Episode II Level 10 Dust Elemental pursuit

The published Firefox Level 9 passage produced a second Level 10
landing at (33,14), tick 24989, with 1 HP. Its download has SHA-256
`a1de4b823041396aa6459b46c4a7d2b1a96529debd32eb43dd6c7a42a4ba6568`.
After four south moves and one southeast move, the Dust Elemental
reaches (33,18), regains sight and attacks in the same turn. Previously
C# moved it south again and left the player alive. The recorded CASTLE2
trace now matches through the fatal hit at tick 25174 with signed HP
of -11. The HTTP and packaged Firefox `--armed10` checks retain both
landings. These are diagnostic saves from separate builds.

## Episode II Level 9 arrow near-miss

Two searches on the armed Level 9 landing lead to an arrow near-miss.
At tick 20119 terrain 42 with flags 2 at (41,6) previously stopped
scene rendering. All 158 normalized draws now match the uninterrupted
CASTLE2 frame, including icon 28 and both mirrored creatures. The
Hobgoblin hits at tick 20156 and the Young Adult Green Dragon kills
at tick 20193. The 38-turn trace runs in `check_armed_nine` and in
the published Firefox `--armed9` regression.

## Episode II Level 6 Goblin Fighter and gas trap

Four north inputs on the recorded Level 6 gas route now resolve the
Goblin Fighter exchange. The player deals one damage and the fighter
misses. Returning to the gas trap uses the existing tile and trap
record checks throughout this route. The initial Level 6 entry still
requires the recorded builder or stair state.

The generated-room test now requires all 8,008 fourth through eighth
moves to match CASTLE2, including 18 combat and four gas trap outcomes
previously accepted as refusals. It checks messages, movement, data,
random state, heap records, floor caches and the next handle.

## Episode II staff restart and Level 14 Barrow Wight

On the Level 13 staff route, northwest, west and down at 1993-08-07
14:23:17 UTC lead to (17,15) with 2 HP. Southwest attacks the Barrow
Wight at (16,16). CASTLE2 and C# agree on the miss, the Carrion
Creeper's two hits in six attacks, the map and death at tick 19576.
Previously the browser received HTTP 409 before the attack.

The public HTTP regression in `analysis/check_episode_two_staff_restart.py`
also compares the Level 5 ascent at 14:22:00 and Level 14 arrival at
14:23:50 with the active-play CASTLE2 map and random state. The two
`staff-legacy14` fixtures come from commit `27e7c7f8` at 14:23:50
and 14:23:17 respectively (the latter has the west suffix). They retain
the earlier Creeper, glyph and western stair paths. These are separate
save compatibility checks. Neither is an earned campaign.

## Episode II Level 10 arrival with a Dust Elemental

The prepared Level 10 download below starts at (38,51) with the Dust
Elemental on the same stair. Three northeast steps expose terrain 30
at (42,49). At tick 25100 all 88 normalized scene operations match the
CASTLE2 painter, including icon 8 on that tile. The fifth move ends
in death at tick 25174.

Trying to climb instead attacks the elemental. The player misses and
the second counterattack kills at tick 25064. Searching on the landing
also ends in death. The faster elemental completes both due attacks
at tick 25039, leaving signed HP at -13 before the interruption.

The native traces in `check_armed_ten` and the Linux Firefox check
`--armed10` cover all three outcomes. None advances the campaign.

## Episode II Level 9 arrow trap and Dust Elemental

The Level 9 landing from the armed route below retains the slowing
effect. CASTLE2 and C# both charge 900 ticks per search and 37 per
ordinary step on this route. The direct approach triggers an arrow at
(40,8) and ends in a Young Adult Green Dragon attack. One search first
leads to a fatal Dust Elemental counterattack. Seven searches let the
player reach the stairs at (33,2) with 1 HP. The three native traces in
`check_armed_nine` cover 36, 36 and 50 turns, including both deaths.

Packaged Firefox `--armed9` reproduced all three prepared branches and
reopened Level 10 with 1/11 HP, 6 XP, the Morning Star and helmet.
The CASTLE2 harness loaded the download at (38,51), tick 24989, with
RNG bytes `fe613553`. The file
`~/.local/state/cotw/room-I4N3rfVP/arrow9-live/pass/castle2.sav`
has SHA-256 `39a66d760f40ced5a1453a812d8eb884fa435d6facd78a28829fbac3f2d2b870`.
The slowing effect has not expired by this checkpoint.

## Episode II armed route through Level 8

From the Level 5 snake-route landing, Firefox reproduced the Young Blue
Dragon death and separately equipped the Enchanted Leather Helmet.
On the northwest detour the dragon and Pale Wraith clear the remembered
row after pursuing the player. Taking an extra search brings a Smirking
Sneak Thief into range. Its theft roll before attacking leaves the player
at 3 HP after both hits at tick 8976. The first route reached Level 6
with 5/11 HP. The prepared `--blue5` download at
`~/.local/state/cotw/room-I4N3rfVP/thief5-live/reload/castle2.sav`
has SHA-256 `83ba50b6bb3cafa4e2a37cdcd066f486f91997dc03b1f04e13031a25e95f5aae`.

Six searches restore full health on Level 6. A Bear-Man hits on Level 7.
CASTLE2 and C# agree on all 15 and 40 approach turns respectively.
The Linux Firefox checks `--armed6` and `--armed7` descended and
reopened each generated floor.

Three Level 8 routes start at (8,18) with 6 HP. The direct approach
attacks a Gray Wolf occupying a trap and ends in death at tick 13901.
One search lets the wolf move. Slowing gas at (26,21) increases the
step cost to 37. At tick 14512 the 156 normalized draw operations
match 1088:03e0, including the mirrored wolf on a blank backing at
(30,25). Firefox reopened this branch at 1 HP. Five searches instead
reach the stairs at tick 16986 with 11 HP. The native traces cover
20, 24 and 28 turns.

Packaged Firefox `--armed8` on archive SHA-256
`9d949d43b390358eae22f56c72cbaf2d71ab3fb9bbcd380665f36f4640b706bf`
reopened Level 9 at (7,12) with both items and full health. CASTLE2
loaded the same download at tick 17023 with RNG bytes `0e22210d`.
The file `~/.local/state/cotw/room-I4N3rfVP/pass8-live/pass/castle2.sav`
has SHA-256 `8f7af4a315af10bb1378bacaa68147b6c08ed6ba1a03e67fd45fa0c22a0dd714`.
These cross-build segments do not prove an earned campaign.

## Episode II Level 4 Morning Star

On the separately generated Firefox landing at (24,43), moving east
avoids the snakes to the north. The 25 moves in `shade-star4.json.gz`
match CASTLE2 from the prepared `shade-star4.sav.gz` through tick 3651.
The Linux Firefox check `--morning-star4` picked up the Morning Star at
(49,44), equipped it as a Normal Morning Star and restored the equipment
and 11/11 HP in a fresh process. The CASTLE2 harness loaded the download
at (49,44), tick 3751. This branch is outside campaign proof.
The next 39 turns in `shade-snakes4.json.gz` match CASTLE2 through
tick 4851. Two Large Snake kills earn 3 XP each. Packaged Firefox
descended and reopened Level 5 with the weapon and 10/11 HP. The
CASTLE2 harness loaded this generated landing at (1,37), tick 4876.
The prepared download `~/.local/state/cotw/room-I4N3rfVP/snake5-live/restart/castle2.sav`
has SHA-256 `e64cd4ed487de6b5f2efc576478c9088e9ebb040b1e08227e27b67516e9e2fea`.

The download `~/.local/state/cotw/room-I4N3rfVP/star-green/armed/castle2.sav`
has SHA-256 `566fa5a18132eeb623fd29bada479abb1f1f16078ebe6369aacef939774dabed`.

The prepared import restart suite passed on 16c466f3 through Level 14
and on separate legacy segments through Level 27. It predates the
Level 4 statue and Level 3 bat changes.

## Episode II Level 4 west approach

From the post-retreat junction at (30,34), the west branch passes
chain mail at (20,10). The 37-turn CASTLE2 trace in `shade-statue4.json.gz`
leaves the armor on the floor. The Animated Wooden Statue hits at tick
8226. The player misses at 8276 and hits at 8326 before a fatal
counterattack. The port now accepts both observed flags for this
statue. Packaged Firefox `--trapdoor4` reproduced the prepared branch
alongside the dragon and snake deaths.

## Episode II Level 4 north passage

The Wolf-Man moves west after the retreat. The next 41 turns in
`shade-north4.json.gz` follow the passage north and skirt a Shadow.
On turn 39 the Shadow has reached (30,9) and cleared its remembered
row. C# now accepts the retained column as CASTLE2 does. The player
survives two Young Red Dragon hits and reaches (37,8) with 3/11 HP.

Packaged Firefox `--trapdoor4` reopened this prepared branch. CASTLE2
loaded the download at tick 8376 with matching map and RNG `fce5f885`.
The file `~/.local/state/cotw/room-I4N3rfVP/north4-live/retreat/castle2.sav`
has SHA-256 `378b1599971c94bfce4ae896187db745aaf0521d82dda3aa93bb6068d83787cd`.
That older download retained the Young Red Dragon's target row after
it reached (35,9). CASTLE2 found a secret door at tick 8976 from that
file. Playing the approach continuously in CASTLE2 instead clears the
row, retains column 35 and interrupts Search at tick 8526.

C# now follows the remembered target and clears its row on arrival.
The second search also accepts species 129 after it clears its row.
The corrected Firefox download at
`~/.local/state/cotw/room-I4N3rfVP/door4-live/retreat/castle2.sav` has
SHA-256 `5a32e833f3a17f33da47a9b96b78c44dfdc28231ce51a321a065102de02b5c71`.
Both packaged Firefox and the CASTLE2 harness reopened it, interrupted
the first search at 8526 and reproduced the fatal dragon attack at
8576. This branch ends in death.

## Episode II Level 4 Wolf-Man retreat

From the rested southern checkpoint below, CASTLE2 actions `77778433333`
leave the player at (30,34) with 6/11 HP. On move nine C# previously
refused the Wolf-Man's turn at (24,33). Reaching its remembered target
cleared the row while retaining column 24. The Level 4 movement guard now
accepts that state for the Wolf-Man. All 11 turns match the native trace
in `check_trapdoor_four_melee`, including map and RNG.

Packaged Firefox `--trapdoor4` reopened the rested save, played the retreat
and reopened the new download. CASTLE2 loaded it at tick 7351 with matching
map and RNG bytes `18af1bab`. This is a prepared branch.
The file `~/.local/state/cotw/room-I4N3rfVP/boot4-live/restart/castle2.sav`
has SHA-256 `e6bcba86f0077477bdfe92bbab1255d5db32c9c75246abc6e2bf71cd30aaace9`.

## Episode II Level 4 southern passage and melee

From the Firefox trapdoor landing at (6,45), the northeast approach
ends at (14,41). The Shadow hits twice and a Large Snake kills the
character at tick 3326. The southern detour avoids the Shadow. The
Wolf-Man blocks the north passage at (24,32). CASTLE2 and C# agree
on the fatal attacks at ticks 4251 and 7901 on the direct and rested
approaches. The three traces in `check_trapdoor_four_melee` exercise
the seen and alerted opponents through their death frames.

Packaged Firefox `--trapdoor4` reproduced the northeast death. On the
separate southern route it took 43 moves and five searches to reach
11/11 HP at (29,34), tick 7076. Firefox reopened the checkpoint.
CASTLE2 loaded it with the same map and RNG bytes `04875849`.
The download at `~/.local/state/cotw/room-I4N3rfVP/wolf4-live/south/castle2.sav`
has SHA-256 `f10b81d578040ae5854c26cb0a0be3a9b2f7fcb6876bd1eb896482b9cbac0504`.
These branches use a prepared download across builds.

## Episode II Level 3 east stair fight

From the (22,4) Firefox download, six east attacks against the Giant
Bat end at tick 3251 with zero HP. CASTLE2 resolves the first two
bites before day-boundary healing at tick 3001, leaving 8 HP. C# now
accepts the seen and alerted bat states and applies the same melee
ordering on fresh Level 3. The trace in `shade-east-bat3.json.gz`
checks all six turns. Packaged Firefox `--fresh-trap3` reproduced the
fight and separately reopened the west trapdoor landing. These runs
use a prepared Level 3 save.

## Episode II fresh Level 3 trapdoors and Level 4 restart

The Level 3 download at (22,4) below has no cached Level 2. West and
northwest both trigger a fixed trapdoor. The port now stores Level 3
separately and accepts the resulting cache chain only with a triggered
trapdoor. Clearing the triggered bit in a disposable copy makes load
fail with HTTP 400.

At the fixed DOS clock, CASTLE2 and C# land at (49,7) at tick 2976.
On the southwest step a Large Snake bites before the new day restores
one HP. This leaves 9 HP at tick 3001. A south step leaves 6 HP after
another bite and Viper poisoning. The replay checks both approaches,
reloads the landing and compares the maps, messages, HP, mana and RNG.

Packaged Firefox `--fresh-trap3` continued the previous browser download
on a new build, went west and reopened Level 4 at (6,45) with 11 HP.
CASTLE2 loaded that download at tick 2976. Save SHA-256
`2f34cdc6c7c32555bbe940bea65914d9a8b37314b5c7531220d9908dad60570e`.
The browser download is in `~/.local/state/cotw/room-I4N3rfVP/trap3-live/fall/`.
A diagnostic northeast route reached (14,41) before a species 83 melee
refusal. This is a cross-build checkpoint, outside release campaign proof.

## Episode II fresh Level 3 bat arrival

The Firefox opening on 1f4876f6 stopped at (9,14) on Level 2, tick
2926. At 2026-12-20 12:56:52 UTC the fixed-clock replay reproduced
the same refusal for an awake Giant Bat at (12,7). It is due at 2959,
eight ticks after arrival. The sight check now leaves its turn pending.

The native fresh-floor diagnostic exhausted its instruction budget in
the corridor routine. This layout tests the C# fallback. Original
generation parity is unproven. CASTLE2 loaded the C# landing at (30,15)
and moved southeast twice and east once. The restart test compares
the three subsequent maps, RNG states, clocks, health and mana.
The browser opening now downloads the Level 2 save before descending.
The failed opening has no winner or continuation claim.

A separate Firefox opening reached (22,9) but failed to paint. The
recorded download `shade-lit3.sav.gz` now renders in packaged Firefox.
All 922 drawing operations match CASTLE2 1088:03e0 on kind, resource,
position and size. This includes the roster repaint over terrain 46.

A new 60/60/60/50 opening with Linux package SHA-256
`6fbd7ac795e67e1604b49fb6328c936a27f6df824f9b1d0445632a1831376053`
reached (22,4), tick 2951 with 11 HP and 5 mana. Firefox restarted
from the download and CASTLE2 loaded it at the same position and clock.
Save SHA-256
`cac36d81dbb766bbdbb1a7b2da2ac3a2a79333266ba259430b20d7e5af5a6f49`.
The action log and both downloads are under
`~/.local/state/cotw/room-I4N3rfVP/lit3-browser.log` and
`lit3-browser/create/` in that directory.

## Episode II imported Level 26 room and Abyss Fiend

The live-clock Firefox save at (55,19) below has a Horned Devil moving
offscreen. CASTLE2 opens the door at (54,21), then reveals the northern
room at (40,13). A Spiked Devil and an Abyss Fiend wake during the
approach. The C# replay of `import26-fiend.json.gz` checks 25 actions,
including rendering the revealed room before combat. At (40,11) the
character misses and takes two hits, dropping from 5 HP to −4 at tick
47775. The direct southern path also proved fatal in CASTLE2 when a
Gruesome Troll blocked the corridor. These are diagnostic outcomes.

Packaged Firefox `--prepared-import26` saved before the attack and
reopened the encounter. CASTLE2 loaded that download and repeated
the same miss, hits, final HP, map and clock. Download SHA-256
`cb82f35781627d51dab890d52176af8012a53d26fe052896f6686c72797b9661`.

## Episode II prepared import from Level 25 to 27

Starting with the Firefox download below, five moves bring the character
to (43,9). Search reveals a secret door at tick 46300. The imported
route now handles the distant Abyss Fiend, Ice Devil and sleeping
creature turns. On the fixed test clock, 36 actions reach Level 26 at
(60,41) with 4 HP. Another 23 reach Level 27 at (17,32) with 5 HP.
The two traces in `import25-stairs.json.gz` and `import26-stairs.json.gz`
come from CASTLE2 movement dispatch at 4:04a4. The replay compares
each turn and checks each landing in a fresh C# process.
The packaged Firefox `--prepared-import25` route saved and reopened
Level 26. CASTLE2 loaded that live-clock download at (55,19), tick 47100.
Download SHA-256
`e8be8eb9ce85cf2af17d2947ed32dc59de1921ca94c81df1adb8b883b102f534`.

CASTLE2 also loaded the C# Level 27 save at tick 47700 with RNG bytes
`5e7d9aa8` and map SHA-256
`5ecd9f9051e6a9568596123af1635781f928eda8ad1be2692164e4307cb602f6`.
Four alternate Level 26 arrivals check the effects of sight and wake
rolls on the saved random state. The prepared character has an empty
bag and no mana at Level 27. The earned import campaign remains open.

## Episode II prepared import from Level 24 to 25

The Firefox Level 24 download in `import24-fcbada29.sav.gz` starts at
9 HP. Four southeast steps, south, three southeast steps and south reach
the stairs at (9,23) with 1 HP. The route exercises offscreen wandering,
Ice Devil pursuit and rendering of doors and corridors.

With the fixed DOS clock, CASTLE2 and C# reach (45,24) at tick 45575.
`check_import_twenty_five` compares all ten turns and reopens the save.
Three other clock samples check the map and saved random state when
nearby creatures check sight or distant creatures synchronize their
turns. Nine sampled descents completed through the public API.
The packaged Firefox `--prepared-import24` run reopened Level 25.
CASTLE2 loaded that download at (46,12) with 1 HP. Its SHA-256 was
`8a5b8d38cd0342568b4ca336a18968c36f31b0633ad440eedeab5f133e4274fb`.
The live clock can select other layouts. This checkpoint comes from
a prepared legacy import and supplies no earned campaign evidence.

## Episode II Level 27 ranged attack and escape

From the northern passage, one north step and Phase Door bypass
the Spiked Devil. Search at (32,9) ends when Surtur approaches.
Lightning Bolt hits him at (31,10), leaving 242/250 HP. His lightning
counterattack leaves the player at 16/36 HP. After Phase Door he has
244 HP. The packaged Firefox `--prepared-rank7-return27` route saves
and reopens (38,11) at tick 829867 with 6 mana. Download SHA-256
`8151a7a346f4f332a60762db70d4b83e72174053acbcc775f758b06185ae2af6`.

CASTLE2 loaded this download. Another bolt at (33,8) leaves Surtur
at 236 HP. Repeating the same target misses and his whirlwind kills
the player. The C# replay checks the two native traces in
`shade-strike27.json.gz` and `shade-whirl27.json.gz`, including saved
boss HP, position and next turn. Firefox stops before this fatal
branch. This prepared route provides no campaign win.

### Controlled lethal Lightning Bolt

`check_controlled_helm_drop` sets Surtur's HP to 10 on a disposable
copy of the escape checkpoint. CASTLE2 18:00e4 and 4:04a4 targeting
(33,8) triggered page 24. After five moves (88877), 4:0af6 picked up
the Helm of Storms at tick 830097. The C# test checks the kill and
pickup maps, final RNG, and a fresh-process reload with exactly one
Helm in the bag and the keep visit still pending. The altered branch
ends there and is excluded from campaign evidence.

## Episode II Level 27 northern passage

From the tick 828305 Firefox download, CASTLE2 species 115 at
(52,48) retained column 52 with a cleared target row after six
Phase Doors. C# previously refused the seventh cast with HTTP 409.
The Level 27 pursuit check now accepts that state. The 24 actions
in `shade-phase27.json.gz` match CASTLE2 through eleven casts,
eleven north moves including six damage from a blade trap, and two
more casts. Packaged Firefox `--prepared-rank7-return27` saved and
reopened (30,18) at tick 829351 with 30 HP and 11 mana. The Spiked
Devil at (30,14) guards the approach to Surtur at (28,7). This is
a prepared checkpoint.

## Episode II Level 27 recovery after Surtur's first hit

Two Phase Doors from (29,38) reach (24,44). On the second cast
species 58 moves from (34,36) to the remembered (34,37) and clears
only the row. Wandering instead changed the map and RNG at tick
485905 and delayed the interruption by 750 ticks. The first two
rests now match CASTLE2 at ticks 490305 and 559955. The third rest
takes 447 HTTP steps. CASTLE2 did not return from that entire rest
in the emulator. From a C# checkpoint at tick 800105 the final 47
steps match the original endpoint, map and RNG at tick 828305.

Packaged Firefox `--prepared-rank7-return27` reopens the full 36 HP,
24 mana save at (55,53). SHA-256 of this download was
`e13c51cbd1ab157278947031b13abc96aa670aaabba49e0c95344354ff84ef95`.
CASTLE2 loaded it and reproduced the five moves west and north
through the Dust Elemental death at tick 828513. C# now handles both
north attacks instead of refusing the first. The restored save remains
available for a different approach. This is a diagnostic route.

## Episode II Level 27 escape to Surtur

From the interrupted rest at tick 484993, Phase Door, two southeast
steps, eight east and seven south reach (32,31) with 36 HP. The Abyss
Fiend stands on terrain 42 at (32,33). CASTLE2 paints icon 351 over
icon 28 twice. All 845 draw operations match in order at tick 485655.
Three more Phase Doors reach (29,38) with 27 HP and 11 mana after
Surtur hits. The 21 turns match the native map, RNG, messages and stats.

Packaged Firefox `--prepared-rank7-return27` checks the original lethal
Spiked Devil branch and reopens the escape download at tick 485805.
The escape save SHA-256 was
`885c9192307abc689abb592086679718a73d8dd0fc88cf7344bc929b801e8b83`.
CASTLE2 loaded that save with Surtur at (28,38) and 250/250 HP.
Attacking west immediately ends at tick 485855 with −2 HP in both
engines. This prepared route reaches the fight without proving a win.

## Episode II diagnostic import through the east passage

From the Level 3 download at (6,17), 43 commands reach (30,27) at
tick 400282 with 31 HP and 21 mana. CASTLE2 and C# agree after each
turn on position, health, mana, messages, map and RNG. The Hobgoblin
survives three strikes before dying on the fourth. Rendering marks
it seen, including after the first hit. The tick 400100 scene matches
all 149 original drawing operations in order. The lit pile and concealed
trap use pattern brush 0x9201. A published Level 4 save at (30,1)
also needs terrain 25 at (33,7), drawn like the wall beside the door.

A separate live descent stopped with an awake Giant Bat at (5,21)
seven ticks before its deadline. Replaying from a reconstructed Level 2
save at 2026-12-20T11:02:37Z first exposed another stale spare handle
on cold load. Clearing it restores descent. The bat can update sight
without moving early. CASTLE2 loading the resulting Level 3 save agrees
on four south steps through the White Wolf bite and gas trap. These
diagnostic imports do not establish earned campaign completion.

## Episode II imported mana recovery

The diagnostic Episode I ending from 61ff2e9e imports with 4/36 HP,
0/21 mana and 538 XP. CASTLE2 action 80 restores two mana per year in
town and on the empty Level 1 connector. The HTTP check covers all 660
and 659 rest steps respectively and reloads each save in a fresh process.
Firefox on the self-contained build completed the Shade encounter and
reloaded Level 3 at (6,17), tick 399068, with full HP and mana. A cold load used to retain
a stale spare map handle on Level 3. The first south step then refused
to move species 93 off a pile. Clearing the unbound spare on Levels 3
and 4 lets seven south steps match CASTLE2 map hashes, RNG and resources.
Firefox checked the live import and restart separately from those seven
steps on the recorded map because the published game uses live time. These
are diagnostic checks only.

## Prepared import and the two Level 14 maps

The kind-five correction in f9afddb7 affects dungeon generation as well
as shops. CASTLE2 segment index 11 at 00bc rerolls subtypes 0 and 1
when mode bit 2 is set. Applying just that change to 6723de2e moved
the same Level 13 save's landing from (60,41) to (6,1) at tick 27250.
The current route checks the landing, reload and south step to (6,2)
against the post-step map and RNG from CASTLE2 loading the C# save.
This does not independently verify native generation.

The separate statue and deeper restart tests begin on the preserved
6723de2e landing. CASTLE2 checks its original map digest, actor count
and first south step. The Level 23 native runner accepts numeric spell
and direction commands alongside the letter commands for rest and search.

## Episode II trained return to Level 27

From the Level 26 shelter, the west detour uses Phase Door to bypass
the dragon and reaches the stairs at (9,36). All 20 actions through
the cached Level 27 landing at (17,25) match CASTLE2, including map
and RNG. Packaged Firefox `--prepared-rank7-return27` saves at tick
317093 with 36 HP, 5 mana and 1362 XP. Two builds produced the same
save SHA-256 `69b77272b55a85184eb7a32b9e2ebd0a97542eae342f6ef97abaf6347e548058`.

After restart, CASTLE2 action 80 and 280 C# rest requests both stop
at tick 484993 with 36 HP, 15 mana and RNG bytes `0896c4df`.
The Spiked Devil at (18,25) uses the existing burn and gate handler.
Four east attacks now reproduce the burn, lash, gate and lethal turn.
The Firefox regression ends in death. The earlier landing remains
available for another approach to Surtur.

## Episode II trained character recovery on Level 26

From `shade-pursuit1362`, two west steps and Phase Door separate the
character from the Abyss Fiend. Rest ends at tick 248817 with 36 HP
and 6 mana. A second Phase Door reaches (36,9). Rest previously stopped
with HTTP 409 when species 23 became active at (2,36) after tick 288467.
The existing scheduled handler now runs that turn on Level 26.

Both interruptions match CASTLE2 action 80 on the corresponding saves
for time, HP, mana, map and RNG. Packaged Firefox
`--prepared-rank7-shelter26` reopens the second save at tick 316317
with 36 HP, 9 mana and 1362 XP. This is a prepared regression.
On the third southwest step the Bull-Man reaches (35,10), clears
its target row and retains the column. The next turn now accepts
that state. The 13 moves to (23,15) match the original map and RNG.

The Very Old White Dragon at (22,16) uses the same four attacks
as on Levels 20 and 24. CASTLE2 writes HP 30, 21 and then 22 on
the first melee turn. Level 26 now resolves attacks before daily
healing. The second attack kills the character at tick 316885 with
−4 HP. Firefox confirms the fatal branch after reloading the rested
save. The recorded save remains available for other routes.

## Episode II Level 26 pursuit

From the Firefox save at (24,26), Phase Door reaches (26,18).
Species 57 remembers (26,21) when the player turns west. At tick
293450 it moves to (26,23), then reaches its target at tick 293550
and clears only the row. Previously it wandered to (27,25).
All 25 steps after the cast now match CASTLE2 through (4,19),
including map and RNG. Packaged Firefox `--phase26` descends and
reopens Level 27 at tick 293975 with 9 HP and −5 mana.

The post-fix browser save landed at (46,8). A separate earlier
landing at (26,44) ended in a lethal Surtur hit after six north
commands in both engines. Neither establishes an earned victory.

## Episode II Levels 24–26

On the fixed-clock landing at (56,44), moving north triggers sleep gas.
CASTLE2 4:04a4 and the C# handler both spend 25 ticks moving and 600
asleep, ending at tick 291500 with 5 HP, −4 mana and RNG bytes
`1dc729d4`. Packaged Firefox `--gas24` reopens the resulting save.

On the separate Firefox landing at (21,31), two searches reveal the
secret door. All 39 actions to (7,16) matched CASTLE2. Packaged
Firefox `--west24` checks the descent and reload on a generated Level 25.
It also opens the recorded Level 25 landing at (49,30) where terrain 31
previously prevented rendering. The scene matches all 78 native drawing
operations, preserving paint order within each cell. Seven moves to
(56,27) matched CASTLE2. Firefox descends from there and reopens
Level 26 at tick 293275 with 8 HP. These are separate save-based
segments across builds, with no end-to-end campaign claim.

## Episode II Level 23 Abyss Fiend

From the Firefox landing at (23,57), `check_rest_twenty_three` compares
two branches with CASTLE2. Rest is interrupted at tick 299550 with 10 HP
and −3 mana. After reload, moving north triggers two Fiend hits and
leaves 1 HP. Level 23 now uses the existing Fiend attack sequence,
including the burn roll.

The other branch walks east without resting. Species 121 and 4 retain
their target column after clearing the row. All 32 steps check map,
RNG, position, time, HP, mana and messages through (31,41) at tick
290000. Firefox `--rest23` exercises both branches with save and restart.

Approaching (28,31) directly proved fatal. Phase Door at (28,33)
lands at (20,23). Species 5 reaches the old target and clears only
the row. CASTLE2 synchronizes its future deadline to tick 290350,
three ticks earlier than the queued turn. Without that adjustment
the actor falls one tile behind on step eight. The eight northwest
steps from `shade-phase23.sav.gz` match CASTLE2 through tick 290450.
Packaged Firefox `--rest23` also takes this route after restart.

Five more northwest steps expose terrain 42 at (7,9). At tick 290575
the renderer now matches all 308 CASTLE2 1088:03e0 drawing operations,
including brush 0x9200 and icon 28. The route continues to (5,14)
at tick 290850. Packaged Firefox `--rest23` descends and reopens
Level 24 with 4 HP and −4 mana at tick 290875. The landing depends
on the local clock, so the test compares the entire visible state
before and after restart. This is a recorded segment of a fresh
character campaign. End-to-end release evidence remains outstanding.

## Episode II Level 22 mana debt

On the recorded landing at (12,54), the unsigned mana comparison
treated −1 as full. Rest and regeneration now read current mana as
signed. CASTLE2 4:04a4 action 80 and the C# rest loop both end at
tick 288475 with 11 HP, 5 mana, RNG bytes `977de068` and the same
map and Dexterity recovery message. Packaged Firefox `--debt22`
rests from −1 and reopens the full-mana save.

Without resting, four south steps and Search reveal the east door.
`check_debt_twenty_two` compares all six turns including entry against
CASTLE2 and checks the sleeping actors at (51,52) and (29,21)
across reloads.

## Episode II Level 21 rest and Level 22 descent

From the recorded Air Elemental landing, Phase Door and four north
steps lead to (58,28). CASTLE2 4:04a4 completes Search at tick
181975 despite distant movement. Rest for mana from the same spot
is interrupted at 194625 with 11 HP and zero mana. The C# map,
clock, messages and RNG match both actions. Firefox reopens the
interrupted rest save.

On a separate branch, casting Phase Door twice and confirming
overdraw in Firefox reaches (52,22). CASTLE2 18:00e4 also leaves
11 HP and −1 mana. Eight north and five west steps reach the stairs.
The packaged `--glyph20` check reopens Level 22 at tick 181675
with the mana debt intact. These Level 21 branches start from the
recorded landing, independent of the newly generated descent.

After recovery, one Phase Door and a north attack lead to a lethal
Ancient Green Dragon encounter at tick 288575. A separate branch
casts five times, moves west and then northeast four times. The next
northeast command attacks the Pale Wraith on a hidden glyph. CASTLE2
resolves combat before the trap and drains mana to −2 at tick 288900.
The regression checks both branches against native movement and
combat. Firefox verifies the Wraith messages and reopens the drained
save with the player still at (20,35).

On the escape branch, three further Phase Door casts with confirmed
overdraw lower maximum health to 10. The Pale Wraith reaches (25,30)
at tick 289050 and clears the remembered row while retaining column
25. The player crosses acid spray and reaches (17,22) with 6 HP and
−3 mana. The movement regression checks all 20 native turns through
the stairs. Firefox descends and reopens Level 23 at tick 289200.

## Episode II Level 21 Air Elemental and occupied glyph

The packaged Firefox `--glyph20` check continues west, rests for
mana and uses Phase Door twice. Two searches reveal the door at
(28,27). The player descends at (29,28) and the Level 21 download
reopens at tick 181225 with 11 HP.

From the recorded landing at (56,39), south attacks an Air Elemental.
Two north steps, Phase Door and two north commands instead attack a
Very Old Red Dragon standing on a hidden glyph. CASTLE2 5:0000
resolves melee before the glyph. Both encounters are fatal.
`check_air_twenty_one` verifies the native maps, RNG, clock, health
and combat text. Firefox checks both death messages from the same
recorded landing because the generated floor varies with the clock.

## Episode II Level 20 Dexterity glyph and west passage

From the recorded Level 20 landing (31,15), CASTLE2 5:0000 and C#
reduce current Dexterity from 50 to 36 at (33,13) and retain base
Dexterity 50. The spent glyph loses its empty map object. Continuing
northeast ends in combat with a Gelatinous Glob at tick 120750.

The west route passes a dormant creature at (37,11). Painting it
sets the seen bit without waking it. CASTLE2 4:04a4 completes Search
at (24,12) despite distant movement. The packaged Firefox `--glyph20`
run restarts after the glyph and again before Search, finds the
secret door and enters (23,12) at tick 121550 with 8 HP.

## Episode II Level 19 lightning and Abyss Fiend

The Level 19 Firefox save at (13,20) reproduces the hidden lightning
glyph. CASTLE2 5:0000 and C# both take 5 HP on the north step.
`check_lightning_nineteen` checks the messages, health, map, clock
and RNG, then reloads and checks twelve steps to (11,9). The Abyss
Fiend at (19,12) pursues with a valid remembered target. The packaged
Firefox `--lightning19` run restarts after the hit and again on
Level 20 at tick 120625.

## Episode II Level 18 dormant creature and dragon

On the Firefox landing at (49,12), species 118 at (1,7) stays asleep.
CASTLE2 5:0000 advances its due tick to the world clock on each move,
including the door at (51,13). `check_wake_eighteen` verifies the
saved actor across reloads and checks both routes from (53,13).
Continuing east leads to a fatal Old Blue Dragon attack at tick
119900. Phase Door (18:00e4) lands at (56,18) with 11 HP and no
mana. The next south step reaches the stairs. The packaged Firefox
`--wake18` regression descends and reopens Level 19 in a fresh
process at tick 119950.

## Episode II Level 16 to 18 browser route

The packaged Firefox `--wander16` check also takes the first Phase
Door landing west to the secret doors at (30,35). Five west steps
and another cast reach (24,27). Three east and three southeast steps
reach the stairs. The check descends and compares the displayed
state after reopening Level 17 in a fresh process at tick 119150.

The recorded Level 17 landing at (7,38) is specific to that generated
floor. North, Phase Door, east, southeast, eleven east and six north
reached (28,35) in Firefox. The Level 18 download reopened at (49,12)
with 11 HP and 1 mana at tick 119725. Its SHA-256 was
`5f3aafb5e5b5472a6d02986c1ca49815e5817b0fa075d81f6406b02da09e0391`.
These are campaign segments across builds. Release campaign proof
remains outstanding.

## Episode II Level 16 Ice Devil and dragon

From the Firefox save at (50,14), `check_wander_sixteen` checks the
Ice Devil's first three eastward player turns against CASTLE2 5:0000.
The packaged Firefox `--wander16` check saves at (41,27) and reopens
that corridor in separate processes. Four west commands reproduce the
fatal Ice Devil encounter. Four Phase Door casts instead reach (36,33)
with 11 HP at tick 118200. The fourth cast leaves dragon 38 pursuing
the last visible position (33,25), where it clears its remembered row.

Maps, clocks and RNG match CASTLE2 18:00e4 on all four casts and
5:0000 on the south step after reload.
After reopening the escape save, Firefox reaches (30,33) at tick
118350 with 11 HP. All six westward moves match CASTLE2 maps,
clocks and RNG, including the Ice Devil resuming its wander after
reaching (33,25).

With the same four casts and no scene requests, both 46-byte actor
records match the native trace after each cast. Rendering between
casts marks visible actors seen (byte 11 bit 0) in
`EpisodeTwoSceneGraphicsRecovery.Package`. The native spell trace
omits paint, so it cannot verify that rendering side effect.

## Episode II Level 15 Cave Bear

From the Firefox landing at (54,35), the Cave Bear at (48,50) stays
inactive and its due tick follows the world clock. The map, position,
clock and RNG matched CASTLE2 5:0000 on all 23 moves to (32,33).
`check_bear_fifteen` checks the saved bear clock before and after
reloading. The `--bear15` Firefox run follows the west corridor,
descends at tick 115475 and reopens the Level 16 download.

## Episode II Level 14 cold glyph

Moving south from (22,20) triggers glyph 17 at tick 114325. CASTLE2
5:0000 and C# both reduce health from 11 to 7. The map, position,
clock and random state matched on all 21 moves to (38,39).
`check_cold_fourteen` checks the hit and the first step after reload.
The `--cold14` Firefox run reloads after the glyph and again after
descending to Level 15 at tick 114850.

## Episode II Level 13 distant thief

The rested Level 11 character found the secret door and descended
through Level 12 to (26,35) on Level 13 at tick 113650. The inactive
thief at (49,50) is outside wake range. CASTLE2 advances its overdue
clock without moving it. `check_thief_thirteen` compares the map,
position, clock and RNG for all 22 moves to (39,14) against CASTLE2
5:0000. The `--thief13` Firefox check descends at tick 114225 and
reloads the generated Level 14 save in a new process.

## Episode II Level 11 rest and search

At (19,8), tick 25200, the player has zero mana and two active Slow
effects. CASTLE2 4:04a4 action 42 discovers the secret door at tick
26400. Action 80 from the same save restores 5/5 mana at tick 108600,
with two speed recovery messages. Distant movement alone does not
interrupt either action. Nearby creatures and damage still interrupt.
`check_rest_eleven` compares both maps and RNG states. `--rest11`
checks both commands in Firefox and reloads the rested save.

## Episode II Level 11 slowing glyph

From the Level 10 download at (30,32), the fresh character reached
Level 11 at tick 23608. Moving west from (31,8) at tick 24200 triggers
glyph 18 while the gas effect is still active. CASTLE2 and C# both take
50 ticks per move. The first 361 map hashes match on alternating steps.
The gas expires at tick 39050, restoring 37-tick moves. CASTLE2 loaded
the C# save at tick 41936 and confirmed expiry at tick 42010, followed
by a 25-tick move. `check_slow_eleven` checks both expiries and reloads.
The `--slow11` Firefox case checks the trigger and first move after restart.

## Episode II Level 9 slowing gas

The fresh character reached (23,42) at tick 21351 with 11 HP. Moving
northwest triggers trap 14. CASTLE2 5:0000 reports a gas cloud and
slowing at tick 21388, then reaches (23,41) at tick 21425 when moving
east. `check_slow_nine` checks both maps and RNG states, with a save
and server restart between moves. The `--slow9` Firefox case repeats
the two moves across a downloaded save, reaches the stairs at (27,19),
then descends at tick 22461 and reloads the new Level 10 save.

## Episode II Level 7 Rat-Man

The Firefox download at (16,41), tick 10951, faces a Rat-Man to the south.
CASTLE2 5:0000 resolves four attacks with player HP 9, 9, 6 and -3.
`check_seven` compares the messages, map and surviving random states,
then checks the alternative Phase Door cast to (21,36) at tick 11001.
The `--book6` Firefox run loads the corridor save and checks all four
turns and the death screen. At (16,42) the Rat-Man starts with flags
0x010e. CASTLE2 resolves three attacks with player HP 6, 6 and 0. The
alternative Phase Door cast reaches (17,49) with 11 HP and zero mana.
The browser check takes the northwest and north steps, descends at
tick 20001 and reloads the resulting Level 8 download in a new process.

## Episode II Level 6 Phase Door book

From the alternate landing at (44,58), two northeast steps and two west
reach the book at (44,56). CASTLE2 10:1538 teaches Phase Door at tick
5751. Casting through 18:00e4 moves the player to (48,50) at tick 5801.
`check_book_six` checks both random states and casts after reload. The
`--book6` Firefox check picks up and reads the book, downloads the save,
then casts the learned spell in a fresh process.

Fifteen steps from that cast reach (33,48) at tick 6176. CASTLE2 5:0000
resolves two west attacks against the Pale Wraith with mana dropping
from 4 to 3 and current intelligence from 60 to 58. A third attack ends
in death from the Dust Elemental. Casting Phase Door before combat
instead reaches (27,49) at tick 6226. The same checks cover both paths
from the corridor save, with the fatal third attack checked by API.

Two north steps after the escape reach the down stair. The live Firefox
check descends at tick 6301 and reloads the generated Level 7 download.
The recorded landing at (17,5) has terrain 61 at (17,4) and (19,5).
CASTLE2 1088:03e0 paints both with brush 0x9201. After folding the two
mirrored icon copies into mirrored draws, all 113 operations match the
managed scene. The fixture checks that frame before and after resaving.

At 2026-12-19T12:27:39Z the same descent generates a landing at (12,6).
Terrain 32 at (12,5) uses brush 0x9200 and icon 10. The fixed-clock
`check_book_six` replay compares all 78 draws with CASTLE2 1088:03e0.

A local diagnostic replayed the corridor escape and descent for each
second of 2026-12-19 12:27 UTC. All 60 rendered after the fixes, up from 58. At second
05 the landing at (15,4) now renders terrain 31 and matches all 79
CASTLE2 drawing operations. At second 24 the inactive thief at (23,8)
uses the sight check on arrival and on the next turn. After reloading
the generated save in CASTLE2, moving north reaches (13,8) at tick 6326.
The C# regression checks the resulting map, messages, health and RNG.

## Episode II Level 6 western landing

The western descent landed at (6,28) at tick 5551. Five south actions
from this download reach the Evil Warrior. CASTLE2 resolves the fifth
as a missed attack and a fatal hit at (6,32), tick 5701, with -9 HP.

From the same landing, resting and moving four steps north reached (6,24) with 9/11 HP at tick 7401. CASTLE2 segment 5 offset
0 resolves the first attack against the sleeping thief with two hits
against the player. The second attack ends with a tug on the purse.
`check_west_six` checks both turns against the native messages, position,
health, clock, next creature turn and random state. The `--thief6` Firefox
case downloads the tick 7501 save and compares visible state after restart.

The same landing allows a return to (9,40) on Level 5 and a potion
pickup three steps south. The 32-byte Levitation potion has flags 0x22
in place of 0x32 on the 42-byte version. CASTLE2 segment 10 offset
0x1538, slot 18, grants effect 62 for 30 timer units. Drinking it on
Level 5 leaves 5 HP after a bat bite. Carrying it downstairs first
leaves 6 HP at tick 5851. CASTLE2 loads both the initial post-use save
and its re-save with the same effect and three remaining bag items.
Bag capacity shrinks from four to three on reload and handles change.
The Firefox check compares visible state, RNG and the timed effect.

The wand from (31,26) on Level 5 casts Detect Objects. CASTLE2 segment
10 offset 0x1538 with slot 17 spends four charge units and reduces the
value by 125. The API checks both floor maps and the 1290 Level 5 draws,
including the two revealed items on terrain 10. Firefox verifies the
remaining charges and RNG after reopening the Level 6 download.

## Episode II Level 5 decorated terrain

The Level 5 Firefox save at (26,27), tick 4051, failed to render on the
Linux package. CASTLE2's 1088:03e0 painter draws brush 0x9201 and icon 9
at (48,17) for terrain 58 with flags 38. It also draws brush 0x9102 and
icon 53 at (51,39) for terrain 140. The first repair alone drew 1242
operations. With both cells restored, `check_decorated_five` matches all
1244 native operations grouped by coordinate, preserving paint order
within each cell. The republished Firefox build loaded the map, moved
east and saved after collecting an amulet at tick 4076. The `--goblin5` Firefox regression continues from this same fixture.
It kills the Goblin for 1 XP and attacks the Large Snake twice. At tick
4226 the player has 9/11 HP. Each save matches the RNG after the original
movement dispatcher executes with the saved C2O1 creature order and C2R1
random state restored. The original loader alone rebuilds the roster in
map order, which changes the snake's hit rolls. The test also checks the
combat messages and reopens the tick 4226 download in a new process.

On a northwest attack from (27,27), CASTLE2 segment 5 offset 0 resolves
a miss against the Huge Ogre and a lethal counterattack at tick 4276.
The HTTP replay checks the unchanged position and -1 HP. Firefox
checks the attack messages, death cause and new-character focus.

The southwest branch from that download reaches (26,30) at tick 4301
with 2 HP. A Bandit occupies the glyph at (26,31). CASTLE2 segment 5
offset 0 resolves melee before checking the trap. The player misses and
the Large Snake bites, leaving -3 HP at tick 4351. The replay checks
that the glyph stays intact and the player stays at (26,30). Firefox
checks the death cause and new-character focus.

The player escapes northeast, picks up a wand and triggers a teleport
trap. At tick 4551 species 73 has cleared its remembered target row but
retained column 31. CASTLE2 moves it north to (32,14), due at 4630. The
test verifies this actor and RNG 0x404d7330 at tick 4576, with the player
at (44,39) and 4/11 HP.

From that download the western route takes one northwest step, 34 west
and two south. Firefox reaches the connected stair at (9,40) at tick
5526. The descent reaches Level 6 at tick 5551 with 6/11 HP. The landing
varies with the clock, so the restart check compares the downloaded
character against the visible state immediately after descent.

Going east instead after collecting the wand reaches (36,28) with 9/11
HP at tick 4551. CASTLE2 segment 5 offset 0 resolves the south attack
as a miss and six Carrion Creeper hits, leaving 0 HP at tick 4601.
The API replay starts from the wand download. Firefox branches from
the tick 4226 save and checks the death text and new-character focus.

Continuing east past the Creeper and turning north reaches (40,17)
at tick 4826. The Giant Bat at (39,19) has forgotten the target row
but retains column 39. CASTLE2 segment 5 offset 0 leaves it there on
an east step, due at 4882. Search through segment 4 offset 0x04a4
instead moves it to (37,19), due at 4948. Both branches compare the
saved random state and creature record. Firefox takes the east step.

After a restart and rest, the player reaches tick 5126 with 5/11 HP.
CASTLE2 draws the Large Snake at (44,33) on terrain 3 with flags 6
during both map painting and creature repaint. The saved scene matches
all 1239 native operations grouped by coordinate. The Firefox regression
reopens the rested save in another process and compares visible state.

Taking two north actions from the rested save reaches (44,38) at tick
5201. CASTLE2 paints icon 318 unmirrored on terrain 99 at (39,29) and
mirrors the Large Snake on terrain 1 at (44,35). The replay compares
all 1242 normalized operations and Firefox reloads the northern save.

The next two south steps at ticks 5151 and 5176 put the Large Snake
on terrain 99 at (44,34). CASTLE2 paints the tile into a scratch bitmap
and flips it onto the map. Representing each flip as a mirrored snake
produces 1232 and 1229 operations respectively. The first frame is pinned
in `check_decorated_five`. Firefox checks both steps for rendering errors.

Continuing south from (44,49), CASTLE2 segment 5 offset 0 enters the
empty terrain 18 threshold at (44,50). The reveal changes flags 0x2e
to 0x26 at tick 5401 and leaves RNG 0xde27738f unchanged. The HTTP
replay compares the full map and saved RNG after eleven south steps
from the rested save. Firefox follows those steps across the threshold.

At (42,54), search runs CASTLE2 segment 4 offset 0x04a4 with action 42.
The Large Snake clears its target row and retains column 44. The Giant
Bat interrupts the search at tick 5651, leaving 5/11 HP. The replay
checks both messages, RNG 0x93964ade and the snake at (44,44) due at
tick 5671. Firefox repeats the search through the published controls.

Attacking north then kills the Giant Bat. CASTLE2 segment 5 offset 0
awards 2 XP for a total of 3 at tick 5701 with 5/11 HP. The replay
checks the combat text, experience, health, clock and RNG 0x12832f83.

The next search ends at tick 6001. During the attack north, species 19
retains its target column after clearing its row and moves from (44,39)
to (44,40), due at 6114. The Bandit evades the swing and hits with an
arrow. The replay checks the messages, 4/11 HP and RNG 0xd4a1966f at
tick 6051. A second attack ends this branch at 0 HP at tick 6101.

## Episode II Level 4 Giant Bat timing

Run `analysis/venv/bin/python analysis/check_fresh_episode_two_browser.py PACKAGE NEW_DIRECTORY --bat4`.
The Firefox save starts at (44,17), tick 3926. With the saved RNG restored,
CASTLE2 segment 5 offset 0 leaves the awake Giant Bat at (44,42) on the
first south step, tick 3951, because its deadline is 3958. On the second
step it moves to (44,41) and its deadline advances to 3991. The Firefox
test checks both downloaded actor records, RNG 0x530a7d78 on both steps,
and the second save in a new process. The previous Level 4 check handled
an awake bat waiting for its deadline only on stair arrival.

## Episode II Level 3 ring and mace

Run `analysis/venv/bin/python analysis/check_fresh_episode_two_browser.py PACKAGE NEW_DIRECTORY --ring-mace3`
against the extracted Linux build. The fixture is a Firefox download from
the 60/60/60/50 fresh route at (11,5), tick 2951. The player picks up
a ring, crosses a scything blade trap and reaches the mace at (12,16).
The original Get routine (segment 4, offset 0x0af6) expanded the one-slot
bag to three slots and reported “Mace”. The C# early-floor restriction
previously refused the second item. Fresh Levels 3–5 now use the existing
checked expandable-bag append for single non-currency pickups.

Firefox saved at tick 3251 with 10/11 HP and reloaded both items. CASTLE2 also loaded the Firefox save
`19b75c55ddc3aa365d029a573a05277f41f211c512cc827dcf40b980a501846d`
with two occupied slots and matching ring and mace record prefixes.
The loader restores capacity to count. This is a route segment only.

Fresh Level 3 saves can contain a spare map handle without its allocation.
The loader now clears that handle as it does on Levels 2 and 4. Otherwise
equipping the mace after a reload failed when a creature needed a new map
record. The regression equips the Enchanted Mace, checks tick 3351 and RNG
0xd71f9d24, saves, restarts and moves north. CASTLE2's weapon transfer and
100-tick scheduler moved species 73 from (32,7) to (32,8), due at 3352.
The equipped Firefox save loaded in CASTLE2 with the same actor position,
deadline and saved RNG bytes. The native comparison restored the saved RNG
before the scheduler call.

## Episode II Level 27 armor reload

Firefox saved the equipped studded leather at (36,50), tick 117733,
with 47 HP, 12 mana and 767 XP. The uninterrupted replay reproduces
all 114991 bytes of `shade-armor767.sav.gz` after decompression.
Reloading after pickup and again before equipping renumbers the armor
from 0x606a to 0x6008. CASTLE2 opens both saves with an empty bag and
the same equipped armor. After loading and saving both in C#, only
byte 0x4e6 differs in the unused bag slot. The regression checks the
old handle there, every other byte, the loaded states and the next
westward move. The original Firefox download remains unchanged.

## Episode I spell targeting

In the last shielded withdrawal frame on Level 20 the client starts at
(31,10). Clicking (27,14) leaves Magic Arrow pending in CASTLE1.
The session now uses the same signed client bounds as the original
cursor routine. The spell entry cost stands, with no further mana,
clock or RNG change. The native comparison covers the single prompt.
The managed regression checks all four edges and a valid retry.
This diagnostic does not establish a campaign win.

## Level 20 recovery experiments

### Autonomous Level 20 checkpoint victory

The complete `check_dungeon_entry_http.py` executable loaded the earned
a5c2dfc7 B/D0 checkpoint through a diagnostic host at the fixed clock.
The wrapper supplied the session ID, enforced the cap and captured logs.
It supplied no movement, targets, spells or intermediate saves. The
controller reached page 15, Save and A Total Winner after 682 gameplay
POSTs and one explicit pre-ending reload after the initial load.

Evidence is in
`~/.local/state/cotw/diagnostics/area20-amulet-phase-61ff2e9e/complete-controller/`.
The unchanged restart verifier passed on the downloaded 75,074 bytes.
The ending SHA-256 is `9165fd42b43af1413b55c461b8161214e67b4a3414f6c0825ca2af95e190f451`.
Both checkpoint copies still match the original. The generic campaign
success line mentions a new character even for continuations. This run
is strictly a checkpoint diagnostic and leaves every seal intact.

At POST 233 the previous controller phased into combat without clearing
the guards. The revised route rests behind the wall and draws guards
into the east corridor. The first corridor probe combined planned
volleys with search retries, walked away at POST 537 and exhausted its
diagnostic cap. The final route allows three planned volleys, requiring
damage and recovery before repeating. Unreachable targets retain the
eight relocation bound. Earlier experiments below describe intermediate
versions of this route.

### Recorded stop reaches A Total Winner

From the project directory with the Release build available, run

```sh
analysis/venv/bin/python analysis/check_level20_replay.py \
  ~/.local/state/cotw/candidate-a5c2dfc7/B/D0/artifacts/deepest.sav \
  "$(mktemp -d)/replay"
```

This diagnostic pins the earned checkpoint and both output hashes.
It replays recorded coordinates through public controls in one process
with no reload after the initial load. Omitting the three intermediate
Save requests changed byte 3395 (one-based) in the ending stream.
The runner uses the controller’s species lookup on the current scene and
development records for each of the 15 boss shots. Guard coordinates
and movement remain scripted. It refuses existing output directories and reads the source
save into memory. It neither starts a character nor registers an attempt.

After POST 441 at (32,29), use two elixirs, go east seven steps and
cast Phase Door. Three arrows leave Hrungnir at 54 HP. Escape again,
use two more elixirs and phase to (35,36). Fire twice, move southwest
three times and fire seven times. Page 10 opens at POST 627 with 3 HP
and 1 mana left. Close pages 10 and 11 and collect the loot at (35,39).
Transferring the amulet here proved fatal. Spend the last mana on Phase
Door first, then transfer at (30,40). Use the amulet, close pages 12
through 14, save and use it again. POST 680 opens page 15, 681 opens
the Save prompt and 682 confirms the download and returns A Total Winner.

The original evidence is under
`~/.local/state/cotw/diagnostics/area20-amulet-phase-61ff2e9e/`.
The trace SHA-256 is `4e666de06f767ba6ab38a61a121d9cf11b9b09fdfbddb20f073324ecc82b994f`.
The 75,070-byte ending reloads in a fresh process with matching player
fields, inventory names, effects, story flags and 21 inactive caches.
The stricter restart check **fails** when comparing this stream with
the ending generated after loading the 75,054-byte pre-ending save.
That second stream differs in 162 bytes. The separate
`replayed-ending.sav` passes the restart check against its own replay
(SHA-256 `4d8e0043ee266e5740923e2b2cdf52aed2daf83d172357a290e5fe9b0a9a1ab9`).
Keep both artifacts distinct. Acceptance remains closed.

### Controller ending with one recorded reload

A separate diagnostic in `controller-load/` replayed through the pickup
at POST 641, then ran the controller's ending code. At 3/36 HP with an
adjacent enemy the controller spent its last mana on Phase Door before
transferring the amulet. The escape, transfer and both uses matched
CASTLE1. After page 14 the controller explicitly loads the just-saved
checkpoint in the live application. The amulet handle changed from
24650 to 24588. The second use opened page 15 and the downloaded ending
matched the 75,070-byte restart stream above. The unchanged verifier
passed on those exact bytes in `controller-load/restart.log`.

The recorder requires same-character save provenance and charges the
reload against the existing caps. The diagnostic exercised the live HTTP
path without an acceptance recorder. Its scripted approach through pickup
does not establish autonomous boss combat or a new-character victory.

### Controller recovery between volleys

The separate `volley-paced/` diagnostic under the same checkpoint trace
gave the controller both retreats at POSTs 408 and 497. The ten-tile
ranged threat check correctly discouraged a long rest but also prevented
quick healing. After Phase Door, with no actor within four tiles, two
elixirs restored 7 and 9 HP to 36 while retaining 16 and 11 mana.
Hrungnir remained wounded. The default display cadence consumed extra
animation draws and the scripted follow-up hit HTTP 409. Waiting 1.02
real seconds before the first recovery potion frame reproduced the
single-frame animation. Other item uses retain their original cadence.

All 13 controller comparisons across the retreats and ending matched
CASTLE1. The diagnostic omitted the intermediate save at POST 441.
Its pre-ending bytes differ, while the 75,070-byte ending matches
`controller-load/ending.sav` and passed the unchanged restart verifier.
Approach, aiming and movement between retreats still used the recorded
route. The full gate for 2800d391 predates this change.

### Live targeting during the recorded fight

The `live-aim2/` diagnostic used the controller's Magic Arrow cast for
15 live targets and triggered recovery at a quarter health with at least
half mana. All 15 hit Hrungnir. The 28 comparisons including recovery
and the ending matched CASTLE1. The ending matched the restart stream
and passed fresh-process verification. An earlier probe skipped the
first retreat because its trigger was tied to an animation frame. Two
arrows hit a wall and a Huge Ogre killed the character. This is evidence
for checking the firing line and deciding after each resolved spell.
The diagnostic still prescribed the firing windows and movement.

### Controller decisions during the three volleys

In `free-volley/` firing continually from the third landing let a Huge
Ogre kill the character with 3 mana left. In `auto-volley-final/` the
controller chose the number of arrows and the retreat steps from live
state. The first two volleys stopped at 7 HP and 17 mana, then 9 HP
and 12 mana. During the last volley the controller moved away from
Hrungnir while keeping a clear shot and preserving guard clearance.
It opened page 10 with 3 HP and 1 mana. At critical health the final
shot relies on the observed six damage per hit for this character.
The ending again matched the 75,070-byte restart stream.

This diagnostic called the volley routine at the three recorded Phase
Door landings. Travel between fights, the initial approach and walking
to the drop remain scripted. The full campaign entry path is unverified.

### Walking to the live amulet drop

After the third volley, the last known boss position was stale. The
floor item list showed the Amulet of Kings at (35,39). The shortest
route from (32,39) went northeast into a lethal Huge Ogre attack
(`direct-drop/`, matched by CASTLE1). Turning back after six steps
survived pickup but the ogre killed the character during transfer.

In `drop-final/` the controller closed pages 10 and 11, located the
drop and led the pursuing guard past it before routing back. It arrived
after 11 moves with 3 HP and 1 mana. The diagnostic issued Get, then
the controller completed both uses, the explicit reload and ending.
The unchanged restart verifier passed on the 75,074-byte download
with SHA-256 `9165fd42b43af1413b55c461b8161214e67b4a3414f6c0825ca2af95e190f451`.
The change applies to a short straight approach with a single adjacent
pursuer to the side. Initial travel and the three firing positions still
came from the recorded route.

### Full controller from POST 350

In `finish350/` the controller cast Shield immediately and used several
Phase Doors before reaching Hrungnir. It stopped after exhausting the
bounded boss re-entry allowance. The north passage policy checks for
a walkable bridge over the wall and an open room at the far end. It
starts only at full HP and mana with Shield, Phase Door and Magic Arrow
available. It defers Shield on that approach and rechecks resources
before crossing. Return paths are restricted to the same relocation loop.

In `north350/` and `north350-repeat/` only the first 350 POSTs were
scripted. From (58,30) the complete finish_public_part_one routine
selected all movement, casts, healing, pickup, reload and ending actions.
Both runs produced identical pre-ending and ending saves. Each passed
the unchanged restart verifier with the 75,074-byte ending SHA-256
`9165fd42b43af1413b55c461b8161214e67b4a3414f6c0825ca2af95e190f451`.
These are checkpoint diagnostics, with no acceptance registration.

### East corridor guard clearance and full recovery

Release `681306ff` replayed the earned a5c2dfc7 checkpoint through POST 233.
CASTLE1 matched all 31 subsequent operations through POST 350, including
the interrupted rests. This diagnostic used a scratch copy. Acceptance
remains unopened and the controller is unchanged.

Rest for mana at (45,31), cast Shield with the paced first frame, walk
east twice and cast Phase Door. From (44,39), walk east four times and
cast Magic Arrow. Repeat two east steps and one arrow three times.
Cast twice more at (54,39). The arrows aimed at Hrungnir intercept the
Wolf-Man, killing it at POST 302. Rest for mana once, then cast five
more arrows along the same line to kill the Huge Ogre at POST 313
with 20 HP and 8 mana remaining.

Heal Minor Wounds, rest for mana until interrupted, cast Phase Door
and rest for mana at (58,30). POST 350 ends at clock 8676276 with
36/36 HP and 21/21 mana. Shield has expired. Hrungnir is still at
(38,37) with 90 HP. The remaining task is to reach and defeat him,
recover the amulet and finish the ending flow.

Local evidence in `~/.local/state/cotw/diagnostics/area20-kite-phase-681306ff/`
includes `probe.py`, `verify.py`, `native.log` and `actions.jsonl.gz`.
The compressed action log SHA-256 is
`2aee2179f05811d16f4aee29920b2bd79b96b0cf8c454a63dd358606b9bbfdb6`.

### North passage re-entry and healing between volleys

The `withdraw3heal` diagnostic at `3a441b4f` replayed from the same
earned checkpoint. Its POST 350 development state matched the complete
state from `kite-phase`. CASTLE1 matched all 24 subsequent operations
through POST 449, bringing the comparison from POST 233 to 55 operations.

From (58,30), move northwest twice, west eleven times and southwest
twice. Cast Phase Door from (43,30). At (39,36) the first boulder
leaves 28 HP. Three Magic Arrows reduce Hrungnir to 72 HP and leave
the character at 7 HP and 17 mana. Phase Door lands at (32,29).
Four Heal Minor Wounds casts restore 36/36 HP with 12/21 mana.
Hrungnir remains at (41,36) with 72 HP. This leaves exactly enough
mana for twelve successful six-damage arrows before any further movement
spells, misses or regeneration.

Two separate managed probes show the tradeoff. In `withdraw3`, resting
after escape restores both sides to full health. In `return-volley`,
healing three times then casting Phase Door lands at (36,36). Two
more hits leave Hrungnir at 60 HP and the character dead at −4 HP.

The diagnostic directory is
`~/.local/state/cotw/diagnostics/area20-withdraw3heal-3a441b4f/`.
The SHA-256 of `actions.jsonl.gz` is
`00a32c419a62a2cb476f24640046cba26e9c17a47d2b8bc56b6cbf6de428bcce`.
No controller changes or acceptance attempts were made.

### Shield timing and the southern rest

Release 74624a73 replayed the recorded prefix through POST 233 at the
fixed clock. Resting at (45,31) restored 36 HP and 21 mana. Three probes
matched clock 8388426 and RNG bytes `88d97477` at POST 234. The Shield
animation then consumed different numbers of frames. At clock 8388476
the RNG bytes already differed, before walking west or casting Phase Door.

| Diagnostic suffix | Shield frames | RNG bytes after Shield | Landing after two westward steps |
| --- | ---: | --- | --- |
| stage-paced-shield | 1 | c48216af | (40,39), 15 HP after boulder and statue |
| stage-west-volley | 375 | c5d1cef8 | (36,39), adjacent bat |
| stage-west | 455 | 42c7ec1d | (33,39), after two additional blocked moves |

Use the controller's 1.02 second first-frame wait when comparing routes.
The two fast-polling probes cannot establish a repeatable firing position.
The paced two-step volley ended at −6 HP with Hrungnir at 78 HP. One
westward step instead landed at (45,21), behind a wall.

In `south-bat`, killing the Giant Bat after the Wolf-Man allowed another
rest, but mana only reached 8 before a Manticore interrupted. Hrungnir
had regenerated to 90 HP. In `south-shift`, walking southwest six times
before resting left Hrungnir adjacent at (49,49), again with 8 mana.
The east corridor trials also failed to restore enough mana.

Evidence is in `~/.local/state/cotw/diagnostics/area20-<suffix>-74624a73/`.
All eleven completed probes used separate copies matching the earned
a5c2dfc7 SHA-256 below. The first `stage-paced` script failed to parse
before loading. The initial probes used only the managed server. No controller change,
new character or acceptance run was made.

### CASTLE1 comparison of the paced approach

The recorded rest, Shield, two westward moves, Phase Door and both
Magic Arrows in `area20-stage-paced-shield-74624a73/verify-all.py`
matched CASTLE1, the managed turn driver and the public server (seven
comparisons in `all.log`). An earlier headless check omitted the recorded
paint host and disagreed on four actor visibility flags. Repeating with
the controller's actual paint host and animation clock resolved the
difference with the original record checks intact.

The east branch started from the same Shield result. Two eastward
moves and Phase Door landed at (44,39) with 36 HP and 19 mana. Walking
ten tiles east and resting until interrupted drew the Wolf-Man and
Huge Ogre down the passage. Hrungnir stayed at (38,36) with 90 HP.
Phase Door then reached (49,47) with 36 HP and 18 mana. All 15 steps
after Shield matched in `area20-stage-east-return-74624a73/paint.log`
using `verify-east.py`. Both directories are under the diagnostics root
above. The separate managed `stage-east-rest` probe was interrupted
without gaining mana. Guard separation was possible, but the landing
did not provide a clear shot or establish a win.

### Western passage after separating the guards

From (49,47), one northwest step and Phase Door reached (40,49).
Rest advanced the clock from 8389201 to 8410501. Shield expired and
the rest was interrupted with mana unchanged at 17. Hrungnir moved
from (35,37) to (5,42) at full health. The next Phase Door landed
at (32,51) with 16 mana. All four actions matched CASTLE1 and the
managed turn driver at POSTs 316, 349, 350 and 383 in
`area20-postboot-west-rest-74624a73/paint.log` under the diagnostics
root. This route loses contact with Hrungnir without recovering mana.

### Resource limit at the second firing position

The gated 57619e7d Release server replayed the recorded commands from
copies of the earned a5c2dfc7 save at the fixed clock. At POST 321 the
player had 10 mana against 72 HP. At the observed six damage per Magic
Arrow, even ten uninterrupted hits leave 12 HP. Cold Bolt dealt eight
damage for two mana. Staying in place cannot finish this fight with
those spells alone at these damage rates.

| Diagnostic suffix | Last POST | Player HP | Mana | Hrungnir HP | Outcome |
| --- | ---: | ---: | ---: | ---: | --- |
| east-volley | 339 | -12 | 4 | 36 | Fatal boulder |
| east-cold | 334 | 4 | 0 | 36 | Cold Bolt from POST 310 exhausted mana |
| east-potions | 823 | -1 | 6 | 48 | Two boulders during healing, fatal hit after next shot |
| east-rest | 334 | 22 | 10 | 72 | Interrupted at the corridor end (54,39) |
| west-crossfire | 379 | 0 | 4 | 42 | Carrion Creeper after Phase Door |
| south-wolf | 382 | 34 | 7 | 84 | Wolf-Man killed, Giant Bat interrupted rest |

Each directory under `~/.local/state/cotw/diagnostics/area20-<suffix>-57619e7d/`
contains the script, checkpoint copy, log and compressed action snapshots.
POST counts include animation frames. All six copies matched the original
SHA-256 `43dcfec3fa5bcdfc6897b6f6816b632e9687983c8206484daedfa5d3ac49fd99`.
These managed probes did not compare the new branches with CASTLE1.
The earlier east-healing and south-rest probes stopped on an unfinished
animation and a rest-interrupt response respectively. Neither established
a gameplay outcome. No acceptance run started.

### Phase Door staging trials

Four scratch controllers used the same checkpoint, fixed clock and
one load each. The local Release DLL hash was
`d703f00e1b121fd55181d16382c31e66dba1abd5efcd5cd01cda7fec6f4d5096`.
It differs from the detached validation build. Evidence is under
`~/.local/state/cotw/diagnostics/area20-staging-<trial>-57619e7d/`.

| Trial | Gameplay commands | Final HP / mana | Hrungnir HP | Stop |
| --- | ---: | ---: | ---: | --- |
| distance | 617 | 36 / 15 | 90 | Bounded re-entry exhausted |
| align | 377 | 36 / 13 | 90 | Bounded re-entry exhausted |
| walk | 132 | 33 / 19 | 90 | Bounded re-entry exhausted |
| window | 3639 | −11 / 9 | 72 | Killed by Hrungnir during Phase Door |

The original casts from (42,26) cannot land in the room beginning at
row 36. Phase Door samples vertical offsets −10 through +9. In the
walk trial four extra steps after the 12-step limit brought the player
to (37,29). The third Phase Door landed at (32,36) with 36 HP and
17 mana, enough for fifteen six-damage arrows and two spare casts.
The adjacent Carrion Creeper forced an immediate escape. A separate
managed probe firing instead died after three arrows. The next
constraint is separation from guards at first contact. None of these
experimental movement policies was adopted.

The window trial matched the native fatal Phase Door result. The
controller now distinguishes a death during recovery from an alive
player who cannot leave the floor. No ending or acceptance attempt.

### Earlier recovery trials

The gated 85c48d3f diagnostic landed three Magic Arrows before recovery.
At action 321 Hrungnir had 72 HP and the player had 36 HP and 10 mana.
Four consecutive arrows in an isolated native comparison left the player
at 4 HP. A full rest at either action 228 or 233 restored 15 mana to 21
but expired Shield. Both comparisons matched CASTLE1.

Two controller experiments used separate copies of the same earned
checkpoint and the 85c48d3f runtime. The first 099b6fdf launcher failed
to locate CASTLE1 before gameplay. The corrected launch reached 118
gameplay commands and ran out of mana with Hrungnir at 87/90. Limiting
the extra rest to once per game in cc01e3d2 exhausted re-entry after 92
gameplay commands without hitting Hrungnir. Both completed diagnostics
used one load each. Logs and terminal saves are under
`~/.local/state/cotw/diagnostics/area20-precast-path-<commit>/`.
The pre-combat rest experiment was removed. The recorded stop is open.
No acceptance attempt was started.

## Episode II Level 2 area spells

At (2,13) beside the Huge Ogre, CASTLE2 applies Cold Ball, Fireball
or Ball Lightning splash before the Ogre's nine-point counterattack.
The Ogre still acts when splash alone reduces health to zero. A lethal
counterattack advances the turn clock but leaves the calendar and
the two later actors unchanged. CASTLE2 credits the death to the Ogre.

The Magic Arrow fixture generator records 21 additional CASTLE2 comparisons
in `analysis/fixtures/ogre-splash.json`. The item-use regression checks
messages, the first 0x5000 data bytes and all logical heap records at
the lethal and survival boundaries, with resistance and vulnerability
cases for each spell. The target and roster remain specific to the
adjacent Level 2 Ogre encounter.

Targeting sets the native action phase to one. Fresh sessions now retain
their origin independently so a later save still carries the C2F1 marker
and equipment controls remain consistent after restart. The loader's
cache checks are unchanged. This prevents new invalid saves. It does
not attempt to infer the origin of older unmarked saves.

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --ogre`
with the repository virtual environment. The six diagnostic saves use
the adjacent Ogre native spell fixtures with 10 or 36 HP out of 36
and 21 mana. Firefox 162 on the extracted Linux x64 build cast each
spell with keyboard targeting. At 10 HP the Ogre killed the player
and saving was disabled. At 36 HP all three downloads reloaded in
fresh processes. The original CASTLE2 loader confirmed the positions,
clock 1676 and the following results.

| Spell | HP | Mana | Ogre HP | Download SHA-256 |
| --- | ---: | ---: | ---: | --- |
| Cold Ball | 19 | 15 | 15 | `a0015841cd5ece023dcc48d769fcbd373940941d2115e31e1316540309adbb02` |
| Fireball | 17 | 14 | 11 | `76a737bae4669430a24e7013d604120ca774b2a0d337a0d56ac32b5e6ea7febf` |
| Ball Lightning | 18 | 15 | 13 | `57fdc1b03a786415f550dd662e52ae8d769ba22e31fe462e994cb615495fa29e` |

## Episode II coin pickups

On Levels 6–27, Get sends a single ordinary coin stack to the equipped
purse even when the backpack is missing or occupied. Without a purse,
Get tries the backpack. A missing or full fixed backpack leaves the
stack on the floor. The existing purse and player weight checks apply.

The native pickup script varies the level word on the Level 2 fixture.
All 462 comparisons passed across 22 level values, including 15 recorded
coin cases and six additional combinations of backpack and capacity.
The managed pickup group repeats the 15 recorded cases at each level,
checking messages, map and inventory records. These controlled cases
do not establish traversal of the corresponding floors.

Episode II now displays purse and bank balances in copper outside shops.
Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --gold26`
with the repository virtual environment and an extracted Linux x64 build.
Firefox 162 loaded the Level 26 diagnostic fixture at tick 40954 and
collected 44 gold. The purse went from 0 to 4,400 copper. The bank stayed
at zero. A fresh process loaded the download and a second Get found an
empty floor with unchanged balances and clock. The CASTLE2 loader read
44 gold in the equipped purse from the same 102,803-byte save, SHA-256
`11dd8f31c2eeeb481deafffe968a5dcb0958b24b67b5c9d85a7e1d9a1dba98d6`.
This checks a single pickup on a diagnostic save.

## Episode II keep rewards

CASTLE2 1070:2921..2a48 selects one event per visit. With competing
story flags, page 25 takes priority over page 22 for the four throne
rooms. Page 13 takes priority over page 10 after that. With neither
item due, the prisoner rescue opens page 7 and credits 10,000 copper
once. The native and managed tests cover the carry from 60,000 to
70,000 and the closed gate after rescue even without page 2.

A diagnostic copy of the southern gate save with prepared story flags
opened pages 25, 22 and 7 in packaged Firefox. After a process restart
a fourth visit showed the closed gate. CASTLE2 loaded both 5,319-byte
downloads and confirmed flags 25, 22 and 7 and a 10,000 copper balance
in each. SHA-256 before and after the restart and fourth visit respectively
was `3f943a8953313eb905faf14a78ca89875b9d09879aae8ba6e892353ba9d9ee04`
and `693d70a6944bd1122b8bb82f0b8a19cfc7751930ac912a79f7985b3d2472a2e7`.
These prepared events do not establish an earned rescue or victory.

### Equipment on pages 13 and 10

CASTLE2 1070:2993 places a helmet or gauntlets on the previous square.
The managed check compares both 42-byte item records, the random state,
and a second helmet modifier. It exercises pickup on the gate itself
and confirms that the gate still responds. A town save can also contain
reward piles on the four ordinary approach tiles. The layout check
rejects an extra pile moved beyond the approach.

In a diagnostic copy, the southern gate town save was combined with
the Level 1–17 caches from the direct23 diagnostic. Firefox displayed
page 13 and saved with the Enchanted Meteoric Steel Helmet on the ground.
A fresh process picked it up and opened page 10. A third process collected
the Enchanted Gauntlets of Slaying and showed both items in the bag.
CASTLE2 loaded each download and accepted the next eastward move.

| Download | Bytes | SHA-256 |
| --- | ---: | --- |
| Helmet on ground | 70624 | `50ef4c55ea5b5c7588a2600c16848d19f80eb14d6a01f102a6538069415e105f` |
| Gauntlets on ground | 70656 | `c6eaf97c9254df699b8a0dcac7254fbd6eb25a11b1b38106b7f4604281be33a5` |
| Both collected | 70606 | `029701ca47f00e1e57bb3344503dcd70da424caa24faa96567cefe8863791f63` |

Managed tests cover both rewards across six returned town layouts,
including pickup from a renumbered gate and pickup without restarting.
Town reload drops stale free-list handles because the stream omits the
freed records. Reusing a stale handle could overwrite a newly loaded item.

Firefox repeated the diagnostic with the sixth return save and the
same Level 1–17 caches. Three fresh processes saved after page 13,
after collecting the helmet and seeing page 10, and after collecting
both items. CASTLE2 loaded each file and moved east to (28, 23).
These prepared visits leave both earned campaigns outstanding.

| Sixth return download | Bytes | SHA-256 |
| --- | ---: | --- |
| Helmet on ground | 72312 | `77021486a34876047fb26dfefc443b9b2827efd1594f846ebf8e454bf4a135fe` |
| Gauntlets on ground | 72344 | `6be784fb04fcbcc0472670d2d097e65f7397b75ca3a56a9442cab48e22ce7a8e` |
| Both collected | 72294 | `a690ca41f7afecef7b38d393cb84e9992d387da421a9c6b81b4434b4a65d2a9a` |

### Keep visits after repeated dungeon returns

CASTLE2 appends 35 objects on each round trip. The two gates follow the
town connector by two and three slots. Native probes walked from the
connector to the southern entrance on returns one through six and opened
page 2. The managed regression also closes page 3, saves, reloads and
crosses the northern gate each time. On return seven the captured native
map has zero indices for both gates and the connector at the 255-object
limit. The port leaves these events unavailable.

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --returned-keep`
then `analysis/check_episode_two_application_save.py --check-returned-keep OUTPUT/keep/castle2.sav`.
Packaged Firefox 162 started at 60/60/60/50 and saved after six trips
at (27,23), tick 1651. The 7,007-byte download had SHA-256
`fcf94fffb7510037f8f01ac142d5970a21fce95498f1a54e950cddb0c7da4433`.
The default emulator heap at 0xf000 missed the loader return after
consuming the stream. Using the existing larger-floor allocation base
0xd000, CASTLE2 returned normally. Both CASTLE2 and a fresh packaged
process reached (27,22) at tick 1676 and (28,23) at tick 1701.

The same Firefox check now walks back to the stairs, descends a seventh
time and follows the 77 recorded moves to Level 2. Run
`analysis/check_episode_two_application_save.py --check-returned-arch OUTPUT/restart/castle2.sav`
to check the second download. Its 7,325 bytes hashed to
`bf4ee951f14aebb895ddd48fc4ec15e3c5d131c7919c5b4a6b4679fd5d6152d1`.
CASTLE2 and a fresh Firefox process crossed the archway at (12,23),
tick 4301, with the same chill message. This fresh route uses normal
starting equipment. The managed tests separately carry both prepared
keep rewards through the archway on descents two through seven.

### Level 3 after repeated town visits

The seventh descent leaves 253 active objects at the Level 2 stairs.
The fresh route now caches that floor separately before generating Level 3.
The returned-keep Firefox check continues through the shade and saves
at (9,14), tick 5576. Run
`analysis/check_episode_two_application_save.py --check-returned-stair OUTPUT/arch/castle2.sav`
on that 7,379-byte download (SHA-256
`70fe2469fe9d58f9124803ad854e05f060f42541040862f01b84a928cdc23f05`).
The managed regression uses a compressed copy and the native probe clock
of 2026-10-23 10:20:30. Both reach (29,32) at tick 5601 with RNG
0xb9704b0e and identical map SHA-256. The regression also checks both
values on cold load.

With the live clock, Firefox reached (13,18) at tick 5601. A fresh
process and CASTLE2 loaded the same coordinates and tick from the
10,611-byte download (SHA-256
`e261e7c35ef17203550318e0cb7bbcc9d065e1dad7eafede290dc7eb8aeed928`).
The browser checks the generated position against its own download.

The returned-keep route also climbs back to cached Level 2. Run
`analysis/check_episode_two_application_save.py --check-returned-round OUTPUT/stair/castle2.sav`
to replay commands 9, 1 and 10. The original movement routine alone
lands at (9,14), tick 5626. The full command consumes the pending south
step at 0x023a and ends at (9,15), tick 5651. Firefox saves and restarts
there before walking north and descending again. With download SHA-256
`559bfbe8747e74139d1d15759592381c6c11a285dda891c2f222e905d8c85ec1`,
both CASTLE2 and Firefox returned to (11,40), tick 5701. The native
comparison checks position, clock, command queue and the Level 2 map.
The managed test separately verifies the C2R1 random state across reload.

### Exploring after the cached Level 3 landing

On the same (11,40) download, Firefox and CASTLE2 command 3 reach
(12,40) at tick 5626. The pending south command hits a wall and clears.
Command 1 instead hits a wall at (11,40) and clears the queue at tick
5601. Both paths are covered by `returned-landing3.sav.gz`.

On `returned-thief3.sav.gz` (the (13,18) download above), command 1
moves north and the pending south command moves back at tick 5651.
An ordinary CASTLE2 reload loses one HP to the thief. The C# reload
keeps 11 HP and reports a tug on the purse. The original loader ignores
C2R1 and C2O1. A diagnostic restoring C2R1 before the original command
matched the message and HP. Restoring the saved C2O1 roster order as
well matched the entire map and final RNG 0x7e11d044. The C# regression
checks that continuation. The prepared comparison does not imply that
an unmodified original reload preserves those extensions.

### Trapdoors beside the restored landing

On the (11,40) save both west and northwest lead through kind 22
trapdoors. With the saved C2R1 and C2O1 state applied to the original
command dispatcher and the 2026-10-23 10:20:30 clock, both reach
Level 4 (15,52) at tick 5651 with 7 HP after the queued south step
and snake bite. The managed test checks both messages, the landing
and the map hash and RNG after restart. The 2026-12-18 07:21:15 case
also checks that an out-of-range Cave Bear remains asleep at tick 5651.

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --returned-traps`
to replay both actions in separate processes from the saved landing.
With live generation times, Firefox and CASTLE2 reloaded these downloads
at tick 5651 with matching coordinates and HP.

| Direction | Position | HP | Bytes | SHA-256 |
| --- | --- | ---: | ---: | --- |
| West | (30,12) | 6 | 14394 | `d204b47a6a0b122ef1becdf60dd1ab5afc68d2c6c23c57d03362489b80a48e36` |
| Northwest | (46,17) | 10 | 14758 | `9189e131a12139a7708196dd4f7646bcd6f80f3da5243a3832cf0bb1494fdbe9` |

The two downloads above are preserved as `analysis/fixtures/returned-west-4.sav.gz`
and `returned-northwest-4.sav.gz`. Decompress each and run
`analysis/check_episode_two_application_save.py --check-returned-fight SAVE`
to print CASTLE2's row, health, clock and random state after each north
command. The probe restores C2R1 before the first command. Ordinary
CASTLE2 loading ignores that extension. Firefox displayed death by a
Large Snake at tick 5751 on both paths. The managed regression reloads
at tick 5676, after the Viper poisons the northwest character, and
compares all seven turns with the original dispatcher.

The west download also supports an immediate climb and descent. CASTLE2
1038:0c2c selects creature flag 0x08 on the up stair and 0x10 on the
down stair. The two Large Snakes stay on Level 4. With C2R1 restored,
native commands 9 and 10 reach Level 3 (21,17) at tick 5676 and Level 4
(30,12) at tick 5701, both at 6 HP. EpisodeTwoFreshStoryRoute compares
both full maps and random states with a cold load between commands.
The Level 3 scene uses the existing terrain 61 painter for the remembered
tiles near (9,39). The packaged Firefox `--returned-traps` check also
loads the fixed west download and restarts after each stair command.

After climbing from the west landing, 36 steps lead back to the Level 2
stairs. Climb, descend and step west again. The cached Level 3 tile is
now 0x3d with trap byte 0x96. CASTLE2 still drops the player into the
cached Level 4. From the Firefox save at tick 6626 (SHA-256
`273b6c8e2dcc648872bee0341e6e3f953ab968c0261c3fe27aea2848ba785b70`),
the original dispatcher with C2R1 restored reached (30,11) at tick 6651
with 8 HP. EpisodeTwoFreshStoryRoute reproduces the walk from the west
fixture and compares the message, map and random state. Packaged Firefox
also repeated the fall and reopened the resulting save with 8/11 HP.

## Episode II early keep visits

CASTLE2 action 8 from (28,23) with the page 2 flag set opens a message
box saying “The gate is closed” without opening a story window. All
captured movement fields match the first visit. The native new-player
check compares both branches. C# also permits leaving the visited keep
through ordinary town movement after closing pages 2 and 3.

Firefox 162 on the Linux x64 package started at 60/60/60/50 and entered
at (27,22), tick 26. After closing both pages, southeast reached (28,23)
at tick 51. Northwest returned the closed gate message at tick 76.
Southeast returned to the start at tick 101. This covers the early town
state only. The first post-Surtur visit retains priority.

The southern entrance at (27,23) also opens pages 2 and 3 when approached
from the start with action 7. The keep records the opposite direction in
the event cursor. Firefox 162 saved a fresh 60/60/60/50 character after
closing page 3 at tick 26. The 5,319-byte save has SHA-256
`3e91873937316d9ee63a081efdef0eac0e4f2743255ad5504f5dce965ef25789`.
A fresh packaged process restored the visible state. CASTLE2 loaded the
same bytes with the page 2 flag set. Both runs followed actions 3,7,1,5,3
through (28,23), (27,23), (27,22), (27,23), (28,23) at ticks 51, 76,
101, 126 and 151. Firefox showed the closed gate message on all three
gate steps. This is a town save compatibility check.

## Episode II Phase Door display

Firefox showed the new coordinates but left the destination tile unchanged
at (56,47) after a Level 5 restart. Direct spell casts now redraw the scene
once targeting is complete. Each redraw centers the viewport on the player.
On the Linux x64 package, Firefox verified changes to both departure and
arrival tiles for three casts after restart, along with mana, coordinates
and clock. Shield expiry after restart also passed. Both checks start
from a diagnostic save and do not establish a campaign win.

## Episode II market stock and town saves

From a fresh 60/60/60/50 town save, each independent CASTLE2 walk east
along row 23 and two steps north or south produced the stock and title
hashes in ApplicationSaveSelfTest.VerifyMerchant. The digest covers the
stock container, all allocated items and title bytes in handle order from
0x6052. The four equipment merchants add three fixed items before random
generation. In the House of Magic, CASTLE2 segment 11 offset 00bc rerolls
category 5 subtypes below 2 in mode 2. The previous C# rule diverged on
the ninth stock item.

The managed check opens each market twice, saves and cold-loads its
entire inventory graph, title and random state, and rejects malformed
title lengths and player inventory masquerading as shop stock. Each
isolated shop survives the west sign route through the north gate and
the stairs to Level 2, with cold reloads on both floors. A separate branch
returns from Level 1 to town, reloads at the gate and the House of Magic
sign (33,22), then re-enters Level 1 and checks the full stock again.

All ten isolated market cases also walk through the Shade event, descend
and cold-load Level 3. With the House of Magic stair save, CASTLE2 under
Unicorn and C# agree on arrival (28,23), all 12,288 map bytes and RNG
0x18f08bc4 at the Shade fixture clock (2026-10-25 10:20:30.400 local).
This diagnostic restored the C2F1 mode and C2R1 random state after native
load and allocated new local records from free DS:d000 to avoid the
harness stack. It does not prove an unmodified original reload. A separate
1993-08-07 14:23:17 diagnostic hit a blocked room edge in C# and failed to
complete within 30 million emulated instructions.

Fresh characters can enter all ten market doors and browse stock while
standing there. Walking away hides the list. The public regression reloads
at each shop and revisits the armor shop, then walks through the Shade
event and reloads Level 3 at tick 4901. Packaged Linux Firefox displayed
the House of Magic at (33,21), saved there and restored all 15 names in
a fresh process and again after leaving and returning.

The market displays purchase prices in copper, carried funds and the bank
balance. CASTLE2 segment 14 offset 1b44 supplied the 142 prices for the
public ten-shop walk. The diagnostic loaded the combined market save
with the larger local allocation arena, selected each shop at DS:04d2,
and passed each item's value to the original routine. Segment 8 offsets
16b4 and 16e2 returned zero carried and banked for the fresh character.
Episode II debits DS:4d68. The bank-only payment regression uses synthetic
funds separately from gameplay. Packaged Firefox checked the 440-copper
Potion of Levitation, balances and full list across a process restart.

Purchases transfer stock into the bag and teach item knowledge. In a
House of Magic diagnostic with a synthetic 500 copper balance, CASTLE2
component calls under Unicorn removed the potion and appended it to
the bag (10:06d2 and 10:0162), debited 440 (8:1768), identified it
(10:196c) and advanced the clock from 176 to 276 (8:10b6 and 8:0bb6).
This exercised individual routines outside the original shop UI.
VerifyMarketPurchase checks the resulting balance of 60, remaining
14 offers, bag, knowledge, time, stale offer rejection, cold reload
and entry through the north gate.

Bag sales support individual items accepted by the current merchant.
CASTLE2 14:0c2f reads weights at 00b2. VerifyMarketOffers compares all 142
valuations against calls to 11:2a6e under Unicorn after the ten-shop walk
with a save and reload at each door. The digest uses little-endian uint32
offers in ascending shop and stock slot order, with DS:04d2 set per shop.
These values include items the sale UI excludes. The potion above returned
240 copper from 11:2a6e after identification. Managed checks cover credit,
stock restoration, duplicate rejection and cold reload. CASTLE2 25:1706 calls
8:19de for the payment. The component replay returned four tens and two
hundreds, with the bank unchanged at 60. The 100 base ticks at 25:1144
passed through 8:10b6 and 8:0bb6, advancing the clock from 276 to 376.
A rejected purse credit falls back to the bag.

CASTLE2 25:14be checks the low three bits at DS:0432 + 14 * shop before
accepting unknown items. At four or more it refuses. The sale retains the
original quote through identification (25:1556), then increments those bits
for discarded goods (25:15e9). With the potion flags and knowledge cleared
in a separate component replay, 11:2a6e offered 200 and 8:19de paid two
hundreds. Synthetic C# cases cover refusal without save mutation, identifying
the potion, discarding its cursed variant and persisting the counter. These
checks do not exercise the original Windows dialog.

For fewer than five charges, CASTLE2 25:161d draws an increment and
11:2c3c draws the failure roll. A synthetic kind 3 subtype 17 item with
packed charges 13 and value 6900 gave a two-charge increment from seed 2,
roll 22, packed result 21 and value 7300 under Unicorn. Seed 1 produced
roll 11 below the failure threshold of 20. VerifyMarketResale checks both
outcomes, the quoted 4140 payment and persisted random state. The failure
branch discards the item and displays message 038f. The pack regression
sells an empty pack and verifies byte-identical refusal with contents.
In a separate synthetic bank diagnostic each of 142 independently purchased
items across ten shops was reloaded, sold and reloaded via the public API.

Town equipment changes use the recovered removal and activation effects.
For a fresh Amulet of Kings at the House of Magic, CASTLE2 14:0c22
returned weight 3 and 11:2a6e offered 12000. The component replay removed
the amulet from slot 10, appended it to stock, credited the purse, applied
10:1438 as called at 25:1783 and advanced 100 ticks. Drain Life resistance
at DS:4a28 fell from one to zero. Packaged Firefox cancelled then confirmed
the equipped sale and purchased a 440-copper potion, leaving 11560 carried
and zero banked. The separate API diagnostic cold-loaded after selling,
bought the potion and reloaded Level 1 at (51,39), tick 1176. Neither
branch added funds. VerifyEquippedSale also covers a synthetic buyback
with extra bank credit, re-equipping and removing the amulet.

CASTLE2 8:18f4 tries each denomination separately. In a component
replay with zero purse weight capacity, the 240 payment produced loose
silver and gold records (quantities 4 and 2). VerifySaleOverflow compares
the live 22-byte records, then checks the names, quantities, balance and
stock after reload. InventoryStorage rebuilds the allocation nibble on
load. A second case admits silver to the purse and gold to the bag.
Kind 18 has zero acceptance weight in all ten market rows, so loose
coins cannot be sold back.

Intentional protection against payment loss applies in Episode II.
CASTLE2 8:19a7 frees a rejected bag credit after purse refusal. C# cancels
the entire staged sale if any denomination cannot be delivered. The
regression limits the bag to room for four coins and verifies byte-for-byte
save preservation after rejection of the second credit.

The two service locations allocate titles without stock (CASTLE2
14:0828). Separate native walks from the fresh town save reached Geirmund
the Sage at (18,12) and Olaf's Junk Store at (19,2). At USER import 110,
DS:04d2 was 5 and 11 respectively and each active descriptor had title
6052 and stock zero. Olaf's door is one row above its descriptor. The
harness stopped at the UI call. Packaged Firefox walked to both locations
after the market purchase and sold the potion for 25 without adding stock.

The sage charges the fees from 14:0280 (all 18 kinds checked), debits
at 25:1322 and applies mode 3 at 25:1335 without a turn. A synthetic
unknown potion checks refusal at 60 copper, identification at 100 and
knowledge after reload. Olaf's cap comes from 11:2a6e with merchant 11.
The junk sale regression checks removal of the equipped amulet, payment,
loss of its resistance, and reload with no stock.

### Imported market progression

VerifyImportedMarket imports the prepared native page-15 fixture, visits
the House of Magic and reloads in town and on Levels 1 through 27. It
checks the inventory graph across handle reassignment, the clock, map,
HP, mana, attributes, mode and RNG. Imported saves with merchant data retain C2R1
and the original mode. This distinguishes them from the legacy imported
town restart at the gate. The corridor reserves its two map handles before
merchant allocation. The generated cache loader clears slot zero because
the cache contains no backing record for that old spare handle.

At the diagnostic clock 1993-08-07 14:22:09 UTC the public route reached
Level 14 at (6,1), tick 27600, then Level 23 at (27,55), tick 36750
with 15 HP. The route reloads after each descent. It takes the adjacent
down stair on Level 14, heals twice on Level 17 and once on Level 22,
and uses the western stairs at (18,16) to reach Level 23. A separate
ten-shop route reloaded on Level 4 at (36,42), tick 4975. The managed
regression also checks a cached return from Level 5 to 4 and back.

From Level 7 at (45,24), tick 9000, the original CASTLE2 door sequence
ended at tick 10875 with 15 HP, 9 mana and RNG bytes bd964119. Both
rendered and unrendered public routes matched the original map hash
pinned in VerifyImportedMarket. Rendering changes the Goblin's seen bit,
which the imported encounter now accepts in either state.

The alternate regression learns Phase Door at Level 4 and reaches Level 22
at tick 34925 with 1 HP. The imported save SHA-256 is
`c8199d7f8490086a76b8da02e2c7bfc138f224f2a61398f7e737fa0330f94ca1`.
Replaying `46548566678777777768888888` in CASTLE2 ends at (36,44)
with -6 HP from the lightning glyph. The first inactive actor (species 134)
synchronizes to tick 35600 in death mode. The managed regression checks
that callback, the native map hash and RNG bytes aa183be4.

Casting Phase Door twice from that same Level 22 save reaches (53,32).
Walking north five steps wakes a Horned Devil on step three and ends in
death on step five. CASTLE2 and the managed regression agree on the map,
RNG and HP at both steps. Walking north and south eight times first lets
the character reach the eastern stairs and descend to Level 23 at (22,3).
The save one step east on the next stair has SHA-256
`3b45b8233d872e836b85851955ed89df0bef68609d482d09f00f32989126b3f8`.

With both clocks fixed to the diagnostic time above, CASTLE2 and C# generate
Level 24 with seed `0xb00fed01`. The character lands at (56,44) with 2 HP
at tick 35625. The original game synchronizes the active species 120
creature to the arrival clock. A fresh C# process loaded the Level 24
save and moved southeast to (57,45) at tick 35650. The regression pins
the native RNG and map hashes before and after this move.

From the Level 24 landing, three Phase Door casts and three steps north
reach the eastern down stair. The prepared character enters Level 25 at
(44,52) with 2 HP at tick 35875. Two steps north trigger sleep. The
original movement dispatcher queues command 57 for 600 ticks. Running
that command crosses the year boundary, adds two actors and restores
one mana. The western corridor glyph drains that mana at tick 36675.

Continuing west drops the character from Level 25 through a trapdoor
to Level 27 at (9,43) with 4 HP at tick 37100. Level 26 has no cache.
The native comparison starts from the Level 23 eastern stair save above
and uses the same fixed clock throughout. Fresh C# processes loaded the
Level 25 and 27 landings. The Level 27 move north matched CASTLE2 at
tick 37125, including RNG bytes `25db4e4e` and the map hash pinned in
VerifyImportedMarket.

The ordinary stair route branches at (40,47) on Level 25. Phase Door
lands at (49,39), allowing a route through a pool and the western
secret door. Two searches reveal the door. Another 56 searches at (8,37)
advance the year and restore one mana. Phase Door from (8,22) bypasses
the dragon and reaches (8,16). Descending at (11,14) enters Level 26
at (60,41), tick 73150. The character then walks to (46,49) and descends
to Level 27 at (17,32), tick 73750, with 17 HP. Separate C# processes
reloaded both landings. CASTLE2 and C# agree on the landing maps and RNG,
the first moves on each floor and the Level 26 down stair. This route
uses the prepared fixture and the same fixed diagnostic clock.

The Level 27 stair save has SHA-256
`d7eabd72000da74ca00ea84cdb86dbe2024e99f5266882233797e97ba45bb6d5`.
CASTLE2 and C# agree on the Frost Giant pursuit, the glyph at tick
73875 (12 HP) and the missed blade at (46,41). From there, five searches
and the secret passage lead to a teleport to (3,10). Seven searches
instead land the character at (49,18). Walking north past the chamber
door ends at tick 79725 with −14 HP. With 21 searches the teleport
lands at (49,4). The southward attack misses the Abyss Fiend and Surtur
kills the character at tick 87925 with −3 HP. Regression checks cover
the clock, HP, RNG and map digest for both deaths.
At (46,41), 56 searches cross the year boundary and restore one mana.
A fresh server reloaded the save at tick 108300 and continued east.
With 55 searches and a walk instead, the year advances at (48,32).
CASTLE2 and C# agree on both paths through the boundary.

Packaged Firefox imports the prepared fixture and checks
the House of Magic after a process restart. This fixture supplies no
earned-winner or acceptance evidence. The rest of Level 27, other stack types and broader
original-game reload coverage remain open.

## Episode II town signs and north gate

From a fresh 60/60/60/50 start, CASTLE2 and the public C# route agree on
positions and clocks for 36 market moves and both diagonal exits from
the north gate signs. The latter reach Level 1 at (51,39), tick 651.
C# previously returned HTTP 409 on the signs and diagonal approaches.
The browser displays the original sign text beside the position while
standing there. This automatic label is a browser convenience. The
native walk itself emits no status message. Packaged Firefox crossed
the ten market signs and reopened saves on (34,22) and (46,24).

## Episode II resistance while slowed

From `shade-bat8.sav.gz`, Up to Level 7 followed by Resist Acid and
Resist Fear now matches CASTLE2 at ticks 7071, 7146 and 7221. Each cast
takes 75 ticks under Slow. The second cast crosses a day boundary.
The regression restarts the process with all three effects active
and compares 18 Searches with CASTLE2. Both resistances expire at
tick 13521, Slow at 22521. The next Search costs 600 ticks again.
The Linux x64 Firefox package repeated these steps and reopened the
final download at (25,25), tick 23121 with 11 HP and 11/5 mana.
This is a checkpoint retreat, with no campaign victory.

## Episode II Level 7 cave bear and Walking Corpse

From the Firefox download at (20,53), tick 3951, the second southwest
move previously rejected an awake cave bear due for a turn. Northward
movement later rejected melee with the Walking Corpse and then the
calendar change during combat. The 35 actions from `shade-bear7.sav.gz`
match CASTLE2 through death at tick 5076, including the hit at tick
4826. The Linux x64 Firefox package separately saved and reopened
the preceding turn at (6,43), tick 5026, with 1 HP. This is a
checkpoint regression. The alternate route from the same save matches CASTLE2 for 68 actions
through Level 8. The gas trap slows movement to 37 ticks, the empty room
reveals on entry and Search finds a secret door as Resist Acid expires.
The Linux x64 Firefox build reached Level 8 at (39,19), tick 7034,
with 11 HP. Reopening the download and moving north took 37 ticks.
The next north step reached a Giant Bat and originally returned HTTP 409.

## Episode II slowed combat on Level 8

From that download (`shade-bat8.sav.gz`), four north actions match
CASTLE2 through death at tick 7296. A blocked bat flee retains its
normal delay or catches up to the current clock if behind. The bat
attacks three times after the Ice Elemental strikes on the last action.
The self-contained Firefox build reopened the preceding save at
(39,18), tick 7221, with 11 HP. This proves only the checkpoint path.
From the same Level 8 landing, two south actions previously failed at
the occupied square. Both engines now agree on the missed swing and
Ice Elemental hit at tick 7146, leaving the player at -5 HP.

## Episode II Level 6 day change after the trapdoor

From the live Firefox landing at (25,3), 18 moves lead to (29,21)
at tick 3576 (`shade-day6.sav.gz`). Moving south previously returned
HTTP 409 because resistance processing omitted the dungeon day event.
The movement now runs both callbacks. The last west step also reached
an awake bat's exact deadline, when the bat still waits.

The 15 actions through descent match CASTLE2 including the cry for help,
maps and RNG. The fixed clock lands at (18,1) on Level 7 at tick 3951.
The self-contained Linux x64 build separately reached (20,53) at the
same tick under live time in Firefox and reopened the download in a
fresh process. Both checks start from a checkpoint.

## Episode II Level 4 trapdoor and subsequent descent

The Level 3 Resist Acid download continued northeast and down on the
fixed test clock. West and southwest led to (35,4) at tick 3101.
From that save (`shade-fall4.sav.gz`), another southwest step drops
the character through Level 5. CASTLE2 and C# agree on the map, RNG,
messages, clock and health on arrival at (27,2) on Level 6 and after
west and down to (18,1) on Level 7 at tick 3176. These landings use
the native harness clock. The Level 7 save retains Levels 4 and 6.
Removing the triggered bit from the Level 4 trap makes the skipped
floor invalid. On the live clock the packaged Firefox run landed at
(25,3) on Level 6 and reloaded the download with 11 HP and 7 mana.
This is checkpoint coverage across builds.

## Episode II opening resistance spells

A fresh 60/60/60/50 character in packaged Firefox cast Resist Acid
in town, continued through the Shade and saved on Level 3 at tick
3001 with 11 HP and 7/5 mana. The download reopened and the next
move succeeded. CASTLE2 grants two mana for either opening resistance
spell. On the fixed staff layout both engines reached the same map
and RNG with six days of resistance left from town or seven from
Level 1. The HTTP regression covers both spells and rejects altered
timers and counters at the stairs. This covers a single opening cast.

## Episode II rest

Use R for health or Shift+R for mana with the map focused. The browser
also offers both buttons. Another key or pointer press stops the loop
after the in-flight step (50 ticks for health, 600 for mana). Rest
does not search for traps.

Town and Level 1 have no creature roster on the fresh opening route.
With one point missing on the default 45/45/45/45 test character,
CASTLE2 and C# agree on full health at ticks 601 and 1226 and full
mana at ticks 36001 and 36026 respectively. The packaged Firefox
build saved, reloaded and moved after each of the four prepared rests.
All four downloads subsequently reached Level 2 through the public API.

From the prepared (13,7) Level 20 save, CASTLE2 command 80 and the
C# mana steps both stop at tick 36290 with 17 HP and 2 mana. The map,
RNG and messages agree. On the northern approach at (28,11), command
59 ends at tick 34769 with −7 HP after a Hill Giant hit. The Firefox
test `--prepared-rest20` uses the same landing download and checks
full-health rest, interrupted mana rest and fresh-process reload.
A separate Shift+R keyboard cancellation reloaded at tick 34690.

## Imported Level 20 year boundary

From the prepared (13,7) download, 26 south/north pairs cross the
year boundary at tick 36014. Alternatively, three searches find a trap
and cross the same boundary before an interruption at tick 36290.
Both routes restore one mana and report “You feel hardier!”.
The import regression compares every turn’s map, HP, clock and RNG
with CASTLE2 and checks the saved calendar and cross-process reload.
The self-contained Linux x64 Firefox build also reloaded the search
download at (13,7) with 17/17 HP and 1/9 mana.

## Imported Level 20 room entry

From the (13,7) Firefox download, the northern approach reaches (28,11)
at tick 34719 with 7 HP. Southeast enters a revealed room over a floor
item. A sleeping creature at (29,15) wakes and moves to (30,14) before
the Adult White Dragon kills the character at tick 34756 with −6 HP.
The original loader accepted the C# download. With saved RNG and actor
order restored, CASTLE2 matched the 18 movement commands including
the death map. The packaged Linux x64 Firefox test displayed the same
messages and returned focus to New Character. The southern detour
reaches (27,15) with 17 HP. East triggers Rungnir’s introduction on
page 16. CASTLE2 and C# agree on the blocked attack, boulder and
melee hits, death at tick 34905 with −21 HP and the final map.
The packaged Firefox regression (`--prepared-rungnir` with the (13,7)
download) checks that dismissing the speech preserves the messages
and full death title and moves focus to New Character. Both paths
are prepared import deaths. Rungnir’s defeat remains unverified.

## Episode II movement after the Level 20 trapdoor

The Firefox download at (13,7) reproduced with the DOS clock set to
2026-12-16 05:54:00. South and southwest formerly refused actor turns.
West refused a hidden gas trap. CASTLE2 and C# agree on the three
moves from the landing, including the map, clock, HP and RNG. The
packaged Linux x64 build in Firefox 162 showed both gas messages and
reopened the download at (12,7) at tick 34140. Returning east from
the reloaded save took 50 ticks, matching CASTLE2 at tick 34190.
These checks use a prepared import.

## Episode II imported trapdoor arrivals

The Level 17 prepared import at (8,13), tick 34053, exposed Level 20
arrival refusals in Firefox. Eight CASTLE2 clock samples from 2026-12-16
cover sleeping and awake actors and terrain 38 and 41. The import restart
test checks map, RNG, landing, clock, HP and reload for each. With the
default native harness clock, CASTLE2 loaded both the initial C# save
and the Firefox download. The files differ after handle rebinding.
Both had 18 cached floors and 20 linked actors. Restoring the C# RNG and
actor order after native load gave the same northward move to (32,49)
at tick 34127 as the live and reloaded C# sessions.

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT
--prepared-fall17 SAVE` with the pre-fall save. Firefox 162 on the
self-contained Linux x64 build generated (13,7) using the live clock
and reloaded the downloaded save at tick 34090 with 17 HP. Other clock
values can produce different maps. This is prepared checkpoint coverage.

## Shielded Level 20 withdrawal at f53e0218

The detached gate passed 250 managed groups, 656 native checks with
171 unchanged exclusions, seven arena tests and 254 recovery tests.
`area20-kobold-f53e0218` logged all 6,762 POSTs, 4,753 gameplay commands
and one load. Five town handoffs kept the same game ID. XP rose from
429 to 596 and gold fell from 174 to 61. Hrungnir reached 61 HP and
recovered to 84. Bounded re-entry stopped at (14,12) with 36 HP and
12 mana. The terminal diagnostic save has 76,810 bytes, SHA-256
`ebf3bb5092e633f601b4f6dc252a8008298d395c76dd38bbab61fdb036e82bf2`.
The checkpoint, controller and DLL hashes were unchanged. No ending
or acceptance.

At POST 6471 the player had 36 HP and 12 mana at (12,29). Hrungnir
had 67 HP at (10,31). Firing again cost 14 HP. In a separate branch,
three northeast steps and an arrow followed by seven rounds of two
northeast steps and an arrow left Hrungnir at 19 HP. Two more steps
reached (31,10) with 36 HP and four mana. CASTLE1 and C# matched each
of these moves and shots. A further direct spell probe outside the
viewport at (27,14) produced zero native random draws versus ten
managed draws. That discrepancy remains open. The controller requires
an in-view target and the regression stops before this invalid shot.

The regression uses recorded states and substitutes visibility for the
two original follow-up targets. The previous controller fired at (10,31)
instead of withdrawing. The new policy checks Shield, full health, guard
clearance and spell reserves before opening distance. A full checkpoint
replay of this change remains outstanding.

## Interrupted Level 17 rest at 29879c9f

The detached gate passed 250 managed groups, 656 native checks with
171 unchanged exclusions, seven arena tests and 253 recovery tests.
`area20-potion-29879c9f` loaded one copy of the earned a5c2dfc7 save.
All 1,854 POSTs were present, including 999 gameplay commands. The
checkpoint, controller and DLL hashes were unchanged. A Bandit killed
the player at (13,46) with -3 HP. CASTLE1 matched the fatal turn.
No ending or acceptance.

At POSTs 1824 (37,46) and 1833 (29,46), a lone Kobold interrupted mana
rest. Walking on brought the Kobold toward the fight with a Bandit and
Giant Red Ant. From POST 1849 a step east separated the ant, but the
Kobold caught up and the player died. Independently from each interrupted
rest, two east attacks killed the Kobold. Rest then restored 36/36 HP and
21/21 mana. CASTLE1 and C# matched both attacks and rest in both probes.

The Level 17 town retreat now allows one retry per approach after up to
two attacks on an isolated adjacent Kobold. Each attack requires at least
three quarters health and no ranged threat. The existing clearance checks
still govern rest. The regression failed before the change. The complete
checkpoint route with this change has yet to be verified.

## Level 20 potion interruption at 760dc248

The detached gate passed 250 managed groups, 656 native checks with
171 unchanged exclusions, seven arena tests and 252 recovery tests.
`area20-retreat-760dc248` loaded a copy of the earned a5c2dfc7 checkpoint
once. All 1,976 POSTs were present, including 570 gameplay commands.
The controller, Release DLL and checkpoint hashes were unchanged.
Only Levels 19 and 20 were visited. No acceptance or ending.

After the second volley Hrungnir recovered from 72 to 75 HP. The last
potion restored 36/36 HP at (16,56) with 7/21 mana. A Manticore at
(7,46) was now in range. The controller refused to rest and returned
after three of seven relocations. The terminal diagnostic save is
75,191 bytes, SHA-256
`a5eef625296956e001dc1a509685ff4aa07b28aea0ca698f3fb15196efce06de`.

The controller now rechecks the stair route after a successful potion
when threatened with relocations left and mana above reserve. Replaying
the recorded responses through POST 1976 requested another Phase Door.
Separate native and managed comparisons reached (17,46) then (22,48)
with 36 HP and five mana. Rest there was interrupted without a gain.
The regression uses a reachable stair after relocation to check ordering.
A complete escape from this recorded position remains unverified.

## Level 17 town retreat during the Level 20 replay

In `area20-cover-bcb71cb9` the secret-door approach kept walking through
a clear corridor with one mana. The outer retreat could only recheck
recovery after the search returned. From POST 939 the controller now
takes 4,3,3,2 and returns at (29,56) when the Bandit at (18,57) leaves
the ten-tile range. This applies only to the Level 17 town retreat and
reuses the existing set of rest locations. The regression failed before
the change because the search kept walking.

From POST 943, CASTLE1 and C# agreed on the interrupted mana rest.
Health went from 35 to 36 and mana from 1 to 3 before a Kobold reached
(30,55). Waiting until POST 1035 and walking 14 tiles east let the
Bandit close during rest without restoring mana. Neither branch proves
a successful return to town or an ending.

## Episode I gated checkpoint replay at bcb71cb9

`area20-cover-bcb71cb9` loaded the earned a5c2dfc7 checkpoint copy once
with the gated Release DLL and unmodified controller. All 1,099 POST
numbers were present, including 364 gameplay commands. The checkpoint,
controller and DLL hashes were unchanged. No new character or acceptance.

The first observed difference in gameplay command results against
`area20-opening-8cca4aa2` was the interrupted mana rest at POST 429.
Both started at tick 8285051 and ended with 36 HP and 9 mana. The
gated replay advanced 69 times instead of 67 before the interrupt.
The controller requests interruption after 200 ms of wall time, so
a fixed game clock does not fix the number of advances.

From POST 428 at (42,25), CASTLE1 and C# agreed on each independent
keyboard interruption below. Shield expired by advance 20.

| Advances | Mana | Hrungnir HP |
| --- | --- | --- |
| 1 | 7 | 72 |
| 20 | 7 | 74 |
| 30 | 7 | 75 |
| 40 | 7 | 76 |
| 50 | 7 | 77 |
| 60 | 9 | 78 |
| 67 or 69 | 9 | 79 |

Hrungnir was back at 90 HP on Level 20 re-entry at POST 474.
The later town retreat reached Level 17 with six mana. The character
spent the last mana escaping a Smirking Sneak Thief and engaged a Bandit
at (14,46) from (15,46). At POST 1099 the Bandit parried, hit and fired
an arrow, leaving -3 HP. The fatal turn matched CASTLE1. The earlier
covered bend was never reached. The checkpoint replay remains unpassed.

## Episode I opening volley diagnostic at 8cca4aa2

`area20-opening-8cca4aa2` allowed a shielded clear volley against a
full-health boss in the scratch controller. The opening shot still came
at POST 272, as in the earlier volley run. Three arrows reduced Hrungnir
to 72 HP. He reached 79 during recovery and returned at 90 under handle
55744 at POST 7307. The character had earned level 6 and entered with
45 HP and 25/26 mana. Eight Phase Door casts followed. At POST 7603 the
player cast from (49,32) with 25 HP. The landing at (40,36) put Hrungnir
two tiles away. Five Carrion Creeper hits, a Huge Ogre hit and a boulder
left the player at -5 HP. The fatal turn matched CASTLE1.

All 7,635 POST numbers were present, including 5,846 gameplay commands.
One load of the earned a5c2dfc7 copy, original SHA-256 unchanged. No
ending or acceptance. The opening change showed no advantage and stays
out of the controller. At POST 7602, the recovery walk rejected northwest because the step
reduced the distance to Hrungnir from seven tiles to six. Solid terrain
blocked the shot before and after that step. On Level 20, above half
and below three quarters health, the walk now allows that bend behind
cover while staying more than four tiles from the boss. The existing
low-mana Manticore rule retains priority.

The recorded regression follows actions 8,1,1,2,3,3,3 to (52,28).
All seven moves and a separate health rest matched CASTLE1 and C#.
Health rose from 25 to 26 on the walk and to 45 during rest. Shield
expired and mana remained at 18. This is a branch comparison from the
recorded snapshot. The original fatal outcome stands.

## Episode I return to Level 20 at a0c7fe4b

The scratch radius-7 diagnostic (`area20-radius7-a0c7fe4b`) used one load
and 490 gameplay commands on a copy of the earned a5c2dfc7 checkpoint.
It exhausted bounded re-entry at (19,22) with 36 HP and 11 mana.
Hrungnir stayed at 90 HP, but his handle changed from 24636 to 25562
across floor transitions. No native discrepancy was reported.

The controller now resolves the boss from the current scene after recovery.
The regression failed with 83 HP under the new handle before this change.
It checks that only damage permits the extra re-entry for either handle.
This leaves the observed full-health stop intact. The smaller staging radius
was diagnostic only. No winner or acceptance attempt resulted.

## Episode I Cold Bolt replay at 6c3576b9

The first scratch copy could not resolve CASTLE1 and issued zero gameplay
commands. The corrected `area20-cold-6c3576b9-paths` diagnostic loaded a
new copy of the same earned a5c2dfc7 checkpoint once with the fixed clock.
Only the scratch controller preferred Cold Bolt for affordable boss shots.
Hrungnir recovered from 76 to 90 HP by POST 599. Four more Cold Bolts
reduced him to 58 at POST 1249. He was back at 90 by POST 1680.
The recovery route ended on Level 17 at (13,46) with -3 HP and no mana,
killed by a Bandit. The fatal turn matched CASTLE1. All 5,372 POST numbers
were present, including 2,797 gameplay commands. The original save hash
was unchanged. No acceptance, new character or ending. The controller
preference remains unchanged because rest erased the damage in both
engagements.

## Episode I shielded follow-up

In area20-volley-3131442a the earned checkpoint replay hit Hrungnir
at (35,36) with manual tile aim. Darkness hid the icon. The controller
used the public scene position within the viewport. After Phase Door
to (42,36), four further Magic Arrows reduced his HP from 84 to 60
by POST 328. CASTLE1 and C# agreed on all five hits. The last shot
cost the player 13 HP from a boulder. The retreat started on Level 19
at (27,22) with 36 HP and one mana. A Cave Bear killed the character
after 237 gameplay commands, one load. All 945 POST records were
readable and the checkpoint hash was unchanged. No earned ending.

Separate CASTLE1 and managed comparisons from POST 310 of
area19-creeper-7ff4cf8a reached 60 boss HP with three Cold Bolts
and no player damage. That costs six mana versus four for four
arrows. The next check is whether the two fewer mana still allow
recovery after escaping at full health. Neither comparison establishes
browser-only play.

## Episode I Manticore junction

At POST 1366 in area19-cover-db52e560 the player had 27 HP and 3/21 mana.
Walking southwest twice put the player just outside the ten-tile ranged
check. The Manticore closed during rest and hit for eight. The next move
cost ten HP and Phase Door ended in death. At one sixth mana or less the
Level 20 recovery walk now prefers a turn behind solid terrain when a
Manticore is four to ten tiles away (exclusive of four). The existing
rest clearance and movement limits still apply. Fourteen east steps from
the recorded junction matched CASTLE1 through (26,29) with 28 HP.

The separate one-load replay in area20-manticore-06cc9def/replay diverged
before this junction. It stopped at the boss re-entry limit after 172
gameplay commands, at (21,12) with 36 HP and 21 mana. Hrungnir remained
at 90 HP throughout. The later shielded follow-up above
resolved the missed opening. No ending or acceptance.

## Fresh Level 3 mixed room edge

At 2026-12-16 02:58:24 UTC the 60/60/60/50 Firefox route reached
(9,14) at tick 2926 and Down refused. Room (23,26), size 8 by 11,
had eight type 4 cells and two type 7 cells on its east edge, all
with flags 6 and no objects. The original retry requires a zero tile.
For this nonterminating case the port scans from the rolled target for
a clear corridor through plain background. It preserves type 7 and
continues to refuse an occupied edge. The recorded second now lands
at (36,2) at tick 2951, renders and survives process restart. This
is an intentional difference. Seconds 22 and 23 kept their map hashes.

## Staff route after the floor cache corrections

CASTLE2 from the 45/45/45/45 stair saves at 1993-08-07 14:22:00 UTC
confirms (22,38) at ticks 7251, 7301, 7451 and 8551. The earliest
descent survives with 4 HP. The other three arrive with 10 HP. The
Level 9 arrival at tick 10426 is (14,44) with 3 HP. The restart script
checks the new maps, RNG and scenes after reload. Four archived saves
from f4e462f7 keep the combined-floor combat and recovery routes covered.
The former fatal arrival at 7251 has no live save and is superseded
by the original game's surviving result. These branches are separate
diagnostics. They do not establish an uninterrupted campaign.

## Level 8 terrain 61 on reload

The Firefox corridor download at (4,2), tick 10301, has terrain 61 at
(10,9). The renderer accepted the object there but rejected the terrain
in the floor check. The original loader accepts shade-terrain61-8 and
the packaged Linux x64 Firefox app now reopens both this save and the
fixed-clock Level 3 landing above.

## Episode II Level 8 to 9 cache and restart

CASTLE2 cached Level 8 even when the save contained no Level 7 cache.
C# inherited the old floor in that case, changing the layout and actor
population. From shade-south8, South and Down now reach a rendered
Level 9 at all 60 seconds of 1993-08-07 14:22 UTC. Previously nine
moves and nine scenes refused. The original combined-floor save remains
covered by the CASTLE2 loader as shade-legacy-south9.

The native captures in shade-south-stairs9 cover seconds 00, 01, 05,
09, 12 and 16. At 01 the nearby Cave Bear needs a wake roll. At 12
the bat retains its deadline of 10359. The 00 replay restarts and
returns to Level 8 at (53,62), tick 10376. The other 54 clocks have
HTTP movement, save and scene checks only. The packaged Firefox fresh
run also encountered a separate blocked room edge entering Level 3.

## Episode II Level 5 to 6 cache and restart

The fresh descent inherited Level 5 tiles, leaving 14 stairs where
CASTLE2 generated four. The game now caches Level 5 before construction
and accepts that contiguous cache on reload. Five clocks from
shade-render5 (1993-08-07 14:22 UTC at seconds 01, 09, 23, 27 and 31)
match the original map hashes and RNG. CASTLE2 loads each new save.
C# restores each scene in a fresh process, including the creature on
terrain 57. The five previous layouts remain as legacy save fixtures.

After learning Phase Door at the Huge Lizard, the first cast and restart
leave the viewport unset. Three further casts now match CASTLE2 at
(56,47), (57,41) and (55,35), ending with 5/9 mana. The packaged Linux
x64 Firefox run repeated these casts. The separate shade-phase-stairs
fixture records the CASTLE2 branch from the first cast at the harness
clock of 2026-10-23 10:20:30 UTC, with two north moves, Down, Up and Down.

## Episode II Level 5 spell choices

The Episode II status bar shows character level and XP separately from
dungeon depth. Packaged Firefox on Level 5 showed character level 1
with 3 XP before the Huge Lizard fight and level 2 with 13 XP during
the spell choice. All three spell branches retained those values after
download and restart.

The recorded War Hammer route now permits the second Huge Lizard attack
with flags 0x87. CASTLE2 and C# agree through the level-up and the choices
of Heal Minor Wounds, Phase Door and Shield in separate runs. Casting
Phase Door or Shield now advances active dungeon creatures. Phase Door
landed at (57,41) and Shield left the player at (56,47), each at tick
7626 with 12/18 HP and 8/9 mana. The Shield save survived a process
restart. Search advanced the effect across twelve days, with the loss
of protection at tick 14826 and 18/18 HP. Packaged Firefox 162 on Linux
x64 repeated the choices, downloads, reloads and Shield expiry. These
checks cover this Level 5 encounter. Other dungeon layouts and spells
still need campaign evidence.

After the Heal Minor Wounds download, six searches restore full health.
The western route reaches (28,38) and attacks the Berserker twice.
CASTLE2 and C# agree on 4 HP at tick 11951 and −5 HP at 12001. The
fatal attack precedes monthly regeneration. Packaged Firefox 162
replayed the route after restart and displayed the cause of death.
With nine searches instead, the character reaches (28,35). The Pale
Wraith drains mana at tick 13826 and intelligence at 13876. The first
two attacks match CASTLE2 on HP, messages, RNG and map. Packaged
Firefox replayed both effects and the fatal Berserker attack at 13926.

On the southern route, three searches before leaving the Huge Lizard
room lead to a Giant Red Ant kill at (29,53), tick 10426. CASTLE2 and
C# agree on 11 HP, 20 XP, map and RNG. Packaged Firefox 162 downloaded
11,507 bytes with SHA-256
`703c84abb4bd25fc9d37eae8618568973878e46f4517eda1cb2cf65b8d93e05f`.
A fresh process and CASTLE2 loaded the save and stepped north to (29,52)
at tick 10451. With six searches, the ant kills the character at tick
12351. Firefox also replayed this branch.

From the ant download, the Bandit pursues the character along row 59.
When it reaches (34,59), the target row clears while the column remains.
Healing availability now follows the same player checks as casting, so
the player can heal between hits. CASTLE2 and C# agree on all 73 inputs
through the kill, including one blocked step omitted in Firefox. The
character reaches 30 XP at (32,59), tick 12901, with 4 HP and no mana.
Packaged Firefox 162 downloaded 11,469 bytes with SHA-256
`a9ca9c53f90e5b08214d05a094378a8f3fa18bbdb03f8bd814a856059d01411b`.
After restart, Firefox and CASTLE2 both reached 18 HP at tick 21301
with fourteen searches.

## Episode II western stairs from Level 5

After the Bandit recovery, Search at (21,59) reveals the western door.
Up at (9,57) now caches Level 5 before generating Level 4. Previously
the new floor inherited the departing actors. At 1993-08-07 14:22 UTC
seconds 00 and 09, CASTLE2 and C# agree on the landing map and RNG at
tick 22576. At 00 an awake bat keeps its future deadline of 22584.
All 60 seconds passed HTTP scene and save reload checks in both directions.
Adjacent floors need no trapdoor record. Skipped floors still require one.

Packaged Firefox 162 restarted on Level 4, returned to Level 5 at tick
22601 and downloaded 15,448 bytes with SHA-256
`51d8f7689413d24e39487c59985b7ad958e6898190e009b4b8ad73ec61ef4ab1`.
After another restart Firefox revisited Level 4. CASTLE2 and C# loaded
that download and agreed on (23,42), 30 XP, 18 HP, tick 22626, map and RNG.

## Episode II fresh character returning to the Level 4 snake room

Run `analysis/check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-snakes4 SAVE`
with the Level 5 return save (15,448 bytes, SHA-256
`51d8f7689413d24e39487c59985b7ad958e6898190e009b4b8ad73ec61ef4ab1`).
Ascend, move south three times and southeast once, search three times and
move south twice. CASTLE2 allows repeated attacks against the wounded Large
Snake and Viper (flags 0x0187). A blocked Large Snake tries the vertical
detour first. Taking the horizontal detour caused an extra bite.

At tick 24751 on (24,48), three west attacks leave 4/18 HP and 33 XP.
Three southwest attacks instead leave 1/18 HP and 35 XP. In both Firefox
replays a Large Snake kills the character at tick 24801 on the next attack.
With 13 searches immediately after ascending, a Gray Wolf blocks the second
south step beyond the door. Attacking south three times leaves 14, 5 and 0 HP
at ticks 32426, 32476 and 32526. The first bite precedes regeneration.
With 11 landing searches instead, search once at (24,47) and move south seven
times. Firefox saves and reloads at (24,54) with 1/18 HP and 30 XP at tick
31401 in a fresh process.

The doorway route steps north from (24,47), searches once and attacks south
14 times. A blocked Large Snake or Viper can clear the remembered row while
retaining its column. Both try vertical detours first when following a remembered
target. The fifth Large Snake dies at tick 25301. The last two attacks kill
the Viper and unlock level 3. The native probe selects Shield through the
original learn routine and resumes the kill. Run from `analysis` with
`venv/bin/python -c 'from check_shade_landing import check_door_four; check_door_four()'`.
All 24 turns from `fixtures/shade-door4.sav.gz` compare position, clock,
health, mana, attributes, XP, messages, map and RNG against CASTLE2.

Firefox learns Shield and reloads in a fresh process at (24,46), tick 25401,
14/25 HP, 12/12 mana and 50 XP. Starting from the same Level 5 return save
and ascending without reloading, the managed and Firefox saves match at
15,204 bytes, SHA-256
`e5262a3283145da5f7e4c8b3c5cd1f1a313cc9c24d4026464c33231809a2c0fd`.
The native comparison starts from the intermediate Level 4 save and checks
gameplay state. Reloading that intermediate save changes serialized handles.

After reloading, casting Shield and Heal Minor Wounds lets the character fight
the remaining Viper, Gray Wolf and Goblin Fighter. The Level 4 Goblin Fighter
uses flags 0x010f and 0x0187 on successive attacks. The 31-turn follow-up
compares the same state against CASTLE2. Firefox saves and reloads at (24,53),
tick 26726 with 11/25 HP, 4/12 mana and 72 XP. The 15,100-byte Firefox save
matches the managed replay from the same level 3 save, SHA-256
`166ba4de1862b04efe76af8db1540655b8006f6433a1f3d9693ef6afc9ced230`.

After the Goblin Fighter restart, two heals restore full health. With Shield
and Viper poison active, moving north over the day boundary changes health
from 25 to 24 at tick 27001. The managed replay checks 13 more turns against
CASTLE2 through the stairs at (23,42), tick 27101. Firefox descends to the
cached Level 5 and reloads at (9,57), tick 27126 with 24/25 HP, 2/12 mana
and 72 XP. The 15,098-byte save has SHA-256
`d2914319243555e4cb27a8e324c84edb48ce685c21b315e69e615b61fac140a9`.

From that save the character searches 11 times until Shield expires and health
recovers, then casts Resist Acid five times. The original signed spell costs
restore mana to 12. The 89-turn comparison in `check_return_five` reaches the
stairs at (27,55), tick 35801. Firefox descends and reloads at tick 35826
with 25/25 HP, 12/12 mana and 72 XP.

The live clock varies the landing. In `shade-terrain30-6.sav.gz`, the player
lands at (13,33). The original 1088:03e0 painter draws brush 0x9200, symbol 8
and unmirrored actor icon 359 at (13,39) on terrain 30 with flags 44. The
regression compares all 88 ordered drawing operations after reload. The
Firefox check opens this recorded save as well as its newly generated one.

The Level 6 landing at (16,11) leads east through (42,11) to the down stairs
at (43,12). Firefox reloaded Level 7 at (57,10), tick 36551. From there,
`check_statue_seven` compares three CASTLE2 routes on the recorded save.
The Animated Wooden Statue blocks northwest movement at (53,13). Attacking
directly or casting Shield after two searches ends in death. Eight searches
and healing during combat lead to 89 XP and 20/25 HP at tick 42401.

Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-statue7 SAVE`
with the decompressed `fixtures/shade-statue7.sav.gz`. The browser follows the
winning fight through the corridor and descends at (21,30). The recorded
Level 8 save reloaded at (53,34), tick 43301 with 22/25 HP and 2/12 mana.
The landing position varies with the live clock.

On that Level 8 save, `8887777777655666678876777777778888111111111` followed
by Down reached Level 9 at (34,48), tick 44401. The first move advances
the sleeping species 22 actor at (9,38) without moving it. The northern
route encounters a White Wolf and a Spectre and ends at −3 HP. Searching
at (32,50) instead reveals a secret door leading to (26,54). The native
comparison in `check_wolf_nine` covers both branches from `shade-wolf9.sav.gz`.

Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-passage9`
to replay the secret door route, descend, save and restart. Firefox reached
Level 10 at tick 45301 with 25/25 HP, 2/12 mana and 89 XP.

From that download, five Resist Acid casts followed by 78887 and Down
reached Level 11 at tick 45701. 666878111111111111118888767777777777777777
and Down reached Level 12 at tick 46801. From that Firefox save,
`check_giant_twelve` compares three routes with CASTLE2. The Young Blue
Dragon and Hill Giant routes end at −2 and −6 HP respectively. The
surviving route crosses a mana glyph, casts Heal Minor Wounds three
times and reaches the stairs at (9,57). Remembering the player's position
between turns and rolling for a boulder before pursuit keep the giant's
movement and the glyph's random draw in sync.

Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-giant12`
to replay the surviving route from `shade-giant12.sav.gz`. Firefox saved
and reloaded Level 13 at tick 48201 with 14/25 HP, 3/12 mana and 89 XP.

From that Level 13 download, move northwest and search twice. Distant
creature movement allows both searches to finish in 600 ticks each.
The second reveals a secret door. Fifteen moves west trigger a teleport
trap and land on the down stairs at (2,7). `check_teleport_thirteen`
compares all 18 turns with CASTLE2 from `shade-teleport13.sav.gz`.
Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-teleport13`
to descend and restart. Firefox reloaded Level 14 at tick 49851 with
17/25 HP, 3/12 mana and 89 XP.

From the Level 14 download, 2111 triggers a trapdoor. The inactive
species 23 clock synchronizes before the fall. `check_fall_fourteen`
compares the approach and generated Level 15 with CASTLE2 at the native
harness clock (2026-10-23T10:20:30Z), including terrain 30 and 31.
That landing is (42,17). The packaged browser uses live time and generates
a different floor. Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT
--prepared-fall14` to verify the fall and restart at tick 49951.

On the Firefox landing at (55,55), the route
`567777777777777777777666688888767777777777822222222111111111111111111222`
and Down reached Level 16. Firefox reloaded at (29,29), tick 51776,
20/25 HP, 3/12 mana and 89 XP.

The Level 16 Berserker reaches (31,29) and clears the remembered
row while retaining column 31. `check_berserker_sixteen` saves after
six moves and resumes the CASTLE2 comparison through the stairs. Run
`check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-berserker16`
to descend to Level 17 at tick 52201. The live clock changes the landing.
From (31,17), eight southwest moves and Down reached Level 18 at (51,32)
at tick 52426. From (11,58), `check_exit_seventeen` covers five moves
with awake and sleeping species 5 actors. From the (44,58) landing,
`check_elemental_seventeen` covers a distant species 22 turn and verifies
both a lethal Water Elemental strike to the north and a safe east move.

On Level 18 the southern room leads to a Hill Giant. Its lethal attack
precedes regeneration at tick 53401 (−7 HP). Searching at (35,37)
instead reveals a passage to (28,25). `check_passage_eighteen` compares
both 37-turn branches with CASTLE2. Run
`check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-passage18`
to descend and restart on Level 19 at tick 54026 with 14/25 HP, 3/12
mana and 89 XP.

From the (45,9) Level 19 landing, the westbound dart leaves 12 HP.
The glyph at (7,33) leaves 3 HP. Walking directly south leads to a fatal
Carrion Creeper attack. Three searches at (6,34) followed by three
Heal Minor Wounds casts restore full health before combat. The character
survives with 1 HP and 105 XP, then crosses terrain 31 to reach the
stairs at (31,53). `check_creeper_nineteen` compares both branches with
CASTLE2 and checks three native Level 20 landings after a restart.
The generated map and creature wake checks depend on the clock.
A separate diagnostic loaded the same stairs save at each second of
2026-12-17 18:27 UTC and rendered and saved all 60 Level 20 arrivals.

Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-creeper19`
to descend from the Level 19 Firefox fixture and restart on Level 20
at tick 58476 with 3/25 HP, 0/12 mana and 105 XP.

From the Level 20 landing at (11,3), four Resist Acid casts interleaved
with three Heal Minor Wounds casts restore health and leave 5 mana.
`check_wight_twenty` compares two 49-turn routes with CASTLE2. The
direct attacks on the Castle Wight reduce maximum health to 22.
The diagonal approach reaches (43,14) with 25 HP but the Wight still
drains strength. The test checks two Level 21 arrivals against native
map and RNG hashes. A separate diagnostic rendered and saved all
60 arrivals at one-second intervals from 2026-12-17 18:27:00 UTC.
After reload each accepted a turn, trying directions 1 to 8 until
the clock advanced. For 12 of these saves, `shade-wight20-arrivals.json`
records CASTLE2 turns from the exact saved bytes. The regression
regenerates those landings, verifies each save hash, restarts and
compares movement, trap and melee outcomes. The two live Firefox
landings at (19,60) and (9,32) have separate native replays in
`check_exit_twenty_one`. Both retain the earned strength loss.

For second 30, the original movement fixture was generated at
`e5b82c56` before the Level 21 Wizard timing fix. Replaying CASTLE2
4:04a4 at 18:27:30 gives (53,48), RNG bytes `8fa6b63a` and Wizard
(10,5) due at 59901. The historical download had 59909. The regression
keeps the historical hash, checks every regenerated byte against the
original with that one clock correction and replays both versions.

Run `check_fresh_episode_two_browser.py PACKAGE OUTPUT --prepared-wight20`
to descend and restart at tick 59901 with 25/25 HP, 5/12 mana and
105 XP. The earlier Level 17 restart at (14,16) is covered separately
by `shade-clock17.sav.gz` in `check_exit_seventeen`. The first north
move coincides with the scheduled time of species 118.

The Firefox download at (27,42) is preserved as shade-passage21.sav.gz.
check_passage_twenty_one compares 20 moves to CASTLE2 through tick 60401,
including a cleared pursuit row, species 5 clock synchronization and
room entry. The Level 22 descent at 2026-12-17T18:27:32Z matches the
native map and RNG. All 60 seconds of that minute render and save.
The wake checks for species 22 and 134 restore native RNG at seconds
14, 45 and 58. Maps match at 45 and 58. At 14 CASTLE2 places species
109 over species 22 at (8,31), leaving the resident without a map link.
PlaceStairActor keeps the resident and places the follower at (8,32).
The restart test verifies distinct actor links and the native map hash
after removing only the additional link from a comparison copy.

The packaged Firefox route --prepared-passage21 reached Level 22 and
reloaded with 25 HP, 5 mana and 105 XP at tick 60426. In the same run
--prepared-passage18 failed on Level 19 arrival with species 5 at
(36,22), flags 000e, due d312, world d30a and RNG 8fff7373.

The Level 19 failure above was reproduced at 2026-12-17T19:44:04Z.
CASTLE2 synchronizes the inactive creature to tick 54026 on arrival.
All 60 seconds of that minute now support descent, rendering, save,
reload and a first action. check_passage_eighteen compares twelve
CASTLE2 descents and first actions against the saved and restarted
port, including arrow, flame and gas traps and a fatal Berserker
encounter. The native traces continue from the same Level 18 save.
All nine prepared Firefox descents passed on the rebuilt package.

The Level 22 Firefox save at (12,16) reaches the stairs at (25,12)
on tick 60876. CASTLE2 leaves the prior target column on species 109
after clearing the row. check_passage_twenty_two compares all 18 moves
and 14 native descents with the first action after a C# restart.
All 60 seconds at 2026-12-17T18:27 support descent, rendering, save,
reload and a first action on Level 23. The rebuilt Linux package
passed ten prepared Firefox routes, including --prepared-passage22
at tick 60901 with 25 HP, 5 mana and 105 XP.

Two earlier Firefox landings are preserved in check_firefox_landings.
The only exit at (14,17) on Level 21 crosses a gas trap. The Horned
Devil kills the player on the first north step from (34,52) on Level
17. Both outcomes match CASTLE2 and were replayed in Firefox.
The Level 23 download at (5,9) now replays 40 actions. After two
searches reveal the door at (18,17), the Evil Warrior at (26,28)
clears its target row but retains the column. The Vampire drains
current and maximum HP and the stored adjustment even with resistance.
check_vampire_twenty_three and --prepared-vampire23 save after the
first drain at 17/23 HP and reload before the fatal exchange.

Intentional difference for lethal Vampire drain. At tick 63351 CASTLE2
leaves HP at -1 with no recorded death. The port finishes the scheduled
actor turns, records Killed by a Vampire and ends play. The native check
covers the original empty reason, the port reason, messages, HP, map
and random state. A separate Level 23 Cave Bear fight from (24,33)
matches CASTLE2 through death on action nine.

On the Firefox landing at (19,6), two southeast moves and one east
survive the Ice Devil. --prepared-passage23 reached Level 24 and
reloaded at (19,45), tick 61001 with 8 HP, 5 mana and 105 XP. All
twelve packaged Firefox routes passed before the final terrain 31
rendering change. All 60 seconds of 2026-12-17T18:27 then rendered
and saved on Level 24. Second 25 matches the original map and RNG.

The next Firefox run exposed a Level 14 scene refusal on terrain 71
with terrain 61 visible, and an inactive species 118 on Level 17.
--prepared-landings reopens both exact downloads and moves north.
check_firefox_landings compares the same turns to CASTLE2. The rebuilt
package passed both saved cases and all twelve prepared Firefox routes.

On Level 24 the Horned Devil interrupted two searches and killed the
character at tick 61351. The Very Old White Dragon killed her at tick
61826 on another landing. --prepared-pursuit24 repeats both in Firefox.
On the third download, direct melee with the Old Red Dragon ends at
-12 HP. Moving south, southwest, healing once, then going south, five
steps southwest and west reaches the stairs at tick 61301 with 12 HP.
--prepared-passage24 descends and reloads Level 25 at tick 61326 with
4 mana and 105 XP. The native checks cover both paths from that save.

Level 25 was checked at all 60 generation seconds of 2026-12-17T18:27.
From the passage24 stairs take action 10, save, reload, and try directions
1 through 8 until the clock advances. Replay that direction immediately
after descent in CASTLE2. All 60 arrivals and first turns matched the
native map, position, clock, HP, mana, attributes, XP and messages.
RNG bytes matched on every surviving save. Deaths count as compared
turns only. The permanent check retains 13 pairs including all seven
previous refusals and the second 25 Ice Devil timing divergence.

The Level 25 Ice Devil synchronizes its clock on arrival. Species 5
checks sight before its first scheduled move, including the wake roll
at 1078:1df7. At second 16 the spent mana glyph must retain its object
because it contains a potion. A fresh process finds the potion and
resaves identical bytes. At second 25 moving north reaches (13,41)
at tick 61351 with RNG bytes 2971765d.

The next Firefox Level 25 download starts at (18,55). The corridor25
comparison covers 70 actions to (19,11), including the distant species 21
turn on the second east step and the hidden glyph at tick 61601.
Intelligence drops from 60 to 46 on the first northeast step.
Search at (31,37) reveals the west door. The full CASTLE2 dispatcher
consumes 600 ticks of sleep after the gas trap. The scything blade
leaves 7 HP. Packaged Firefox --prepared-corridor25 descended and
reloaded Level 26 at tick 64301 with 7 HP, 4 mana and 105 XP.

The Level 26 Firefox download reaches (6,20) in 30 actions matching
CASTLE2. Level 27 checks sight for Cave Bears and species 118 on
arrival and preserves future deadlines for active species 22. All
60 seconds at 2026-12-17T23:18 rendered, saved and reloaded. Seven
native comparisons include second 20 with the adjacent Cave Bear.
--prepared-passage26 reached Level 27 and reloaded at tick 65101
with 8 HP, 4 mana and 105 XP.

On Level 27 the Firefox landing at (40,31) has a Water Elemental
blocking the southeast passage. --prepared-water27 confirms the death
after three southeast commands. CASTLE2 and C# agree at tick 65201
(-9 HP) and after healing twice before moving (tick 65326, -14 HP).

From the same save, --prepared-escape27 retreats to Level 26, heals twice,
casts Shield and returns. The follower retains its travel delay. Both the
follower and Water Elemental can clear a remembered row while retaining
the column. All 27 actions match CASTLE2. Packaged Firefox reloaded the
west corridor at (23,34), tick 65851 with 16 HP, 1 mana and 105 XP.

--prepared-giant27 starts at (23,34). Moving southwest before healing
lets the player pass the Fire Giant and find the secret door at (28,48).
Species 39 pursues its remembered target after losing sight. Both it
and the Fire Giant can retain the target column after clearing the row.
All 26 actions match CASTLE2. Packaged Firefox reloaded at (28,49),
tick 67151 with 2 HP and no mana after the Ancient Blue Dragon attack.

--prepared-blue27 leaves the dragon by moving southeast. The Ancient
Blue Dragon follows its remembered target and the character reaches
(52,51) with 3 HP, no mana and 105 XP at tick 67751. Packaged Firefox
saved and reloaded there. CASTLE2 agrees through the fatal north attack
on the Abyss Fiend and both earlier dragon deaths.

--prepared-northeast27 attacks the Abyss Fiend from (51,51) instead
of moving east. Surtur pursues the remembered position via (52,49)
and (53,50), leaving the door at (51,48) for the next actor. All 24
turns match CASTLE2. Packaged Firefox saved and reloaded at tick 67776
with 3 HP and no mana, including the mirrored actor on terrain 33 at (54,50).
Two west inputs after reload match CASTLE2 through tick 67826. Firefox
shows "Surtur burns you!" followed by "Killed by The Demon Lord Surtur".

These are gameplay regressions, separate from campaign completion.

## Episode II trained character on Levels 16 and 17

Level 16 attacks against the Dust Elemental and Tunnel Wight now resolve.
The eastern Firefox save retained the attribute drain across restart. CASTLE2
confirmed the fatal dragon encounter. The western route used healing and
secret doors to reach Level 17 with 18/18 HP and 3/9 mana. CASTLE2 loaded
the packaged Firefox save and matched the northeast move to (29,55) at
tick 20776. These are checkpoint runs. Both full campaigns remain open.

CASTLE2 and C# agree on two Level 17 branches from that save. West, the
Very Old Red Dragon leaves 2 HP after 13 commands. East, Search reveals
the secret door at tick 22201. Continuing north ends in death against the
Horned Devil on command 48. Neither branch establishes a safe descent.

A detour past the Horned Devil reaches the western staircase in 95 commands.
CASTLE2 and C# agree through the sleeping gas trap, including its 600-tick
wait. Firefox descended to Level 18 at (52,6) with 12/18 HP and 3/9 mana
and reloaded the download in a fresh process. CASTLE2 and C# both move
north to (52,5) at tick 24401 from that save.

## Episode II trained character through Level 27

Packaged Firefox checkpoint runs continued from the Level 18 download.
Following the east wall avoided the Old Green Dragon. On Level 19 the
direct step east was fatal, while south then northeast reached the stairs.
The Level 20 glyph drained one mana before the pit. On Level 21 a retreat
drew the Horned Devil out of the corridor. The west route crossed Level 22
poison gas and reached Level 23 at (11,49), tick 29826, 10/18 HP and 2/9
mana. Two Searches on Level 23 opened the route west. Crossing Level 24
and evading the Spiked Devil on Level 25 led to a fresh-process reload on
Level 26 at (59,13), tick 31751, 2/18 HP and 2/9 mana. CASTLE2 and C#
agree on four fatal actions there. North triggers a glyph of warding,
south slows the character before a dragon attack, and both healing and
trying to climb the stairs leave the character exposed to an Ice Devil.

CASTLE2 and C# agree on nine commands each for healing on arrival at
Level 24 and healing at its stairs. Both reach (18,34) at tick 31601 with
18/18 HP and 1/9 mana. Their maps and random states differ. Healing at
the stairs still leaves a generated transition with incomplete map objects
at 14:22:00 UTC on 1993-08-07.

After the early heal, 33 of 60 fixed-clock descents initially worked
(one per second of that minute). Extending the existing Level 25 arrival
rules allowed all 60 to enter the floor. Seven layouts have regression
checks. These are C# transition checks. Packaged Firefox saved and
reloaded the early heal at the stairs and reached Level 25 at (62,49),
tick 31626 with full health. CASTLE2 loaded that browser download and
matched C# through the west corridor, pool and Wizard pursuit. The direct
approach ends at 0 HP from an Air Elemental. Healing at (28,57) instead
reaches the stairs at (33,58) after 83 commands. All 60 fixed-clock
C# descents entered Level 26 after extending inactive Wizard and Cave
Bear arrival handling. Packaged Firefox descended, downloaded and reloaded
at (55,36), tick 33751 with 18/18 HP and 0/9 mana.
CASTLE2 and C# matched on 67 moves to the Level 26 stairs. The hidden
glyph cost six HP. Firefox descended and reloaded Level 27 at (59,9),
tick 35451. Both engines matched on another 35 commands through two
secret doors. Firefox saved and reloaded at (30,6), tick 38126 with
12/18 HP and 1/9 mana.

From that download CASTLE2 and C# agree for 54 commands. A dart at
(42,25) costs two HP. Packaged Firefox saved and reloaded after Search
at (44,33), tick 40051 with 10/18 HP and 1/9 mana. Opening the secret
door east lets Surtur hit twice, ending at −23 HP. Healing before searching twice
instead permits entry at (45,33) with 8 HP and zero mana after two Abyss
Fiend hits. Packaged Firefox rendered the occupied throne, saved at tick
40751 and displayed Surtur’s introduction after restart and an eastward
attack. CASTLE2 and C# agree through all 57 commands including page 23.
The character misses and Surtur opens a gate and calls lightning, ending
the run at −21 HP. This checkpoint has no demonstrated winning route.

Turning northeast at tick 40751 previously refused the Abyss Fiend attack.
CASTLE2 and C# now agree over the 57 commands through the miss and
Surtur’s whirlwind (−27 HP at tick 40801). The throne tile remains visible
to the scene composer after death. Packaged Firefox 162 on Linux x64
reopened the same download in separate processes and displayed both the
northeast death messages and the eastward introduction. Separate CASTLE2
comparisons confirmed fatal resistance casts on Levels 13, 23 and 24.

The Level 19–27 downloads came from successive builds. The native comparisons
cover the recorded floor commands. Fixed-clock descent tests use separate
layouts. A single published-build campaign remains open.

## Current completion dashboard

| Workstream | Verified | Remaining proof |
| --- | --- | --- |
| Episode I | Prepared Firefox ending and restart at 1512a174, earned Level 20 checkpoint replay and restart at 61ff2e9e | Registered B/D0 then gated D1–D3, separate full browser campaign |
| Episode II import | Prepared import segments through Level 27 and restart | Continuous earned import, boss fight and ending |
| Episode II fresh | Earned fresh 60/60/60/50 Firefox segments through page 26 and restart | Replay the complete chain on one release build |
| Gameplay | See the generated recovery ledger for scoped evidence | General actor and effect scheduling, targeting, inventory, services and remaining commands |
| Delivery | Self-contained Linux x64 preview, both episodes in Firefox with searchable offline help | Complete campaign validation |

The packaged Firefox test `analysis/check_fresh_episode_two_browser.py`
creates a 60/60/60/50 character using the normal Episode II form and walks
through the Shade story. The old Level 2 stair check only recognized the
reference character. The check now validates character-dependent fields
against the creation rules before comparing copies with the reference.
The live character and save retain the selected attributes. Firefox 162
reached Level 3 at clock 2951 with 11 HP and 5 mana. The downloaded save
reopened in a fresh process and movement advanced the clock to 2976.
This covers the opening only. The generated landing varies with the clock.

The recorded Firefox Level 3 download in `analysis/fixtures/fresh-shade3.sav.gz`
continues north to the stairs. Firefox on the self-contained build descended
to Level 4 at clock 3001 and reloaded the download in a fresh process.
The independent `check_shade_landing.py` uses the test clock. It repeats
the descent, picks up the War Hammer on the next stair and reaches Level 5
at 7 HP. CASTLE2 loaded both saves and verified 16 and 24 actor links,
respectively. Both floors matched their C# state and scene after restart.

Two intentional differences now cover fresh Level 4. Where CASTLE2 can
retry an occupied edge forever, the existing corridor rule preserves a
passage or searches for a clear background route without cutting through
objects. An arriving follower can share an item tile or move to connected
floor instead of overwriting a resident. These are save integrity fixes.
They do not establish original generation parity for the affected layout.

The second browser fixture `shade-terrain4.sav.gz` reproduced a renderer
refusal. CASTLE2 drew cell (49,3) with brush 37377. The executable renderer
now handles terrain 61 there and the packaged game reopens the save.
On this landing the player shares the stair with a Smirking Sneak Thief.
The four attacks from east through southwest now resolve after painting
the opponents. Each matches CASTLE2 at clock 3051 with −3 HP, including
the two final hits from the thief, ordered messages and map bytes.
The comparison restores the saved generator and roster order after
original load and sets the seen flags observed during native repaint.
Firefox showed the fatal result for each direction. Separate
system-clock starts encountered an occupied special-room decoration and
a fatal Level 3 encounter after reload. The latter download is preserved
in `shade-elemental3.sav.gz`. The published build drew the scene, then
the Large Snake and Dust Elemental killed the character on the east step.
Firefox now reports that death explicitly. The development renderer
previously refused the mirrored actor at (38,4). Without an exact native
frame it now uses the executable renderer, which draws the mirrored
creature twice as observed in the original paint and roster repaint.
The complete fresh browser campaign and a repeatable pass across generated layouts remain open.

The prepared import now reaches Level 24 via the second Level 22
stair at (53,27). On cached Level 23 the following Horned Devil
shares (22,3) and waits. The east step onto the next stairs triggers
its burn, leaving 9/17 HP. CASTLE2 and C# match position, HP, map
and RNG at tick 45300 on two Level 24 layouts, including an Abyss
Fiend due exactly at arrival.

North from the fixed 1993 landing at (56,44), sleep gas queues a
600-tick wait. CASTLE2 writes HP directly from 9 to −5 at tick 45925
when the Ice Devil attacks. C# now runs the scheduled actors before
daily regeneration. The import regression checks the lethal turn
both immediately and after reload. Packaged Firefox `--gas24 SAVE`
checks the same death with the fixed Level 24 import download and
also verifies the surviving fresh-character sleep and restart.

Packaged Firefox `--prepared-import23` saved the live-clock landing
at (2,14) and reopened it in a fresh process. CASTLE2 loaded the
same download (SHA-256
`fcbada295d5a0771da1e80bb578be93b80d192ce4f40567691362742bef4faba`)
with matching map, health, position and tick. This uses the legacy
prepared import and does not establish a continuous campaign.

The alternate ridge approach from the prepared Level 23 import
returns upstairs to (46,7) on Level 22 at tick 38175. Northeast
previously refused the Horned Devil collision. CASTLE2 resolves the
same parry and lethal counterattack at tick 38225 with or without
the visibility flag set by painting. C# matches the messages, map
and −7 HP. Packaged Firefox `--prepared-import23` reloaded the ridge
download (SHA-256 `f733c342d184ebde518ed12fb0cc0d59bf24f418527be8e8f542f60bff158759`)
and returned focus to New Character. This branch ends in death.

On the prepared Level 23 import at tick 37425, going upstairs,
searching 37 or 59 times and reloading before descending exposed
two HTTP 409 failures. CASTLE2 moves species 118 north from (54,22)
in the first case and species 76 northwest from (14,22) in the second.
Both C# descents and two west steps now match the original maps,
health, clock and RNG. Packaged Firefox `--prepared-import23` repeats
the 37-search branch. CASTLE2 loaded its Level 22 download (SHA-256
`164eb3cd40d5d7e50faa44c720021149e17db34383e25550bc61cafc57f8bced`)
and matched the return to (25,55) at tick 59725 with 17 HP.
This covers a cached stair return on the legacy import route.

The Level 22 cloak route now also checks a delayed descent. After 57
Search commands upstairs, the imported character reaches Level 23 at
71625 with 17 HP and zero mana. Search and ordinary movement previously
returned HTTP 409 at the year boundary. Both now match CASTLE2 through
the first mana recovery and Constitution restoration message at 72225
and 72000 respectively. The movement comparison includes the following
step at 72025. In a separate branch the player spends that mana healing
from 7 to 15 HP. At 72600 the Ice Devil attacks before daily regeneration.
C# previously awarded one extra HP before the lethal attack. Both engines
now end at −1 HP with matching maps and attack messages.
This prepared import is separate from an earned campaign.

On the prepared Level 23 import at (27,55), Resist Acid and Resist
Fear returned HTTP 409 with active creatures. Both now advance the
dungeon scheduler. CASTLE2 and C# agree on all four ordered pairs at
ticks 37475 and 37525, including messages, map, HP and random state.
The original signed cost adds two mana per cast, leaving 4/9 mana.
CASTLE2 loaded all four C# saves and their fresh-process resaves and
confirmed the effect records and counters. The prepared import chain
through Level 23 and the Level 13 and 15 resistance checks passed.
Neither traversal beyond this landing nor an earned import is proven.

With a single Acid or Fear resistance active, the next day boundary
previously rejected movement at tick 37800. Movement now dispatches both
types through the existing player expiry queue. CASTLE2 matched each
of 13 turns per spell including healing and the Ice Devil freeze at
(16,54), 7 HP and 1 mana. CASTLE2 loaded the fresh-process resaves
and confirmed 11 days remaining and one matching resistance counter.

A third Acid or Fear cast previously failed when the second effect
was pending. The spell menu and cast handler now check the entire
resistance queue against both counters. On the prepared Level 23 import,
CASTLE2 matched three Acid casts followed by two Fear casts. The last
two casts also matched after restarting from the third. The original
signed cost leaves 10 mana with a maximum of 9. Search advanced to
tick 38275 with 16 HP. CASTLE2 loaded the C# save after Search and
confirmed the active timer had fallen to 11 and all four queued effects
retained their order. This covers a day boundary, not final expiration.

Returning to Level 22 with Acid and Fear active exposed a Search
failure at the next day boundary. Search now advances the active
resistance queue across floors. Dungeon casting uses the existing
actor scheduler for both fresh and imported characters. CASTLE2 loaded
the upstairs save with 25 actors and 23 cached floors. All 12 Searches
matched on clock, health, map and random state. Acid then Fear expired
at tick 44750. CASTLE2 loaded the fresh-process resave with both counters
and the queue cleared. Recasting Fear then Acid matched through tick
44850 with 17 HP and 8 mana. This verifies the prepared stair return,
expiry and recast, not an earned campaign.

Taking the same stairs at tick 37800 previously returned HTTP 409.
After Acid, Fear, a restart and ten steps, the ascent now matches
CASTLE2 at (18,16) with 16 HP and 4 mana. CASTLE2 opened the resulting
Level 22 save with 25 actors, 11 days left on Acid and Fear pending.
Separate fresh-character spell probes matched the fatal White Wolf
attack on Level 13 and Horned Devil attacks on Levels 23 and 24,
including messages, mana, HP, clock and map.

On the prepared Level 23 import, four Resist Acid casts, ten westward
steps, Heal Minor Wounds and ten eastward steps now return to (27,55)
at tick 38175 with 17 HP and 7 mana. Healing previously refused an
Ice Devil turn. Three steps later a dragon wandered instead of pursuing
the last known player position. Both creatures retain the remembered
column when clearing the row on arrival. CASTLE2 and C# agree on clock,
HP, map and random state for all 25 actions. A second C# process reloaded
the save and CASTLE2 checked its map, effect counters and 15 actor links.
This covers a return to the stairs on the prepared import.

Firefox 162 on the self-contained Linux x64 package at d1b2eb4f also
completed this sequence. Run `analysis/check_fresh_episode_two_browser.py
PACKAGE OUTPUT --prepared-import23 SAVE` with the prepared Level 23
arrival at tick 37425. Three downloads matched byte for byte (102764
bytes, SHA-256 `d08deda63fa138d93cc411b4064a58258b3e8f5a6d31a999afdce75cecff1568`).
CASTLE2 loaded the download. After a fresh process loaded it in Firefox,
the character went upstairs and returned to cached Level 23. Four west
commands ended at tick 38350 with zero HP, the Ice Devil death message
and focus on New Character. This is a prepared checkpoint regression.

On the prepared Level 23 import, moving east and searching four times
reproduced a ranged Ice Devil hit outside the nearby-object check. Search
continued to 39875 and 7 HP. CASTLE2 stopped at 39425 with 6 HP. The
regression compares each turn's clock, HP, map and saved generator state.
Search now stops on reported creature damage even when the attacker is
distant. The Level 5 alt194 case still permits silent health changes.

The last registered B/D0 at 8e6c933c is sealed as unmatched-stop. The early
Phase Door scratch replay at 1512a174 ended on Level 14 after six town returns.
In the original trace the controller restored 36 HP and 21 mana on Level 19
at POST 459 but continued up at POST 465. The final-floor retreat now
rechecks resources before ascending and can resume locally once per game.
The follow-up scratch experiment in `area20-local-c6310c9f` retained the
diagnostic-only early Phase Door changes. It diverged at item use, recovered
on Level 19 and returned directly to Level 20 after Shield. After 331 gameplay
commands and one load it stopped at (43,45) with 21 HP, zero mana and
Hrungnir at (35,41) with 90/90 HP. Nine successive Phase Door casts followed
a Cold Bolt against a Huge Ogre. No town handoff, ending or acceptance.
The recorded map at POST 1285 offered no safe step at (34,40). At POST
1318 the existing pathfinder allowed action 3 from (43,46), but the ranged
retreat remembered the blocked walk. It now rechecks cover after each
subsequent ranged relocation within the existing seven-cast loop.

### Earned Level 20 replay at b3500cc1

The committed route in `~/.local/state/cotw/diagnostics/area20-baseline-b3500cc1`
stopped after 287 gameplay commands and one load. Hrungnir moved from
(38,36) to (23,40) and remained at 90/90 HP. The Amulet of Kings (5,10)
remained in his sixth inventory slot. The actor, inventory and amulet
handles changed from 24636/24638/24650 to 25478/25480/25492 across floors.

At POST 919 the controller resumed on Level 19 with Shield and 11 mana.
It descended at 925 beside a Manticore. Phase Door at 926 spent one mana,
leaving 10 against an engagement minimum of 11. At 962 the rest at (40,19)
restored 36/36 HP and 21/21 mana. CASTLE1 and C# agreed through 48,659
random draws for this rest. The exact stop was “resources recovered on
Level20 but bounded boss re-entry exhausted”. The ordinary retry was spent
and there was no boss damage to qualify for the progress retry.

The sibling `area20-reserve2-b3500cc1` tested a safe rest before returning
from Level 19. Mana rose from 11 to 21. After Shield and two relocations
the player had 5 HP. Using the potion ended in a Manticore death at -2 HP,
matching CASTLE1. The experiment remains outside the controller. The first
scratch setup (`area20-reserve-b3500cc1`) failed to locate the executable
before gameplay. Each run used a separate checkpoint copy. No acceptance
attempt was registered or resumed.

The follow-up `area20-return-cover-16c77284` used the same checkpoint and
one load. After the local Level 19 return, the route now seeks cover inside
the existing relocation loop when a ranged threat prevents a mana rest.
POST 962 matched the baseline at (40,19), 36 HP and 21 mana. Shield was
restored and the approach continued without another re-entry allowance.
After town recovery, three Magic Arrows hit Hrungnir. At POST 3696 the
player had 21 HP, 7 mana and a usable Elixir of Heal Medium Wounds at
(15,10). Hrungnir had 73/90 HP at (25,16). Phase Door landed at (24,17).
His hit killed the player at -3 HP, matching CASTLE1 at POST 3729.
The diagnostic ended at 1,983 gameplay commands. This clears the earlier
stop only. The replay still needs an earned ending and persistence proof.

The six snapshots from POSTs 3691–3696 in `area20-stair-cover.json.gz`
reproduce the retreat after the second relocation. Walking toward the
stairs brought the wounded boss back into range. A single cover recheck
now selects southwest at (15,10) instead of casting Phase Door. The
separate step diagnostic `sw-5f88860c` matched CASTLE1 for all seven draws,
moving to (14,11) with Hrungnir at (26,15). Health rest restored 36 HP.
Full mana rest also restored Hrungnir to 90 HP. Interrupting each mana
rest after one advance instead yielded 9 mana after 64 rests. Neither
branch reproduces the timed HTTP interrupt or proves an earned ending.

The live `area20-stair-cover-ff3c3c9c` diagnostic diverged on the first
healing item. Its animation took 48 frames instead of 47, with 14,418
random draws instead of 14,121. The fixed startup clock leaves animations
on system time. After one load and 931 gameplay commands, the player
survived at (38,19) with 36 HP and 16 mana. Hrungnir remained at (40,38)
with 90 HP. The bounded re-entry stop recurred before the wounded-boss
case. The 76,720-byte terminal save and trace are hashed in the diagnostic
directory. No winner or acceptance evidence was produced.

The injured landing regression uses POST 1702 from that trace. It checks
that a wounded player above half HP with adequate mana seeks cover after
the ordinary retry is spent. The route retains its relocation limit.
The first scratch setup failed during import before gameplay. The separate
`area20-injured-cover-cc7ca97a-route` diagnostic diverged before that
landing. One load and 302 gameplay commands left the player at (50,33)
with 36 HP and 13 mana. Hrungnir fell to 84 HP at POST 855, regenerated
to 85 at 941 and returned to 90 at 1097 during mana recovery. With no
remaining damage the route stopped at the bounded re-entry guard. The
save and trace are hashed. This is still an incomplete replay.

The follow-up `area20-firing-ec8e619d` reproduced POST 942 at (27,40).
The earlier route cast Phase Door when guards blocked a path to Hrungnir.
The shielded player now seeks a clear firing position against a wounded
boss. Two more Magic Arrows at (31,40) reduced Hrungnir to 73 HP. A
boulder and Giant Bat left the player at 15 HP. Three mana rests advanced
the clock by 76,800 and Hrungnir recovered to 86 HP. Both retries were
spent. After 315 gameplay commands and one load the player survived at
(42,26) with 36 HP and 12 mana. The trace and terminal save are hashed.
No ending was reached.

At POST 952 of that trace, Hrungnir and a Giant Bat were both two tiles
away. CASTLE1 and C# agreed that walking west cost 19 HP. Immediate
Phase Door preserved 36 HP and 10 mana, though another creature was
within two tiles. The shielded volley now uses the existing escape
allowance here. The snapshot probes are in `area20-volley-cover-38ec0aa3`.

The separate `area20-volley-escape-38ec0aa3` replay diverged before the
second hit. Hrungnir recovered from 84 to 90 HP before the first retreat.
Two descents from Level 19 left 23 and 21 HP. The last Elixir restored
the player to 36 HP with 12 mana at (43,27), enough for engagement but
the re-entry allowance was spent. One load and 458 gameplay commands
ended without a winner. Both diagnostic directories have SHA-256 manifests.

The injured return at POST 1442 now uses its one remaining recovery
before targeting. Replaying the landing and healed scene with the
transition mocked selected Hrungnir at (8,39) without another retry.
The independent `area20-return-6fbac4e9` diagnostic had healthy landings.
POST 1414 restored two mana in 39,000 ticks, lost Shield and allowed
Hrungnir to heal from 79 to 85 HP. He fully recovered before the next
fight. The second volley left him at 78 HP. After one load and 542
gameplay commands the player could not leave Level 20 at (15,41) with
23 HP and 5 mana. The trace and terminal save are hashed. No ending.

At POST 1379 the shielded player had full health and 11 mana. A
Phase Door dropped mana below the engagement threshold. When the
wider route is blocked at this threshold, the route now allows passing
two tiles from guards to reach firing range against a wounded boss.
CASTLE1 and C# agreed on four movement probes. Replanning after three
steps selected a shot with visibility mocked. The separate live replay
in `area20-range-88a6e232` never wounded Hrungnir. One load and 161
gameplay commands exhausted re-entry at (14,27), 36 HP and 16 mana.
The hashed evidence includes both probes and the incomplete replay.

Keep D1–D3 reserved. A new window requires separate authorization after the
replay and clean gate pass.

Run `analysis/venv/bin/python analysis/check_episode_two_import_restart.py`
after a Release build. This fixture checks the imported Level 4 landing at
tick 3125, then a northwest step and a second save/load. It compares object
indices and drawing operations because the loader reassigns object handles.
The original CASTLE2 loader verifies the landing map, four inactive caches,
all 13 actor links and the Bandit on the up stair at (36,42). After restoring
the managed turn order and RNG, the original up-stair command and C# both
resolve a miss at tick 3175 with matching map, health and generator state.
After 38 further stair attacks the character learns Heal Minor Wounds and
reaches Level 5 at tick 5950. CASTLE2 loads the four actor links and five
inactive caches. C# verifies a fresh restart, northward step and a separate
Level 5 to 4 to 5 round trip across tick 6000 with resaves on both floors.
A second path crosses the month boundary, teleports, searches for the hidden
door and fights a Goblin. At tick 8575 the map, position, calendar and RNG
match CASTLE2 with the C# save RNG restored. CASTLE2 loads the Level 6 save
at tick 8600 with six cached floors and twelve actor links. Continuous and
restarted C# sessions render the same scene and step onto a potion at tick
8625. Reload assigns new item handles, so the comparison checks unique
nonzero handles within each session and compares all other ground item fields.
Taking the east stair instead reaches Level 7 at tick 8650. CASTLE2 loads
seven cached floors and eight linked actors. Nine steps north through a door match across
a C# restart, including scene operations after each step. At tick 8900
the map, player health and RNG match CASTLE2. A separate attempt to go upstairs on the occupied entry tile
produces the same clock, player health, map and RNG as native combat at tick
8700 after restoring the saved actor order and RNG.
After the Goblin interrupts a search, three attacks and two more searches
reveal the western door. At tick 10525 the map, RNG, health and clock match
CASTLE2. The import descends at (11,14) and CASTLE2 loads the Level 8 save
with eight cached floors and eight linked actors. The C# landing scene and
first northward step at tick 11400 match across a process restart.
Both sessions find two secret doors and reach the stairs at (43,14). The
map, health, clock and RNG match CASTLE2 at tick 14350. CASTLE2 loads the
Level 9 save with nine cached floors and seven linked actors. The C# scene
and southward step match after reload. A separate Level 8 to 7 to 8 round
trip checks both cached floors with saves and reloads.
On the Level 9 landing at (44,52), four attacks against the Shadow end in
death at tick 14575 in both engines. The test covers saves before and after
painting the creature. Returning upstairs instead brings the Shadow along.
After the lightning glyph and a search, the Level 8 map, position, health,
clock and RNG agree at tick 15500. Continuing on Level 8 before the first
descent also permits the stairs at (14,11). CASTLE2 loads this alternate
Level 9 landing at (45,24) with 15 HP and seven linked actors.
From this landing a southward route reveals the door at (10,37). At the
stairs at (4,31), the clock, health, map and RNG match CASTLE2 at tick
18600. CASTLE2 loads the Level 10 arrival with ten inactive caches and
twelve linked actors. Live and restarted C# sessions agree on the landing
and the northward step to (6,2) at tick 18650.
On the eastern route, both C# sessions render the same 53 steps through
the room. At (47,9) the map, health, clock and RNG match CASTLE2 at tick
20000. Native species 16 occupies the next corridor tile at (46,10).
Three attacks leave the player at 11, 1 and finally -5 HP in both engines.
The Bull-Man strikes twice during the second exchange and a Brown Bear
ends the fight. A separate branch uses the other stairs on Level 9.
CASTLE2 loads that Level 10 save and matches the route to (46,49) at tick
20100. The Level 11 save loads with eleven inactive caches and nine linked
actors. Two northward steps match CASTLE2 at tick 20175 with 17 HP.
The southern route reveals a secret door and triggers a mana glyph at
(4,36). At tick 22775 both engines reach the stairs with 17 HP and 7 mana.
CASTLE2 loads the Level 12 arrival with twelve inactive caches and six
linked actors. The map and RNG after stepping north match at tick 22825.
On the alternate southern route a Carrion Creeper hits six times at (29,48).
The map, RNG and 5 HP match CASTLE2 at tick 23275. Moving south again
misses the Creeper. Three hits kill the character at exactly zero HP at
tick 23325 in both engines, with and without rendering in C#.
Following the western corridor around the Creeper reaches (12,57) at tick
24075 with 17 HP. CASTLE2 loads the alternate Level 13 landing at (45,24)
with thirteen caches and thirteen linked actors. Both C# sessions render
the diagonal corridors and pass the Shadow after it clears its target row
but retains column 25. Two searches reveal the secret door at (10,37).
Every turn through (4,35) matches native clock, HP, map and RNG. At tick
26675 the player has 17 HP and 7 mana. The next encounter is a Magma
Elemental. The alternate northern passage contains a mana glyph at (8,31).
The glyph takes mana from 7 to 5. At tick 27225 both engines reach the
stairs at (11,14) with 17 HP and identical maps and RNG. CASTLE2 loads
the Level 14 arrival at (60,41) with fourteen inactive caches and eleven
linked actors. Live and restarted C# sessions render the same landing and
southward step. Map, health, mana, clock and RNG match CASTLE2 at tick
27275. On the southwest route the Animated Iron Statue hits back at tick
27400, leaving 11 HP. It deflects the next strike and kills the character
at tick 27450 with -4 HP. Both exchanges match CASTLE2 with and without
scene rendering. On a separate route the statue reaches the remembered
player position and clears only the target row. Both C# sessions match
CASTLE2 through the retreat to (62,45) at tick 27650 with 12 HP.
At the northern dead end a save beside the closed door reloads and opens
it at tick 27550. On the southwest route, healing during the pursuit lets
the player slip past the statue with 1 HP. At (46,49) the clock, map, RNG,
2 HP and 4 mana match CASTLE2 at tick 28200. The original loader accepts
the Level 15 save with fifteen inactive caches and nine linked actors in
natural order. The live and restarted sessions agree at (45,24) and on
the first southward step at tick 28250, which also matches CASTLE2.
Two healing casts restore 17 HP. Moving south and southwest leaves 6 HP
after a Bear-Man hit. The player strikes back and dies from two claw hits
at tick 28425 with -4 HP in both engines, with or without C# rendering.
North instead, Search reveals the door at (41,13) and the route skirts
the Blue Dragon to reach (11,14) at tick 30075 with 17 HP and 2 mana.
CASTLE2 loads the Level 16 arrival at (20,4) with sixteen inactive caches
and nine linked actors. The live and restarted games agree after moving
south. Map, health, mana, clock and RNG match CASTLE2 at tick 30125.
On Level 16 the scything blade at (48,10) leaves 12 HP. Two glyphs reduce
health to 4 and Constitution to 32. The original removes both empty glyph
objects. Map, RNG, health and clock agree on all 48 moves through the
down stair at (30,26), where a second process restores 5 HP at tick 31325.
CASTLE2 loads the Level 17 save with seventeen inactive caches and ten
linked actors. After one southward step the original and both C# sessions
match at tick 31375 with 5 HP. Another step attacks the Very Old Red Dragon
and ends at -18 HP. On a separate route two heals precede the glyph at
(44,50). The dragon interrupts Search twice, killing the player at exactly
zero HP at tick 31850. Both deaths match with and without rendering.
A northwest detour crosses the spent glyph as the dragon follows. The
pursuer at (20,48) can follow remembered coordinates and clear only its
target row. Search reveals the west door at tick 33125. The glyph at
(8,31) slows movement to 37 ticks per tile. A separate process reloads
that save and agrees through (8,13) at tick 34053 with 17 HP. The next
northeast step triggers a trapdoor. The prepared import now falls directly
to Level 20 without requiring caches for unvisited Levels 18 and 19.
At the native harness clock of 2026-10-23 10:20:30, CASTLE2 and C# land
at (32,50) at tick 34090 with 17 HP, matching map and RNG. A second
C# process restores the landing and rendered scene. This branch uses
the prepared import and does not establish an earned winner.
Continuing west from the secret door instead reaches (4,31) at tick 33475
with 17 HP and zero mana. The descent lands at (51,45) on Level 18.
CASTLE2 loads all eighteen inactive caches and eleven linked actors.
After restoring turn order and RNG, the southward move matches both C#
processes at tick 33525, including the map, health, mana and RNG.
Four steps from the Level 18 landing reach (50,49) at tick 33600.
CASTLE2 loads the Level 19 arrival at (23,54) with nineteen inactive
caches and six linked actors. The first southward move agrees after
restart at tick 33650 with 17 HP and zero mana. The northeast route
now matches all 38 CASTLE2 moves through the dart at (34,49), two doors
and recovery from 16 to 17 HP. The stairs at (30,30) reload in a second
process at tick 34625.
The descent lands at (60,24) on Episode II Level 20 at tick 34650.
CASTLE2 loads all twenty inactive caches and ten linked actors. Both
C# processes match the original southward step at tick 34675 with
17 HP and zero mana. This prepared import is independent of the
Episode I final-floor replay.
On the northern route, opening the door at (49,10) draws a Stone Giant
boulder at tick 35200. The next attack misses and the counterattack
kills the player at tick 35250. The 22 moves match CASTLE2 with and
without rendering, including the fall from 17 to 2 to -12 HP.
The other Level 19 staircase is reachable after a Water Elemental
buffet leaves 4 HP. CASTLE2 loads this alternate Level 20 landing
with eleven linked actors. Four moves reach (50,49) at tick 35225
in both the live and restarted sessions.
The western descent reaches Level 21 at (45,57) with 4 HP. CASTLE2
loads the 90,673-byte save with twenty-one inactive caches and twelve
linked actors. After one step north, the second triggers a fatal Ice
Devil freeze at tick 35300 with -1 HP. The death scene renders after
restart. Taking the direct westward path on Level 19 avoids the Water
Elemental attack. The character arrives on Level 21 with 17 HP, survives
the freeze and reaches the stairs at (43,51) with 13 HP at tick 35400.
CASTLE2 loads the 97,677-byte Level 22 save with twenty-two inactive
caches and twenty-five linked actors. The Very Old Blue Dragon kills the
player at tick 35500 on the southeast path. The southwest path ends at
tick 35600 after two Berserker counterattacks. Both match with and without
rendering. North of the landing a glyph reduces current Strength from
45 to 33. The pursuing actor crosses the spent glyph. After restart
at (56,39), Search is interrupted at tick 35650 with 13 HP, matching
CASTLE2. Imported saves above Level 23 remain guarded.
An eastern escape past the Blue Dragon reaches (60,35) with 1 HP.
Reloading at tick 35875 and searching across the year boundary restores
five Constitution and one mana before the interruption message. Both
sessions match CASTLE2 at tick 36125 with 2 HP.
Healing restores the player to 10 HP. The next southward attack misses
the Water Elemental. Its counterattack ends the run at tick 36225 with
-9 HP. The map and messages match CASTLE2 across the restart.
A dragon that loses sight of the player follows its remembered target
at (53,50). This preserves the Berserker counterattack at tick 35650.
A southern detour avoids both attacks. At tick 36000 the year changes,
restoring five Constitution and one mana. The lightning glyph and dart
leave 5 HP. Reloading at (35,43) preserves both the damage and recovery.
The eastern detour reaches (44,35) at tick 36650. After reload, Search
reveals the door at (44,34). Both processes render the concealed door
and follow CASTLE2 through the hallway to (51,28) at tick 37625 with 15 HP.
Immediate healing matches CASTLE2 through the fatal Ice Devil attack
at (30,25) at tick 36625.
Waiting four more moves before healing avoids that death. A second
dragon and the Ice Devil pursue their last known targets.
At (35,18) the cold glyph shares a map record with a cloak. CASTLE2
retains its item link when the glyph fires. The C# save reloads with
the cloak on the ground at tick 36800. All 76 commands match through
the stairs at (18,16) at tick 37400 with 15 HP.
Descending reaches Level 23 at (27,55) at tick 37425 with 15 HP and no mana.
CASTLE2 loads the 102,710-byte save with 23 inactive caches and 15 linked
actors. Going west reaches (16,53) on move 12, where the Ice Devil kills
the player at tick 37725 with -8 HP. After twelve extra moves the player
can begin Search there. The Ice Devil interrupts it at tick 38075 with
-10 HP. Both outcomes match with and without rendering.
Taking ten extra moves instead leaves the character alive at (16,52).
The freeze and interrupted Search match CASTLE2 through tick 38050.
A second C# process reloads the 102,742-byte save with 8 HP.
Moving west from this position attacks the Very Old Green Dragon.
It avoids the blow and the Ice Devil kills the player at tick 38100
with -9 HP. Both live and reloaded sessions match CASTLE2.
On the northern Level 22 branch, a Frost Giant wakes at tick 37050.
After reload at (45,8), the Ice Devil freezes the player to 2 HP. A wake
check precedes the fatal iceball at (47,6), tick 37100, with -6 HP. Both
rendered and headless runs match CASTLE2 on the map and damage.
The western route reaches the stairs with 7 HP and 7 mana at tick 23675.
CASTLE2 loads the Level 13 arrival with thirteen inactive caches and thirteen
linked actors. After stepping south, map, RNG, health and mana match at tick
23725. Moving north instead leaves 1 HP after an Air Elemental attack.
The next northward move matches the original miss text, both counterattacks
and death at tick 23775 with -27 HP, with and without scene rendering.
CASTLE2 selects melee text using the equipped item class from segment 12
at 0x460 + 13 times the subtype. Only an empty slot defaults to class 2.
The southern route matches CASTLE2 through tick 24050 at (40,61) with 8 HP.
At the same month boundary, turning north to attack instead ends at tick
24025 with -3 HP. The lethal counterattack precedes regeneration.
Casting Heal Minor Wounds on arrival spends 1 mana before the Air Elemental
responds. The surviving save reloads at tick 23750 with 9 HP and 6 mana.
Casting after one northward step instead ends at tick 23775 with -19 HP.
Both outcomes match CASTLE2. Other healing tiers use the same dungeon
scheduler but have no active Level 13 comparison yet.
This is a prepared import and does not establish an earned winner.

## Linux x64 preview

The extracted archive built from game revision `773a9a67` passed
`analysis/check_linux_release.py` on Fedora 45 with Firefox 162.0.
The two server processes loaded the packaged runtime with an empty PATH
and an unrelated working directory. Firefox saved and reloaded an original
Episode I character and a Level 18 Episode II character. The latter also
exercised Search, stairs and Ice Devil combat. Both inputs were prepared.
The local archive SHA-256 is
`2183259309799f6abc0651538541aa0d581edd7fa511223cf88cc67c0372bf68`.

## Browser windows

Both episodes have adjustable map height and status width, Arrange All,
a scrollable description pane with up to 29 earlier messages, and inventory
tiling. Narrow screens stack the readouts. Layout choices last until reload.
Episode I shows accessible open containers alongside the bag. Select a pane
to work with its items. Closing a parent leaves open child panes available.
Arrange inventory tiles all visible panes.

## Episode II map targeting

Firefox routes map clicks and cancellations for Haste Monster, Teleport
Away, Clone Monster and Transmogrify Monster through the spell endpoints.
The item form of Clairvoyance uses the item endpoints. The server resolves
the pending spell inside the session lock. Firefox routing tests use
synthetic pending states and intercept requests. Managed tests compare
the spell handlers with the original Level 2 encounters. These checks
do not establish unrestricted targeting on other floors.

With the map focused, use the eight movement directions to aim from the
player tile and Enter to confirm. Aiming costs no game time. Packaged
Firefox produced identical 83,493-byte saves using the keyboard and
mouse to aim Cold Ball at (5,21). Reload preserved 3/11 HP at tick 29226.

With map focus, Escape cancels the pending target. On the Level 26
Cold Ball scroll, packaged Firefox produced identical saves from Escape
and the Cancel target button, both matching the cancellation digest below.

## Browser help

The packaged Firefox check opens local help via F1 in Episode I and the Help
button in Episode II. It checks 109 and 128 topics respectively, searches
inside Phase Door, renders a bestiary bitmap and verifies that historical
ordering text has no interactive ordering controls. The help index replaces
the old WinHelp jumps. The historical instructions describe original features,
including some that still need browser equivalents.

## Historical reports (process IDs and run states below are archival)

The active registered run is now `candidate-126cdcaa-admission2/B/D0`, owned by
3884648/3884677. Candidate126cdcaa passed its full gate in793.077 seconds:
654 included native checks,250 managed groups, public chapters/save/restart,
Firefox ending/reload, temple and clean distribution;171 exclusions unchanged.
Its first admission failed before recorder/server/character creation because
registration listed eight files while the actual HTTP controller requires seven.
That failure is sealed in `candidate-126cdcaa/admission-failure-seal.json`.
Corrected admission uses the actual controller requirements, unchanged source,
assemblies, profile, caps and deadline, with evidence in
`candidate-126cdcaa-admission2/admission-correction-evidence.json` under the
durable root. It has reached a protected area4,level2,14-XP checkpoint at16 HP,
9 MP, with bracers, gauntlets, cloak and helmet. No ending is proven.

The next controller preparation trades only the known unused starting Normal
Dagger while healthy, wielding a Normal Hammer, and able to fund a known native
protection upgrade from its actual sale offer. It preserves recovery funding
priority, unidentified/enchanted gear and unaffordable offers. A copy of the
recorded12-XP save sold that dagger for240 gold and bought a525-gold helmet,
turning508 gold into223 and adding3 protection. Sale and transfer matched native
with0 RNG draws. It returned to town1 at16 HP/9 MP with12 XP; ordinary Firefox
save/reload retained the helmet.351 focused recovery and116 recorder/protocol/
bridge checks pass. Evidence: `~/.local/state/cotw/spare-protection-evidence.json`.
This is a diagnostic copy; the live frozen126cdcaa run remains unchanged.

The frozen cfef748b B/D0 is now terminal: `campaign-blocked`, no winner,
14487 cumulative intents,15 loads,one creation and3730.802 active seconds. Its
best protected state remains area4,level2,19 XP,17/17 HP and9/9 MP. Final up-stair
combat ended in an Ant death. Preserve its original blocker outcome: the report,
journal, manifest and protocol are sealed in
`~/.local/state/cotw/candidate-cfef748b/B/D0/failure-seal.json`.

The terminal reporting bug was an early return after the stair's successful
native comparison: the controller appended the comparison internally but did
not emit the death/classification lines required by the acceptance parser.
A failing regression reproduced that omission. The fix emits the existing
proof once, without rerunning the operation or comparison.349 focused recovery
and116 protocol/recorder/bridge tests pass. Two fresh earned-save stair replays
survived with native comparison; the fatal reporting branch is regression-tested.
Evidence: `~/.local/state/cotw/stair-death-reporting-evidence.json`.

The3f3017d2 full gate is running. Its guarded acceptance starter was stopped
before execution so the known reporting omission is fixed and fully gated
before another attempt. Prior snapshots below are historical. The new candidate
must retain the original profiles, cumulative rules, phase deadline and reserved
cases; no failed attempt is resumed or relabelled.

Latest snapshot: the frozen cfef748b B/D0 remains live (owner acceptance3664686),
with an earned area4,level2,19-XP checkpoint at17/17 HP and9/9 MP. Fresh-server
load verified its recorded save: `~/.local/state/cotw/cfef-19xp-checkpoint-proof.json`.
The latest observed budget is13687/20000 intents and14/40 loads. Completion and
level3 remain unproven. The subsequent paragraphs preserve earlier snapshots.

The newest copied-save fix abandons an early-mine down-stair approach when
threatened at half health. The original descent continued after17->6 HP, spent
all remaining escape mana and ended in a native-matched Ant death. Capturing
the actual living6-HP/8-MP state proved town recovery was still possible there.
The corrected full route switched to town recovery, reached area2 at its200
command diagnostic cap, then returned to town1 at17 HP/7 MP with17 XP and the
upgraded Normal Bracers. Ordinary Firefox download and fresh-process reload
passed. This sortie preserved XP; it did not gain XP.347 focused recovery and
116 protocol/recorder/bridge tests pass. Bound native comparisons, saved inputs,
failed predecessor, selector replay and browser proof are in
`~/.local/state/cotw/wounded-descent-evidence.json`. A full gate is still required
before a separately registered attempt; the live frozen run remains untouched.

A later separate copied-save rehearsal returned from area13 to town7 at28 XP,
then recovered through ordinary Firefox rest controls to18/18 HP and8/8 MP.
Browser download and fresh-process reload passed in
`~/.local/state/cotw/browser28xp-copy-town-recover-reload.log`; save
`area19-browser-escape-j8i05g40/castle1.sav`. This is a diagnostic copy of the
exhausted historical browser lineage, not its continuation or an acceptance pass.

The latest earned early-mine rehearsal returned to town1 with18 XP,20/20 HP and
9/9 MP. Real browser download and fresh-process reload retained that state:
`~/.local/state/cotw/area4-xp18-town-browser-reload.log`; save
`area19-browser-escape-g_3779qt/castle1.sav` under that durable root. Level3 needs
50 XP and remains unproven. Episode I campaign completion remains unproven.

Candidate661c56a7 includes protective equipment purchases, earlier recovery from
multiple creatures, known cached terrain route ranking, banking earned XP, and
level3 training from native depth2. Its focused checks pass371+81 tests. Its
isolated full gate passed in856.614 seconds:654 included native tests,250 managed
groups, public chapters/save/restart, temple, Firefox and clean distribution.
Evidence: `~/.local/state/cotw/validation-661c56a7/verified-gate.json`. The171
exclusions are unchanged. Source and assemblies remained unchanged.

Both acceptance attempts are now terminal failures. Frozen6a927ff7 stopped at
20000 cumulative intents,22 loads,one creation and7092.316 active seconds, with
no ending. Its report/journal/manifest hashes are sealed by
`candidate-661c56a7/prior-attempt-seal.json` under the durable root. After the
verified full gate, a separate B/D0 on661c56a7 started with unchanged profile,
caps and shared deadline. It stopped after996 intents,one load,one creation and
78.751 active seconds as `subprocess-failed`, with no ending. The Giant Red Ant
death matched native state (4 RNG draws); subsequent cached routing attempted to
use the terminal native floor and raised `Invalid Episode I floor for cached
routing`. That extra controller exception is being fixed; neither failure is
resumed or relabelled. The661c56a7 report/journal/manifest hashes are preserved in
`candidate-661c56a7/B/D0/failure-seal.json`.

Candidatecfef748b passed its independently verified full gate in822.604 seconds:
654 included native tests,250 managed groups, public chapters/save/restart,
temple, Firefox and clean distribution. The171 exclusions remain unchanged.
Evidence: `~/.local/state/cotw/validation-cfef748b/verified-gate.json`.

A separate registered B/D0 is running under guarded owner3627315 and acceptance
child3664686. Latest observed public state: area4,level2,17/17 HP,9/9 MP,
314 gold, alive;2434 cumulative intents (2389 commands,42 saves,two reloads,
one creation). This exceeds the prior996-intent failure point. Source and
assemblies are frozen in the isolated validation checkout. Status:
`~/.local/state/cotw/candidate-cfef748b/starter.log`. Do not start a duplicate.
D1-D3 remain gated on the preceding ending and fresh-process proofs. All original
outcomes, counters, profiles, phase deadline and reservations remain.

The main-workspace browser bridge now admits an independently registered fresh
browser run using the existing recorder, in addition to sealed continuations.
It checks the frozen clock and executable identities before recorder creation;
character creation still requires the ordinary browser control. Broken parent
seals cannot fall back to fresh admission. Its12 bridge tests pass; the existing
73 recorder tests also pass. This tooling is separate from the frozen live
cfef748b attempt and has not yet undergone a new full candidate gate or started
a browser acceptance run. The exhausted historical browser lineage remains
terminal and cannot be reset or resumed.
A copied earned checkpoint now demonstrates16->17 XP, safe return to town1 at
17/17 HP and9/9 MP, ordinary Firefox save download and fresh-process reload.
Evidence: `~/.local/state/cotw/progress-checkpoint-town-browser-reload.log`;
`progress-checkpoint-evidence.json` binds the actual recorded saves, selector
replay, controller hash and browser proof. This is a diagnostic copy, not an
acceptance pass. The live candidate remains frozen.

The audit found a controller loss of banked progress: after native-matched death,
the primary area4 checkpoint at16 XP was chosen even when a recorded area2 retreat
checkpoint had17 XP with equal full health and mana. The next candidate prefers
such an earned retreat checkpoint only when level/XP increase without decreasing
level, XP, health or mana. Otherwise it retains the deepest checkpoint. Recorder
verification and cumulative caps remain unchanged.116 protocol/recorder/bridge
checks and265 recovery checks pass. A missed test import from the browser helper
rename was also corrected. The queued14bd056a full gate was cancelled before
execution, with its reason preserved in that validation directory; it did not
start an acceptance attempt. A replacement candidate must pass a fresh full gate.

The next controller fix handles the observed Rusty Bracers (zero effects,
zero protection) occupying the bracer slot while Normal Bracers (+3 protection)
are affordable for105 gold. It retains unknown, nonremovable and useful-effect
gear, and stops before purchase if the old gear cannot be placed in the actual
pack. Village recovery now uses the existing discovered-merchant traversal so
the armor shop is visited as well as the nearest general merchant.

A copy of the earned17-XP save completed the production shopping route, bought
and equipped Normal Bracers, and returned to town1 alive at17/17 HP,9/9 MP and
209 gold. Both equipment transfers matched native with0 RNG draws. Ordinary
Firefox download and fresh-process reload retained the new equipment and XP.
345 focused recovery checks and116 protocol/recorder/bridge checks pass.
Evidence: `~/.local/state/cotw/rusty-bracers-evidence.json` and its bound logs.
The banked-XP selector replay was repeated on the actual recorded saves against
this controller. These are diagnostics, not acceptance passes. This fix needs
its own full candidate gate; the frozen live cfef748b run remains untouched.

Details and durable diagnostic evidence follow in chronological sections.

## Current retreat rehearsal (2026-12-03)

The copied earned area20 retreat has reached recovery town7 alive at39/39 HP,
20/20 MP and420 XP, up from410 XP. The final area8->7 connector passed through
ordinary Firefox movement buttons, followed by save download and fresh-process
browser reload. A normal browser move then returned the character to area8,
with another earned save downloaded. The earlier area20 retreat and isolated
repairs used ordinary browser controls and public commands with native
comparison; this does not claim an uninterrupted full-browser campaign.

Durable evidence under `~/.local/state/cotw/`:

- `retreat-route-z_jywh2b/journal.jsonl` and `castle1.sav`: ordinary browser
  arrival in town7 from the earned area8 checkpoint.
- `town-browser-reload-resume.log`: town reload,420 XP retention and ordinary
  browser departure to area8. Town save:
  `area19-browser-escape-yb6zfd1c/castle1.sav`; resumed progression save:
  `area19-browser-escape-yb6zfd1c/tmpmmxiq9as/castle1.sav`.
- `area12-recovered-retreat.log` and `area8-town-retreat.log`: public/native
  retreat through areas12..8 to town7, preserving intermediate earned saves.
- `area15-browser-mana-rest.log`: ordinary mana-rest control,3->5 mana at39 HP,
  download and fresh-process reload.

Controller changes retain lower-floor checkpoints beside the deepest save;
restrict bag-potion transfers under attack; share escape-position history
through routes, secret search and blocker handling; put low-health recovery
before generic Cold Bolt; restrict retreat spell targets to the next step;
and retain viable townward stair alternatives ranked by creature clearance
when no clear route exists. Planned dungeon retreats now try low-mana rest
when clear of nearby and ranged threats, once per position after interruption,
without delaying arrival at a target. The area2 connector behavior is retained.

The area12 native mana-rest comparison exceeded its previous100-million-
instruction limit. An isolated200-million-instruction reproduction passed
native/managed/public comparison:10->39 HP,0->20 MP,66245 RNG draws. Its full
input is retained at `area20-native-retreat-c3kn4__t/native-request.json`, with
`area12-long-mana-probe.log` and the recovered earned save. Only the native
mana-rest emulator allowance is now200 million; other operations retain their
previous allowance. This does not change gameplay or registered acceptance
command, reload or wall-time budgets. The original limit failure remains in
`area13-mana-retreat.log`.

Focused progression/controller/gate checks pass355 tests; recorder/browser
bridge checks pass81 tests; both native mana-rest regression groups pass.
`git diff --check` passes. The agreed full gate passed on isolated source
`51f506e202f03d5c766956727568a02c7d6388d7` in812.609 seconds:654 included
native tests,250 managed groups, bounded public chapters, prepared public
ending/fresh-process replay, temple, real-browser ending and clean distribution.
The171 native exclusions are unchanged and cover the remainder of the825-test
inventory; this is not evidence for those excluded cases. Source and assemblies
remained unchanged. Evidence is at
`~/.local/state/cotw/validation-51f506e2/verified-gate.json`.

The separate B/D0 acceptance attempt on frozen source51f506e2 stopped as
`campaign-readiness-stop` in area17:3757 intents,5 reloads,673.184 active seconds,
one character and no ending. The256-step hunter exhausted its local loop while
level2 remained below target3. The final observation was20 HP,0 MP; the retained
best area17 checkpoint has20 HP,8 MP and12 XP. D1-D3 remain unstarted.
Its frozen protocol is `~/.local/state/cotw/candidate-51f506e2/frozen-protocol.json`;
its journal, saves and counters are under `candidate-51f506e2/B/D0/` in that
same durable state directory. Profile B, the fixed clock,20000 intents,40 loads,
14400 active seconds, the existing2026-12-05 phase deadline and sequential
B/D0..D3 gates are retained. Previous budget-exhausted attempts remain failures;
this run does not reset or continue them. This candidate remains a failed attempt; it must not be resumed or relabelled
as a passing attempt. Episode I campaign completion, full new-character browser play,
final audit and Episode II remain incomplete.

## Follow-up controller diagnosis and recovery

A copy of the failed51f506e2 run's earned checkpoint reproduced its visible
area17 stall: the hunter repeated over100 iterations without a command after an
interrupted mana rest. Fallback reachability included creatures already excluded
by training and omitted its hazard clearance. The shared helper now receives the
same filtered targets and clearance; blocked training requests recovery, including
at full health. The failed acceptance report, journal and manifest hashes were
reverified in `candidate-51f506e2/B/D0/failure-seal.json`.

The next rehearsal died passing a Gruesome Troll after exhausting mana. Recovery
now starts when a failed fight loses all damage at low health. Planned retreat
moves that increase distance from nearby melee creatures can proceed before an
automatic escape spell, excluding closed-door steps and known ranged threats.
The key move (14,14)->(15,13) preserved the last mana, matched native/managed/public
state (0 RNG draws), and passed ordinary browser movement, download and fresh-
process reload. See `area17-step-away-native.log` and `area17-browser-step-away.log`.

The continued area16 route then died under Bandit fire (native match,9 draws)
after a90-step floor-item detour. Retreats now use carried recovery items without
searching for floor items; progression preparation retains the existing search.
A regression confirms that carried mana items still work in this mode. The
bounded retreat subsequently reached town7 with20/20 HP,9/9 MP and17 XP, retaining
the12->17 XP gained during training. Browser download, fresh-process reload and
ordinary departure back to area8 passed in `town17xp-browser-reload-resume.log`.
The town save is `area19-browser-escape-63q0926l/castle1.sav`; the resumed save is
`area19-browser-escape-63q0926l/tmpi6c814c5/castle1.sav`.

All paths above are under `~/.local/state/cotw/`. Other current journals are
`area16-no-loot-detour-probe.log`, `area13-no-item-detour-continue.log`,
`retreat-no-item-detour-tests-green.log`, and `no-item-detour-recording-tests.log`.
Focused checks pass363 tests and81 recorder/browser tests. The next step is a
new isolated full gate before another separate acceptance registration. The full
gate recorded above applies to51f506e2, not these later changes. An independent
area6 earlier-training probe did not reach level3 before its bounded recovery;
no training-schedule or profile amendment has been adopted from that probe.

The isolated agreed full gate on `6a927ff7c068747a79ee6ad5b5406afdb4a35ab0`
passed in807.286 seconds:654 included native tests,250 managed groups, bounded
public chapters, public ending/save replay, temple, real-browser ending/reload
and clean distribution. The171 exclusions are unchanged. Source and assemblies
remained unchanged; the verifier checked the complete825-test inventory.
Evidence: `~/.local/state/cotw/validation-6a927ff7/verified-gate.json`.

A separate registered B/D0 attempt is now active on frozen6a927ff7, under
`~/.local/state/cotw/candidate-6a927ff7/`. It retains the same B profile, clock,
20000-intent/40-load/14400-active-second limits and existing2026-12-05 phase
deadline. One character has been created. No ending is verified yet; D1-D3
remain gated. The prior51f506e2 failed report still matches its failure seal.
This is a distinct attempt, not a continuation, reset or replacement.

## Verified source and validation scope

Clean isolated source `fd9f0acf95371a3a9b9535cecc31f983d728fe40` passes
canonical `--suite all`: 1151.546/1800s, total 1200.629s. Both native shards
completed without failures or unexpected skips; public HTTP, persistence, temple
and clean-distribution phases pass. Source and assemblies were unchanged. The
source-bound report is archived outside the repo under
`/home/robin/.local/state/cotw/validation-reports/fd9f0acf95371a3a9b9535cecc31f983d728fe40.json`.
The later commits change acceptance documentation and browser control text only.

Owned world/player expiry and fast/slow timed lists share recovered Teleport and
delayed recovery callbacks, retaining original RNG, healing arithmetic, poison
removal, queue compaction and paint invalidation. Episode II's narrower timed-list
contract and unowned-caller guards remain. No generality-count promotion follows
from this caller packet; supplied producer reachability remains separately scoped.

Prepared player/slow/fast Teleport callbacks survive disk save and fresh-process
load, execute ordinary HTTP Wait with native/managed/public parity, and survive
another save/restart after consumption. These checks are included in this canonical
run. Original10b0:2e8c clears the world-queue parameter low bit except for type144;
world105/25 restores as105/24. Its separate alias control is not executed or counted
as restored Teleport. No runtime save artifact is committed.

The first delayed-recovery canonical93df65b6 was red on three stale native tests
that expected recovered scheduled healing to refuse. Their exact inputs remain
native positives; unowned Review History remains the strict rollback control.
Both the failed report and corrected green report are retained by source commit.

Real Firefox160 prepared-ending verification also passes: file picker -> visible
Use -> page15 -> Done -> downloaded50816-byte save -> A Total Winner. A fresh
application process loads that download through the browser and preserves player,
inventory, current effect/story fields and16 inactive-floor payloads. The optional
[repeatable browser check](analysis/check_browser_ending.py) takes5.059s; it is
component evidence and does not complete a new-character browser campaign.

Native category11 default kinds0/24..127 follow the recovered common prelude/
return through direct and queued movement callers.22/23 remain guarded. The
prepared differential matrix does not establish supplied-producer reachability.

## Campaign acceptance boundary

The frozen v3 A/D0 case failed at its original40/40 cumulative loads without an
ending:5927 intents,1932.002 active seconds, one character. Its failed phases,
native comparisons and explicit postmortem report seal remain recorded in
[the protocol](analysis/recovery/episode-1-acceptance-v3.json). No automatic retry,
seed/profile rotation, cap extension or counter reset is authorized. Historical
ending proofs do not clear this failed case or prove a full new-character browser
campaign. The v3 higher-difficulty cases remain unexecuted.

[The proposed B sequence](analysis/recovery/episode-1-next-campaign-proposal.md)
was approved and B/D0 ran once; its failure stopped the sequence. The frozen
clean-start reservation was not replayed.

Approved B/D0 was executed once on de8e5b64: the controller stopped at area2
with critical health and no route to an up stair. Result `campaign-blocked`,
346 intents, one reload, no ending. B/D1–D3 remain unexecuted under the approved
stop-on-failure rule. The journal, report and approved protocol are retained at
`/home/robin/.local/state/cotw/readiness-v3-terminal-death/B/D0/`.

The separately registered same-profile training-route attempt on `a34e7dee`
ended `budget-exceeded` after 14,400 active seconds, 8,794 intents and 28
reloads. Its deepest checkpoint was area 3, level 1, with 9 experience; no
ending or fresh-process ending proof was produced. Its retained report is
`/home/robin/.local/state/cotw/acceptance-training-replan/B/D0/final-report.json`,
SHA-256 `78c4ae81aa56c54c53317e939c35a204b63b9200bf5fa8d454de372d9c2d420a`.
The result is a failed acceptance attempt, not evidence of a native gameplay
mismatch. B/D1–D3 remain unexecuted and the consumed reservation was not replayed.

## Remaining completion boundaries

Native1038:04a4 inherited0330 nonmovement repeat ownership, unowned1050:0714
modal/callback continuations, remaining070a callers/producers and physical
10b0:2776 partial-I/O restoration remain specific ledger gaps. Preserve their
guards. Level7 activation remains an unobserved hypothesis; do not fabricate it.

Episode I still needs the required completed campaigns, full new-character browser
campaign and final admission/runtime-fixture audit. Episode II retains captured
runtime paths and follows Episode I completion. No full-port completion is claimed.

[Archived status](INTEGRATION_STATUS_ARCHIVE.md) preserves prior snapshots;
[the decision log](analysis/recovery/decision-log.md) records exact packet evidence.

## Empty-slot protection follow-up

The active frozen6a927ff7 B/D0 attempt remains unchanged. At the latest check it
had9596 command intents,9 reloads and one character, with no ending report;
its protected deepest checkpoint remained area17,level2,20 HP,9 MP,12 XP.
Repeated town recovery has not yet demonstrated sustained training progress.

A separate copy of the earned17-XP town save exposed an overlooked affordable
upgrade. Recovery shopping considered body armor but ignored protection effects
on equipment for empty slots. The controller now considers known, noncursed
protective equipment for empty preferred slots, choosing stronger protection
then lower price. It retains occupied equipment and existing recovery purchases.
The actual town stock supplied normal bracers for105 gold: native/managed/public
equip comparison matched with0 RNG draws, defense increased14->17, and433 gold
remained. This is a verified equipment improvement, not a campaign victory or
proof that training is now sufficient.

Focused recovery checks pass330 tests. The production shopping rehearsal and
native comparison are recorded in `~/.local/state/cotw/town17xp-protection-shop.log`,
with the earned upgraded save at `area20-native-retreat-69ll1h1q/helmet.sav`
(the diagnostic filename predates selection of the cheaper bracers).
`town-protection-browser-reload.log` verifies real browser download, fresh-process
reload, retained bracers and ordinary southward movement. The downloaded save is
`area19-browser-escape-n5odrl4t/castle1.sav`. The first northward movement probe
was blocked by town terrain; the successful southward move changed(6,10)->(6,11).
A new full gate is required before registering any acceptance on this change;
all previous attempts, counters, exclusions and reservations remain intact.

The follow-up change is committed as `aea3ed2c`. Its isolated full gate is running
under `~/.local/state/cotw/validation-aea3ed2c/` (runner PID3312925). The default
phase passed in75.54 seconds within its120-second budget, with unchanged source
and assemblies. Remaining native, managed, public, Firefox and distribution
checks must pass and be verified before any new acceptance registration.

Two separate bounded earlier-training sorties with the upgraded earned save
returned to town7 at17 XP without a kill. Area8 was already clear; area9 supplied
a Goblin Fighter. Three sampled melee actions matched native/managed/public
state (4,5,6 RNG draws respectively), including hits, misses and damage.
`area9-native-melee-probe.log`, `upgraded-earlier-training-route.log` and
`earlier-training-second-sortie.log` retain the evidence and durable save paths.
No earlier-training schedule change was adopted. The remaining blocker is
sustained combat/XP progression; a protection purchase alone does not resolve it.
The frozen6a927ff7 acceptance was still active, most recently alive in area13
with20 HP and2 MP; no terminal report existed at that check.

## Multiple-creature training retreat

The full gate onaea3ed2c passed and was independently verified in872.287 seconds:
654 included native tests,250 managed groups, public chapters/save/restart,
temple, Firefox and clean distribution. The171 exclusions remain unchanged.
Evidence: `~/.local/state/cotw/validation-aea3ed2c/verified-gate.json`.
This does not cover the subsequent multiple-threat controller change below.

A separate earlier-floor route experiment reached a Skeleton at1 HP but died
attacking it from11/20 HP when a Giant Red Ant also closed. The original game
matched that death (8 RNG draws). The controller's isolated-wounded-target
exception correctly did not apply; its ordinary half-health retreat threshold
was insufficient for multiple creatures. Training now requests recovery at or
below three-quarter health when more than one creature is nearby, retaining the
single-creature threshold and isolated1-HP exception. No secret-route preference
or earlier-training schedule amendment was adopted.

The earned pre-action save is retained at
`~/.local/state/cotw/area20-native-retreat-r6bdcj8q/before-two-attacker-turn.sav`.
Production rehearsal chose northeast movement rather than the fatal westward
attack:11->5 HP, position(11,25)->(12,24), native/managed/public match with2 RNG
draws. It subsequently returned to town1 alive with20 HP,5 MP and10 XP.
Evidence: `area3-first-recovery-move-native.log` and
`area3-production-multiple-threat-recovery.log` under the same durable root.
Ordinary Firefox movement, download and fresh-process reload passed in
`area3-browser-two-attacker-retreat.log`; downloaded save:
`area19-browser-escape-_1p8c6z8/castle1.sav`.
Focused recovery tests pass332 cases. This establishes survival, not XP progress.
The frozen6a927ff7 acceptance is still separate and unchanged; no new acceptance
may use this change before its own full gate and registration.

## Productive early-mine rehearsal and next controller work

Commit719226ba is undergoing a separate full gate in
`~/.local/state/cotw/validation-719226ba/` (runner3375201, verifier3375202).
Its default phase passed in74.346 seconds; remaining checks are still active.
The older frozen6a927ff7 acceptance is still active with its original counters,
profile and caps. No replacement acceptance has been registered.

Separate earned-save diagnostics now demonstrate an early-mine XP path:

- Resupply after the survived two-creature encounter equipped protective leather
  boots and a wool cloak, leaving135 gold. The subsequent area3 hunt killed a
  weak creature, gained10->11 XP and returned to town1 at20 HP,8 MP. Browser
  download and fresh-process reload passed in `area3-xp11-town-browser-reload.log`.
- An area4 training probe and continuation gained10->16 XP. Continuing to engage
  the last Giant Red Ant depleted the retreat reserve and later died in area3;
  the native game matched that death. The earned pre-fight checkpoint preserves
  area4 at20 HP,4 MP,16 XP. This is not a completed training target or acceptance.
- Retiring immediately from that checkpoint through the default area4 stair
  (25,42) also died in the area3 creature corridor, matching native behavior.
  An isolated controller-only choice of the other actual up-stair (8,10) returned
  to town1 alive at20 HP,4 MP,16 XP. The alternate branch is a diagnostic, not a
  production stair-selection amendment. `area4-alternate16xp-retreat.log` records
  the complete bounded route, including native stair comparisons.
- Browser download and fresh-process reload retained the16-XP town checkpoint:
  `area4-xp16-town-browser-reload.log`; save
  `area19-browser-escape-9egdpdfh/castle1.sav` under the durable root.

`~/.local/state/cotw/early-training-recovery-evidence.json` seals the relevant
earned input and output save hashes and raw save HP/MP/XP summaries. Logs are
`area3-resupply-retry-training.log`, `area3-resupplied-hunt-continue.log`,
`area4-level3-training-probe.log`, `area4-productive-training-continue.log`,
`area4-bank-earned16xp-retreat.log` and `area4-alternate16xp-retreat.log`.
Diagnostic legs retain their200-command bounds and failed outcomes; they are
not fresh or resumed acceptance cases and do not change acceptance budgets.

Next: replace the demonstrated straight-line cached-floor stair ranking with
an evidence-backed route/hazard ranking, using existing native cached-map data.
Rehearse the same earned16-XP retreat through the resulting production policy.
Then test banking XP before another risky fight exhausts retreat mana, and prove
an earlier level3 training milestone before adopting a training schedule change.
Only after the resulting candidate's full gate and registration may it start a
fresh acceptance; preserve the active and prior attempts, phase deadline,
sequential gates, exclusions and reserved cases. Episode I ending and campaign
completion remain unproven; Episode II remains deferred.

## Cached terrain route ranking

The agreed full gate on719226ba passed in856.693 seconds, with654 included
native tests,250 managed groups, public/Firefox/save/distribution checks and
unchanged171 exclusions. Evidence:
`~/.local/state/cotw/validation-719226ba/verified-gate.json`.

The new controller reads the native cached terrain plane (including the optional
world-effect queue prefix), finds known routes from cached entrances to townward
exits, and uses those distances instead of straight-line estimates where the
cache supplies evidence. Secret doors and unsupported event edges remain
unproven. If every townward choice needs exploration, the existing estimate and
search fallback remains available. Cached objects are not classified as creature
hazards by this change. All three townward stair-selection callers use the same
route costs; native gameplay and saved cache contents are unchanged.

The earned16-XP case's preferred landing(13,17) has no known terrain route to
area3's up-stair(38,19); the alternate landing(27,38) has a46-step known route.
Production now selects area4's stair(8,10) without a forced stair coordinate.
The bounded rehearsal returned to town1 at20 HP,4 MP,16 XP, with native stair
comparisons. Evidence: `area4-cached-route16xp-retreat.log`; output save:
`area20-native-retreat-re3g2iqg/retreated.sav` under `~/.local/state/cotw/`.
Browser download/fresh-process reload passed in
`area4-cached16xp-browser-reload.log`; downloaded save:
`area19-browser-escape-cb63dvti/castle1.sav`.
Focused progression/recovery checks pass369 tests; recorder/bridge checks pass81.
This change needs its own full gate before a campaign candidate uses it.

An isolated additional policy probe stopped the area4 hunt after gaining13->16 XP
and safely recovering to20 HP with4/9 MP, before starting another fight. With
cached route ranking it returned to town retaining16 XP. Evidence:
`area4-bank-xp-before-next-fight.log`, earned output
`area20-native-retreat-ptcrees5/town-recovery.sav`. Banking policy and an earlier
training schedule have not yet been adopted. The frozen6a927ff7 acceptance
remains active: one character,13808 intents and13 reloads at the last counter
check, without a terminal report. It has not been changed or restarted.

## Bank earned training progress before another fight

Training now remembers the starting XP for its current hunt. When XP has
increased, health has safely recovered to maximum, mana is at or below half,
and no nearby/ranged threat remains, it requests the existing town recovery
route before selecting another target. This does not alter spell costs, native
combat, training-loop limits or campaign acceptance caps. The first-iteration,
no-XP, higher-mana, injured and threatened cases retain their prior behavior.
A controller integration test executes the actual hunter through the first
movement and verifies the recovery return only in the qualifying case.

Production rehearsal from the earned area4 save at13 XP,15 HP,4 MP killed the
nearby Skeleton, recovered health, and requested recovery at16 XP,20 HP,4 MP.
Cached terrain ranking selected the alternate up-stair and reached town1 alive.
Evidence: `~/.local/state/cotw/area4-production-bank-xp.log`; earned output:
`area20-native-retreat-ja607iu_/town-recovery.sav`.
Browser download/fresh-process reload passed in `area4-banked16xp-browser-reload.log`;
its downloaded save is `area19-browser-escape-eh2zp2i9/castle1.sav`.
Focused progression/recovery checks pass371 tests; the previous recorder/bridge
81-test pass also covers the cached route change. Cached event/trap tiles are
excluded from known route costs; exploration remains the fallback when required.

A further separate earned-save sortie has reached18 XP and returned from area4
into area3 alive. Its town arrival is not yet verified. The bounded legs and
checkpoints are recorded in `area4-second-banked-sortie.log`,
`area4-second-sortie-continue.log` and `area4-second-sortie-retreat-continue.log`.
The two earlier legs reached their200-command diagnostic limits and preserve
those outcomes; they are not acceptance cases. No earlier training target has
been adopted and no new acceptance has started. The next campaign candidate
still requires a full gate on its final source. Frozen6a927ff7 remains active
under its original profile, deadline and budgets, without any alteration.

## Earlier training candidate

The second earned-save sortie has now returned to town1 alive with18 XP,
20/20 HP and9/9 MP. Its final bounded retreat is recorded in
`area4-second-sortie-retreat-continue.log`, with earned output
`area20-native-retreat-55778g_6/retreated.sav`. Browser download and fresh-process
reload passed in `area4-xp18-town-browser-reload.log`; downloaded save:
`area19-browser-escape-g_3779qt/castle1.sav`. Native metadata and the recovered
threshold formula place this character's next level at50 XP; level3 remains
unproven.

The plan is revised in light of the two productive safe early-mine returns:
the candidate now requests level3 training from native depth2, rather than
waiting until native depth7. Depth0/1 retain target2; later targets, explicit
minimums, native metadata depth selection, the256-iteration hunter limit and
safe-target-exhaustion descent rule remain unchanged. This is a controller
scheduling heuristic, not a new native restriction or a claimed completed
milestone. The normal production call (without a diagnostic required-level
override) reproduced the13->16 XP hunt and safe town return in
`area4-early-schedule-production-rehearsal.log`, output
`area20-native-retreat-hvezd40g/town-recovery.sav`.

The acceptance procedure description now records the earlier target, XP banking,
multiple-creature recovery, cached-route ranking and empty-slot protection
policies accurately. Attributes, sex, fixed clock, starting/preferred spells,
acceptance command/reload/time caps, phase deadline and sequential campaign
cases are unchanged. Focused progression/recovery checks pass371 tests;
recorder/bridge checks pass81. A full gate on the final candidate source must
pass before registration and any fresh acceptance. The previous frozen attempt
continues unchanged; its protected best remains area17,level2,12 XP.

The final661c56a7 gate completed and was independently verified in856.614 seconds.
`candidate-661c56a7/starter.log` still shows the single guarded starter waiting
for the previous acceptance parent3235336; it has not created a replacement
character or frozen a new protocol yet. Preserve the old attempt's terminal
outcome and do not start a duplicate.

## Historical browser budget audit (2026-12-03)

The old `browser-recovery-b79/interruption-report.json` describes a preserved
journal prefix, not the final extent of browser play. A subsequent authorized
checkpoint amendment and further recorded play remain in the live journal.
Read-only auditing reproduced the prefix's7033 intents,7 loads and8324.021 active
seconds, then counted the complete closed execution intervals and intents:
10788 cumulative intents,17 loads,14403.629 active seconds and one creation.
The original limits remain20000 intents,40 loads and14400 active seconds.
No ending views or winner messages were recorded. The lineage cannot resume
within its exhausted time cap. No counters, reports or journals were rewritten.
Audit and hashes: `~/.local/state/cotw/browser-recovery-b79/budget-audit-20261203.json`.
The last recorded save retains area13,level2,18 HP,2 MP,28 XP, SHA-256
`9093d838ce32189403ceb20cfdd990c7d8c4e254c1dca556980c8cb6234a3c38`.
A future browser campaign needs a separate registration and new character;
do not treat importing this save as a fresh new-character campaign.

A separate copy of that last save was rehearsed on the frozen661c56a7 source.
The first200-command diagnostic leg reached area10 alive at3 HP,1 MP; its earned
checkpoint was continued in another bounded diagnostic leg. Native movement,
spell, rest and carried-item comparisons passed through retreat to town7 at
17 HP,0 MP,28 XP. The original browser recorder was not attached or resumed.
Evidence: `browser28xp-copied-retreat.log`, `browser28xp-copy-retreat-continue.log`;
earned output `area20-native-retreat-0vj04mkc/retreated.sav` under the durable root.
Ordinary browser health/mana rest recovered18/18 HP and8/8 MP; download and a
fresh-process reload preserved28 XP in `browser28xp-copy-town-recover-reload.log`,
with downloaded save `area19-browser-escape-j8i05g40/castle1.sav`.
These checks establish this copied save's recovery and persistence, not universal
save compatibility, a budget extension, campaign completion or a new acceptance.

## Terminal routing correction after661c56a7

The shared stair-recovery wrapper now stops on death or an unexpected area at
entry, after its first approach fails, and after failed blocker combat, before
requesting another scene, search command or cached route. The cached-data
validator remains strict. The real public fatal response still reports area3
while carrying the Giant Red Ant death reason; the native terminal area isFFFF.
Tests cover both forms, unexpected area transitions and fatal blocker combat.
Replaying the actual recorded pre-/post-fatal public responses through the
corrected wrapper returns without further scene/cache requests or game commands.
Evidence: `~/.local/state/cotw/terminal-retreat-observed-response-replay.json`.
Focused progression/recovery checks pass375 tests and recorder/bridge checks
pass81; the final real-public-state regression module also passes74 tests.

A diagnostic restoration of the older half-health area2 threshold died from
7/11 HP under four rat attacks, matching native state (10 RNG draws). That
policy change was discarded; the earlier multiple-threat recovery remains.
An isolated-target ranking experiment returned alive but earned no XP and was
not adopted. Its subsequent200-command sortie limit is retained. Evidence:
`area2-preserved-threshold-rehearsal.log`, `area2-isolated-target-rehearsal.log`
and `area2-isolated-second-sortie.log` under the durable root.

The failed case's earned cave checkpoint (area3,level1,6 XP,11 HP,5 MP) was
separately replayed through the production descent caller after the routing fix.
It collected reachable gear/coins and returned to town1 alive at11 HP,5 MP,6 XP
with355 gold. This is equipment/currency recovery, not XP or campaign completion.
Evidence: `case661-area3-descend-rehearsal.log`; earned town save:
`area20-native-retreat-i2qw5q22/town-recovery.sav`.
Village stock inspection found no available healing spell book in that state;
no book-buying policy was added. `case661-area3-item-inventory.log` found no
stronger weapon or healing book among that checkpoint's ordinary floor piles.
These copied-save probes do not alter the failed attempt or its budgets.

The terminal-routing correction is committed ascfef748b. Its isolated default
gate passed in66.595 seconds within120 seconds; the agreed full gate remains
active. The prepared starter3627315 binds the exact sealed661c56a7 subprocess
failure and the observed-response replay's controller hash, rather than admitting
an arbitrary unclassified failure. No failed attempt is resumed or relabelled.
All four difficulties retain the existing B profile, caps, shared phase deadline
and predecessor ending/fresh-process gates.


### Occupied early road connector retreat

Candidate126cdcaa-admission2 ended at20,000 intents,16 loads and5628.59034371376
active seconds, without an ending. Its earned checkpoint reached30 XP,level2,
16 HP and9 MP. Candidate11e65b9a passed the full gate in850.1943814754486
seconds, then independently ended campaign-blocked after763 intents,zero loads
and78.46567940711975 seconds. Its original report and journal are sealed;
no attempt was resumed or relabelled.

The first blocker reproduced from recorded save016507-561decf3b66e9485: at
area2's town connector24,39 with4 HP and5 MP, a Kobold occupied the only
walkable neighboring tile. The controller refused to fight the healthy blocker
and stopped, despite an affordable Phase Door. The focused correction permits
one existing, natively compared Phase Door per occupied connector position,
then replans the ordinary retreat. No spell, RNG or game rule changed.
The corrected copy reached town1 at11 HP and4 MP; XP remained3. Native
Phase Door matched with2 RNG draws; the health rest matched with0. A fresh
Firefox process loaded the earned town save and retained those values.
Evidence and hashes: ~/.local/state/cotw/area2-occupied-connector-evidence.json.

A separate ordinary Run rehearsal moved32 town tiles in one input, with
matching native state and declared drawing behavior. No Run policy was added:
route callers currently assume one-tile movement and need safe replanning
before using it. Neither diagnostic is an acceptance pass.


### Training-route isolation rehearsal

The30-XP earned area4 checkpoint still returned to town without XP gain under
the current controller. Route inspection found its chosen4-HP Rat required66
steps through other creatures, whereas an isolated10-HP target had a19-step
route. Target routes had only excluded ineligible creatures; other eligible
creatures could close along the route and force repeated emergency retreats.

A separate diagnostic maintained the existing two-tile exclusion around every
non-target creature, recomputing it per target. It gained30->33 XP and banked
that gain at full16 HP and4 MP. The200-command diagnostic cap interrupted the
retreat, preserving limit.sav; separate supported copied-save rehearsals then
returned to town, recovered through the existing town/shop flow, and restored
16 HP and9 MP. This is diagnostic evidence, not an accepted continuation or
budget reset. The original30-XP acceptance remains exhausted and unchanged.

The production correction only extends target-route exclusion to other eligible
creatures. Lowest-health ordering, poison exclusions, target locking, existing
blocker fallback, original rules and frozen acceptance budgets are unchanged.
The regression fails on the old controller and checks both another eligible
creature and the existing excluded creature;507 focused tests pass. Actual
controller replay also banked33 XP; its separate log retains the bounded
retreat outcome. Evidence is in ~/.local/state/cotw/isolated-training-* and
isolated33-*; fresh browser reload evidence is isolated33-browser-reload.json.
No new acceptance is admitted until its own full gate passes.


### Ordinary Run for safe town departures

The isolated-route candidate b85a2bc9 passed its full gate in832.1119699478149
seconds. Its separate registered starter waits for c953a9ac's terminal outcome.
The latter remains active and has earned9 XP in area3, with a protected11 HP
and5 MP checkpoint; these are separate outcomes and no limits were reset.

Ordinary Run was rehearsed from the recovered33-XP town save. Replanning after
each actual Run reached the mine connector in11 commands rather than39 single
steps, retaining16 HP,9 MP and33 XP. Three whole Run actions matched original
state, messages and declared drawing behavior, each with0 RNG draws. The actual
production helper reproduced that result. Logs: ~/.local/state/cotw/
ordinary-run-town-departure-rehearsal.log and ordinary-run-actual-departure-rehearsal.log.

Only town1 mine departure callers use the helper. It permits Run after five
straight planned steps only at full health, without poison or any creatures
on the town map; it compares every Run and replans from the returned position.
Wounded, poisoned or actorful maps retain ordinary single steps. A Run that
makes no progress is tried once per position before falling back. Tests cover
overshooting the planned waypoint, no progress, all three fallback guards,
and retaining death checks after recovery shopping before connector entry.

To keep space for durable acceptance journals, a clean closed validation
checkout06fc now sparsely omits its tracked evidence directory. The original
bytes remain in shared Git tree dcfccc5ea9a7dc7791821e25b6e012170290718b; the
restore command and clean/no-live-process/no-frozen-binding checks are recorded
in ~/.local/state/cotw/closed-06fc-sparse-checkout.json. Active checkouts, saves
and outcomes were not altered; free space increased from about0.5 to2.5 GiB.


The ordinary Firefox uppercase-K control also ran32 town tiles, matched the
original with0 RNG draws, saved through the page button and passed a fresh
Firefox/server reload at33 XP,16 HP and9 MP. The first two diagnostic scripts
had stripped paint-host metadata by reading raw snapshots; their scroll replay
refusals are retained. Using the existing wrapped snapshots fixed the harness;
no runtime or comparison guard changed.509 focused tests pass. Evidence and
all log hashes: ~/.local/state/cotw/town-run-evidence.json.


### Finish an isolated early pursuer before resuming navigation

The combined controller's13-XP rehearsal spent its200-command diagnostic cap
without gaining XP. Capturing the first damaging movement localized a westward
step at36,17: a Kobold hit20->17 HP, matching original gameplay with2 RNG
draws. The controller kept walking while the creature followed and struck.

Reusing the existing compared adjacent-attack loop cleared the Kobold and
reached area4 at15 XP; the bounded rehearsal then reached18 XP at full20 HP
and5 MP. Production now permits this only for ordinary early-floor movement
when unpoisoned and above half health, with one eligible creature within four
tiles whose native maximum HP is at most half the player's maximum. Eligibility
is rechecked each attack. Planned retreat, training target choice and later
floors retain their existing behavior. Each inserted attack is natively compared.

The narrowed production replay and exploratory replay produced byte-identical
18-XP ending saves. Supported copied-save recovery phases returned to town
and full20 HP/7 MP, followed by browser Save and a fresh browser/server reload.
511 focused tests pass. All capped diagnostics and failed capture attempts are
retained in ~/.local/state/cotw/early-adjacent-evidence.json. This is rehearsal
evidence; the live accepted candidate remains unchanged and has banked21 XP.


### Restore training progress and forest emergency escape

The df4e062c independent B/D0 attempt stopped at3 XP after256 training
iterations: isolated-route selection rejected every target while ordinary
reachability still reported a route. It ended campaign-readiness-stop with
1074 recorded intents, no reloads and116.722548 seconds; its outcome remains
sealed. Training now prefers isolated routes, then tries ordinary routes when
none exist, retaining poison and recovered-creature exclusions.

An earned-save rehearsal exposed the next failure: forest retreat died with
5 MP unused. Emergency Phase Door had explicitly excluded the forest and used
a later health threshold than multiple-creature retreat. The existing compared
spell now applies there, at half health against one creature or three-quarter
health against several. Native escape comparisons passed. The corrected copied
save gained3->8 XP and returned to town with11 HP/5 MP and no poison; browser
Save and fresh Firefox/server reload retained that state. All515 focused tests
pass. Evidence, negative rehearsals and save hashes are durable in
~/.local/state/cotw/training-fallback-forest-evidence.json. This is rehearsal,
not an accepted campaign win. Game rules, saves, profiles and budgets unchanged.


### Allow the cave blocker approach to reach its creature

Candidate b63959ac passed the full agreed gate in787.719 seconds, including
654 native checks and250 managed groups, public save/browser and clean publish.
Its independent B/D0 then ended subprocess-failed after4292 intents,3 reloads
and646.245643 active seconds. It remained alive at full16 HP/8 MP in area2,
with a12-XP area4 earned checkpoint. This terminal outcome and all prior
results are sealed; D1-D3 remain unstarted.

The cave-entry loop allowed only12 blocker-resolution iterations although
fight_route_blocker makes one ordinary approach step per call. The final
12 recorded commands were successful walking steps, ending at26,27 before
the controller asserted that29,3 had been reached. The loop now uses the
existing512-iteration navigation bound; death exits and campaign caps remain.
A25-step blocker regression fails on the old controller and passes now,
including immediate stop on death. All517 focused tests pass.

Copied-save native replay matched all12 recorded approach inputs and positions
with zero RNG draws each and continued through ordinary cave entry. The
blocked layout itself did not recur on reload, so that replay is not claimed
as a direct reproduction of the assertion. A separate supported12-XP copy
gained15 XP and returned safely to town at16 HP/3 MP; its next sortie later
died by a Large Snake, matching the original. Negative results are retained.
Evidence: ~/.local/state/cotw/cave-entry-evidence.json. No fresh candidate is
admitted until another full agreed gate passes.


### Buy stronger known normal weapons without downgrading equipped gear

An earned15-XP town copy had656 coins and an identified Normal Hammer1d4.
Ordinary village inspection found an identified Normal Quarter Staff1d5 for
630. The old recovery shop ignored this upgrade and could also replace any
non-Hammer, including a stronger Short Sword, with a Hammer. Both behaviors
are captured by a failing controller regression before this correction.

Recovery shopping now compares only identified normal weapons with one native
damage effect, buying strictly greater expected damage when full-health and
unpoisoned after existing recovery-item purchasing. Unidentified, magical,
cursed and irremovable equipped weapons are retained. Existing armor swapping
now accepts an explicit equipment slot and serves weapons too, retaining its
full-pack/free-hand fallback and restoration behavior. All521 focused tests pass.

Production bought the Quarter Staff through ordinary purchase commands and
native-compared equipment transfers, gained15->18 XP, and returned to town
at16 HP/4 MP within337 gameplay commands. Its ending save is byte-identical
to the prototype. Browser Save and fresh Firefox/server reload retained18 XP,
the equipped Staff and the previous Hammer in the bag. The following sortie
reached its600-command diagnostic cap alive in the forest; no ending is claimed.
Evidence: ~/.local/state/cotw/known-weapon-production-evidence.json.

The independently registered295a034d attempt remains on its original source,
profile and budgets; it has separately banked19 XP. Its outcome must remain intact.
This correction requires its own full gate before any new admission.


### Preserve a known weapon upgrade when choosing an earned recovery save

The295a034d B/D0 attempt ended budget-exceeded at20000 recorded intents,
12 reloads and5454.953788 active seconds, with34 XP earned and no ending.
Its sealed terminal outcome remains unchanged. The65488af9 weapon controller
passed the full gate in850.200551 seconds and began a separate B/D0 attempt.
It bought the Quarter Staff but, after a native-matched death, selected the
older Hammer checkpoint despite an earned Staff retreat save at equal level,
XP, health and mana. The live attempt remains unchanged.

Checkpoint metadata now records the same conservative known normal weapon
damage score used for shopping. Recovery selection may retain a strictly
stronger known normal weapon at equal character progress; level, XP, health
and mana must all remain nondecreasing. Missing/unknown scores retain the
existing preference, and no native save bytes or game rules change.

The old selector fails the new regression; all523 focused tests pass now.
On private copies of the actual recorded saves, production checkpoint metadata
recorded Hammer5 and Staff6, selected the Staff, and restored it through the
browser. Ordinary movement buttons returned to town with native command and
scene-component comparisons. Browser Save and a fresh Firefox/server load
retained12 XP,16 HP/8 MP, the Staff and the previous Hammer in the bag.
Evidence: ~/.local/state/cotw/weapon-checkpoint-evidence.json. This is a
checkpoint-recovery rehearsal, not a campaign ending or extra XP award.
The correction needs its own full gate before any new admission.


## 2026-12-04: earned parchment quest and second-town progression

A private copy of the recorded Staff checkpoint (area4, level2,23XP,16HP/7MP)
reached area5 after11 gameplay commands and area6 after67. Choosing the shorter
reachable early down stair and allowing level2 at native depths2..3 avoided
repeated level3 training on the same early floors. The character collected the
parchment, returned it, completed the burned-town story and reached Town7 at
command427; the450-command diagnostic ended alive at16HP/8MP with23XP.
The production replay produced byte-identical final native save bytes. Native
movement, stair and story comparisons stayed enabled. This changes controller
scheduling only; explicit minimum levels and later depth targets remain.

At Town7 ordinary browser movement matched native commands plus presentation
composition; browser Save and a fresh server/Firefox load retained the Staff,
old Hammer,23XP and full health/mana. The first diagnostic attempted artifact
Save during a story modal; that409 was correct game behavior. The corrected
probe respects modal state and writes results before optional save capture.
All negative and capped diagnostics remain in durable storage. This is earned
quest progression on a copied save, not a registered campaign ending. The
previous actual acceptance run remains untouched; a new source requires the
full agreed gate and a separate registration after its terminal outcome.
Evidence: ~/.local/state/cotw/early-descent-production-evidence.json.


## 2026-12-04: bounded training recovery after the second-town campaign stop

The registered69f1de50 B/D0 attempt is terminal: campaign-readiness-stop,
11,683 recorded intents,9 reloads and one creation, with35XP earned. Its
256-step hunt ended at14/16HP and0/8MP after interrupted health rests.
All previous outcomes, reservations and budgets remain unchanged.

The controller retains that256-step limit. At its boundary it now requests
the existing town retreat when training began and mana is at most half or
XP increased, including XP earned on the last action. A healthy, full-mana
hunt without progress still stops; story-only loops retain their guard.
No native gameplay, save bytes, training targets or spell choices change.
The regression fails on the old controller;514 focused tests pass.

A private copied-save diagnostic exercising the boundary gained41 to58XP
and level3, then returned alive toTown7 at25HP/8MP. Native comparisons stayed
enabled. The diagnostic uses a private level4 preparation target solely to
exercise the boundary; that target is not adopted. This is not acceptance.
Evidence and the earned save: ~/.local/state/cotw/training-yield-recovery-evidence.json.
Final-source replay and the full gate are required before fresh admission.


## 2026-12-04: isolated adjacent combat during later dungeon navigation

The existing pre-move attack loop was limited to mine areas3..6. During cave
walking it could step away from an isolated, eligible small creature instead
of finishing it. The same bounded loop now also covers dungeon areas10..20.
It still requires more than half health, no poison, one creature within four
tiles and creature maximum HP at most half the player's. Existing training
targets and townward retreat remain excluded; no native game rules change.

A copied, actual earned Hammer checkpoint returned toTown7 at44XP without
gaining XP under the previous policy. The narrower correction matched the
prototype native save bytes. The production replay, with the existing spell
choice and depth targets, reached level3 and53XP, then returned alive at
19HP/11MP. Its added adjacent attacks matched the original. Ordinary browser
movement, Save and a fresh server/Firefox load retained53XP, the Hammer,
equipment, bag and spells. The new integration regression fails on the old
controller; all516 focused tests pass. Evidence is retained in
~/.local/state/cotw/late-adjacent-production-evidence.json.

The registered8c8dbe54 attempt continues from its separate immutable checkout;
this correction needs the full gate and a fresh independent admission. The
private level4/ColdBolt preparation milestone is separate from this patch and
is not a registered campaign victory.


## 2026-12-04: critical-health final-floor movement defers optional bolts

Optional HugeOgre and Hrungnir bolts could return from the move controller
before its existing PhaseDoor/recovery checks. At5/33HP,6MP the captured
earned character fired at an Ogre and died to Hrungnir's boulder. Those two
optional bolt branches now require more than half health; healthy offense
keeps its existing behavior. No game damage, creatures or saves are edited.

The same native save now executes PhaseDoor for the recorded movement intent
and survives at5HP/5MP. The old explicit bolt still reproduces the native
death. Both short actions matched native/managed/public state; the longer
rehearsal escaped and recovered33HP before a separate fatal Intelligence
drain from a PaleWraith. That later failure is retained and remains open.
The regression fails on the previous controller; all518 focused tests pass.
Evidence: ~/.local/state/cotw/critical-bolt-priority-evidence.json.

The precedingad5dd4df isolated-adjacent change passed its agreed full gate in
867.457663 seconds:654 selected native checks,250 managed groups and the
public/browser/save/clean-publish checks. This additional correction requires
its own combined full gate before a new campaign admission. The8c8dbe54
registered attempt and its actual journal counters remain unchanged.


## 2026-12-04: incomplete final-floor refresh returns to town

The bounded Level19 recovery loop could finish with only3/15 mana, then
re-enter Level20 because any positive mana was treated as a refresh. The
controller now returns to the existing town services and continuation when
local recovery remains incomplete. A completed local refresh keeps its
existing return path. A failed town retreat does not resume descent.

The regression exercises the actual final-floor function: interrupted recovery,
a fully restored local return, and a town route that fails to reach town.
It fails on the preceding source; all520 focused tests pass after the fix.
Game rules, save data and acceptance budgets are unchanged.

A supported earned Level19 save with191XP,33HP and4MP returned to Town7
with196XP,33HP and10MP in461 native-compared gameplay commands across
two diagnostic segments. Ordinary browser movement, Save and a fresh-process
browser reload of that earned town checkpoint passed, retaining inventory,
equipment and spells. The full retreat itself was driven by the production
HTTP controller, not browser clicks. Evidence is retained in
~/.local/state/cotw/final-floor-town-recovery-evidence.json.

The new full-source final-floor rehearsal and continuation from that earned
town save are still running. This change requires its own full gate before
campaign admission. The8c90c84d registered attempt continues independently
from its immutable source; no Episode I campaign winner is claimed.


## 2026-12-04: allow survivable poison to expire during town rest

The recovery controller refused health/mana rest whenever poison remained and
no carried cure or affordable NeutralizePoison spell was available. On the
earned production53XP town save this prevented ordinary recovery. One native
health-rest command instead heals19 to21HP and clears the remaining poison.
The final-source controller and ordinary browser R key both reproduce that
native result. Browser movement, Save and fresh-process reload retain the
cured state, inventory, equipment, spells and53XP.

The controller now permits that rest in an existing recovery town only when
current HP exceeds the upper bound of all remaining poison damage in both
timed queues. The bound assumes no regeneration or resistance, includes
wrapped zero durations, and retains the existing malformed-record check.
Carried cures and affordable cure spells retain priority. The existing
outside-town and potentially lethal-poison refusal remains in place.
All524 focused tests pass, including the old-source failing town regression,
both queues, exact lethal boundary, wrapped duration and invalid records.

The unchanged production HealMinorWounds/Shield/PhaseDoor character then
advanced from53XP Town7 to55XP area17 alive in450 diagnostic commands.
Its subsequent native-compared continuation reached Level20, then died to a
HugeOgre after choosing melee at14/21HP. That next encounter remains open;
no offensive-spell fallback or training-target experiment is adopted here.
Durable evidence is under ~/.local/state/cotw/town-poison-rest-*.log and
~/.local/state/cotw/town-poison-rest-production53-browser-proof.json.

The preceding05c66fc0 source passed its full gate in875.7871685028076 seconds:
654 selected native checks,250 managed groups and public/browser/save/clean
publish checks. This additional controller correction needs its own combined
gate before campaign admission. The registered8c90c84d attempt remains
independent and its outcomes and budgets are preserved.

### Episode II occupied decorations

Repeating the native 1038:22ee placement for templates 12 and 17 on
their own occupied cells changed map index 1 to 2 and allocated another
record, leaving the previous one behind. The C# port intentionally reuses
the validated index and handle to preserve links. It writes the decoration
word at offset 4 in both the map and save heap. Subsequent allocation IDs
can therefore differ. ReplayRandomSpecialRoomDecoration checks the original
empty placement and repeats it with separate map and heap copies, link
sentinels, unchanged allocation cursor and the same random draw. This
isolates the refusal seen on the fresh Level 3 descent. The original
system-clock run did not record a reproducible seed.

### Level 5 terrain and creature reload

The system-clock Firefox download in analysis/fixtures/shade-render5.sav.gz
had reached Level 5 at tick 3101 with 3 HP, but the renderer rejected the
visible creature on terrain 4 at (29,28). The original loader verifies
all 26 actor links. The landing check verifies the terrain and mirrored
icon 313 in both drawing passes. The packaged Firefox check loads that
same download and checks the success message and painted canvas. This
covers a restart from the saved descent, with no campaign completion credit.

### Fresh Level 6 descent before the Level 5 cache fix

From shade-render5.sav.gz, two south moves and Down reach Level 6.
The packaged Firefox download at tick 3176, column 18 row 2, retained
3/11 HP and 5/5 mana across process restart. Its SHA-256 was
`68ab95f71e0adf3874ab034a5e082b32fa4b0b16079ee19363b744c067877e3f`.
This continues a saved character across builds.

The fresh Level 6 generator now applies the existing safe differences for
occupied stairs and blocked room edges. Keep the resident linked, place
the follower on connected floor, and reuse a verified passage on another
edge when the original retry cannot terminate. No extra random draw is
taken for that fallback. The scheduler defers active species 96 before its
deadline and synchronizes inactive species 23 after its wake check when due.
The original loader validates all actor links on five fixed-clock layouts
in check_shade_landing.py. The two terrain cases also check draws against
native 1088:03e0. These checks do not certify every actor turn.

A diagnostic sweep of 1993-08-07 14:22:00–59 UTC from the same Level 5
download produced 57 saved arrivals and three Slime deaths (03, 22, 25).
The sweep is separate from campaign and acceptance evidence.

### Level 6 southeast movement

The saved Firefox landing in analysis/fixtures/shade-turn6.sav.gz reaches
(21,5) at tick 3251 after three southeast moves. The first turn needs the
Sneak Thief's adjacent theft roll. On the third turn species 10 has cleared
the remembered row but retained column 40. The original moves it east.
The native comparison restores the C# roster order and RNG from the stream,
applies the original landing painter's seen flags and checks the map, RNG,
health, messages and time after each action. Firefox also checks the three
moves and a fresh-process reload. This covers one route on the sixth floor.

### Level 9 slowing glyph and trapdoor

Two east moves from the active Level 9 application save hit a slowing
glyph and fall to Level 10 at tick 2125. The older southeast then northeast
case arrives at tick 2101. The extra time matters for inactive thieves.
With the clock at 2026-12-14 21:02:05 UTC, CASTLE2 advances the distant
thief's deadline from 2121 to 2125. At second 43 the original draws a
white background, stair icon 4 and actor icon 363 at (38,5). The four
trapdoor cases in check_episode_two_staff_restart.py compare map and draw
hashes and fresh-process persistence. A diagnostic sweep over all 60
seconds of that minute and 32 movement paths completed without HTTP
refusals. The sweep checks availability, not native parity for every path.

### Level 6 room encounters

The native replay now covers eight moves from shade-turn6.sav.gz to
(24,5) at tick 3376. Species 14 reaches (19,3) and clears its target row
while retaining column 19, just as species 10 retained column 40. The
fresh sixth floor accepts that state for creatures using ordinary pursuit.
The published Firefox movement check saves and reloads after move eight.

Separate native comparisons cover attacks on the Manticore and Sneak
Thief, a hit followed by the purse message, and two interrupted Searches.
The second Search ends at tick 3476 with a fatal Manticore bite and -3 HP.
An attack that ends the game or advances its deadline to the current
tick completes that turn. The death branch is diagnostic only.

### Level 6 south door

From the same Firefox landing, southeast and seven south moves reach
(19,10) at tick 3401 with 3 HP. Opening the door costs an extra 25 ticks.
Firefox downloaded this position and reopened it in a fresh process.
Continuing south is fatal at tick 3426 in CASTLE2. Attacking diagonally
from (19,9) instead misses and leaves the player at -1 HP on the same
tick. The fresh Level 6 melee path now recognizes the existing Carrion
Creeper attack record. Turning east at (19,9) exposes an actor on terrain
10 at (21,9). The scene check requests the final frame on surviving routes.
These are landing regressions. The character has yet to reach Level 7.

### Level 6 eastern encounters and west passage

The 23-move west passage replay crosses the scorpion's poison attack,
leaves the room through (18,15) and reaches (9,14) at tick 3801 with
2 HP. The stair symbol there has no corresponding Level 6 connection.
The native descriptor at 0x3e7a points down to Level 7 at (30,25) and
(33,20). The replay stops before attempting to descend.

From (22,10) the northeast and east attacks exercise the Giant Scorpion
and Walking Corpse. C# accepts their single-attack records on the fresh
sixth floor. Both branches and the west passage match the original
turns in check_shade_landing.py. No campaign completion is claimed.

### Level 6 poisoned melee and unexplored floor

The scorpion poison queue and a one-day dungeon event are both pending
at tick 3551. A melee miss against the Carrion Creeper at (23,13) ends
at tick 3601 with zero HP. The native turn ends after the counterattack,
before either queue advances. Fresh Level 6 melee now uses the same
dungeon day handler as movement and advances the actors first.

On two surviving branches at tick 3576, CASTLE2's 1088:03e0 painter
renders the pursuing creature at (20,12) or (20,13) over unexplored
terrain 46 with flags 32. It fills the backing with brush 0x9000 and
mirrors icon 317 without symbol 33. Both final frame checks verify those
operations. These branches exercise the same Level 6 save as the west
passage and do not establish a route to Level 7.

### Fresh healing potion and pursuit on Levels 4 and 5

From fresh-shade3.sav.gz, go north, descend and pick up the potion on the
arrival stair. The browser selects the carried item by handle. The original
comparison opens the bag and calls the item-use routine at segment 10
offset 0x1538 with slot 15. Both start with the same saved actor order
and random state. The potion heals before creatures act for 100 ticks.

* Southeast then south leaves 7 HP. Drinking here ends at tick 3151
  with a lethal Manticore bite after its claws hit twice.
* Southwest then three south moves reach the down stair at 7 HP.
  Drinking here ends at tick 3201 with 6 HP and a purse message.
* Take the War Hammer into the free hand on that stair and descend
  before drinking. The Sneak Thief sharing the Level 5 arrival stair
  hits four times. The character finishes at tick 3226 with 3 HP.

The two surviving cases compare the saved generator with CASTLE2 and
reload in fresh processes. The Level 5 restart also checks the free hand.
These test-clock routes use the public API after the Firefox Level 3 save.

### Leaving a shared Level 5 stair

The fresh thief follower now runs its own turn when the player steps off
the arrival stair. In shade-render5 the first south move previously saved
random bytes 23e9d15f. CASTLE2 saves 0878114d, then 42375bef after
the second south move. The corrected route matches both maps and random
states. This changes the five generated Level 6 restart saves. Existing
Firefox downloads remain separate replay inputs.

Carrying the potion instead of drinking it on the Level 5 arrival stair
allows north, northeast twice, northwest and eight north moves to (57,39).
Species 10 reaches (40,7), clears its target row and retains column 40.
The native comparison covers all twelve moves through tick 3426 at 2 HP.
A public API diagnostic descended to Level 6 at (51,3) with the potion.
A Giant Trapdoor Spider blocked the passage south at (53,12).

### Spider passage and healing on Level 6

The north route from the Level 5 save now includes a public descent and
restart at (51,3), tick 3451. Two southeast moves and nine south commands
reach the Giant Trapdoor Spider and attack it twice. The second attack
previously refused the spider's 0x0187 flags. Both engines now return the
miss, bite and fatal −1 HP at tick 3776.

A separate branch uses the carried healing potion immediately at (51,3).
The pending dungeon event falls outside the 100 ticks spent drinking.
CASTLE2 and C# both report healing followed by two Goblin hits, ending
with 6 HP at tick 3551. The test compares the saved random bytes and map,
then reopens the save in another process with the potion consumed and the
War Hammer still in the free hand. Neither route establishes Level 7.

### Passing the spider and descending to Levels 7 and 8

The fixed-clock route from the Level 3 Firefox save regenerates the exact
Level 6 input in analysis/fixtures/shade-north6.sav.gz. Drink on arrival,
approach the spider, retreat and circle it in the room. The passage leads
to (53,23) with 8 HP. CASTLE2 confirms all four moves through the glyph
and door to (51,25). The spent glyph loses its empty map object so the
next actor can reuse that index. The character retains 4 HP.

The API comparison reaches Level 7 at (18,3), then Level 8 at (55,10)
with 1 HP. CASTLE2 loads both saves. Separate C# processes reproduce
the state and scene. The Level 7 room generator now also checks other
sides for an existing passage when the original would retry a blocked
edge indefinitely. It cannot carve through occupied cells. This extends
the documented safe difference. A sweep of all 60 seconds of 14:22 UTC
on 1993-08-07 from the corridor save produced 56 reloadable arrivals and
four deaths (seconds 17, 25, 44, 52). The sweep tests availability and
persistence, without claiming native parity for all generated scenes.

Firefox 162 on the self-contained Linux build used the Level 6 input
and browser controls with the system clock. It downloaded Level 7 at
(19,59), tick 4651 with 4 HP. The download reopened in Firefox in a new
process and loaded in CASTLE2 with 38 linked actors. Its SHA-256 is
cab96e47728cd5e81b6598619c56eb33f8be25419131c0bcb5c9ab7c2660e749.
This is a browser segment from a diagnostic save. The full fresh
campaign remains open.

### Episode II Level 7 secret door

The system-clock Firefox download in `analysis/fixtures/shade-search7.sav.gz`
starts at (19,59) on tick 4651. Distant actor activity interrupted C# Search
after 50 ticks. CASTLE2 runs all 600 ticks and reveals the eastern door.
Level 7 now checks nearby creatures and ranged damage for interruption.
The native comparison covers Search and stepping east, including map, RNG,
messages, health and time. Firefox 162 on the self-contained Linux build
saved and reopened (20,59) at tick 5301 with 5/11 HP. This is a checkpoint
replay, separate from the required full browser campaign.

### Episode II trapdoor and Sneak Thief

The supplemental published Level 9 check on 52473116 failed after two east
moves at 2026-12-15T01:24:57Z. Replaying that instant reproduced the exact
HTTP 409 and RNG 89e2b739. The glyph slows the player before the trapdoor
generates Level 10. The adjacent thief wakes and takes a turn while the
old scheduler only supported a clock update for that actor on this floor.

`check_episode_two_staff_restart.py` now checks the CASTLE2 messages, map,
position (35,27), 3 HP, tick 2125, RNG and thief record after painting
(excluding relocated handles), then reopens the save in a fresh process.
The regression uses the recorded clock in Release. Distribution still uses
the system clock.

### Episode II Level 7 corridor and Level 8 restart

From the Firefox Level 7 secret-door save, walking straight east leads to
a Bandit. CASTLE2 and C# now agree on the failed attack, lethal reply,
position, map and tick 5976. Searching six times in the cleared passage
instead allows natural recovery to 11 HP. The diagonal passage leads to
the stairs at (25,43) on tick 10276.

Firefox 162 on the Linux x64 package saved Level 8 at (24,22) and initially
failed to render it on reload. The saved map contains terrain 10 and 46,
actors on terrain 4 and a decorated cell of type 140. The repaired renderer
matches the 1,420 native operations grouped by coordinate, preserving order
within each cell. Independent actor cells repaint in a different order.
The recorded save now reloads, saves and reloads again. A second system-clock
descent reached (27,50) at tick 10301 with 11/11 HP and reopened in a new
process. These runs start from checkpoints and cover part of the campaign.

### Episode II Level 8 door and Giant Bat

The Level 8 Firefox corridor download now supports the ten moves
`3333455555` through the eastern door. CASTLE2 repaints a mirrored creature
on terrain 98 twice. The Giant Bat handler at 1078:19bb checks its active
flag before calling the default handler at 1078:1142. A bat awakened by that
handler cannot take the earlier flee branch in the same turn. A distant
creature blocked by terrain 7 and 89 takes the vertical detour first.
The native replay compares positions, health, clock, map, messages and
surviving RNG at each step. Firefox shows the lethal Manticore bite at
(29,28), tick 10576. This route ends before the stairs.

A separate system-clock descent timed out waiting for Save. The exact
landing was not logged. A diagnostic at 2026-12-15T02:36:34Z encountered
a lethal Young Blue Dragon on arrival. Nearby seconds 37 and 38 exposed
unsupported species 65 and 22 turns. The browser check now reports the
visible state and message when saving is disabled.

### Episode II southern stairs to Level 9

From the Level 7 corridor, the fixed-clock descents at 2026-12-15T02:36:37Z
and :38Z previously refused the Slime turn and an active species 22 actor
whose deadline was still in the future. Both now complete. CASTLE2 loads
both saves, and the south step from (53,61) matches the original after
restoring the saved RNG and actor order. Native save loading selects play
mode 1 while the fresh C# route retains mode 0. The original stair dispatch
from the Level 7 save generated different layouts, so native generation
parity on this route remains open.

The Level 9 arrival handles a remembered target with its row cleared and
an overdue species 22 turn. Two Firefox saves originally failed to redraw
on reload. Their 1,465 and 1,414 drawing operations now match CASTLE2 in
order, including terrain 61 and 140. The Linux x64 Firefox 162 check reopens
both saves and separately takes the southern stairs from the Level 8
checkpoint. A system-clock run reached (41,17) at tick 10351 with 11 HP.
The original loaded that download with 55 actors. This covers the stair
transition and restart only.

### Level 11 room connection safety fix

Published sample 7 of 12 at commit 9e20aa4e failed during generation.
The healed Level 10 save reproduces the failure at 2026-12-15T21:18:06Z.
The north edge of the room at (41,39) is blocked. The original retry
algorithm has no empty candidate on that side. The managed fallback
previously refused the layout, although a passage runs along row 49.

When the existing corridor and passage checks fail on a fresh Level 11,
the generator can join two floor cells across a single empty tile with
no object. It uses the original target roll and normal door selection.
This intentional departure from the nonterminating retry preserves the
existing refusal when no safe connection exists. The fixed-clock test
checks the resulting map, scene and fresh-process reload. This layout
has no native completion claim.

### Level 11 landing and death rendering

Two Level 11 scenes refused by the published renderer now match the original
1088:03e0 painter on the same managed states. At 2026-12-15T03:21:56Z a
Large Snake kills the player on arrival. An actor on unexplored stairs at
(37,4) needs a white backing and stair symbol before its icon. At
2026-12-15T02:53:08Z the surviving landing exposes terrain 33 at (54,16).
The regression checks all 1,391 and 1,374 operations respectively, and
reloads the surviving save. All 60 Release layouts in the 02:53 UTC minute
rendered, including ten deaths.

The supplemental published check is now in
`analysis/check_episode_two_live_eleven.py`. Pass the healed Level 10
`depth-18276.sav` to run 12 system-clock samples. The script checks the
scene for every arrival, reloads survivors and exits unsuccessfully if
any sample fails. These samples can repeat layouts and are separate from
the agreed gate.

### Fresh Level 9 movement after restart

Three Firefox downloads refused the first move at tick 10376 while the
active species 22 actor at (52,3) was due at 10386. The fresh Level 9
scheduler now leaves that actor alone until its turn. The southern stair
test compares a south step on both recorded layouts (4,47) and (1,55)
with CASTLE2 after aligning saved RNG and roster order. Both retain 11 HP
and match position, tick, messages, map and RNG. The third Firefox download
(`shade-dragon9.sav.gz`) starts at (41,17). After southwest and three
west steps, a Young Blue Dragon occupies (36,18). The next west input
attacks it from (37,18). CASTLE2 and Release agree on the failed attack,
lash and trample, leaving the character at -1 HP at tick 10501. The
southern stair test compares all five turns including the final map.
This is a lethal branch, so further descent requires another route.

### Level 9 southern corridor

On the (1,55) Firefox download, species 77 pursuing a remembered target
takes the vertical alternative to (27,32) on turn three. Species 22 waits
when its deadline equals tick 10551. The southern stair regression now
compares two CASTLE2 branches from this save. Going straight leads to two
Brown Bear exchanges and death at tick 10801. Taking two southeast steps
from (14,58) avoids the bear. All 27 turns through (28,59) match the map,
messages, position, health, clock and saved random state.

Firefox 162 repeated the surviving branch on the self-contained Linux
build and reloaded its download at tick 11026 with 11 HP and 5 mana.
CASTLE2 loaded the same save with 59 actors (SHA-256
`c77fd8aceb174dcbebc5214f3b3f5ee0331a52e823445d87db6bdc0098cd807d`).
This is a checkpoint replay. The descent to Level 10 remains open for
this character. Separate repeated Search probes still refused to draw
some fatal Brown Bear encounters near the starting stairs.

### Level 9 Manticore passage and fatal scenes

The tile9 replay now checks 66 turns from (1,55). Three northeast steps
on the eastern approach get through the doorway before the Manticore.
Its bite leaves 9 HP. Firefox 162 saved at (28,59), restarted and continued
to (33,52) at tick 12001 with 10 HP. CASTLE2 loaded the second download
with 59 actors (SHA-256
`9a3f26b91d0b04e833968d6d8de472e1b81d53c5e75629a66e8dde76c38f802e`).
Continuing west into the next room led to a fatal Dust Elemental attack.

On the slower approach, the Manticore blocks the doorway. The north input
now resolves melee and death at tick 11676. The Level 9 death renderer
retains the terrain rules used before death. CASTLE2's painter on the same
managed states matched all 1,445 Manticore and 1,421 Brown Bear operations.
The latter follows five Searches from (1,55). Both fatal routes compare
native turns and the final scene digest.

A separate Firefox system-clock descent from south8 landed at (24,44)
(SHA-256 `a29d3f430a84b89fd9cdc9ca2c1b35c6e75bf2251a0e41e8e288fb828199e7d8`).
East then down on the fixed-clock server refused species 10 at (43,5)
during the Level 10 transition. This remains a separate diagnostic.

### Level 10 from the eastern stair

The (24,44) Firefox landing is preserved as `shade-stairs9.sav.gz`.
The fixed-clock east and down route previously refused a cleared target
row with column 40, then a Slime occupying the landing and an overdue
species 22 turn. The player now arrives at (27,28) at tick 10401 with
8 HP after the Slime hit. CASTLE2 loaded both saves with 60 and 73 actors.
The native painter on the managed arrival state matched all 1,551 draws,
including an actor on terrain 98 at (50,37). The regression checks the
same scene after restarting. Firefox 162 also reopened this save.

Separately, Firefox on the self-contained Linux x64 build took the east
step and descended on the system clock from the recorded Level 9 download.
It reached (38,12) at tick 10401 with 11 HP and 5 mana. The downloaded
save reopened in a fresh process, and CASTLE2 loaded it with 68 actors
(SHA-256 `90f7c205b6a73ba3529301b5237952964df73fcf956f7c0f4ebd73cf9a376b2c`).
This checks a browser segment. Native generation and complete turn parity
for the descent remain open.

### Level 10 Huge Ogre and statue

The system-clock Firefox download at (38,12) is preserved as
`shade-ogre10.sav.gz`. The Huge Ogre shares the stair and strikes during
Search. Three Searches now end at -1 HP at tick 10551. Moving northwest
instead previously refused a future species 22 deadline. Matching the
original also required correcting remembered pursuit for species 48 and
77. After three northwest and six west steps the Animated Bronze Statue
leaves the character at 7 HP. Another west input misses and the statue
kills the character at tick 10676. Both branches compare CASTLE2 turns
with saved RNG and actor order restored, including maps, messages and
surviving RNG. Neither route reaches Level 11.

On the separate fixed-clock Slime landing, south refuses an inactive
species 0 turn at (48,18). CASTLE2 allows that step to (27,29) and
reports a Giant Trapdoor Spider miss.

### Level 10 movement after the Slime landing

On moving south, CASTLE2 advances the inactive thief and Cave Bear clocks
to 10426. The spider misses. A second south input attacks the Tunnel Wight
and ends in death at 10476. Northeast instead passes a Giant Bat and enters
an empty room tile with flags 0x2e. Six northeast and three north inputs
end in death against a Shadow at 10676. Both branches now replay against
CASTLE2 from the fixed-clock save with the saved RNG and roster order.

Turning west after the first north step survives. The 13 inputs
`2222221777777` matched CASTLE2 through (27,21) at tick 10726. Firefox
162 on the Linux x64 package followed that route from the Slime save,
downloaded and reopened it with 7 HP and 5 mana. CASTLE2 loaded the
download with 73 actors (SHA-256
`9a14ab9ef3894fe20295b53e77f657c8389f56ff41bd94f6e7e402715c9eaa81`).
The next west input still refuses melee against a Huge Lizard. Other
diagnostic branches refused Search on the occupied Slime stair and an
early turn west beside the bat. Level 11 remains open for this character.

### Level 10 Huge Lizard and regeneration

The Firefox download at (27,21) is now `shade-lizard10.sav.gz`. Two west
inputs match CASTLE2. The first leaves 2 HP at tick 10776. On the second
the Lizard dodges, and a Giant Bat kills the player at exactly 0 HP at
tick 10826. Previously the melee calendar restored one HP before the bat
attack, allowing a subsequent Wild Dog attack to replace the death reason.
Fresh Level 10 melee now schedules the actors before regeneration.

The southwest route `67777777` from the same download now dispatches the
Smirking Sneak Thief through its own handler on fresh Level 10. CASTLE2
and Release agree through the thief hit at 3 HP and the fatal Rat-Man hit
at -4 HP. A separate `67777716` detour reaches (20,22) at 8 HP. West
from there now resolves the Rat-Man encounter. CASTLE2 and Release agree
through all nine inputs. The Rat-Man avoids the attack and misses, the
Giant Bat bites and the Smirking Sneak Thief hits twice, killing the
character at -1 HP at tick 11001. The regression includes the map,
messages and surviving RNG from the recorded Firefox save.

### Level 10 southern Search

From the fixed-clock Slime landing, four southeast, four south, four
southwest, five south and three southeast steps reach (30,48) at 4 HP.
The scene at tick 10601 now draws the mirrored actor on terrain 3 at
(48,36). All 1,571 operations match CASTLE2's painter on the managed state.
A blocked Manticore clears its remembered target row. Distant movement
alone no longer interrupts fresh Level 10 Search. The first Search lasts
100 ticks until the Bandit is adjacent. The next ends at tick 11051 with
0 HP. The regression compares the 22 turns against CASTLE2 with saved
random state and roster order aligned. The secret door remains undiscovered.

An earlier southeast turn exposes a separate refusal at (30,44).
CASTLE2 steps onto terrain 1 with flags 0x37 and retains the map link.

### Level 10 eastern doorway

The marked tile at (30,44) now permits passage with its empty type 20
object intact. The 22-turn marker regression checks the eight bytes
before, during and after crossing and compares the route with CASTLE2.

On a separate eastern path, species 105 uses the vertical alternative
when pursuing its remembered target. Both 36-input replays match CASTLE2
through the doorway at (32,52) and the final attack against either the
Giant Red Ant or the Hill Giant. Both end at -4 HP at tick 11376.

Firefox 162 on the self-contained Linux x64 build followed the shared
35 inputs from the Slime landing. The download reopened at (32,52) at
tick 11326 with 4 HP and 5 mana. CASTLE2 loaded it with 73 actors
(SHA-256 `d29efa367ed988bc72fbefa97e18482aa9e9aea4da5ae1ff54dd1875ecb4b1c6`).
A separate Release detour reached (29,51) but a Hill Giant killed the
character on the stair. No descent to Level 11 was earned.

### Fresh Episode II reaches Level 11 from the Slime checkpoint

The 51 moves in `--check-shade-stair11` reach (29,51) at tick 11726
with 5 HP. At tick 11476 species 129 tries vertical alternatives first
when pursuing its remembered target. The descent advances the overdue
clock of an inactive thief outside wake range.

On a full Level 11 table the port uses the Level 12 placement rule.
A generated actor can share an unseen item-only tile without replacing
the pile or drawing a new random position. This is a safety choice.
Fixed-clock tests cover both ordinary and full tables, native loading
and fresh-process restart. Generation equivalence remains open.

Firefox 162 on the self-contained Linux x64 build saved and restarted
on the stairs, descended and restarted at (4,55), tick 11751, 5 HP and
5 mana. CASTLE2 loaded the 79-actor download with SHA-256
`88ec8b1036e953fa4ab8d90e34e9222c115623559b2c4166c85414c6bdf8ef61`.
A separate Firefox download at (21,29) exposed a mirrored actor on
terrain 98. The repaired build opens and resaves that fixture. Its
native drawing trace has 28 unresolved bitmap calls and differs from
the managed frame. The regression pins the managed overlay only.

Other clock samples still expose follower placement on full tables,
species 65 scheduling and scene refusals. This checkpoint segment
does not establish a complete fresh browser campaign.

### Level 11 crowded arrivals and Slime attack

From the Firefox stairs download
`dbacbf149ccae5ccc39fa83d5190300b889684d53b6d6076326dc6a90e3b4067`,
the Release server rendered all 60 seconds of 1993-08-07T14:22 UTC.
All 55 survivors matched map, position, attributes, HP, mana, clock and
draw operations after a fresh-process save reload. Seconds 12, 15, 31,
40 and 52 produced deaths with reasons and refused saves. This is a
clock sweep from a checkpoint, outside campaign acceptance.

On fresh Level 11 descents with a follower, the port reserves one
object slot during creature and trap placement. A generated creature
may share a ground pile earlier, and a new trap requiring the last
slot is skipped. This deliberate difference keeps the incoming actor
and existing objects intact when no pile is reachable from the stairs.
Seconds 16 and 28 check the follower record in slot 255 and a native
save load. Second 28 also exercises terrain 10. Second 33 exercises
the adjacent Slime attack, acid message and restart at 2 HP.
The original loader accepts these saves. Native generation, attack
and drawing parity for these arrivals remain unverified.

### Two branches from the Firefox Level 11 download

`shade-live11.sav.gz` holds the unmodified (4,55) download. CASTLE2
1088:03e0 marks the actor at (4,52) seen. The four north inputs now
match the original through the Hill Giant miss, hit and fatal boulder
at tick 11901 (-6 HP). The six inputs 433433 instead reach (10,57)
with 5 HP at the same tick. Both regressions compare each map, message,
position, HP and clock, plus surviving random states.

When all map slots are in use, a wandering actor sharing a pile may
need repeated draws before finding a destination. Native 1078:36ab
drew 18 times from (58,9) at tick 11901. The fresh Level 11 retry
limit is 32 failed allocations for species 10, 98 and 126 to bound
work if every available destination needs another slot. This limit
is a port safeguard.

Firefox 162 repeated the eastern branch on the Linux x64 package and
reopened its download. CASTLE2 loaded 79 actors from save SHA-256
`2f6dd225220a42a646db80ff64cdfc4a45ebf80828ddaef051cfb95142e57987`.
The stair graphic at (10,57) has no descriptor connection. The two
recorded Level 12 links are at (59,46) and (26,25).

### Eastern Level 11 allocation stall and Giant Red Ant

The (10,57) Firefox download is stored as `shade-wolf11.sav.gz`.
After loading it in CASTLE2 and moving northeast, the original turn
exhausted 30 million emulated instructions. A separate bounded trace
at 1078:3c69 recorded 202 visits in 500,000 instructions with the same
last 100 stack samples at (37,40). Slot 106 holds species 105 and a
trap. All 255 slots are occupied. The original loader succeeds, but
there is no completed native turn to compare after this point.

The port advances the blocked actor's deadline and keeps the shared
trap and actor together. The regression checks both links. The player
can move to (11,56), exchange misses with the Giant Red Ant and save
at tick 11976. CASTLE2 loaded 79 actors from SHA-256
`3edce08761f214c3b0254f945d3a8bc167099b74080dd53ae9cf87d84d99e7da`.
Fresh Level 11 melee now uses the existing monthly creature health
callback. After restart, another attack crosses tick 12000 and ends
at -2 HP at 12026, as in uninterrupted C# play. A separate detour
reaches (26,59) before a lethal White Wolf bite at (27,59).

### Eastern Level 11 passage and connected descent

Firefox 162 on the Linux x64 package at e36982f3 followed
`2423333544572366226577223843423333333333332361632333333333321121`
from the (10,57) download. The player survived the wolf corridor and
restarted at (49,53), 2 HP, tick 13501. The download is preserved as
`shade-passage11.sav.gz` (SHA-256
`28d4c95042eccf656b94781b700be885b50963030a3c4a52c113147213d1c23d`).

The next two moves match CASTLE2 through the acid spray and the full
table retries. At tick 13576 native roster entries for species 1 and
35 coincide on the trap at (49,18). The port retains separate actors.
The later map and random states diverge. The comparison stops at the
last matching turn. Fresh Level 11 ordinary random movement now retries
blocked allocation up to 32 times for all species using that branch.
This changes earlier routes, including the wolf passage. The browser
segments below start from recorded checkpoints.

An intermediate build reached (41,38) on Level 12 at tick 13976 with
5 mana. The revised package followed 811122222334424 from (49,53)
and reopened the stairs download at (59,46), tick 13901, with 2 HP
and 3 mana after the Pale Wraith. The first live descent timed out
waiting for Save. Retrying the same stairs file with the live clock
reached (29,34) at tick 13926. Firefox saved and reopened the result.
CASTLE2 loaded 90 actors from SHA-256
`f1093c2a1cf43ccfedab790d43f335708979b373b1f30cae2734bf155c438aaa`.
Both live Level 12 files have native checks of shared actors and piles.

The fixed-clock regression reaches (27,40) with 83 actors. When the
fresh Level 12 object table fills, the container selector continues
its scan for an existing floor record without contents. This preserves
existing piles and avoids another random draw. If none exists, it
ends container generation. This is a safety choice. Native generation
parity and a continuous browser campaign remain open.

## Level 12 scroll and Level 13 descent

The fresh Firefox checkpoint at (41,38) could not advance past an
inactive frost giant. The recovered wake path now handles that record.
The direct path reaches lethal acid at (48,52). The regression takes
`4444564454432246667377447466` around it to (47,56) at tick 14676.
Picking up the scroll there used to discard the generated map records
needed for stair validation. Pickup now preserves existing map records
and updates their pile links, including for free-hand pickup.

In the Linux x64 preview, Firefox 162 downloaded and reopened the
stairs save, descended and reopened Level 13 at (10,38), tick 14701,
2 HP and 5 mana. CASTLE2 loaded 11 actors, the scroll and cached
Level 12 from SHA-256
`64b96786c0a784ec322db4722ede657da68aff555c9848d477ac7dc1b6828d41`.
Five fixed clocks exercise descent and restart, including four formerly
refused inactive turns. At second 9 CASTLE2 checks the first save and
the restart export. Handles relocate, so compare bag properties and
the native scroll prefix. This segment starts from a checkpoint.

The alternate (29,34) landing has no surviving ordinary move. Five
completed native turns cover blocked movement and deaths, including
misses against the Cave Bear, Giant Trapdoor Spider and Air Elemental.
The full table wander retry changes the subsequent spider damage.
For actions 1, 2, 4 and 7 native tracing repeatedly reached 1078:3c69
on shared creature and pile records. C# bounds retries and preserves
both links. Those outcomes and the incomplete native paint trace are
excluded from parity claims.

## Level 13 fire and White Wolf

Three CASTLE2 replays use the Firefox Level 13 download at (10,38).
This save omits the turn-order extension because the map indices are
already ascending. The replay restores that order and the saved RNG.
Ten turns agree on position, health, tick, messages and map SHA-256.

* Three northward steps end at 0 HP in the fire trap at (10,35).
  The spent tile must release its object index.
* Two northward steps and two searches end at −5 HP after a White
  Wolf freeze interrupts the second search.
* Going south and trying to return twice produces two melee misses
  and a fatal freeze at −6 HP.

These are terminal gameplay regressions. They establish neither a
surviving passage to Level 14 nor an exhaustive search for one.

## Level 13 Create Traps scroll

The captured scroll now exposes Use on normal-speed fresh Level 13
when the placement planner can allocate traps. The Level 12 pickup
still lacks a verified use path. Its original-game probe was stopped
after two minutes without a result on the 254-object floor.

On the Level 13 stair at (10,38), using the scroll leaves traps 5 and
6. The White Wolf on the same tile completes two attacks in 100 ticks,
ending at −7 HP. Three steps south, reading it places traps 1 and 8
and leaves 2 HP at tick 14876. Both cases match CASTLE2 messages,
map hash, trap kinds, health and time. The surviving case also matches
the saved RNG. The native loader checks the emptied bag, the wolf on
the northern trap and both trap records before and after C# restart.

Firefox 162 on the self-contained Linux x64 preview used the bag button,
downloaded the surviving save and reopened it in a fresh process.
Its SHA-256 matched the API export at
`94e60cfdd8e7a01d416d49c5d7d9c1de035f444a51c6fc0ebaf16481200a26e9`.
The corridor ends to the south. This does not establish a path onward.

## Level 13 resistance spells with active creatures

Casting Resist Acid at (10,38) previously returned HTTP 409. CASTLE2
applies the effect first, then the White Wolf freezes the character
at tick 14751 for a fatal −7 HP. Resist Fear after two northward moves
leaves 2 HP at tick 14801. The next move north still hits lethal fire.

Three steps south, all four ordered pairs of Resist Acid and Resist
Fear survive. Each cast takes 50 ticks and adds 2 mana, including
above the displayed maximum. The original loader checks both counters,
the current effect and the queued effect after save and C# restart.
This covers two concurrent effects on fresh Level 13. More stacking
and other floors remain outside this check.

Firefox 162 cast Fear then Acid, downloaded the save at (10,41)
with 2 HP, 9/5 mana and the scroll, and reopened it in a fresh process.
CASTLE2 verified SHA-256
`a5fc559e93724b02ffb784f67d14f509765ffabe029485008067bc93f88fd4d3`.
The preceding Level 12 save also links (27,54) to the second Level 13
entrance. Reaching that staircase remains unverified.

## Western approach to the second Level 12 descent

Starting from shade-live12, Firefox 162 on the self-contained Linux x64
preview followed `4565465435656677773737737776` to (32,52) at tick 14676
with 2 HP. The fresh-process reload and the API run with a final scene
draw agree on the checkpoint. The download SHA-256 is
`d313ab68a987c63e0ee627ff32ec7c8e87b49efe4b1f19125d620f4c4ccc9e02`.

Northwest and southwest used to refuse melee against a White Wolf
and a Giant Red Ant. Each now matches the original miss message.
In both cases CASTLE2 did not return within 30 million instructions.
A shorter 500,000-instruction probe recorded 216 allocation attempts
at 1078:3c69 with the final 100 at (27,47). The C# fallback bounds
retries, preserves both links in map object 137 and continues to a
fatal White Wolf attack at tick 14726. Only the opening miss has
native parity. Moving west instead also proved fatal. The stairs at
(27,54) remain unreached.

## Western melee and the fixed-clock Level 13 secret passage

Three additional attacks from shade-live12 now handle the Wizard,
Frost Giant and Adult Red Dragon. CASTLE2 reports the initial misses
and then repeatedly attempts allocation at (49,20), (27,47) and
(46,44) respectively. The bounded managed responses retain both
links on each shared square. Their fatal outcomes are safety
regressions, with native agreement only through the miss.

The Level 13 landing from the second-9 clock at (45,24) previously
stopped on the second move when inactive species 118 was overdue.
Its clock now advances. Species 83 and 99 can continue wandering
after clearing the row of a remembered target. CASTLE2 replays cover
the Ice Elemental to the north and two Magma Elemental encounters
beyond the southwest secret door. The checks compare each move,
Search, messages, map hash, HP and clock, plus RNG on surviving turns.

From the fixed-clock download, packaged Firefox 162 reached (4,34)
at tick 16926 with 2 HP and the scroll. The original loader accepted
SHA-256 `0d203e27cc8649b578732cba059ea4ba46e4094e41f3bb09f99f45f9f5af5574`.
A fresh process restored the same position. The next northward
attack still ends at −17 HP. The stairs at (4,31) remain unreached.
This is a checkpoint segment separate from the live-clock campaign.

## Level 13 mana glyph and Level 14 descent

The fresh character can bypass the fatal north attack. Starting at (45,24)
on the fixed-clock floor, CASTLE2 and C# agree across 77 actions including
Search and the hidden glyph at (8,31). The fresh-mode glyph previously
returned HTTP 409. It now reduces mana from 5 to 3 on action 55.

Packaged Firefox reached the stairs at (11,14), tick 17226, with 2 HP.
Its save matched the C# route byte for byte, SHA-256
`2cf9a5397347df77a3f9cd8a5208711ef07455126f8e7b5c0bf784f705f23e56`.
After restart the live-clock descent reached (36,25) at tick 17251,
SHA-256 `ddbe4cfd670bce59b8b6fc40eaa76a2dc7f6e252a58a0f24b9bf87acb6b8220a`.
The original loader accepted both downloads. A new packaged process
restored the landing with 2 HP, 3 mana and the scroll. The separate
fixed-clock descent reached (50,15). These are checkpoint tests.
Moving east from the live landing previously returned HTTP 409.
The fresh Level 14 fire glyph at (37,25) now matches CASTLE2.
At tick 17276 the character dies with −4 HP.

On the same download, distant movement no longer interrupts Search on
fresh Level 14. Nearby creatures and damaging ranged attacks still do.
Four Searches and 15 eastward moves agree with CASTLE2 on messages,
position, clock, HP, map and RNG. Search reveals the trap at tick 17851.
The fire glyph leaves 2 HP and its spent tile now renders. The C# server
reaches (51,25) at tick 20051 with 3 HP. Packaged Firefox 162
repeated these 19 actions from the live landing and restored the same
state after a fresh process start. CASTLE2 accepted the download,
byte-identical to the API save with SHA-256
`a56cb794b6bdaa4ae8a245d3f16ad459917099fa752e0cc75e59c24d2e6ad539`.
This remains a checkpoint segment.

## Level 14 second secret door

From the Firefox corridor save, 55 HTTP actions reach (53,43) at
tick 23226 with 5 HP. The native thief wake check consumes a random
draw before the Manticore moves to (53,44). Skipping it displaced
four actors. CASTLE2 and C# now agree on every turn's position, HP,
clock, map, messages and RNG. The 182 native paint operations also
match, including the unseen terrain beneath the thief at (56,45).
The southeast step now reveals the room. The Manticore kills the
character at tick 23251 with −3 HP. Seven Searches before opening
the door instead restore 11 HP. On that route all 62 actions match
CASTLE2 through the bite at tick 26851 with 9 HP. Terrain 71 and
73 render with symbols 31 and 33. The four offscreen bitmap calls at room
entry form two mirrored
redraws of icon 342. With those pairs represented as mirrored icons,
all 229 draw operations match. The later frame at (56,47) matches
229 operations including symbol 33 and item 75 under icon 342.

The Wizard and Gelatinous Glob can resume moving after clearing only
the row of a remembered position. From the corridor save, 80 HTTP
actions match CASTLE2 through (53,61), tick 27376, with 5 HP. Search
is interrupted after 100 ticks. The secret door at (52,61) still blocks
the stairs. Packaged Firefox also reached this interruption.

## Western stairs to Level 15

From the same corridor download, 93 actions via the western passage
agree with CASTLE2 through (16,50) at tick 24751 with 11 HP. Firefox
162 on the self-contained Linux x64 build repeated both routes.
The southern and western downloads match the API byte for byte.
All three files below passed the original loader and fresh packaged
process reload. These are checkpoint segments of the same character.

| Download | Bytes | SHA-256 |
| --- | ---: | --- |
| Southern Search | 34982 | `9f02bc4a2c21f327f6de5ae59e9a40ab02fdcc7dcb02258fcb98d6ceae78d894` |
| Western stairs | 34954 | `046aedd6cfd3de159c2e6a7f8734e75de2f39a70bbd281ed0ae8268709261edf` |
| Level 15 landing | 38516 | `4fd33cd8796a67995063f3e5b98744f210a938523fcb7872de8027818f7a3920` |

The live landing is (13,25), tick 24776, 11 HP, 3 mana and a scroll.
Two approaches previously stopped at an occupied tile with HTTP 409.
The original and C# replays now agree on both deaths. The Old White
Dragon northwest leaves −6 HP at tick 24851. The Young White Dragon
east leaves 0 HP at tick 25301. These are HTTP replay checks. Neither
route proves passage to Level 16.

## Level 15 resistance spells and Create Traps

Resist Acid and Resist Fear previously returned HTTP 409 when the
dragons took their turns. From the Firefox landing, each spell and
all four ordered pairs now match CASTLE2. Each cast advances 50 ticks
and adds two mana. The original loader accepts all four paired saves
and their re-exports after a fresh server restart, including both
effect records and resistance counters.

Reading the scroll creates traps 17 and 4 and consumes the scroll.
The Old White Dragon kills the character at tick 24876 with −3 HP.
These checks used the Release HTTP server. A surviving route through
Level 15 remains open.

## Packaged spell use and the Level 14 armor return

Firefox 162 cast Resist Fear then Resist Acid on the Level 15 landing.
The original loader and a fresh packaged process restored both effects
and 7/5 mana from SHA-256
`c8984316d0a8cf07c1ae9f955e5476ffd53ef356ff744e0554e4ccb72845f461`.
Reading the scroll separately produced the expected death at −3 HP.
The item handler originally showed the lash and trample but omitted the
death reason. The shared turn handler now appends the cause and focuses
New Character. The packaged Firefox `--prepared-landings` check verifies
“Killed by an Old White Dragon” and keyboard focus from `shade-live15`.
The Level 26 Cold Ball checks also cover lethal splash after learning.

Returning upstairs and walking south four steps reaches a Suit of Rusty
Armor. CASTLE2 Get expands the bag from one slot to three and retains
the scroll. The C# pickup now stages changes before committing them.
Fresh characters on Levels 6–20 can add a single supported noncurrency
item to an expandable bag. The armor case verifies both records and
their order with the original loader before and after C# restart.
Packaged Firefox restored both items at (16,54), tick 24901. Its save
matches the API download, SHA-256
`25f2f5e1b4fa3df9ca070bedaee64af1a55bc6bdc2a0035a972847b93f1725ab`.

## Returning with armor

Fresh Level 14 and 15 equipment changes now run the generated-floor
scheduler and retain map records for saving. In packaged Firefox,
equipping the armor at (16,54) advanced the clock to 25001. A fresh
process could remove it at tick 25051. Another restart restored both
items in the bag. CASTLE2 loaded both downloads and verified the
equipment slot, scroll and armor bytes. The browser hashes were
`55e9385a2a258bdcdc77d32a34d84f67cfefff0e025b496aa87d8c719a5996e5`
while worn and
`dcd9f0d7c7fa1a4ba2d878ba7f15c04adee49b0bd78b86253d9dd70276994fe8`
after removal. These are save checks. The armor did not prevent
either dragon death on the direct routes after returning downstairs.

### Fresh Episode II alternate stair and trapdoor

From the worn armor download, the other Level 14 stair returns to the
cached Level 15 at (20,59). The 38 moves to the trapdoor at (53,45)
now agree with CASTLE2 on position, clock, health, messages, map and RNG
at every step. Matching the native harness DOS clock gives Level 18
at (24,2) on tick 27001. The loader accepts a gap of up to two floors
only with a triggered random trapdoor on the preceding floor.

The Linux x64 Firefox preview timed out once during the fall route.
A traced retry from the same Level 15 download with the live clock
landed at (56,4). A new process reloaded the Level 18 download
`30ff861f5fd8aad044d034b8a51aff30bdf715225ba586a61c53addc25c82e29`
with 11/11 HP, 3/5 mana, scroll, armor and amulet intact. This is
checkpoint evidence. The full browser campaign remains open.

### Level 18 dragon pursuit and Level 19 stairs

The Very Old Red Dragon pursues its remembered position after losing
sight of the player. On arrival it clears the row and retains the column.
The Very Old Blue Dragon uses the same attack descriptors as species 51.
From the archived Level 18 Firefox download, CASTLE2 and Release agree
on both fatal approaches (9 and 12 actions) and the 20-action route
around the dragons to (55,16). The comparisons cover position, health,
clock, messages, map and surviving RNG. Firefox reproduced the first
death and disabled saving.

The packaged live-clock route reached Level 19 (39,13) at tick 27526
and reloaded in a new process with 11/11 HP, 3/5 mana and armor.
Five more Firefox moves reached the down stair (44,16) at tick 27651.
The save SHA-256 is
`27844b65f9abe6fb8639506fe7df2e6354e0773507a9f259710bcdf24cb4c6be`.
The next descent refused an inactive Cave Bear. A separate fixed-clock
Level 19 arrival refused species 118. Both arrival cases remain open.

### Fresh Level 19 and 20 arrivals

CASTLE2 action 10 from the Firefox stair downloads synchronized the
selected creatures to the arrival tick. The archived native samples
in `analysis/fixtures/shade-arrivals.json` cover Level 19 at 14:22:00
and Level 20 at seconds 02, 04, 06, 07 and 08 on 1993-08-07.
`check_deep_arrivals` compares position, messages, health, map, RNG,
serialized actor clocks, rendering availability and fresh-process reload.
These checks cover the two arrival failures above. Native pixel parity
for the newly admitted terrain remains unverified.

The self-contained Firefox build reached Level 20 (28,40) at tick 27676
and reloaded the download with 11/11 HP, 3/5 mana, armor and scroll.
SHA-256 is `4b8800c2f0e9a46fe3b409fb65f09b7e5811e4c3b60f145dcb7891b93ed14e36`.
The first southwest move stopped on species 119 at (26,50).

### Fresh Level 20 water trap and fall

Ten southwest actions from the archived Firefox Level 20 save now
match CASTLE2. The ninth action costs 2 HP in water and the tenth
drops the player to Level 22. The fixed DOS clock gives (34,27) with
9 HP at tick 27926. Reloading in another process preserves both gaps
in the floor history and the destination map.

The first live Firefox run timed out without capturing the message.
A retry from the same Level 20 save reached (54,10) and reloaded
`102e6c7dfdfba30d83425f7ecc82b54d26d1989856fa7a961b2694de8ab2bd3e`
with 9/11 HP, 3/5 mana, armor, amulet and scroll. The second southwest
move on this floor refused a due turn for species 120 at (51,1).

### Level 22 Ice Devils

The archived Firefox landing now matches CASTLE2 across four routes
(46 turns). An unseen Ice Devil wanders without a remembered target.
The northern pursuit retains the last target after losing sight.
Four southwest moves end in freezing damage at tick 28026. Delaying
and engaging the southern Ice Devil ends at -16 HP. The northern
rock trap route can end in freezing damage or reach (44,5) with
5 HP at tick 28351. The latter door faces a wall. Neither route
has reached the next stairs. These comparisons used the Release
command path and the original executable.

### Fresh Level 22 scroll descent

Search at the western dead end is interrupted by a fatal Ice Devil
attack at tick 28501. On the landing the original Create Traps scroll
places acid and slowing traps. The published browser consumed the scroll
and restored the empty bag on restart. Both trap actions match CASTLE2.

Taking the northwest route to (47,5) before reading the same scroll
places a trapdoor at (46,5). The ten movements, reading, and west step
match the original executable, including the extra door cost on move two.
The fixed DOS clock lands at (36,9) on Level 23. The published Firefox
run reloaded at (32,6), tick 28326 with 10 HP, 3 mana and an empty bag.
Download SHA-256 is
`137d7d121cacbbc27a694807147477f985000c90136f0a1e8c687d394e061fb5`.
This remains checkpoint evidence. The fixed-clock Level 24 descent
from (31,16) refused an inactive species 118 turn.

### Fresh Level 24 arrival

The eleven moves to (31,16) match CASTLE2, including the Fire Elemental
burn on move three. The downloaded Level 23 stair save matches the
Release replay byte for byte. The fixed-clock arrival at (33,26)
matches the native map, RNG and three species 118 clocks at tick 28626.
The packaged Firefox descent reached (28,20) and reloaded at 2/11 HP,
3/5 mana, with the armor and amulet equipped and the scroll spent.
Level 24 download SHA-256 is
`f473270d880409345c7e76e2ee36f1ea94c2d40f12ba88b88b4491083ac2193e`.

### Level 24 encounters and alternate approach

On the 2 HP landing, north, south, up and Search are each fatal
in CASTLE2 and Release. The glyph and overlapping Horned Devil
now resolve. The southern Level 23 Search is also fatal.
An alternate 12-move approach on Level 23 avoids the Fire Elemental
and reaches the stairs with 10 HP. The first live descent refused
species 5. In a diagnostic sweep of seconds 00 through 59, 21
layouts refused turns before the change. All 60 now descend.
Five Level 24 samples have native comparisons and restart checks.
Active species 22 and 23 retain later deadlines in the recorded cases.

Firefox reloaded the alternate route on Level 24 at (53,3), tick 28651,
10/11 HP and 3/5 mana, SHA-256
`5b3c394e594bda9715b820004631a0e0a62a0aeb317987113319e778a92ffd2d`.
The east step toward the stairs refused the due turn of species 5.

### Level 25 arrival

The east step to (54,3) advances the Level 24 Necromancer from (4,33)
to (5,33). The Firefox stair download and the post-render command replay
have identical bytes. CASTLE2 loading that save gives (47,5) at fixed
DOS time 14:22:00 on 1993-08-07. The Level 25 map, RNG and six selected
arrival clocks match and the save survives a fresh process.
The packaged Firefox live-clock arrival reloaded at (17,22), tick
28701, with 10/11 HP and 3/5 mana. Download SHA-256 is
`3f4d844294eb244373ae0277da49fb6783a3647fbbe79b153c8cda037f0586a7`.

### Fresh Episode II through Level 26

The eleven Level 25 steps `88811118768` reach (10,14) at tick 28976.
The packaged Firefox stair download matches the post-render replay
(`4d41120a46ce9a9cfb336857600c539f5fc08431e10a903c59833363ac815fe7`).
At fixed DOS time 1993-08-07 14:22:00, CASTLE2 and C# land at (12,38).
The Abyss Fiend wake check consumes a roll even though it stays asleep.
The active Ice Devil clock synchronizes to 29001. The map, selected actors
and RNG bytes `94cc0743` agree.

The live-clock Linux x64 Firefox download reloaded in a new process
at (5,16) with 11/11 health, 3/5 mana and clock 29001. SHA-256
`89eb3037d1ebeb16e1ad92b0c4070202845c7b20f0871a9d8fee35a491912774`.
This covers a checkpoint segment only.

The supplemental staff restart at 1772e60e exposed stale Level 26
map expectations. On the 14:23:17 route, CASTLE2 descending from
(39,7) at tick 31331 wakes the Fiend at (40,9) and remembers (39,4).
Native south and west dispatch from the corrected landing save
`609851990941baec23853e06e9d021a31c7f80d3464b715611e960da1f9f2393`
now checks both map hashes alongside the existing messages and RNG.
Native down/up/down from the same Level 25 stairs also matched the
cached return map at tick 31442.

### Level 26 eastern corridor

From the unmodified Firefox landing at (5,16), the 28 actions
`2333333333344433333444444543` match CASTLE2 on every position,
clock, health, message, map and RNG check. Species 118 moves before
acquiring a target. Species 22 is asleep and species 21 moves on its
deadline. Room entry reveals terrain 43 under the Abyss Fiend.
The packaged Firefox download at (32,26) matches the post-render
C# replay byte for byte and reloaded with 11/11 HP, 3/5 mana at
tick 29726. SHA-256
`e5840643772b061594aeec36d6f0244dd717ba570e8fa6f907d59e1be775262e`.

Continuing east in the original dispatcher burns the character for
8 HP and the next attack is fatal. The C# targeted Spiked Devil
turn and a surviving route remain open. This checkpoint is separate
from the completed gate at d4b27d02.

### Level 26 Spiked Devil

From the eastern checkpoint, three east actions in a separate process
match CASTLE2 at ticks 29751, 29776 and 29826. The Spiked Devil checks
its adjacent burn at 1078:25e7 before the gate roll at 1078:265e.
The burn descriptor is 04 02 00 61. The original and C# agree on
health 11, 3 and -28, the combat messages and all three map hashes.
Packaged Firefox also displayed the death cause and focused New Character.
The gate summon success branch was not exercised here. The unchanged
checkpoint remains available for route work.

### Level 26 landing room pickups

Two independent routes from the landing save exercise Get with an
empty bag. CASTLE2 1020:0af6 and C# agree on pickup text, map, item
bytes and unchanged clock. The packaged Firefox downloads reloaded
in fresh processes with the item in the bag and the floor cleared.

| Route | Item | Tick | Download SHA-256 |
| --- | --- | --- | --- |
| 334 | Staff | 29076 | `e9c4529d89f42d548be01b8ca7ea885f73cf4160f432624c0dddec248f5bc502` |
| 65555 | A Scroll | 29126 | `24b536b524c90190dc16d28e77faade196e422cd376995960413543b5b9b7bc0` |

Use remains open. CASTLE2 consumes the scroll and enters spell
targeting at the same tick. Neither route proves a surviving descent.

### Level 26 Cold Ball scroll

The landing scroll selects spell 13 with a 100-tick pending action.
The original dispatcher and C# agree on consumption, cancellation,
empty-floor targeting at (10,18) and splash at (5,21). Each branch
starts from a copy. Cancellation keeps tick 29126 and the scroll
stays consumed. Both completed casts reach tick 29226 with RNG bytes
`9b619b3a`. Splash reduces health from 11 to 3.

Packaged Firefox used the cancel control and a mouse click on the map
in separate sessions. Both downloads reloaded with an empty bag,
11/11 HP and 3/5 mana. SHA-256 digests follow.

| Branch | Save |
| --- | --- |
| Cancel | `2b3908dd6f44536fc5c468e2a5e00d58fd16d4f78e5aaa4a08e54f1790681320` |
| Distant cast | `4896a96c5a8c3c9b947d3f60d382fcb1d9778a00a59e62062230d686df7e592b` |

--prepared-cold26 also checks lethal splash on a diagnostic copy of the
Firefox pickup with 8 HP. CASTLE2 and C# spend 100 ticks, leave the map
unchanged and report zero health at tick 29226. CASTLE2 leaves RNG unchanged.
Firefox shows “Killed by a spell” and focuses New Character.

On separate diagnostic copies, cold resistance counters 1, 2 and 4
reduce splash damage from 8 to 4, 2 and 0. Vulnerability (−1) doubles
damage to 16 and kills the 11 HP character. The original and C# agree
on feedback, health, clock and map. Packaged Firefox saved and reloaded
the first resisted cast with 7 HP and the counter intact.

Aiming at the staff at (8,17) matches the original item-only blast.
Diagnostic copies place the player at (21,12) facing the Gruesome Troll.
A direct hit deals 16 damage and an adjacent blast deals 8. The surviving
troll advances and strikes back. Packaged Firefox reloaded the direct
hit at 5/11 HP. On a separate copy with the troll reduced to 16 HP,
the kill awards 20 XP and pauses for a spell choice. After learning
Heal Minor Wounds, Firefox saved and reloaded at Level 2 with 17/17 HP
at tick 29226. The scroll costs 100 ticks including the level-up.
On a nearby kill, CASTLE2 resolves the spell choice and reports the
troll death before applying player splash. With an 8 HP troll and
3 HP player, the level gain supplies 6 HP before the blast takes 8.
Packaged Firefox saved and reloaded at 1/17 HP. Starting at 2 HP instead
ends with “Killed by a spell” after learning. The resisted and adjacent
direct-hit cases also match CASTLE2. Other species and multiple kills
remain guarded. These diagnostic copies do not count toward campaign
completion.

### Level 26 Staff of Summon Undead

The landing staff spends a charge and summons a hostile creature.
Six consecutive uses on a copy match CASTLE2 through death by a Shadow
at tick 29676. The comparison covers messages, health, signed mana,
clock and map on each turn, plus saved staff bytes and RNG on each
surviving turn. The third summon exercises Barrow Wight attribute drain.
The original mana counter goes below zero on the second use.

Packaged Firefox used one charge, saved and reloaded at (8,17), tick
29176 with 11/11 HP and 1/5 mana. The downloaded save matches the
post-render replay, SHA-256
`abb9d1867421eb8efb1e3f1a3c065eb8442f3b2b13d81fba6f311242bfd350fc`.
Last-charge and depleted staff behavior remain open.

### Staff depletion diagnostics

Disposable copies with one or zero charges exercise cases the original
eight-charge character cannot survive long enough to reach. CASTLE2
and C# summon on the last charge. Using the empty staff identifies it,
prints `Phhhhttt` and costs 100 ticks without a new summon. Both
depleted saves retain the identified zero-charge staff on restart.
These modified copies are excluded from campaign evidence.

### Fresh Level 27 arrival

Two ordinary steps east and back before the Level 26 crossing change
the pursuit timing. The new 63-action path from the same landing
matches original dispatch on health, position, clock, messages, map
and RNG. The Fiend and Spiked Devil retain the old target column
when the row clears. Firefox and the command replay reach (15,30)
at tick 30626 with identical stair save SHA-256
`ac836f2a4d34f52dd10f6ee38c3a571b5bb6f90cb3c05b10931ddcebe7f87919`.

At fixed DOS time 1993-08-07 14:22:00 the Level 27 arrival at (53,31)
matches CASTLE2 including all 23 actor clocks, map and RNG.
The separate live-clock packaged Firefox save reloaded at (5,32)
with 11/11 HP and 3/5 mana at tick 30651. SHA-256
`2e2443dbc55606bf19b951cc1f358917e959e22011f3f15d238c8e133d38e012`.
This proves a checkpoint segment. The throne encounter and return
with the Helm remain open for this character.

### Fresh Level 27 south passage

From the Firefox arrival above, CASTLE2 and Release agree on six moves,
the pit at (4,35), Search and the blocked move south. The distant Ice Devil
can wander during Search. The full 600 ticks restore one HP. Packaged
Firefox saved and restarted at (4,38), tick 31401, 6/11 HP and 3/5 mana.
SHA-256 `6c0e091417481bd143a10025526efe01df22307d74d84aeb2330639c81b54789`.
The secret door remained hidden. This diagnostic branch proves no ending.

### Fresh Level 27 eastern passage

Two Searches expose the secret door. Rendering terrain 33 on Level 27
allows the last step to (15,41). All 18 actions match CASTLE2. Packaged
Firefox saved and restarted with 11/11 HP and 3/5 mana at tick 32276.
SHA-256 `5c1e215cbf46aa46a6e8b0479491c4877abab0e70ba73baf0038c3254f41d42c`.
The following southwest move was recovered in the encounter below.

### Fresh Level 27 Fire Elemental

Moving west onto terrain 33 or southwest onto terrain 1 from (15,41)
enters the room. Both 19-action CASTLE2 comparisons end at tick 32301
with -2 HP. Packaged Firefox also reported death by Fire Elemental
after loading the eastern save and stepping southwest. This character
needs another approach or better protection before entering the room.

### Episode II free-hand equipment

An eligible free-hand item can now use Equip on the same floors as bag
equipment. The fresh Level 3 fixture led to a War Hammer on the Level 4
stairs. Taking it in hand and equipping after descent left 7/11 HP at
tick 3226. CASTLE2 loaded the packaged Firefox download and verified
weapon kind 6, empty hand and 24 actor links. Firefox restarted and moved
north at tick 3251. Download SHA-256
`48f3cc49590a85bb82904da168fa9ece39bec4ae9b5840b57f62fa12e461271d`.
This checks save compatibility. Native timing of direct free-hand equip
has not been independently traced.

### Armed Level 5 encounter

From the equipped Firefox download, four steps north and one attack east
match CASTLE2 through the Wild Dog's death. A distant Sneak Thief still
has a target column after clearing the row. CASTLE2 loaded both downloads
and verified XP rising from 0 to 3, actor count falling from 24 to 23
and the weapon staying equipped. Packaged Firefox saved at tick 3376
with 2/11 HP and moved north after restart. SHA-256
`3802530682dd0fae27df0356ca5dc0796d05602a3c4df51b51f2a79122ee8bf2`.
This branch has no healing potion. Further training and recovery remain open.

### Earned character level 2 on dungeon Level 5

Seven Searches after the Wild Dog restore health from 2 to 9. The Huge
Lizard interrupts the last Search. Seven attacks and choosing Heal Minor
Wounds match CASTLE2 through tick 7576, including messages, RNG and map.
The native harness supplies the choice at the original dialog, then runs
the original learning routine and resumes combat. CASTLE2 loaded the
Firefox download with character level 2, 13 XP, 12/18 HP, 9/9 mana,
the learned spell and 22 linked actors. SHA-256
`5f2313615852c27e8be9f36214e97d9f76ec1f1b56cd5431b37d6d034d0472fc`.
Firefox verified that the lizard tile redraws on learning. After restart,
casting Heal Minor Wounds restored 18/18 HP at tick 7626 with 8/9 mana.
That download (SHA-256 `28a45706116690de2bcfc0b0f9a728f3e55c40e44f13d930463836324ce3f484`) restarted and moved north.
This is an early training branch, separate from the Level 27 checkpoint.

### Trained Level 6 arrival and equipment

The Level 5 branch through the secret door matches CASTLE2 for 32 actions,
including both Berserker attacks ending at -5 HP. The separate stairs
route from the healed download first landed at 14/18 HP, exposing an
incorrect fixed-health assertion. A second live-clock Firefox descent
saved and restarted at (30,45), tick 7851, with 18/18 HP, 8/9 mana and
the Enchanted War Hammer. SHA-256
`29758ad356b1e448e7d162f0eed39a232538abaa3a73f7dfb9172ea13891bc24`.
CASTLE2 verified level 2, 13 XP, the learned healing spell and 26 actors.

Seven moves from there match CASTLE2 to (27,40). The equipment action
now uses the existing Level 6 day event handler. Packaged Firefox took
and wore studded leather, revealed its curse and reloaded at tick 8126.
CASTLE2 verified the equipped curse in download SHA-256
`ce23a54ffa4364e4bb46daf8001cdd7abe7763060895f47b1ce530cce642a3f8`.
Keep this diagnostic separate from the uncursed landing. The equipment
action itself has save validation but no independent native timing trace.

### Trained Level 6 Search and Giant Bat

From the uncursed landing, Search runs until the Brown Bear approaches
at tick 8351. On the next Search its bite precedes daily healing, leaving
10 HP at tick 8401. Both turns match CASTLE2. The separate north route
enters the open room and fights the Giant Bat. After fleeing, the bat's
deadline catches up to tick 8351. All 22 actions match through the kill
and northwest move. Packaged Firefox restarted at (29,25), tick 8451,
17/18 HP. CASTLE2 verified character level 2, 15 XP and 25 linked actors.
Download SHA-256
`bd3a4d016dae986ad595561fbc03be09ad4e74e23702ca850c9111676e242e03`.

### Trained Level 7 arrival

From the Level 6 Giant Bat download, west then northwest twice reaches
Bracers at (26,23). Packaged Firefox equipped Enchanted Bracers of Defense
and restarted at tick 8626. CASTLE2 verified the bracers and weapon slots.
Download SHA-256
`044101fdef390fd38acc4dada6c9a5d631e89dda0865367303aeb819a963d0bf`.
The five-action north branch matches the Huge Lizard and Pale Wraith
encounter. Nine moves southeast, south, southwest and west instead reach
the stairs at (27,31) without taking that drain. Both branches match the
original through their last movement. The live Firefox descent restarted
at (9,62) on Level 7 with 17/18 HP and 8/9 mana. CASTLE2 verified the
60/60/60/50 profile, 15 XP, learned healing, gear and 29 actor links.
Download SHA-256
`5413b5d9ca8b707a48cc5979e511c480b968720ef4e3ebfdc3aed3160b3da9d2`.

### Episode II trained character, Level 7 to 8

CASTLE2 stores Level 7 before generating Level 8. Reusing the old terrain
changed room connections and the random sequence. The fresh route now caches
the departing floor and applies the recorded special-room checks only at the
recorded seed. The legacy Level 8 download format remains readable.

The trained Level 7 Firefox save reaches (14,57) in five northeast moves.
At 14:22:00 and 14:22:09 the original descents land at (35,21) and (3,51)
respectively. The regression compares the map, random state and actor
deadlines, then reloads and takes both stairs. A separate Linux x64 Firefox
run landed at (26,45), clock 9026, HP 18/18, mana 8/9. Firefox reloaded
the download and CASTLE2 loaded its six actors, level, experience and gear.
This verifies a segment of the fresh campaign. Both complete campaigns remain open.

### Episode II trained character, Level 8 to 9

The Level 8 Brown Bear encounter now uses the recovered fresh-character
melee and calendar order. The direct approach is fatal. CASTLE2 and C#
agree on HP 18, 15, 8 and −3 across the four attacks. At tick 9601 the
bear acts before regeneration. The alternate 57-move approach reaches
(36,28) at tick 10451 with HP 18, with matching messages, maps and RNG.

Firefox replayed that approach from the trained Level 8 download on the
self-contained Linux x64 build. The Level 9 download reopened at (49,33)
at tick 10476 with HP 18/18 and mana 8/9. CASTLE2 loaded the same eight
actors, attributes, experience and equipment. The fatal branch is a
separate regression from the surviving browser segment.

### Episode II trained character, Level 9 to the Level 10 Wizard

CASTLE2 and C# agree on the 24 moves to (29,33), tick 11101. Firefox
descended on the self-contained build and reopened the Level 10 download
at (17,21), tick 11126. The direct route kills a Goblin, takes a Bear-Man
hit and ends at the hidden glyph with −12 HP. The native comparison covers
all 25 actions, including the first scheduled actor after the lethal glyph.

On a separate Firefox route, four uses of the earned Heal Minor Wounds
spell allow the character to save at (31,53), tick 12476 with 16/18 HP,
4/9 mana and 16 XP. CASTLE2 loaded this save. Repeated west attacks
lead to Slow and lethal Fire Bolt. At 1078:1ee0 the Wizard selects from
seven set bits after masking off the three low flags. The C# bolt handler
now uses that selection. Other selected spells still require their own
handlers. The alternate 15-move withdrawal matches CASTLE2 through tick
12851 with 17 HP. Neither combat replay constitutes a campaign finish.

### Episode II trained character, Level 11

CASTLE2 advances Phase Door from the Wizard's existing deadline and adds
one tick at 1078:4c11. On losing sight of the player the wounded Wizard
can heal silently before resuming movement (1078:1f62). The long retreat
now matches the original through the visible Heal Medium Wounds and
lethal Lightning Bolt. A shorter retreat reaches (39,60) with 11 HP at
tick 13652. Both routes start from the same Firefox Level 10 Wizard save.

Firefox played the 32 moves and descended on the packaged Linux build.
The Level 11 download at (33,41), tick 13689, has 11/18 HP and 4/9 mana.
A fresh process reloaded it and moved south to (33,42) at tick 13726.
CASTLE2 loaded the download and checked all three actor links.

### Episode II trained character, secret doors and Level 16 landing

Two searches on Level 11 reveal secret doors at ticks 14663 and 17083.
The Level 12 stairs are one move north of the Firefox landing. Firefox
reopened the Level 12 and Level 13 downloads and reached a trapdoor on
Level 13 after the 45-move approach checked against CASTLE2. The fall
skipped Levels 14 and 15 and landed at (32,56) with full health.

The first post-load movement previously failed because an inactive
Necromancer at (34,36) could not advance its clock. The corrected package
reopened the same download and moved east to (33,56), tick 18976.
The west route matches CASTLE2 through the two fatal Dust Elemental hits.
These are saved segments. No continuous browser campaign is claimed.

### Episode II Level 6 Brown Bear

From the trained Level 6 download at tick 7851, Search and three east
attacks now match CASTLE2 through death. The first attack previously
returned HTTP 409. The native replay checks messages, map, clock and
health (18, 11, 6, -2). The packaged Firefox check `--bear6` confirms
the Brown Bear death screen. Avoid this exchange on the training route.

### Episode II Level 6 water trap

From the same trained download, five north and seven east steps trigger
the pool at (37,40). CASTLE2 and C# agree on the two HP loss at tick
8151 and the step back west at 8176. Packaged Firefox `--pool6` saved
on the pool and reopened the download in a new process at 16/18 HP,
8/9 mana and 13 XP.

### Episode II Water Elemental on the Level 26 stairs

From shade-water27, casting Resist Acid three times before ascending lets
the Water Elemental follow. CASTLE2 keeps the travel delay and attacks on
the shared stair during the second heal. C# previously granted that heal
without the attack. All seven turns now match, including the fatal Shield
turn at tick 65426. Packaged Firefox `--prepared-stair27` saves after
the first heal and verifies both attacks after restart. The earlier
escape without the three casts still reaches (23,34).

### Episode II Shield and resistance overlap on Level 27

The fresh character can cast Resist Acid with Shield still queued.
The native comparison for `--prepared-acid27` covers four older Acid
effects expiring during the third cast. The sixth cast brings mana to
13 before healing spends one. Packaged Firefox reloaded at (28,47),
tick 66776 with 25 HP and 12 mana. The original secret door search
timing no longer works on this branch.

Starting separately from shade-blue27, `--prepared-recover27` moves
21 steps before six Resist Acid casts and three heals. All 33 turns
match CASTLE2. Packaged Firefox reopened the download at (52,51),
tick 68201 with 25 HP, 9 mana and 105 XP. Download SHA-256
`d42d312eb497ad9a9877de6bf223f5e9528428ab1a5761826fe99c04c6a8b535`.
A north attack from this save remains lethal. Neither branch is a win.

### Episode II level 4 promotion on dungeon Level 9

Packaged Firefox `--prepared-wolf9-win` starts from shade-wolf9 at 89 XP.
Two searches, five Resist Acid casts and Shield allow the White Wolf
fight to end at 117 XP. Three more Shield casts before the southwest
attack allow the character to defeat the Eerie Ghost. The ghost still
drains attributes. CASTLE2 and C# agree through the Cold Bolt choice
and the stairs, including the map, random state and attributes across
45 turns. Firefox reopened shade-ghost9 at (26,54), tick 47926,
137 XP, 32/34 HP and 14/14 mana. The managed restart descends to Level
10 at tick 47951. This is a checkpoint route.

### Episode II earned Cold Bolt on Level 9

CASTLE2 assigns Cold Bolt a cost of two mana on promotion. The packaged
Firefox checks below start from shade-ghost9 and use keyboard targeting.
Both runs save and reload in a fresh process. The native replay begins
before promotion and compares the same commands across the save boundary.

* `--prepared-bolt9` hits open space, a wall and an immune Spectre twice.
  The Spectre retaliates, leaving 15/34 HP and 6/14 mana at tick 48576.
* `--prepared-thief9` follows the southern passage and fires five times
  at the approaching Smirking Sneak Thief. Two purse tugs precede the
  kill. The download at (19,60) has 152 XP, 32/34 HP and 4/14 mana at
  tick 48451, SHA-256
  `d99f293d979e20daa237a647ae2054b3fd013069f5c5c7b64e8950dcffe384f2`.

* `--prepared-far9` opens from seven tiles. The first Cold Bolt misses
  without waking the thief. The second hits and the thief approaches.
  The fifth hit kills it. Firefox reopened at (22,60), tick 48476,
  with 152 XP, 33/34 HP and 2/14 mana. Download SHA-256
  `848be6f05ee6ee59b3fd3fef0b56fd8bd0122f72ef50980a0e7b01ae659d0279`.

CASTLE2 and C# agree at the accuracy boundary. The same roll of five
hits at six tiles and misses at seven. The managed comparison checks
the random state after each completed shot. These are saved campaign
segments.

### Episode II Cold Bolt kills and the Level 10 return

The extended `--prepared-far9` continues from the thief kill without
taking the purse. After the Giant Red Ant and Gray Wolf die, CASTLE2
keeps an empty eight-byte record on each tile. The C# replay checks
the map after each action and both records after reload. Firefox
reproduced shade-trained170 byte for byte at (16,55), tick 49351,
26/34 HP, 2/14 mana and 170 XP.

`--prepared-trained170` restores mana, returns to the stairs at
(26,54) and descends at tick 50151 with 27 HP and 14 mana. The live
clock varies the landing. On the recorded landing at (41,25), a
sleeping species 22 actor at (51,45) previously blocked every open
exit after restart. `--prepared-rank4-10` steps north to (41,24),
matching CASTLE2 at tick 50176. Firefox then saved, reloaded and
moved north again. These are checkpoint runs.

## December 26 gate and fresh Episode II checkpoint

The detached full gate passed on c2381764102e0f975137c7fe0e5a4bf14da1fa08.
The 250 managed groups, seven arena tests and 264 recovery tests passed.
The verified gate and undated protocol are in
`~/.local/state/cotw/validation-c2381764/`. All 74 prior attempts remain
preserved. No acceptance window was opened. Later changes need their own gate.

Firefox 162.0.2 on the self-contained Linux x64 build from 2e79c571 reached
Level 15 with a fresh 60/60/60/50 character. The route and browser downloads
are in `~/.local/state/cotw/fresh-c05590ce/single1275/`. The Level 15 save
reopened at (18,46), tick 186651, 20/20 HP, 3/8 mana and 11 XP. Its SHA-256
is `bf1e7e27c82060c412435df244d496b68daf70ea08a735980414770e69425880`.
The package showed a scene error on Level 4 and blocked the first northeast
step on Level 15. This is diagnostic evidence only. A campaign on one
published build through the ending remains required.

## December 27 detached gate and Firefox checks

The detached gate passed on e608de42a869430108a777007f85d1a5d7f6ec4b.
The verified result in ~/.local/state/cotw/validation-e608de42/ covers
656 native checks with 171 exclusions, 250 managed groups, seven arena
tests and 264 recovery tests. The undated pending protocol retains 74
prior attempts. Acceptance has not started.

Under ~/.local/state/cotw/fresh-c05590ce/, the published e608de42 build
replayed the two single1275 failures in Firefox. The Level 4 hallway and
37 Level 15 moves both passed across restarts. The f1916be5 build reopened
single1276/recheck1277 at Level 7, clock 6801, with 11 HP and 7 XP.
On 76dd78dc the single1277/verify1279 Goblin encounter reopened at clock
3951 with 2 HP, including the visible first strike missing from 11edb91a.

The single1279 run hit a blocked room edge on first descent. Retrying
from the unchanged before-level3.sav reached Level 4, where the falling
rocks and fire glyph scenes failed at clocks 3501 and 3810. Preserve both
browser downloads as regression inputs. These checks span builds and do
not establish a complete campaign.

### 2026-12-27 — Episode II browser restarts and detached gates

The agreed full gate passed on both 76dd78dcd4f6ad4f7a3ea91175601d148ca9710e
and 0e5257ce8fe4eaf2691599824fceb91dc388fad9. Each validation directory
has its own verified gate and undated pending protocol with 74 preserved
attempts. Acceptance remains unstarted.

Under ~/.local/state/cotw/fresh-c05590ce/ the Firefox restart logs show
the following results on published Linux x64 builds.

| Log | Build | Result after restart |
| --- | --- | --- |
| single1279/corridor1281.log | 3634c548 | Level 4 after rocks and glyph, 2 HP, clock 4624 |
| single1281/arrival1282.log | 3eea8b4b | Level 7 after day rollover, 10 HP, clock 7801 |
| single1282/door1283.log | 0e5257ce | Level 6 after room reveal, 11 HP, clock 7926 |
| single1286/passage1287.log | dc744bc1 | Level 5 stairs after teleport, 7 HP, clock 10151 |

These are individual checkpoint replays. The fresh single1287 character on
dc744bc1 reached Level 8 with 11 HP and 4 XP. Keep the browser saves separate
from exploratory copies used to compare the original and managed turns.

### 2026-12-27 — Fresh Episode II combat and inherited keep events

Detached b6f2ecb718ab3eea0dd1a699b3e4076ead188e85 passed the agreed
full gate with 250 managed groups, 7 arena tests and 264 recovery tests.
The verified gate reports acceptanceStarted=false. The undated pending
protocol preserves the 74 prior attempts.

The following Firefox replays are under ~/.local/state/cotw/fresh-c05590ce/.
The published dc3b52ca build reopened single1287/wolf1288 at 4 HP and
clock 5626 after the White Wolf exchange. The ce90d055 build passed the
Hill Giant repaint at clock 4751 and reopened single1288/hill1289 on
Level 4 with 2 HP. On b783e2fe, single1289/arch1290 reopened at (12,23),
clock 3201, with the relief message shown on crossing.

The same Level 3 map retained a disconnected stair at (9,14). CASTLE2
entered invalid Level 48 at (0,0) in single1289/stairx.n. The existing
stair safeguard returned HTTP 409 with all 7,546 bytes unchanged in
single1289/check.py. The Level 3 descriptor instead leads down at (11,5)
and (33,11). This is the same intentional safety difference already
covered for the disconnected Level 4 stair in check_linux_release.py.

### Episode II stair returns and Level 3 ambush

Detached ce90d05577853c16a230370a8546e5fa438c71cf and
340898ba7951c737001a69e2cc1260223d6fb742 passed the agreed gate.
Both verification logs record acceptanceStarted=false.

Under ~/.local/state/cotw/fresh-c05590ce/ the published Firefox Level 4
restart checks include single1290/broken1291 (disarm, 3 XP),
single1291/icons1292 (unrevealed room), single1292/rat1293 (1 XP),
single1293/icon1294 (room entry, 7 HP) and single1294/combat1295
(occupied stairs, 1 HP). On 72685236, single1294/recheck3.log records
60 byte-identical landing saves, 37 climbs, 16 combat turns and seven
blocked room edges on return. These are diagnostic replays.

At single1295/create, the first east strike was refused. After admitting
the Viper, the port missed one damage point when the attack added poison
at day rollover. Commit 79df3182 checks the queue after the actors act.
The two strikes match CASTLE2 in single1295/f.n at ticks 3001 and 3051
with 7 then 5 HP and random states 697f3203 and 4e14768e.

### December 27 return sweep and packaged combat

On 0ab8a1f2 the two managed groups EpisodeTwoFreshStoryRoute and
EpisodeTwoGeneratedRoomSelfTest passed. Under ~/.local/state/cotw/fresh-c05590ce/
single1294/recheck5.log records all 60 byte-identical Level 4 landing
saves, 44 climbs and 16 stair combat turns. No return refused. Case 40
kept both the follower and item links at (12, 17). The README describes
the fallback for rooms with an existing passage on a different side.

The published 477239f1 package reopened the diagnostic Level 5 room
icon in single1296/icon1297 at clock 4276 and 2 HP. CASTLE2 drew 0x9200
and icon 9 at (1248, 576). A separate Level 3 probe at single1297/arch
sent CASTLE2 to zero-sized Level 48. C# preserved all 7,717 bytes. The
Linux release test uses the existing fresh-arch3 fixture for that event.

The published 669c8340 package passed both Firefox stages and reopened
single1297/goblin1298 after four strikes on the returning Level 2 Goblin
at 7 HP, 1 XP, clock 3201. Its fresh Firefox run reached single1298/floor4
at 7 HP, clock 3376. On 3ea8d4da, the Slime strikes match single1298/attack.n
at 1 HP and -9 HP, including the RNG. These are focused checks and
diagnostic saves. Neither unmodified Episode II campaign is complete.

Detached 72685236bb97d9f3cda6f104a98b863db877cafa passed the agreed
gate with 250 managed groups, 7 arena tests and 264 recovery tests.
The verified gate records acceptanceStarted=false. Its undated pending
protocol preserves all 74 attempts. The dfe5396b package reopened
single1298/slime1299 at clock 3426 and 1 HP. On the next Level 3 route
single1299/scene.sav at (16, 20), the native painter drew background
0x9200 then Rat-Man icon 380 at (576, 704) on unrevealed terrain 10.

### December 27 alternate Level 7 route and countdown

Detached dfe5396b08d7e3aa0fe086bd794714df8edc2803 passed the agreed
gate with 250 managed groups, 7 arena tests and 264 recovery tests.
The undated pending protocol preserves all 74 prior attempts and
the verification log records acceptanceStarted=false.

Under ~/.local/state/cotw/fresh-c05590ce/ the 70927fe5 Firefox replay
single1299/rat1300 reopened at clock 4076 with 5 HP. The single1300
restart probe died to a Manticore. Reloading the same Level 3 save
and taking the east stair reached Level 7 at 8 HP, clock 5501.
On b168db0a single1300/repaint1302 reopened at 2 HP after the two
Skeleton exchanges. The original browser failure was the seen bit
set on repaint between attacks. The regression includes that repaint.

The following single1300 diagnostics span builds. On 3d0e300b west1303
used the western Level 6 route, disarmed the pit and returned to Level 7
at 11 HP and 2 XP. On 10dc03ae teleport1304 matches the native Level 8
trap at (39, 14), clock 11301. The same character reached Level 10 in
Firefox at clock 13251 after moving away and back on the Level 9 stair
to avoid a day rollover refusal. Commit fb13c0e7 covers the direct
crossing and the next westward rollover. Original evidence is in
9x.n, check10.n and step.n. The separately cached landing difference
is documented in README.md. No acceptance case was launched.

### December 27 Level 16 story and occupied tiles

Detached 10dc03ae615b38e1fb5b5cc30ddd579d6b4f0ce9 passed the agreed
gate with 250 managed groups, 7 arena tests and 264 recovery tests.
Source and assemblies stayed unchanged. All 74 attempts are preserved
in the undated pending protocol and acceptanceStarted=false.

The single1300 Firefox diagnostic continued on fb13c0e7 to Level 11,
then b9be1dd9 to Level 14, earning Phase Door at 13 XP on Level 13.
After an Adult Red Dragon killed the direct route, west15 reopened
from the same Level 14 save. On 25706fbc floor16 reopened at (9,12)
with 18 HP and 7 mana at clock 23226. This spans builds.

From single1300/shore the southeast attack originally returned 409
on the page 12 tile. CASTLE2 (shore.n) attacks the Barrow Wight and
stays at (30,10). The managed replay now matches its messages, map
hash a7dc673696a2c1492e011091a9ba7e1c36927e6aad0ccb446bb5f0c95c304d03,
clock 24676, HP 18 and RNG 3355b7b2, leaving the story pending.

### December 27 Level 16 crossing to Level 24

Detached 996dfb1802af490572fbd4e76a137c69c2bbaa8d passed the full
agreed gate with 250 managed groups, 7 arena and 264 recovery tests.
The source and assemblies were unchanged. Its frozen pending protocol
keeps 74 preserved attempts and no dates. acceptanceStarted=false.

The single1300 Firefox diagnostic spans builds. In the fresh-c05590ce
state directory, shore-a21d24f0 and west23-a21d24f0 have SHA256SUMS,
routes, traces and browser saves. On 11c0240e the character saw page 12,
lost Dexterity to the glyph, then reopened Levels 17 and 18. On a21d24f0
the first four moves matched CASTLE2 including the mana glyph and Horned
Devil attack. Firefox reopened Levels 19 through 23, disarming the Level
21 pit for two XP. Separate replay of the fall matches CASTLE2 at 11 HP.
The Level 22 Cave Bear regression comes from a separate API layout.

All 33 successive map hashes in single1300/west23.api matched west23.n
through the Level 23 stair. CASTLE2 recorded mana fcff after the Abyss
Wraith touch. On b7b9b5a6 Firefox reopened west24 at (14,9), clock 31051,
13/18 HP, -4/7 mana and 15 XP. No single-build campaign is claimed.

Detached b7b9b5a62d52189796d4eef596c16cc3a1cad65f passed 250 managed
groups, 656 native checks with 171 exclusions, 7 arena and 264 recovery
tests. Source and assemblies stayed unchanged. The frozen board has 74
preserved attempts, no dates and acceptanceStarted=false.

In single1300/routes the Firefox diagnostic reached Level 27, learned
Magic Arrow on Level 26, returned to the keep and equipped the helmet
and gauntlets. Three Magic Arrows killed the Giant Scorpion on Level 3.
The scorpion3 restart has 61 XP, 17 HP and 7 mana at clock 545501.
From that save 95333555555555 failed clearing Level 2 at the arch.
The cache had restored a spare handle without a heap record. Restoring
only allocated objects now reaches Level 1 at clock 545851 in one session.

Detached 2d304fa4442e050ad1f5fdc32e0877cc8cec241e passed the full gate
with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Verified unchanged source and assemblies, 74
preserved attempts, undated handoff and acceptanceStarted=false.

The single1300 Firefox diagnostic crossed the arch twice on efe501fd,
restarted on Level 18 after recovering from 5 to 17 HP, then exposed
a scene refusal at the hall. On 8efc74c1 the hall rendered and reopened.
After 14 Magic Arrow hits CASTLE2 loaded hits14 with Utgardhalok at 7/90.
Two more hits in Firefox earned level 4, Shield and Utgardhalok's story.
The utgard18 restart shows 147 XP at clock 740626. Level 20 reopened at
741201. The fresh-c05590ce/utgard-8efc74c1 directory has checksums for
18 files including the saves and traces. This is multi-build evidence.

Detached 8efc74c1f631b75be15dcc59654d91e9b04a39e1 passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. The
undated handoff preserved all 74 attempts with acceptanceStarted=false.

The single1300 Firefox diagnostic defeated Rungnir on 8efc74c1 (227 XP),
then Thrym on 00d09845 (317 XP, level 5, Heal Minor Wounds). The first
hall24 trace used the preceding package without the Fire Elemental fix.
Phase Door was refused and subsequent inputs killed the character.
Replaying from south24 on d66cfcfc reached near24b with 11 HP, 7 mana
and clock 757751. The fresh-c05590ce/thrym-00d09845 directory preserves
23 checksummed files including the failed trace. These are diagnostic
restarts across builds and do not qualify as release campaigns.

Detached 1f799d4e870811597b1eee054c5dd2b2c04a2f96 passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Verified clean source, unchanged assemblies and
the undated handoff with all 74 preserved attempts. acceptanceStarted=false.

Firefox on 1f799d4e earned Thiassa's page 21 and 417 XP. On b17589fa
the same diagnostic character reached Level 27, defeated three dragons,
learned Lightning Bolt at 692 XP and opened page 23. The successful
path after page23 was surt64, surt87, surt130, approach214, defeated27,
helm27. The surt117 and surt224 diagnostic branches were abandoned.
One separate probe reached page 24 at negative HP and is excluded.
The live Firefox finish showed page 24 with 9/32 HP and 1036 XP at clock
811601. The Helm of Storms persisted in the bag after restart at 811626.
The fresh-c05590ce/surtur-b17589fa directory has 50 checksummed files.
This multi-build diagnostic still needs the return home and proves no
single-build release campaign or Episode I acceptance.

### 2026-12-27 — Fresh character returns with the Helm

Detached b17589faf74a1e1866a8a48783d16059bd36a383 passed 250 managed
groups, 656 native checks with 171 exclusions, 7 arena and 264 recovery
tests. Verified unchanged source and assemblies and 74 preserved attempts.
The pending protocol is undated and acceptanceStarted=false.

The single1300 Firefox diagnostic carried the Helm home across builds.
Level 26 needed remembered-target movement before the Fire Giant's turn,
Level 22 needed a cave bear with a cleared target row, and Level 5 needed
the same cleared row for a Glob. The captured spell turns match CASTLE2
map bytes and RNG. The Level 17 stair probe retained the 20 departing
actors plus 19 restored actors. The entry regression checks the player
only. The separate Level 17 pursuit regression compares the full map
and RNG after loading a save already on that floor.

On 4b2c0174 Firefox reached page 25 at 822201 and page 26 at 824676.
The fresh process reopened the shade save at (3,5), 32/32 HP, 7/23 mana,
1036 XP with the Helm. CASTLE2 emulation loaded it with pages 24–26 seen.
The 144477-byte save has SHA-256
b451ca4abacafff5eabfa490cd1f5f041fdb05ee9d39837a5fa8799d886d0b19.
See fresh-c05590ce/shade-page26-4b2c0174 for 67 checksummed files.
This diagnostic does not establish a single-build playthrough.

Detached d4470d877bef40b655945851ce42814070cb9bdb passed 250 managed
groups, 656 native checks with 171 exclusions, 7 arena and 264 recovery
tests. Source and assemblies were unchanged. The undated frozen handoff
retains 74 attempts and acceptanceStarted=false.

The single1328 diagnostic first reached Level 8 on 4b2c0174. Its early
folders named floor4 through floor7 are all on Level 3. Use the actual
reload logs. The route resumed from that character, reached Level 9 on
2b82c768 and Level 12 on e1694e37 after two trap disarms for 6 XP.
It predates the Manticore correction and is not single-build evidence.
The Level 10 trapdoor test uses a scratch copy separate from the successful
Firefox disarm. See README for the different landing and native load.

Detached 815d889bd719d104e18d2365bd6445adf819ea6b passed 250 managed
groups, 656 native checks with 171 exclusions, 7 arena and 264 recovery
tests. Source and assemblies stayed unchanged. The frozen handoff is
undated with 74 prior attempts and acceptanceStarted=false.

The same single1328 Firefox character continued through Level 16. On
0e2cb9ea the western trap disarm reached 19 XP and a Phase Door led to
the down stair. The north17 and north18 downloads reopened in fresh
processes. Level 18 starts at (54,13), 16/16 HP, 0/10 mana, clock 73601.
This remains a multi-build diagnostic. Separate CASTLE2 replays cover
the fatal Earth Elemental attack, Shadow stair hit, fire glyph and
attacking a Fire Giant standing over a second trap.

Detached 0ad2f56c32dc6a3bda869b8035486957eb54c042 passed 250 managed
groups, 656 native checks with 171 exclusions, 7 arena and 264 recovery
tests. Source and assemblies stayed unchanged. The frozen handoff is
undated with 74 prior attempts and acceptanceStarted=false.

The single1328 Firefox diagnostic retreated to Level 16, recovered
16/16 health and 10/10 mana, and returned through cached Levels 17 and
18. On d7baf8e4 the route reached Level 23 after three Level 21 trap
disarms. On 4ea0a15f north24 reopened at (21,16), clock 383651 with
29 XP and 16 HP. The character spans builds. The cached Level 18 stair
harness retains three actors from Level 17. An independent CASTLE2
reload of the managed landing reproduces the next Phase Door fatality.

Detached 4bfd294dcee39a339dbad94f8dd0b7a785b86f93 passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. The
undated handoff preserves all 74 attempts with acceptanceStarted=false.

In single1328, six more Level 24 disarms brought the character to 50 XP
and Magic Arrow. After Level 27, back1 stopped on a regenerated Level 3
and keepNorth encountered an unsupported Level 2 scene. On a514eeed,
archNorth reached Level 1 and giftTown reopened in town at (28,23),
clock 722451, with 21/21 HP, 15/15 mana, the Amulet of Kings, Gauntlets
of Slaying and Meteoric Steel Helmet equipped. This remains a multi-build
Firefox diagnostic. The next descent encountered a Brown Bear on Level 2.

On a fresh Level 2 return with Level 3 cached, Magic Arrow now retains
the browser exploration mode while a target is pending. CASTLE2 sets its
dispatcher byte to 1. As with deeper projectiles, the browser uses its
pending-target flag so the fresh character can continue moving. The
bearArch regression checks two adjacent hits and retaliation. A second
route kills the follower at range and descends with a spare roster slot.
CASTLE2 reloaded the managed stair save and matched the Level 3 landing
at (43,22), clock 725851, 21 HP, 8 mana, map and RNG.

In the single1328 multi-build Firefox diagnostic, south3b was an empty
input run. On a9c7db4f south3c defeated the Level 2 bear and reopened
at (43,22), 67 XP. The Level 10 Dust Elemental left 6 HP. On Level 17
CASTLE2 killed the player after 2321 in a scratch probe. The regression
now checks that fatal interception and the alternate Resist Acid and
Phase Door route against native RNG. Firefox instead used rr2ppppp,
rested to 13 HP and used p1px on f6b0154d. On Level 18 the character
rested to 21 HP, defeated Utgardhalok with Magic Arrow and learned
Shield. The download reopened at (32,37), 137 XP, 9/27 HP, 17/17 mana,
clock 743276. A separate Level 18 scene probe checks the single mirrored
dragon pass at (54,9) and two mirrored passes at (53,7) against CASTLE2.

Detached be44e46fce0a17d72e3c7ffbff14365a2ca8e54e passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. All 74
prior attempts remain in the undated handoff with acceptanceStarted=false.

In single1328 on f6b0154d the Firefox character defeated Rungnir, reopened
at clock 767676 with 217 XP, rested to 27 HP and reached Level 22 at
(12,51), clock 776401. A separate Level 20 probe after firing and walking
east showed Rungnir tracking the player at the exact turn deadline.

The same single1328 Firefox diagnostic on f6b0154d defeated Thrym, learned
Heal Minor Wounds and reopened at 36/36 HP, 19/19 mana and 307 XP. After
Thiassa's story the Level 24 download reopened at (2,62), clock 783626,
32/36 HP, 6/19 mana and 407 XP. This establishes Four Kings progress
across builds. On a separate Level 23 branch after Resist Acid and Phase
Door, CASTLE2 drew brush 37376 with icons 10 and 11 at (12,8) and (16,10).

Detached 138598910ab5635ded2e83851293ff75a633a97c passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. The
undated handoff retains 74 attempts and acceptanceStarted=false.

On f6b0154d the single1328 Firefox diagnostic reached Surtur on Level 27,
defeated three dragons and learned Lightning Bolt. The bolt692 download
reopened with 11/45 HP and 24/24 mana at clock 792501. After opening the
secret door at (49,14) and defeating the Fire Elemental, elemental752
reopened with 3 HP and 1 mana. Phase Door from that save left the player
at (44,7) with no mana and the next Resist Acid cast proved fatal in a
scratch probe. This branch provides no ending or acceptance evidence.

On 393640f0 the single1344 fresh Firefox character reached Level 3.
A Brown Bear killed the player after two south moves in a scratch probe.
Firefox went upstairs instead, returned to town and closed pages 2 and 3
at the keep. The first browser script timed out waiting for a single
page to close. The audience replay handled both and reopened at (27,23),
clock 5101. A scratch copy taken back to Level 2 at clock 6876 reproduced
a refusal on the north step. CASTLE2 cleared queued direction 3 on that
step, retained 11 HP and reached (12,23) at 6901 with RNG d6987daa.
EpisodeTwoFreshStoryRoute reproduced the refusal before the fix and
passed afterward. The fixed scratch route returned to Level 3 at 8176.

The 1db7d55a Linux package passed both Firefox stages. The single1344
audience download continued through the arch and reopened at (12,23),
clock 6901. This is cross-build evidence. On a scratch return to Level 3,
the displayed stair at (9,14) had no matching connection. The original
dispatcher went to (0,0). C# refused that climb. Investigate why the
symbol appears there before treating this as a compatibility difference.

On the same package, single1345 began at 60/60/60/50 and reopened Level 3
at (11,5), clock 2951. The Hobgoblin and Huge Lizard blocked both exits
to the east. The two first attacks were refused with flags 010f and both
follow-ups with flags 0187. After admitting these records for fresh Level 3,
EpisodeTwoFreshStoryRoute and EpisodeTwoGeneratedPlayerMeleeSelfTest
passed. Independent CASTLE2 probes and C# agree on health 11 and 8
at 3001 and fatal -1 and -4 at 3051, with RNG ee5c5f12 on both deaths.

The single1344 stair at (9,14) repeats the documented single1289
disconnected stair. The HTTP 409 preserved the entire 12,855-byte save.
The earlier Level 20 replay ending still hashes to
9165fd42b43af1413b55c461b8161214e67b4a3414f6c0825ca2af95e190f451.

The single1346 Firefox run on 1c3f21bb encountered the guarded native
room-connection retry on first descent. Reloading the pre-descent
download and retrying with the ordinary local clock reached Level 3.
A north branch matched CASTLE2 after the Gray Wolf fix at 8 and 5 HP.
Firefox went east instead and reopened at (40,24), clock 3551.
The download matched the scratch fixture byte for byte. CASTLE2 uses
the connected stair despite the sign. At 2026-12-27 01:30:46 both
dispatchers reached Level 4 at (24,50), 11 HP, clock 3576 and RNG
2ae3e2d8. EpisodeTwoFreshStoryRoute passed. This is diagnostic evidence.

Detached 393640f057916cdad3be29205d2e9185b0138a91 passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. The
undated handoff retains all 74 attempts with acceptanceStarted=false.

On 4664d522 the single1346 eastern stair download continued to Level 4.
Both Firefox and CASTLE2 reopened at (19,28), clock 3576. A new
60/60/60/50 character in single1347 reached Level 4 at (51,50), clock
3001. The Level 3 Giant Bat probe matched CASTLE2 through both attacks.
Five north steps from north4 lead to a gas trap. The next step at (51,44)
was refused by both the trap and movement checks. The fresh Level 4
route now queues poison and matches the native map, 11 HP, clock 3151
and RNG 979a04e6. The fresh story, generated movement and generated
melee suites passed. These fixes postdate the 393640f0 gate.

Both package checks on 9b92c1f2 passed. The earlier single1347 north4
download crossed the gas trap in Firefox and reopened with 11 HP at
(51,44), clock 3151. Another branch on 4664d522 returned to Level 3 and
found an amulet on the up stair at (17,1). CASTLE2 climbs without pickup.
The fresh story regression now reaches Level 2 at (9,14), 11 HP, clock
3076. The stair harness retains departing actors and the map hashes
differ. Only the landing, health and clock are asserted here.

On 54c95322 the single1347 loot3 download reopened on Level 2 at (9,14)
with 11 HP at clock 3076 after climbing past the amulet. Both Firefox
package stages passed. The new single1349 character reached (30,19)
on Level 3 but the scene failed on descent and restart. CASTLE2 drew
brush 37376 and icon 9 at pixels (928,608) and (960,640). The published
scene path now admits tile 31 with flags 38 on fresh Level 3 and the
fresh story regression checks both draws.

The single1349 restart on 65d86312 succeeded but one step north exposed
tile 31 with flags 34. CASTLE2 drew brush 37376 and icon 9 at (928,544).
On 5b65cbad Firefox walked north, found and disarmed the fire trap and
reopened at (30,15) with 3 XP, 11 HP, clock 4251. This spans builds.

The separate single1350 fresh Firefox character on 65d86312 reached
Level 6 and reopened at (11,4), 11 HP, 5 mana, 3 XP, clock 4926 after
a trap disarm. In a scratch branch a Rat-Man followed upstairs. When
the player tried to descend, the first C# fix allowed the player strike
but missed the Rat-Man's response. The actor can now fight from the
same stair square. The first two attacks match CASTLE2 through 5276
and 5326 with 11 then 4 HP. Fresh story and generated melee passed.

Starting one command earlier exposed a premature attack in c5232e0a.
Do not use road1352 for campaign proof. CASTLE2 climbs without an
attack at 5226, RNG 494d144c. The shared stair combat now excludes
arrival. The pre-climb and post-climb regressions both pass, and a
continuous 9xx probe matches 11, 11 and 4 HP through clock 5326.

On ea7c2b9b Firefox continued the single1350 earned6 save through
443325555q9xx. The climb left 11 HP at 5226. The two attempted descents
resolved combat at 5276 and 5326 and the download reopened on Level 5
at (47,1) with 4 HP and 3 XP. This is cross-build evidence. CASTLE2 also
allows the player to step west and attack the follower from beside the
stair. The two attacks from the west leave 11 then 4 HP at 5301 and 5351.

Detached 9b92c1f2b010c47a73ac00120ba32f7fc4291201 passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. The
undated handoff retains all 74 prior attempts with acceptanceStarted=false.

On 6178cafe both Linux x64 Firefox stages passed. The single1354
60/60/60/50 character reached Level 4 after a lightning glyph and
Rat-Man strike and reopened at (33,32), clock 3101, 5/11 HP and 5/5 mana.

On 6178cafe single1354 reached Level 6 with 3 XP. The Level 7 landing
at (47,3) failed to render. Replaying the descent at 07:26:56 UTC on
2026-12-27 reproduced the failure at clock 12526. CASTLE2 reloaded the
reproduction and drew brush 0x9201 then icon 30 at (48,8). A separate
browser retry generated a different floor and returned to Level 6 for
7 XP, so it cannot verify the failed landing.

EpisodeTwoFreshStoryRoute failed on that save before d7b140ea and
passed after it. Both Linux x64 Firefox stages passed, archive SHA-256
524ab398e4a2b3961645bd0ada6ecde3e735eedbf9821ee4be62c6315462c5c4.
Firefox loaded the reproduced save, moved southwest three times and
reopened the download at (44,6), clock 12601, 10/11 HP, 5/5 mana, 3 XP.
This is a diagnostic replay only.

Fresh single1355 on d7b140ea lost its automatic restart movement to a
Hobgoblin. Reloading the Level 3 save and moving east instead reached
Level 4, then Level 6. Firefox earned 4 XP on a return to Level 5 and
reopened on Level 6 at (22,48), clock 10401. Search refused the stage 2
rescue countdown. CASTLE2 advanced the timer from 10 to 9, clock 11001,
RNG cedc75c9. EpisodeTwoFreshStoryRoute now checks that transition.
The change covers ordinary countdown ticks, leaving expiry separate.

Detached 409898e0f61f8c7fcb605bc18d87c981cfc5e139 passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. The
undated protocol preserves 74 attempts with acceptanceStarted=false.

On 67575370 both Firefox stages passed. The single1355 trap6 replay
disarmed the trap and reopened with 7 XP at clock 11601. Fresh single1356
reached a Level 4 down stair with a pile at (18,1). CASTLE2 began
Level 5 generation but the native probe reached its instruction limit.
On bfcd610c the managed regression verified the cached pile after cold
reload. Both Firefox stages passed and the cross-build descent reopened
at (16,29) on Level 5 with 11 HP, clock 3326. Fresh single1357 encountered
a Cave Bear timing refusal and an unconnectable room on Level 3 generation
before a retry reached Level 4. These are open generation issues.

The single1356 west5 replay of five climb commands against the Walking
Corpse produced 11, 7, 7, 3 and -1 HP in CASTLE2 and managed play at
clocks 3376 through 3576. The earlier scratch replay that climbed back
with 7 XP lacked counterattacks and is invalid.

The single1357 arrival at 07:42:09 UTC involved species 23, a Hill
Giant despite the old Cave Bear refusal text. The native generation
probe hit its instruction limit. CASTLE2 independently loaded the
reproduced landing and synchronized the distant inactive giant at
(37,1) to 2976 on the south step, RNG a5e77f9b. The managed regression
checks the descent and this step. EpisodeTwoFreshStoryRoute passed.

Detached fa6c16f0431b988e880f18ba02385a80bd2fbf37 passed the agreed
gate with 250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 recovery tests. Source and assemblies stayed unchanged. The
undated protocol preserves all 74 attempts with acceptanceStarted=false.

Fresh single1358 exposed all four diagonal landing tiles on Level 3.
CASTLE2 drew brush 0x9001 and bitmaps 24, 23, 26 and 25. After ef1f8ac6
the scene displayed but the seen bit blocked the statue attack. On
e5db702e Firefox reopened at clock 3001 with 2 HP after that attack.
The single1359 Level 4 Creeper replay on 99eaa65a matched the native
death at clock 3601. Both focused groups passed, as did both Firefox
smoke stages on the self-contained Linux x64 archive with SHA-256
43bfe8ed6a4c8da012cc273ad421d43ad603a7d40ab9e168be50aa7715b356d3.

Fresh single1361 on 99eaa65a used Resist Acid, evaded a troll and a
Shadow, and disarmed three traps on Levels 4 and 6. Firefox reopened
bypass6 at (16,30) with 10 HP, 7 mana, 8 XP and clock 18051 after
drawing a Manticore out of the passage. The campaign remains open.

On 99eaa65a the single1361 character learned Phase Door at 12 XP and
reopened on Level 7 (24,58) with 7 HP at clock 20326. The stage 2 rescue
warning at expiry matched CASTLE2 drums on Level 6 and silent removal
on Level 7. With 3ba4f63b the cross-build Firefox replay reached Level 8
and reopened with 20 HP at clock 28376. Fresh single1362 died on the
automatic restart move. The separate south/east Dust Elemental replay
on 5edd1ec9 matched native death at -18 HP and clock 3026 in Firefox.
Both packages passed both Firefox stages.

Single1363 reached Level 5 (35,39) with 11 HP, clock 3701. Six northeast
steps in CASTLE2 show a Hill Giant following the remembered (40,34)
square to (38,34), due 3896, RNG c3caaf78. The updated managed story
regression checks the second and sixth steps, including the sight update
between movement turns.

The detached gate at d6d05d944906bdc36c833e755200e9ea4b87dcbe
passed 250 managed groups, the agreed 656 native checks with 171
exclusions, 7 arena tests and 264 integration tests. Source and assemblies
were unchanged. The undated handoff preserves 74 attempts and
acceptanceStarted=false.

Firefox on 47a96a9c reopened the cross-build pursuit at (41,33) with
11 HP at clock 3851. Fresh single1364 on Level 3 found a visible
Rat-Man east and Gruesome Troll southeast. On 9899bfb2, Firefox replayed
the two separate attacks from the same save and matched CASTLE2 deaths
at -6 and -1 HP respectively at clock 3001. Both packages passed both
Firefox stages. These are encounter checks, not campaign wins.

9899bfb2bbd34c99022497dffa4d3fa86dd49f15 passed the agreed detached
gate (250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 integration tests). Source and assemblies were unchanged. The
undated handoff preserves 74 attempts with acceptanceStarted=false.

4d585d42 reopened the single1365 Walking Corpse replay at 1/11 HP,
clock 3051. On single1366 a disconnected stair led to a pre-descent
reload, then a trapdoor to Level 5. The Level 6 Tunnel Wight replay on
a38b6077 reopened at 9/10 HP, clock 7476. Both packages passed both
Firefox stages.

Fresh single1367 on a38b6077 reached Level 14 at 19/19 HP, clock
292726, with Phase Door learned at 10 XP. The route reloaded Level 8
to rest after reaching Level 9 without mana. Diagnostic output replaced
the deep9 through deep11 text logs. The saves and route list survived.
Separate Firefox checks verify9 through verify11 reopened matching
visible states. Re-serialized bytes differed. This is partial campaign
evidence only.

dc5b232e88842214dc396ed721fa140cb2c018f2 passed the agreed detached
gate (250 managed groups, 656 native checks, 171 exclusions, 7 arena
and 264 integration tests), with source and assemblies unchanged.
The undated handoff retained all 74 attempts and acceptanceStarted=false.

Single1367 continued across packages for diagnostics. It reached Level
15 on dc5b232e, Level 20 on 1b1d8234 after resting from the Level 18
save, and Level 27 on a6622aa6 after resting from the Level 25 save.
On 265a4e8c the Fire Elemental branch matched native death at -17 HP
and clock 973551. The alternate eastern path earned 31 XP. Returning
to Level 26 with four mana before two escape casts led to 44 XP.

Level 26 fire trap at (10,18) on 4ffccd99 matched the fatal turn but
failed to paint. The 73b4ee7e Firefox replay showed flames, Horned Devil
burn and death at -12 HP, clock 999676. The alternative disarm and
three-step continuation on 6e1a5bd2 reopened at (10,16), 13 HP,
clock 1000426. None of these cross-build checks proves release completion.

265a4e8c918a6f653e30a415bb26dd99cfa27ab5 passed the detached gate
(250 managed groups, 656 native checks, 171 exclusions, 7 arena and
264 integration tests). Source and assemblies stayed unchanged. The
undated handoff preserved 74 attempts with acceptanceStarted=false.

Firefox diagnostics continued with single1367 on fd46dc64. The Horned
Devil killed the character at -1 HP, clock 1000476. The single1375
Level 3 scene refusal on that build was resolved on d8439a2b. The
save reopened at (23,14), 11 HP, clock 2951 with the CASTLE2 overlays
at (22,12). Single1376 reloaded before descent following a room
connection refusal. Two Huge Ogre attacks on b35f026e left 3 HP at
clock 3051.

Single1377 reached Level 4 at (31,5) on b35f026e. On 5661556e two
attempts to climb the occupied stair in Firefox left 6 then -7 HP
at clocks 3051 and 3101. CASTLE2 finishes the thief's due attacks
even after a lethal blow. Both focused managed groups and both Firefox
package stages passed. These checks used multiple builds.

b35f026e01aadbcf64a82123aea28fae28221e97 passed the detached gate
on December 27 (250 managed groups, 656 native checks, 171 exclusions,
7 arena tests and 264 integration tests). Source and assemblies stayed
unchanged. The undated handoff retained 74 attempts, acceptanceStarted=false.

Follow-up Firefox checks used browser saves from earlier packages.
On a5be2afd single1378 reopened at 3 HP, clock 3251 after six Kobold
attacks. On Level 4 the Young White Dragon and Cave Bear encounter
ended at -5 HP, clock 3126. On e1a8fbdc single1379 showed Slime immunity
and fatal acid damage at -5 HP, clock 3076. On 5a3c0122 single1380
reopened after the Walking Corpse encounter at 4 HP, clock 3276.
On 9cce6226 single1381 showed the Evil Warrior killing the character
at 0 HP, clock 3326. All four archives passed both Firefox package
stages and checksum verification. Single-build completion remains open.

9cce6226f51d0726ef4e4820d665b3b012387056 passed the December 27
detached gate (250 managed groups, 656 native checks, 171 exclusions,
7 arena and 264 integration tests). Source and assemblies remained
unchanged. The undated handoff preserved 74 attempts, acceptanceStarted=false.

Firefox on fabaeb7c reopened single1382 after Giant Rat kills on Levels
3 and 4 at 1 and 5 HP respectively. Single1383 reloaded before the
first dungeon descent twice. Its western staircase exposed a Bandit
fight on Level 4. Combat matched CASTLE2 on 2d529c6d but the final
scene failed. Firefox on 985af903 displayed the shot at -2 HP, clock
4076. During route exploration the east branch reused the path3.log
diagnostic filename. Browser saves, move logs and routes remain separate.

Single1384 reached Level 6 with 7 XP on 2d529c6d after branching from
the Level 4 stair save to disarm two traps. The e1053a23 Firefox
replay reopened after poison gas at clock 13676, 10 HP, then failed to
render the fatal Skeleton turn. On 8f46a55b the final scene displayed
at -4 HP, clock 13876.

Single1386 reached Level 13 on e1053a23. One Level 7 branch earned
6 XP and exposed a Cave Bear refusal. A separate Level 8 descent
refused species 0 at (13,27). Reloading Level 6, disarming a trap and
taking the eastern secret door led to 11 XP and Phase Door on Level 7.
After reaching Level 13 without mana, reloading Level 12 and resting
led to a fatal Spider encounter. From the rested save, Phase Door and
65 searches allowed a second descent with 20 HP and 2 mana. A distant
Vampire stopped the second move. Firefox on 5d8eb0d2 verified the
Cave Bear death at -2 HP, clock 9126. The first bc1c0a60 packaging
command left an empty directory. The retry passed both Firefox
stages and checksum verification. It reopened the Vampire replay at
(14,10) and a separate descent to Level 14 at (41,54), 20 HP, 1 mana.
These cross-build checks do not establish single-build completion.

8f46a55bd9cbb774f068bcaaf9783671dd658393 passed the detached gate
on December 27 with 250 managed groups, 656 native checks, 171
exclusions, 7 arena and 264 integration tests. Source and assemblies
stayed unchanged. The undated handoff preserved all 74 attempts and
acceptanceStarted=false.

Single1389 on bc1c0a60 reached Level 5 with 7 HP, clock 3451. Firefox
on cb52ed81 replayed the Goblin Fighter attack at -4 HP, clock 3551.
Single1386 continued across packages on d2e10c5f. Resting on Level 14
restored 9/9 mana, clock 216501. The regression fixture rest14Far
is a diagnostic save after 63 rest steps. The browser replay began
from after14 and completed the entire rest. Firefox reopened Levels
15, 16 and 17 with 20 HP and 8, 4 and 2 mana respectively. Three
unseen actors of species 120 stopped the next turn on Level 17.
Single1391 on d2e10c5f reached Level 4 at 11 HP, clock 3001 and
exposed the second Giant Red Ant attack refusal.

### December 27 northern routes and Level 22

The 5fcf48f3 Linux x64 package passed both Firefox stages and checksum
verification (ee9fb795faf75eda7f1abf473d61b3c32750e5e5bafc9e5c720ac349447e5b06).
Single1391 reproduced the Giant Red Ant death at -2 HP, clock 3601.
Single1386 reopened Level 17 at (52,35), clock 218026, then Level 18
at (12,32) with 20 HP and no mana, clock 218976. Reloading recover16
and resting restored 9 mana. The low17 branch reopened Levels 17–20
with 8, 4, 3 and 0 mana. At 1 HP on Level 20 the player escaped to
(48,42) and rested to 20 HP and 9 mana, clock 504051. Firefox reopened
Levels 21 and 22 with 20 and 4 HP. Phase Door then refused an active
Abyss Fiend at (8,31). This character spans several builds.

The bcfbc573 Linux x64 package passed both Firefox stages and checksum
verification (b71ca77208f4e93365e6e756e8d015f104e68f5216fb59ac9e17da43a2ec5cfd).
Firefox replayed single1392's north4 approach and Huge Lizard attack,
reopening at (40,1), 7 HP, clock 3301. The attack fixture is the
diagnostic save immediately after the bite. Single1393 began on this
package and disarmed three traps on Level 5 for 4, 3 and 3 XP. Firefox
reopened after learning Phase Door with 19 HP, 9 mana, clock 11476,
then reached Level 8 with 19 HP and 4 mana.

Detached 5fcf48f356b1b743260d85b829e670c1d632a18f passed the full
gate on December 27 with 250 managed groups, 656 native checks,
171 exclusions, 7 arena and 264 recovery tests. Source and assemblies
were unchanged. The hash-checked undated handoff preserves 74 attempts
and acceptanceStarted=false.

The following Linux x64 packages passed both Firefox stages and
checksum verification. Their focused story-route regressions passed.

- 503bd9fc 86eb36de7038f7342e63d33fddf92c789c078af54548236407abac2bbd022f4b
- 448ee0fe f6218627588c5b1f96af56db4cb97cab4c5cd7512aaeb731e42954b549dc4fc6
- dda893b2 b1c37c8132916cf8ccb64e572b3f20a9dcc2a930add02afb59313e39276d5af6

On 503bd9fc single1386 reopened after Phase Door at (48,59), 4 HP,
5 mana, clock 505051 and reached Level 25 after recovering on Level 24.
On 448ee0fe it reopened Level 26 at 20 HP, recovered 9 mana at
(40,35) and reached Level 27 at (33,41), 20 HP, 5 mana, 11 XP,
clock 867001. No traps on that floor. Reloading replenish26 and
disarming at (38,41) earned two more XP on the alternate branch.

Single1393 reached Level 13 on bcfbc573. On 448ee0fe it rested after
Phase Door and reopened with 9 mana at (45,15), clock 360051.
On dda893b2 it completed the Level 16 search and rested to 19 HP
before interruption. Reloading north16 and walking to (25,21) instead
led to Levels 17–20, reaching (9,44) with 10 HP, clock 364226.
These are cross-build diagnostics.

Single1395 on 448ee0fe reloaded its pre-Level 3 browser download
three times (east, west, south) with the ordinary live clock. The
south branch reached Level 7, then reloaded door5 on Level 5 to earn
2, 4, 2 and 3 XP from traps. Firefox reopened after learning Phase
Door with 18 HP, 9 mana, 11 XP, clock 16276. This is one character
with reloads, separate from the sealed Episode I acceptance attempts.

### Level 21 stair attack and sustained rest

Three more Linux x64 builds passed both Firefox stages and archive
verification. Each passed EpisodeTwoFreshStoryRoute with its new
CASTLE2 regression.

- af8ccd88 0b93a341d5504b64175dc1dfe1e63a6578b572bff1544f36e09bf3052b23f669
- 9c90e183 db039e965f824f4b141506b005cc42ac63a232f7f74ff1c7c99e18fcece136bc
- d4798a21 7d525e12d6dc222ac6545b105eec661c510aafa97c61c11df542ed393d41feb0

Single1393's fresh21 Search exposed an unseen Vampire and a Horned
Devil on the player's stair. The Vampire change alone left 9 HP.
With the stair attack Firefox and CASTLE2 both ended at -4 HP,
clock 418501. Reloading deep19 on dda893b2 and resting before descent
instead reached Level 26 with 19 HP. On 9c90e183 Search and mana rest
reopened at (52,42), 19 HP and 9 mana, clock 720051. Firefox then
reopened Level 27 at (53,52), 17/17 HP and 5 mana, clock 720401.
Single1386 separately reached 33 XP after seven Level 26 disarms.
A second consecutive attempt at (10,45) was refused on a trap trigger.
Searching between disarms avoided the trigger and earned 4 XP.
The refusal remains open. The Ice Devil killed the player during the
next branch at (6,38), clock 876276.

Single1395 reached Level 15 on 448ee0fe. Returning to far14 exposed
a species 23 refusal on rest step 55. The fixture starts after 54
diagnostic steps. Firefox on d4798a21 replayed the full rest from
far14 to clock 360101. After two Firefox session startup timeouts,
a scratch 100-second socket timeout allowed a fresh process to verify
the original download at (7,30), 18 HP, 9 mana and 11 XP. These
campaigns span builds. Single1399 began on d4798a21 and its Level 3
download reopened at (38,12), clock 2951 after a similar startup retry.

Detached dda893b2a1625bdcaf2d565754a3bf4ef117a50a passed the December
27 full gate with 250 managed groups, 656 native checks, 171 exclusions,
7 arena and 264 recovery tests. Verified unchanged source and assemblies,
74 preserved attempts, no dates and acceptanceStarted=false.

Single1393 earned 41 XP on Level 27. Firefox restarted the earn27k
download at (5,28), 17 HP, 1 mana, clock 881726. The earn27c restart
used the same download after Firefox startup timed out.

Single1399 disarmed two traps at (38,13) and (37,13) for 8 XP on
d4798a21. Both cleared thresholds retained flags 0x3e and no object.
On 3d21f444 both moves matched CASTLE2 maps. Firefox crossed south,
disarmed at (38,14), learned Phase Door and reopened with 20 HP, 8 mana
and 12 XP, clock 7376. The Linux archive passed both Firefox stages
and SHA-256 5d5e5b1fba4433b49f0e4bdbf345dd4d9087136f30556ca0f8f7ca43a24701b0.
The stairs7 download reopened before the Level 8 refusal, clock 10576.
At 11:02:20 the direct CASTLE2 generation probe produced a different
landing. The 8082c414 arrival assertion covers C# continuity only.
CASTLE2 independently reopened the generated C# save at (40,51)
and matched the subsequent Search at clock 11201, including RNG
and map. Direct generation parity is unresolved.

The e984f733 package passed both Firefox stages and SHA-256
8e75099e76c0162063cfaa7a386c345250189efcbf0653417fe32899327d15bd.
Single1395 reached Level 21 on d4798a21 after recovering on Level 14.
Reloading heal15, resting and casting Phase Door exposed a premature
Search interruption. Firefox on e984f733 matched CASTLE2 at 396576
and reached Level 16. The separate southward walk from mana15 still
showed a map difference after step two and an unsupported arrow trap
on step three. Neither branch is a single-build campaign.

The 91d5bae5 archive passed both Firefox stages and SHA-256
7c8802de3efd41ee86d50bd4cb697ba34b35073d0d817fda33e5266e77f4fb9b.
Single1395 reproduced the Spiked Devil death at clock 428201, -4 HP.
Single1402 started fresh and reopened east5 with 4 XP from a disarm.
Single1399 reached up9, then rested at stairs7 and reached late12.

On single1395 the isolated Level 15 arrow hit from arrow15probe took
3 HP in CASTLE2. The original three south steps from mana15 took 4 HP.
The second step depended on species 120 synchronizing its clock before
wandering. After e2659b87 and 01abb8ec the maps match all three steps.
Firefox reopened arrow15 with 14 HP at (23,22), clock 396401.
Both Firefox stages passed on 01abb8ec, archive SHA-256
ee0ac49fee65fabc24db8e2d2e7eafd070f982b843a6f880b318e48d6068c8de.
Single1403 reached north8 on that build, 11 HP, 0 XP, clock 5026.

Single1399 rested on Level 10 and reached rested12. On f2946e89
Search moved the Hill Giant and the Brown Bear attacked from the
shared stair. Firefox reopened bear12 at 6 HP, clock 216501, matching
CASTLE2. Reloading rested12 and escaping reached hill14 at 10 HP,
2 mana, clock 216951. Both Firefox stages passed, archive SHA-256
b52e23d6b786b6732f27ed8f125f5783affb37ae4426b7be97dbd70142a9e236.
The separate pursuit12 reload in CASTLE2 synchronized the Hill Giant
from 216756 to 216751 without a random draw. The 68fc4953 regression
checks the actor clock directly. These branches are diagnostic.

Detached 91d5bae5e93f88754eb7e995ca96f3948de1a1f0 passed the agreed
full gate on December 27. Managed 250 groups, native 656 checks with
171 exclusions, arena 7 and recovery integration 264 passed. Source
and assemblies stayed unchanged. validation-91d5bae5 holds the verified
gate and undated handoff with all 74 preserved attempts. Acceptance
has not started. Later fixes require their own gate.

On e8eddece Firefox reopened single1403 fight8 after the Goblin Fighter
exchange, 11 HP, clock 5126. Both Firefox stages passed, archive SHA-256
67e8f7cc378efef16cfa15bc2d9c7f90e7ccd669984ed229c1acd88453d3c05b.
Single1405 started on this archive and reached north4.
On c885b208 Firefox reproduced the single1399 hill13 Dust Elemental
death at (34,4), -11 HP, clock 217101, including both attacks after
a missed strike. Both Firefox stages passed, archive SHA-256
ff34f75e1e3f29f0266725b23acfaacfbf14c5fb95345d5e2faf8f7a3782db36.

The 17ab017b package passed the standard two Firefox stages and checksum
e30797567f7e5c499f0b279119f51a001e4e1a9cde27c3d30c8e0d477ec56fe3
but refused single1405 town4 at clock 3301. The first test had exercised
the development renderer. e057187f removes those fallback changes and
checks ReadExecutableScene directly against CASTLE2 paint operations.
Its archive passed both Firefox stages and checksum
ee00e79e5d184ff88ea10837384d39a4fb41e74bd30c8cff58a51e95e0412626.
Firefox crossed the same tile, fought the Huge Lizard and reopened
townfix4 with 4 HP at (22,29), clock 3676. The separate alert Creeper
and Huge Lizard strikes matched native at clocks 3526 and 3676.

Single1407 stopped on the Level 2 descent. Its before-level3.sav
matches fresh-north-giant3 byte for byte. At 2026-12-27 11:35:28 UTC
the Level 3 room at (29,26) has objects across its north edge on row 25
and no other open passage. The original retry has no empty candidate.
For a fresh room below the fixed town area the managed scan skips the
occupied side, retaining the target and length rolls and checking each
other corridor for obstructions. The no-safe-path refusal remains.
The managed regression checks the resulting map and published scene.
An independent process reopened the save at (6,15), 11 HP, clock 2951.
This is a safety difference, with no native generation parity claim.

Detached 17ab017b0646c789e7759e54ac0e9e25de8a6308 passed the full
gate on December 27 with unchanged source and assemblies, 250 managed
groups, 656 native checks, 171 exclusions, 7 arena and 264 recovery
tests. The undated handoff preserves all 74 prior attempts. No acceptance
started. The separately observed published town4 failure makes this
revision unsuitable for release despite the passing standard gate.

On 202c5071 the archive passed both Firefox stages and checksum
5c397d0c3e96fd602ee0a8a5a38ccda0f1e7bce4d18e94e7f08c9dbfd37270f4.
Firefox moved east and reopened the generated single1407 after3 save,
and single1408 dustplay5 reopened with 1 HP at clock 3926.
Single1409 started fresh on this archive. Two Level 5 disarms and
one Level 6 disarm earned 10 XP and Phase Door. After rests on Levels
9 and 11 Firefox reopened full12 with 17 HP at (4,2), clock 216651.
The next 44 moves reached (48,6), 12 HP, clock 217751, matching CASTLE2
health and map. Firefox could not display tile 32/35 at (48,7).

## Level 15 routes and the Level 16 restart

Detached 925f6549668fe6fc8b2770eb5847ea6fbe1a81b9 passed the agreed
full gate on December 27. Source and assemblies stayed unchanged.
The gate covered 250 managed groups, 656 native checks, 171 exclusions,
7 arena tests and 264 recovery tests. The verified undated handoff
preserves 74 attempts with acceptanceStarted=false.

Each Linux x64 archive below passed its checksum and both Firefox stages.
The single1409 saves span revisions and include reloads. They document
gameplay and restart coverage only.

| Revision | Archive SHA-256 | Firefox evidence |
| --- | --- | --- |
| 925f6549 | cf19259c8f5131f196dfed1aff982f4e7bccc019e9cd57898dc8c6a6d7b99942 | The secret door beyond full12 led to past12 on Level 13 at (29,45), 16 HP, clock 219826. After rest the character reached Level 14. |
| 37829819 | 44402091e4755d89b4bf2fece0bc2c49067e517771724f502bf736ea41bc7aa0 | Rest restored 7 mana on deep14. Level 15 reopened at (25,21), clock 399251. The separate single1410 Bandit counterattack left 4 HP at (41,57), clock 3951. |
| d547b537 | b53529989414be54d3c474cec717d5d3540cde13ac9037a3264bf5b7b269ab78 | The acid and pit traps left 14 and 12 HP. Beyond15 reopened with 13 HP at clock 399626. |
| 304807b4 | 30ce85375e68b0bef1c15838e480ff97e885ff29c918f59ced46d1b712c8967e | The Ice Devil killed the character at clock 399676 with −3 HP, matching CASTLE2. |
| 0c2d474d | 50a53c68c08067d7c0d129b5ce832c36e8602d6c4d45bb7b8be28ecfb5497e03 | Northwest from deep15, slowing gas and the Very Old Blue Dragon left 7 HP at (16,12), clock 399587. Returning to deep14 and spending five mana left two mana at reserve15. |
| 32eced42 | bed8f313bc8a0de2e950dfc0abe56e84c2bccd1a5db7c75046cc75cd81e5b725 | Search advanced the Horned Devil at (5,42) to (9,42) in CASTLE2. The regression checks the map and RNG at clock 399176. Two Phase Doors and four southwest steps reached the stairs. Firefox reopened reserve16 at (12,5), 17 HP, 0 mana, clock 399401. |

## Level 16 chamber through the western Level 19 arrival

The following Linux x64 archives passed SHA-256 verification and both
Firefox stages. All single1409 branches below used the same earned
character. These are diagnostic saves spanning builds.

| Revision | Archive SHA-256 | Browser result |
| --- | --- | --- |
| 1121d401 | a4a7e21fb655ac7230c1b20201575ee342dbc771b050ea4e7fc596adb7788b2a | Single1414 died on the second Creeper attack at clock 8326, matching CASTLE2. Single1409 reached 17 XP after two Level 16 disarms and reopened bridge16c with 17 HP. The east approach failed to render at (50,12). |
| 1e3b23ec | c22f524b4ddfc3881a69aaa732d15c35256e417ca31b986c84ed64db6792eb3d | From paint16 the repaired route reached east17b, clock 406101. A third disarm and the south stairs reached east18 at (2,59), 19 XP. A separate northern rest from east17b restored four mana at (14,8), clock 480676. |
| f0b06628 | f113bbad0fed1abcc3dabe23abba5657486aba8926c282f19fdead5bb02aecee | At east18 the Pale Wraith branch ended with −9 HP at 408501. The southeast fire trap branch reopened with 6 HP at 408476. From northrest17 the other stair reached north18a with 17 HP and two mana at 481926. |
| 0a07a67d | d5258db92774cdde5ca377d783c0816b772dbc9c8f42f01de2cfaf2318a89247 | From beforeWest18 Firefox crossed the western chamber and reopened west19b at (12,52), 7 HP, two mana and 17 XP at 483551. |

The independent fresh single1419 run on 0a07a67d reached Level 4.
The arch at (12,24) required drawing icon 316 over icon 29 twice.
The fallback error instead identified an unrelated hidden trap. Both
the northeast and western approaches stopped on this build.

The 1a7a6fd4 package passed both Firefox stages and checksum
ddc71e1c8414b2e337b785bf889fbd556cb5e367871391fb62bbab1fc91b4e67.
Reloading west4 and continuing through the formerly refused arch frame
reached west5b with 9 HP at (35,18), clock 3626. This continuation spans
builds. From single1409/west19b two Phase Doors escaped the dragon and
Firefox reopened escape19 at (14,41) with 8 HP and no mana, clock 483651.
The next Search regression checks the CASTLE2 map and RNG at 484251.

Detached 1121d401c74acd08b2c6237336c15fbe1f729662 passed the agreed
full gate with unchanged source and assemblies, 250 managed groups,
656 native checks, 171 exclusions, 7 arena tests and 264 recovery tests.
The verified pending handoff preserves all 74 attempts, without dates
or registration. acceptanceStarted=false.

## Fatal drain and the Level 23 approach

Each archive passed the checksum and both Firefox stages. Single1409
continues across builds with reloads.

- 9965914b, SHA-256 21c96e2d488ea998a70e745f34940c8bc44a84893d8ff670c990056a87efe2d5.
  Single1419 head5 reopened with 6 HP after the Kobold counterattack.
  Single1409 restEast19b reopened with 17 HP and two mana at 531101.
- 625b7065, SHA-256 54b45653af2f9952d68016418d481c5076466dfcb158bb53f04e1a31925588e0.
  On a separate diagnostic branch the Eerie Ghost reduced Dexterity
  below zero. CASTLE2 stored effective Dexterity zero and phase 4 with
  17/17 HP. Firefox displayed “Killed by a fatally low Dexterity” and
  disabled saving at 533751. The surviving branch reached Level 20 and
  reopened west21c at 541151. A separate fresh single1422 reached
  Level 4 and could not attack the Rat-Man on its up stair.
- 5945f516, SHA-256 b9042dd73555dfe52d6f7e2a18b7cf84bab3ad34b26c39620206242453ccd7f1.
  Firefox reproduced the Rat-Man death at 3051, −4 HP. Both single1409
  Level 22 arrivals reopened. Rest and disarm on rest22d led to earn22d
  with 20 XP and full HP and mana. Firefox reopened east23d with 17 HP
  and five mana at (39,32), clock 722626.

The refused Level 22 arrival at 2026-12-27T12:40:36Z has a separate
managed regression. The newly awake Frost Giant retains its target
(58,17) and waits for its deadline. The published run generated a
different layout. Native generation parity is unverified.

### Level 24 pursuit and detached gate, 27 December

Detached 9965914b1ac706fe8ba04ebf10e4533c4022cbe1 passed the agreed
full gate with 250 managed groups, 656 native checks, 171 exclusions,
7 arena and 264 integration tests. Source and assemblies were unchanged.
Verified the undated handoff hashes and all 74 preserved attempts.
Acceptance remained unstarted. The following later packages passed
archive verification and both Firefox stages separately.

- 82002c46, SHA-256 f58e238367b8ef13c82571461518eb4ef92877110b3362e1964e502ed8f3fb9f.
  Single1409 reopened frozen23 at (45,26) after the Ice Devil freeze
  and Phase Door with 1 HP and four mana at 722676.
- c74089b4, SHA-256 2e3a9b64fc94c18702f7db178e86ce2b9006115e2baa0068a7780a3cce94b8fb.
  Walking from east23d reached east24d at (8,28) with 17 HP, five mana
  and 20 XP at 723276. Separate fresh single1425 fell through a trapdoor
  to Level 4 at (17,42) with 11 HP and five mana.
- 4e00e21f, SHA-256 a191c65827067cb76cf516c5b58bdc91a79acd49d1e1a32231bb50929494e5df.
  Single1409 reopened phase24e after two relocations at (8,26) with
  17 HP and three mana at 723501. This remains a multi-build diagnostic.

### Level 27 arrivals and Level 3 Search, 27 December

Each listed Linux x64 archive passed its checksum and both Firefox stages.
All routes here are diagnostics. The two late-floor characters span builds.
No new acceptance window, earned winner or single-build completion is claimed.

| Build | Archive SHA-256 | Firefox evidence under fresh-c05590ce |
| --- | --- | --- |
| 4e00e21f | a191c65827067cb76cf516c5b58bdc91a79acd49d1e1a32231bb50929494e5df | Single1409 reopened south25e and south26e. Single1426 retried the guarded first descent from the original before-level3 download and reopened retry3 and north4. |
| e7b380cb | 0c44ba9d4ab3841a8502c3b98cb3570ee702d33746e1a5691d3f46367295b888 | Single1409 door25f reopened after the door was smashed. CASTLE2 painted resources 28 then 321 over the background at (24,18). The separate pass26f branch reopened at (49,42). |
| 1db325e7 | dea789fbb0d44aead2d6c2f9d06756574744d6274ab0d99169e754093c13cb95 | Single1426 fatal4 matched the Large Snake death at 3101, −1 HP with saving disabled. Fresh single1428 reached north4 and returned to back3. |
| 28422667 | ce8e55aeb77f6f62ac698eddde8cef2272a02b78501b8a15b184a6b56beb0420 | Single1409 reopened north27g at (25,45), 17 HP, zero mana, 20 XP at 725451. A separate pursuit regression matched all 20 native map hashes and ended at 15 HP after a statue hit. |
| 9b082560 | 48f06cd2c5e9368a0c85c241e5679cb3418429449c39efb5b0dc68e8c1e60f10 | Single1428 fatal4 matched the Manticore death at 3126, −3 HP with saving disabled. |
| f74d3bf1 | 0909d650b0893a7efa0cc1a16b126cccf5f615bec09bdf2060862ac29ea59afb | Single1409 reopened fire27h at (17,55), 6 HP at 725976. Species 5 remained at (27,5) with deadline synchronized to the clock. |
| 019f6986 | 70613a13b96b4e5175847097254ebab44fbfef0d5002ee0b5a07bf8b0c70b250 | Single1428 fatal3 matched the Gelatinous Glob death from glob3 at 4001, −1 HP with saving disabled. The earlier Search timing differs on the route to glob3. |
| 8aafe37e | abda2e83be09222ccea938c825aeef6fa814662d4213241b162d59955b662b6f | From single1428 search3, distant movement no longer interrupted Search at 3401. Firefox reopened interrupt3 at the native 3551 with 11 HP. |
| 63a79dd1 | 792a622f2ce25194564269ea79f6632ce0d8450ad509f978071eddb0233d2b0f | Single1393 reopened east27m with 44 XP and west27n with 47 XP. Disarming the trap at (21,5) on the second try earned Magic Arrow. Firefox reopened arrow27n at (22,6) with 50 XP, 22 HP and 11 mana at 958776. Single1434 separately died to a Rat-Man during the restart movement probe after saving Level 3. |

Detached 9e204e66ace9fd8c2d27d65754152ea294b3c812 passed the agreed full
gate on December 27 with 250 managed groups, 656 native checks, 171
exclusions, 7 arena and 264 recovery integration tests. Source and
assemblies were unchanged. The undated handoff retained all 74 attempts
and both file hashes verified. Acceptance remained unstarted. This gate
predates e7b380cb and the subsequent corrections.

The stair27n return on 423b534a is a managed cached-floor regression.
CASTLE2 reopened its Level 26 landing at (6,59) with 2 HP at 959851,
matching map and RNG. Direct native stair emulation retained the Level 27
roster including the Abyss Fiend and ended at −1 HP. Direct stair parity
remains unresolved. This branch cannot establish an earned campaign.

### Cached ascent and Level 22 encounters

Detached edf8cd14087c43e2421f7beea5059f5e2464e648 passed the agreed full
gate on December 27. All 250 managed groups, 656 native checks, 7 arena
and 264 integration tests passed with 171 exclusions. Source and assemblies
were unchanged. Verified both undated handoff hashes and 74 preserved
attempts. Acceptance remained unstarted. Only the first package below
predates this gate. Each package passed archive verification and both
Firefox stages. These diagnostics do not establish a campaign win.

| Build | Linux x64 archive SHA-256 | Firefox evidence |
| --- | --- | --- |
| 423b534a | 25ee46a503eff2f6df16551509ec9d92b3c3cf784ae19a7b7bb1140184213844 | Single1393 reopened return26n with 8 HP and upper25n with 8 HP. Single1435 reopened north5 and found a secret door to east5. |
| 57610337 | 88fc3e1dc051828341c6347080b54ce2c5ed3f593e6dc03ca55b68759c6cfd04 | Single1393 fatal25n matched the Very Old Blue Dragon death at 963451. The alternate east25p route reached upper22q with 17 HP at 976676. |
| b1105f1a | 8782ba0f16938a2cee9b6829bb867315f4315e2cf0a5522f26fed1b40cfc3705 | Single1435 rat5 reopened after the two Rat-Man swings at 8651 with 9 HP. This branch crosses packages. |
| 8d7be4ec | 46fab5c1eb998854267e8c260b85734745b16648f0929269d28084cc72bc85dc | Single1393 fatal24p matched the Ice Devil death at 973126 with saving disabled. |
| 4208b8a9 | 78775ba48bc79b4fd2263a2dce8c59c9d068ce410900feebf763ee36ae941651 | North22s reopened at (15,14) with 7 HP. Corner22s recovered to 14 HP at 981126. |
| 86f2ec9d | bb7d6d46019179d829905a02eb34904243b8baa9930cbe432b8cac8b1d6ab87e | Drain22s reopened after a resisted Barrow Wight attack with 7 HP at 977176. |
| bc64f998 | e226334807d6db1aef4fa76dfb7e4c964ee2d1975f2e8c26f9b68e868c8ba155 | Sleep22s reopened at 977801 with 8 HP. East22t reopened at (28,5) with 15 HP. |
| 79a7676f | a70b870ae663b92d0e9189941074335645ec347b6b033677f21b156d52cfb32c | Wight22t reopened with 15 HP at (13,13) at 981726. |
| 09fe92ff | 82a2923af8d5cee42283f3b27841ed3eda06ff1c5e84cc447792b85e9d4d2a2d | Wall22u reopened at (47,11) with 18 HP, clock 983401. Native paint repeats the background and Spectre at (47,12). |
| 3fb1ba9b | 3054536009c14f483701703e1d612bea6c49197e3815fc77945a361389db96dc | Frost22u reopened at (48,13) with 14 HP, clock 984276. Native paint repeats the background, smashed doorway and Frost Giant at (48,12). |

### Level 4 stair combat and Level 22 pursuit

Each Linux x64 archive passed checksum verification and both Firefox stages.
The following are separate browser diagnostics across builds. No acceptance
attempt was registered. The original executable and C# agreed on the two
fatal sequences, including final HP, clock and map digest.

| Build | Archive SHA-256 | Firefox evidence |
| --- | --- | --- |
| b5720dd9 | cb7c4d244990cfdadf34ed973d2488d87a8bcd9d69cf1d7dfd2298b04d87c8c1 | Single1444 fatal4 ended at -2 HP, clock 3151, after the Bandit fired and the Rat-Man killed the player. Single1445 gas3 and north4 reopened with 3 XP. |
| 1e24755d | 483921d56624076db6283b48d90a373a310d63158095e5c138363782460d69ce | Single1445 evade4 reopened after the Goblin Fighter evaded the blow on the stair, 4 HP at 4251. |
| fed5ff94 | 7e501c0b5bc69b56f6090ce78316be6623ea542ff2fa36725bc2bdbcf4903ab6 | Single1445 block4 reopened after the shield block off the stair, 4 HP at 4326. |
| a83fd578 | 5dcd8b5d3f8cef906554960c9bfa8b8cd7b7d13073fc9266650b55f63985bd4c | Single1393 search22v reopened at 983951. The east22t branch reached mana22v with 22 HP and 1 mana at 1008001. After Phase Door, bear22v reopened at 1009351. Two swings south ended in death by Spectre at -8 HP and 1009451 with saving disabled. |

### Level 4 Slimes and Level 5 thief

Detached aa76a262966a5361a80811d0f8f0ce358b2aa31e passed the agreed full
gate on December 27 with 250 managed groups, 656 native checks, 171
exclusions, 7 arena tests and 264 integration tests. Source and assemblies
were unchanged. The verified handoff retained all 74 attempts, with both
hashes checked, no phase dates and acceptanceStarted=false. The following
later builds each passed archive verification and both Firefox stages.

| Build | Linux x64 archive SHA-256 | Evidence |
| --- | --- | --- |
| fe1eed79 | 72e0c1aee74f491ebe6d80a95c6d7968a017c3489259b4225398824154381ec0 | Single1448 stair3 at 1993-08-07 14:22:09 landed on the Slime with 8 HP at 3026 in CASTLE2 and C#. Live Firefox generated a different landing at (25,44), then reopened north5 and south5 at 11 HP. |
| 03eeb790 | 6dd43c02d6dfcadca45aa3f5bcd4c3eebb7997b947665f0b67c2c92285f9278c | The fixed-clock eastward attack met immunity and both acid attacks. Managed and original HP reached -4 at 3076. |
| 715b5651 | a1b6b5f4a70f4218d70f66eea4741077ed963bc5a14cf15aa77bc64586d2e47c | Single1448 thief5 reopened with 11 HP after the purse message at 3626. |
| a9bfaf89 | a5c7526d94564b2e807121e51be3211f5e280b8530ffa7625d1ba8751f81c3e3 | The managed south5 replay matched both retaliatory hits, map and RNG. The rendered target still required separate coverage. |
| be7cbac6 | 14b96a6ea8d73d607b5b26dfde8f1313ebdcb619f4db6e501b42cb2dd0ea6314 | Single1448 fatal5 matched CASTLE2 at -1 HP and 3676 with saving disabled after one southeast attack from thief5. |
| ac51aa6d | 98c9dea5359694fc47a7b9155c3c8ae88aac3e0ea1247f76725d35856b065ffc | Single1448 fatal5b matched CASTLE2 at -2 HP and 3776 with saving disabled after Search and two southeast attacks from thief5. |

### December 27 detached validation and pending Episode I registration

Both 1a25f3651676e022682c241a26055ed2a5f428b4 and
0f092a67dc64897990df7ad57459b2ee0a49c9ea passed the agreed gate.
Each ran 250 managed groups, 656 native checks with 171 exclusions,
7 arena tests and 264 integration tests. Source and assembly checks
passed. Both undated handoffs retain the same 74 attempts and report
acceptanceStarted=false. No seven-day window has been opened.

For validation-0f092a67 the verified-gate.json SHA-256 is
cbeb09ce28fbb4bc94e119b81629ea2ded16741c142e98f2f0eeba95d25efcf3.
The pending-protocol.json SHA-256 is
7a1bb4cc91e00acfeec4887f97a86f8d27ddf5c936383de5b02f04bb6fe04c86.

### Level 8 dart and interrupted Search

Single1454 reached north8 on ac51aa6d with 6 XP after disarming traps
on Levels 5 and 6. The eastward step had refused a kind 6 trap.
CASTLE2 and 3854a40c both missed the player with the dart at tick 12201.
Firefox reopened dart8 after the return step at 12226. The 3854a40c
Linux x64 archive SHA-256 is
0aa36c4bcd9d2dc62891db07d66e9602e0c4769dd11be467fd1218eee55e8b3e.

Five steps south from north8, distant movement interrupted Search after
50 ticks. CASTLE2 completed 600 ticks. Build f8eb1781 matches the original
map and random state at 12901. Firefox continued from dart8, disarmed the
dart, found the secret door, then disarmed the next trap and learned Phase
Door. The phase8 restart showed 12 XP, 19 HP and 10 mana at 18476.
The f8eb1781 archive SHA-256 is
310d8772098fe658eb4f54c6558f33f28f154639c619c1c4c13131c4823f792a.
Both archives passed checksum verification and both Firefox stages.
This diagnostic crossed builds and does not count as a release campaign.

### Level 9 scheduling and Level 11 encounters

Single1454 continued across these Linux x64 packages. Each archive passed
checksum verification and both Firefox stages. These checkpoints are
diagnostic evidence only.

| Build | Archive SHA-256 | Firefox evidence |
| --- | --- | --- |
| d0a10e79 | 2eede5800470a20ca89d658f0a45535edcee6b82187f2b8f651f0029647c0aa8 | The distant thief clock advanced on Level 9. North10 and north11 reopened. Rest11 recovered to 19 HP and 2 mana at 56976. |
| 7e953602 | 4e57022113bf86be6996399f163a0404273f0fb5ee52697d8673780e11fac9b5 | Door11 reopened at 57726. CASTLE2 painted the background, smashed door and actor twice at (10,17). |
| 07a7a382 | da141d3b4f7392a69b1737af99e982c9d450a5030b0a98a08b4434928b818c5b | Fight11 reopened at 57201 with 15 HP after the Gruesome Troll retaliated. |

### Authorized Episode I v4 B/D0 terminal result, 27 December 2026

The detached gate for b9a800d61c6d549f9bca793072fcb52dad7084ab passed
250 managed groups, 656 native checks with 171 exclusions, 7 arena and
264 integration tests. Its undated handoff was verified before registration.
It predates the following attempt. Its 74-entry history is now incomplete.

The separately authorized build 0f092a67dc64897990df7ad57459b2ee0a49c9ea
ran B/D0 in the window 2026-12-27T15:59:42Z to 2027-01-03T15:59:42Z.
The preflight protocol digest was
3b591e32a3018ed29732bf662723e75dc6cfc02e177b4b2c6c6c9f6b079f6638.
Exactly one new character used 19,446 intents, 7 loads and 7,706.69 active
seconds. The controller stopped within budget at the bounded boss re-entry
guard after recovering on area 20. The result is unmatched-stop. No winner,
ending save or fresh-process ending proof was earned. D1–D3 remain reserved.

Under ~/.local/state/cotw/candidate-0f092a67-v4/B/D0 the verified hashes are

| File | SHA-256 |
| --- | --- |
| terminal-seal.json | 8a450b51783ea60ffbd96c5ef8b304d89f9489c8c0109c8f49f05e8ccd983bbb |
| final-report.json | 30d2e2f7725aca87d1e4ae9ef9b7a0d9b5c859db1a1b7b592b5b4fd77e4f47eb |
| artifacts/deepest.sav | bbd523cc41dd5fc8cd4cc1690298f036b67aef11478612fb4fe3dffffd3187a2 |

The 76,640-byte checkpoint is at (52,10), level 5, 452 XP, 36 HP and
21 mana. Use a copy for diagnostics only. Preserve the report and seal
alongside all prior evidence in any future board. A new attempt requires
a fix, full validation and separate authorization.

### 2026-12-27 — v4 checkpoint replay and Single1454

The copied v4 checkpoint loaded with Hrungnir at (17,40), 90/90 HP,
handle 24638. His inventory contained the Amulet of Kings (24652,
type 5 subtype 10). The scene, records and action snapshots are in
~/.local/state/cotw/diagnostics/area20-v4-0f092a67/{replay,guard}.
The first continuation died on the fourth arrow at request 600.
At (32,36) the player had 21/36 HP, 13 mana, two adjacent guards and
a 72 HP boss. The boulder, Goblin Fighter and Gray Wolf took 24 HP.
The native comparison matched. The regression failed on that shot.

Breaking off a wounded volley near a guard unless one hit can finish
the boss let Phase Door and healing restore 36 HP. The revised trace
reached the sealed bounded re-entry stop at (20,29), 12 mana, boss
85 HP at (40,38), 754 requests and zero reloads. No mismatch reported.
The second diagnostic omitted intermediate checkpoint exports.
Neither continuation earned an ending. All 265 integration and 7 arena
tests passed. No attempt or budget was reopened.

Episode II commit 65c7a94f passed the story and melee groups and both
Firefox package stages. Road1460 SHA-256 was
bc39c727358cf58aa7d7036364dfe16af202d7e0e3c4620d0432354dc4c40b9f.
The Level 12 Pale Wraith branch restarted at (33,20), clock 75626,
19 HP and -2 mana after native drain. The separate stairs branch reached
Level 14 (42,51), clock 147801, 19 HP, 2 mana and 16 XP. Single1454
spans builds and remains diagnostic.

Single1454 reached Level 15 and restarted at (43,59), clock 148126
on Road1461 (c91294ca). The Level 14 return fixture isolates a subsequent
interrupted rest. CASTLE2 loaded the C# return save and matched clock
148326, RNG d3dc07f7 and the map hash after rest. The uninterrupted
emulated stair transition plus rest instead gave RNG 2c38a439 and two
different object cells (4,6) and (14,52). Cross-stair parity remains open.

### 2026-12-27 — verified 09756378 candidate, awaiting authorization

Detached 0975637890d98c2f523b502f260ebd97887614a2 passed 250 managed
groups, 656 native checks with 171 exclusions unchanged, 7 arena and
265 recovery tests. Source and assemblies unchanged. Prepared browser
ending and clean distribution passed. No earned ending or registration.
In ~/.local/state/cotw/validation-09756378 the verified-gate.json SHA-256
is 674e939fd577add34d631be70af501861d486bd5d6fb9334c3df39fd82266521
and pending-protocol.json SHA-256 is
c403b399b1dc230e3703650e2c2b0bd3e43636b9cf8648f09d3084f70317b900.
All 76 prior evidence entries verified. B/D0 pending, D1–D3 reserved.
No phase dates. The v4 authorization for 0f092a67 was consumed.

Later Episode II work through 6aaf4200 is outside this gate. Road1462
passed both Firefox stages. Single1454 up14 matched the API return save
byte for byte. Rest14 restarted at 148326. The uninterrupted emulator
trace shows 11 departing creatures plus the 9 returning ones, versus
9 in the reloaded save. Keep this difference open for native verification.

### 2026-12-27 — 09756378 B/D0 terminal outcome

Authorized window 2026-12-27T20:17:11Z through 2027-01-03T20:17:11Z.
One new B character. Controller exited 1, campaign-blocked, at 22:14:48Z.
18,500 budget intents, 7 reloads, 7,052.73 active seconds. Level 20
reached and one Magic Arrow hit Hrungnir. A Manticore killed the player
on Level 19 during Phase Door. After the controller restored Level 18,
the Level 19 down-stair approach stopped at (26,23), 17 HP and zero
mana, with “critical health during down-stair approach”. No ending.
D1–D3 reserved. No retry, new attempt requires fix, gate and authorization.

Under ~/.local/state/cotw/candidate-09756378-v4/B/D0, 260 files verified
against terminal-seal.json, including the separate validation board,
preflight and controller log. Preserve both the seal and report next time.

| Evidence | SHA-256 |
| --- | --- |
| terminal-seal.json | c84df3a0ad5e3d56342b33b0b439f431641f91b027726b38744e3df07ab8f834 |
| final-report.json | 8fd0270b391d4905c98343c247feb75b66ab32c2f2bc676c17f8fc9ef8a4a6ef |
| run/saves/365495-e79b503b5052e22c.sav (Level 20, 73,262 bytes) | e79b503b5052e22cb53fef9de51b761c73c4afe17688b3738015d5bf4337b8d8 |
| artifacts/deepest.sav (Level 19, 76,634 bytes) | f92a5e0bb760f94c1b15ac1084d965c1e630d9d6607f0ee56ca9b14c391f2c49 |

### 2026-12-28 — Level 19 escape mana diagnostic

The 09756378 journal ends with a 200-tick interrupted rest at (26,23),
17/36 HP and 0/21 mana. Handle 24588 was in the bag after a scroll
transfer. Its checkpoint record is a synchronous Medium Heal elixir.
The stair fallback bypassed bag healing. Its regression failed before
the change and now checks both covered and ranged-threat cases.
266 integration and 7 arena tests passed.

A cold diagnostic of a copied checkpoint under
~/.local/state/cotw/diagnostics/level19-09756378/base reached town
(area 7) with 34 HP and 7 mana after 598 requests and no reloads on the
old controller. Reissuing recorded commands from the cold save differed
on command 6 (33 versus 34 HP). The original area 18 reload used live
application context. No exact replay or earned victory claimed.

### 2026-12-28 — detached 93a45614 gate passed

93a45614291446934c9982f0a1326bd0d9d5d719 passed the agreed full gate.
250 managed groups, 656 native checks, 171 unchanged exclusions, 7 arena
and 266 integration tests. Clean source and assemblies unchanged.
~/.local/state/cotw/validation-93a45614/verified-gate.json SHA-256
37b5c5f93ea16a5ea1dcc19e877d3a946fb5688da84e38b240ff0ca8c337bc0c.
Pending board SHA-256
c2b003ae9bf55bde612f827950af9b585949b43581c501530b6ecdd7f5e803d4.
78 preserved entries verified. No dates or registration. B/D0 awaits
explicit authorization. D1–D3 remain reserved. acceptanceStarted=false.

### 2026-12-28 — Single1454 Level 23 browser checkpoint

Road1473 (258cde2f) passed both Firefox package checks. The original
Level 19 return save triggered an unsupported creature turn after Phase
Door. CASTLE2 retained the old target column with row 255 for species 78.
The fixed move matched the native landing (2,8), clock 389201, RNG
9e41006b and map hash. The separate escape19 browser branch restarted
at the same landing. Following restUp18 and return19, the walk20 through
walk23 branch restored each floor in a fresh process on Road1473.
Level 23 at (39,5), 19/19 HP, zero mana, 16 XP. Save under
~/.local/state/cotw/fresh-c05590ce/single1454/walk23/castle2.sav
SHA-256 4e3642bbb64c22cbb6f69ac50111a56cd14685c56175c849674699fc6c2d8271.
This diagnostic spans builds. Neither a release campaign nor an import.

### Episode I B/D0 93a45614 — Level 20 re-entry

Controller exit 143 was recovered with explicit authorization under the
execution lock. The original journal prefix was preserved and downtime
charged. One creation, seven loads, 18,094 budgeted intents and 7,205.11
seconds ended in unmatched-stop after Level 20 recovery. The terminal
seal covers 228 files. No winner or import. D1–D3 remain reserved.

The checkpoint showed Hrungnir at 90/90 after an earlier volley. The
route skipped a shielded clear shot from (8,33) to (8,37). The fix allows
that opening with distant guards and lets a safe shielded escape with
healing and displacement use the existing one-shot progress retry.
The branch regression uses recorded player coordinates and resources
with simulated threats. The scratch checkpoint replay in
diagnostics/boss-93a45614/final.log landed the opening shot but later
died during Phase Door recovery against Hrungnir, matching native combat.
The replay does not establish a win or reproduce the entire live session.

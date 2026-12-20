from pathlib import Path
import sys
from check_fresh_episode_two_browser import STAIRS17, STAIRS20, STAIRS21, STAIRS22, STAIRS23
THRONE_APPROACH = (8,) * 4 + (1,) * 19 + (8,) * 3 + (1,)
THRONE_INSIDE = THRONE_APPROACH[:-1] + (4, 8) * 20 + (1, 1, 1)
THRONE_PURSUIT = THRONE_APPROACH[:-1] + (4, 8) * 78 + (1,)
THRONE_SURVIVAL = THRONE_APPROACH[:-1] + (4, 8) * 25 + (1, 1)
THRONE_ESCAPE = THRONE_SURVIVAL[:-1] + (5,)
LOWER_ROUTES = {
    "--check-twenty-seven-gates": THRONE_ESCAPE,
    **{"--check-twenty-seven-" + case: THRONE_SURVIVAL for case in ("direct", "hit", "defeat")},
    "--check-twenty-seven-escape": THRONE_ESCAPE,
    "--check-twenty-seven-survival": THRONE_SURVIVAL,
    "--check-twenty-seven-pursuit": THRONE_PURSUIT,
    **{'--check-twenty-seven-' + spell: THRONE_APPROACH[:-1] + (4, 8) * turns + (1,)
       for spell, turns in (('lightning', 25), ('whirlwind', 28), ('fire', 55))},
    "--check-twenty-seven-inside": THRONE_INSIDE,
    "--check-twenty-seven-wait": THRONE_APPROACH + (42,),
    "--check-twenty-seven-guard": THRONE_APPROACH + (1,),
    "--check-twenty-seven-retreat": THRONE_APPROACH + (5,),
    "--check-twenty-seven-rollover": (),
    "--check-twenty-seven-search": (8,) * 4 + (1,) * 9 + (42,),
    "--check-twenty-seven-year": (8,) * 4 + (1,) * 10,
    "--check-twenty-seven-entry": (2, 2, 2, 2),
    "--check-twenty-seven-west": (6, 6, 6, 6),
    "--check-twenty-six-alternate": tuple(map(int, "4466677677788")),
    "--check-twenty-six-entry": (5, 5, 5),
    "--check-twenty-six-gold": (),
    "--check-twenty-six-west": (6, 6, 6, 6),
    "--check-twenty-five-entry": (5, 5, 5),
    "--check-twenty-five-west": (*map(int, "2233333334443333333322222287777778111888877777777777777777777777777777777"), 42, 42, *map(int, "76765555555555")),
    "--check-twenty-five-east": tuple(map(int, "2233333334443333333322222287777778187887")),
    "--check-twenty-three-entry": tuple(map(int, "445677777777777777777777666766564333333333333333333333333334")),
    "--check-twenty-three-arrow": tuple(map(int, "3737373737373222188811111118811111")),
    "--check-twenty-three-devil": tuple(map(int, "3222188")),
    "--check-twenty-three-dragon": tuple(map(int, "324444555")),
    "--check-twenty-four-entry": (1,),
    "--check-twenty-four-giant": (5,),
    "--check-twenty-four-throne": tuple(map(int, "444566667888877777777777777777777777778111111")),
    "--check-twenty-four-alternate": tuple(map(int, "55444456666655567777777777778878")),
    "--check-twenty-four-east": (3,),
}
TWENTY_TWO_ROUTES = {"--check-twenty-two-entry": (1, 1, 1),
                     "--check-twenty-two-stair": (*map(int, "55444566666678888888887777777777777777777777777777811"),
                                                  42, 42, *map(int, "23222222333333332"))}
TWENTY_ONE_ROUTES = {"--check-twenty-one-east": tuple(map(int, "33333343433333333333333345")),
                     "--check-twenty-one-entry": (1,), "--check-twenty-one-south": (5, 5)}
TWENTY_ROUTES = {"--check-twenty-white": (5, 5, 4),
                 "--check-twenty-blue": tuple(map(int, "556777777768888")),
                 "--check-twenty-entry": (1, 1, 1), "--check-twenty-south": (5, 5, 5)}
NINETEEN_ROUTES = {"--check-nineteen-entry": (1,) * 10, "--check-nineteen-bear": (9,), "--check-nineteen-dragon": (5,)}
EIGHTEEN_ROUTES = {"--check-eighteen-stair": (3, 4, 5, 2, 6, 6, 7), "--check-eighteen-speech": (5, 5), "--check-eighteen-king": (4, 5), "--check-eighteen-southeast": (4, 4, 4, 4),
                   "--check-eighteen-north": (1,), "--check-eighteen-east": (3, 3)}
SHADE_POTIONS = {
    "--check-shade-heal6": ((6, 3, 51, 2, 3451, 31), {(52, 3)}),
    "--check-shade-heal5": ((5, 51, 56, 7, 3126, 24), {(56, 47), (56, 51)}),
    "--check-shade-heal4": ((4, 6, 42, 7, 3051, 16), {(41, 5), (42, 5)}),
    "--check-shade-healstair4": ((4, 8, 40, 7, 3101, 16), {(40, 6), (42, 6), (40, 7)}),
}
EAST_DOOR10 = tuple(map(int, "44445555666644444444333345577777776"))
WRAITH_MOVES = {f"--check-shade-wraith12-{a}": (a,) for a in range(1, 10)}
RESISTANCE_FIFTEEN = {"--check-shade-acid15": (21,), "--check-shade-fear15": (22,)}
RESISTANCE_FIFTEEN.update({f"--check-shade-stack15-{a}-{b}": (a, b) for a in (21, 22) for b in (21, 22)})
RESISTANCE_THIRTEEN = {
    "--check-shade-acid13": (21,),
    **{f"--check-shade-stack13-{first}-{second}": (5, 5, 5, first, second)
       for first in (21, 22) for second in (21, 22)},
    "--check-shade-fear13": (1, 1, 22),
}
# Action, player row/column, clock and blocked allocation coordinates.
WEST_TWELVE = {
    "--check-shade-west12-6": (6, 52, 32, 14676, (27, 47)),
    "--check-shade-west12-8": (8, 52, 32, 14676, (27, 47)),
    "--check-shade-west12-wizard": (7, 51, 35, 14526, (49, 20)),
    "--check-shade-west12-giant": (7, 49, 41, 14251, (27, 47)),
    "--check-shade-west12-dragon": (5, 41, 42, 14076, (46, 44)),
}
SECRET_THIRTEEN = tuple(map(int, "566677777777777765555555555666687777777788888")) + (42,) + (7,) * 6
ELEMENTAL_THIRTEEN = {
    "--check-shade-glyph13": SECRET_THIRTEEN[:-3] + (1,) * 24 + (2, 3, 4, 5),
    "--check-shade-ice13": (1,) * 4,
    "--check-shade-magma13": SECRET_THIRTEEN + (8, 1, 1),
    "--check-shade-dormant13": SECRET_THIRTEEN + tuple(map(int, "64217715151111")),
}
TROLL_KILLS = {"--check-shade-adjacent26": (21, 10), "--check-shade-kill26": (21, 10), "--check-shade-indirect26": (21, 11),
               "--check-shade-mutual26": (21, 11)}
TROLL_SCROLL = {**TROLL_KILLS, "--check-shade-direct26": (21, 10), "--check-shade-near26": (21, 11)}
COLD_SCROLL = {**TROLL_SCROLL, "--check-shade-item26": (8, 17), "--check-shade-cold26": (10, 18), "--check-shade-splash26": (5, 21),
               "--check-shade-lethal26": (5, 21), "--check-shade-cancel26": None}
TRAINED_NO_ORDER = ("--check-shade-trained17", "--check-shade-stairs17", "--check-shade-dragon17", "--check-shade-trained18", "--check-shade-trained21", "--check-shade-stairs21")
TRAINED26 = {"--check-shade-trained26-" + name: (action,)
             for name, action in (("glyph", 1), ("slow", 5), ("heal", 0), ("up", 9))}
HEALED25 = ("--check-shade-healed25", "--check-shade-stairs25-heal")
WEST25 = (6,) + (7,) * 47 + tuple(map(int, "667755555")) + (3,) * 18
THRONE27 = (3,) * 23 + (5,) + (6,) * 12 + (5,) * 4 + (4,) + (5,) * 9 + (3, 3)
TRAINED_DEEP = (*TRAINED_NO_ORDER, "--check-shade-fiend27", "--check-shade-throne27", "--check-shade-trap27-healed", "--check-shade-healed26", "--check-shade-healed27", *HEALED25, "--check-shade-trained19", "--check-shade-stairs19", "--check-shade-trained20", "--check-shade-trained22", "--check-shade-stairs22", "--check-shade-trained23", "--check-shade-trained24", "--check-shade-heal24", "--check-shade-late24", "--check-shade-trained25", "--check-shade-escape25", "--check-shade-east25", *TRAINED26)
STATUE_SEVEN = {
    "--check-shade-statue7": (6, 5, 5, 5) + (42,) * 8 + tuple(map(int, "77888000080008800808")),
    "--check-shade-statue7-death": (6, 5, 5, 5, 42, 42, 7, 7) + (8,) * 5,
    "--check-shade-statue7-shield": (6, 5, 5, 5, 42, 42, 5, 7, 7) + (8,) * 4,
}
GHOST_NINE = ((42, 42) + (21,) * 5 + (5,) + (1,) * 5 + (0, 0, 1, 1, 0, 1, 5, 5, 5, 6, 5, 7, 42, 7, 7, 7) +
              (5,) * 3 + (6,) * 12 + (5,))
BOLT_NINE = {
    "--check-shade-wolf9-win": GHOST_NINE + (7, (26, 53), 7, (25, 54)) + tuple(map(int, "222133331211111112")) + (7, (36, 41)) * 2,
    "--check-shade-six9": GHOST_NINE + tuple(map(int, "557556677")) + (7, (15, 61)),
    "--check-shade-far9": GHOST_NINE + tuple(map(int, "5575566737")) + (7, (15, 61)) * 2 +
        (7, (17, 60), 7, (19, 60), 7, (20, 60), 7, (21, 60)) +
        (7,) + (21,) * 6 + (7,) * 5 + (7, (16, 57), 7, (16, 58)) + (1,) * 4 + (7, (16, 54)) + (7, (16, 55)) * 3 + (1,) +
        (21,) * 6 + tuple(map(int, "5555533333332211311")),
    "--check-shade-thief9": GHOST_NINE + tuple(map(int, "55755667777")) + (7, (15, 61), 7, (17, 60)) + (7, (18, 60)) * 3,
}
WOLF_NINE = BOLT_NINE | {
    "--check-shade-wolf9": (1,) * 7 + (2, 1, 1),
    "--check-shade-passage9": (6, 5, 7, 42, 7, 7, 7, 6, 6, 6, 5),
}
GIANT_TWELVE = {
    "--check-shade-giant12-dragon": tuple(map(int, "3332877777777777777777811111111888811")),
    "--check-shade-giant12-boulder": tuple(map(int, "44466666666666767777777777")),
    "--check-shade-giant12": tuple(map(int, "44466666666666767777777787777777777700076776776667")),
}
CREEPER_NINETEEN = {
    "--check-shade-creeper19-death": tuple(map(int, "77777777776666666787666666666666666666666655555555")),
    "--check-shade-creeper19": (tuple(map(int, "777777777766666667876666666666666666666")) + (42,) * 3 + (0,) * 3 +
                                tuple(map(int, "66655555555555555555555332433443222224333333332243446"))),
}
WIGHT_APPROACH = (21, 0, 21, 0, 21, 21, 0) + tuple(map(int, "4444445465554433333333333333333333443211"))
WIGHT_TWENTY = {
    "--check-shade-wight20-direct": WIGHT_APPROACH + (1, 1),
    "--check-shade-wight20": WIGHT_APPROACH + (2, 8),
}
BLUE_TWENTY_SEVEN = {
    "--check-shade-blue27-heal": tuple(map(int, "444333332333333333333")) + (21,) * 6 + (0,) * 3 + (3,) * 3,
    "--check-shade-blue27": tuple(map(int, "4443333323333333333333331")),
    "--check-shade-blue27-northeast": tuple(map(int, "44433333233333333333333277")),
    "--check-shade-blue27-melee": (3,),
    "--check-shade-blue27-expiry": (7, 4),
}
RANK_FOUR_DOOR = (1, 1) + (3,) * 8 + (4, 42, 3, 3, 2, 2, 1, 1)
PIT_602 = {
    "--check-shade-green602": (27, 41, 3, 39, 110383, 13),
    "--check-shade-south602": (27, 41, 3, 39, 110383, 13),
    "--check-shade-mail602": (27, 53, 6, 35, 110708, 13),
    "--check-shade-worn602": (27, 53, 6, 35, 110808, 13),
}
RANK_FOUR_ROUTES = {
    "--check-shade-drink822": (15,),
    "--check-shade-pursuit1362": (6,) * 6 + (21, 16, (36, 9), 16, (35, 10), 16, (34, 11), 16, (33, 12), 4, 4) +
                              (21,) * 5 + (6,) * 5 + (16, (38, 11), 16, (37, 11), 16, (36, 11), 16, (35, 11), 16, (35, 11)),
    "--check-shade-pair1362": (21,) * 10 + (3, 3, 16, (47, 4), 16, (46, 4), 16, (45, 4), 16, (44, 4), 7, 7, 6, 6),
    "--check-shade-gate1362": (21,) * 11 + (3, 3, 16, (48, 3), 16, (47, 4), 16, (46, 4), 16, (45, 4), 7, 7, 6, 6),
    "--check-shade-spent1362": (21,) * 10 + (3, 3, 16, (47, 4), 16, (46, 4), 16, (45, 4), 7, 7, 6, 6),
    "--check-shade-fiend1362": (21,) * 11 + (3, 3, 16, (48, 3), 16, (47, 4), 7, 7, 6, 6, 6, 6),
    "--check-shade-vamp1297": (0, 0, 0, 5, 21) + (3, (42, 4)) * 10,
    "--check-shade-trap1297": (2,) * 4,
    "--check-shade-plate1297": (4,) * 10,
    "--check-shade-heavy1297": (),
    "--check-shade-bull1297": (4,) * 12 + (16, (25, 4)),
    "--check-shade-lightning1297": (16, (40, 36)),
    "--check-shade-rank7-26": (21, 4, 3, 3, 7, (41, 34), 7, (40, 35), 7, (40, 35)) + (7, (40, 36)) * 4,
    "--check-shade-marble1245": (21,) * 5 + (4,) * 5 + (3,) * 23 + (4, 3, 3, 2, 7, (41, 33), 7, (41, 34), 6, 7, 7, 8),
    "--check-shade-wolf1217": (21,) * 11 + (7, (4, 38), 7, (5, 37), 7, (6, 36), 7, (7, 36), 7, (8, 36)),
    "--check-shade-dark1167": (21,) * 10 + (7, (4, 34), 7, (5, 35), 7, (6, 36), 7, (7, 36)) + (7, (8, 36)) * 4,
    "--check-shade-up1167": (1,) * 10 + (7,) * 10 + (6, 7, 7, 7, 7, 9, 10),
    "--check-shade-hammer1092": (7, (29, 35)) * 4 + (3, 7, (31, 34)) + (7, (32, 34)) * 3 + (7, 7, 0, 0, 0, 21, 21, 0, 0),
    "--check-shade-east1092": tuple(map(int, "22222211222233333333444333334555555")) + (21,) * 5 + (4,) + (5,) * 5,
    "--check-shade-gate1092": (1,) * 10,
    "--check-shade-ice1032": (21,) * 4 + (4,) + (1,) * 6 + (7, (3, 26), 7, (3, 27), 7, (3, 28),
        7, (3, 29), 7, (3, 30)) + (21,) * 3 + (7, (3, 32)) * 3 + (21, 0, 0) + (21,) * 5,
    "--check-shade-corridor957": (21,) * 8 + (5,) * 6 + (7,) * 5 + (4, 7, (4, 43), 1,
        7, (3, 42), 7, (3, 41), 7, (3, 40), 7, (3, 40), 4, 4, 0, 0),
    "--check-shade-step957": (5,),
    "--check-shade-pile957": (),
    "--check-shade-sword882": (),
    "--check-shade-identify882": (15,),
    "--check-shade-crash882": (42, 5, 7, (18, 35), 7, (18, 34), 7, (18, 34)) + (1,) * 4 +
        (7, (18, 32), 7, (18, 31), 7, (18, 30), 7, (18, 29), 7, (18, 29), 5, 5) + (21,) * 3 + (0,) * 5,
    "--check-shade-west882": (21,) * 10 + tuple(map(int, "777777877787777777774444466555555")),
    "--check-shade-ember822": (21, 21, 21, 4, 0, 21, 21, 21) + (7, (48, 34)) * 8 + (0,) * 4,
    "--check-shade-stand822": (21,) * 4,
    "--check-shade-giant822": tuple(a for x in (52, 52, 53, 53, 54) for a in (7, (x, 41))) + (4, 0, 0, 0) + (21,) * 5,
    "--check-shade-eastgate822": (2, 1) + (3,) * 9 + (0,),
    "--check-shade-ne822": (2, 1, 5, 1),
    "--check-shade-lure822": (18, 5, 1, 4, 3, 3),
    "--check-shade-cancel822": (15,),
    "--check-shade-use822": (15,),
    "--check-shade-north822": (2, 1, 1),
    "--check-shade-south822": (4, 3, 3, 3, 1, 1, 1, 1, 7),
    "--check-shade-staff822": (),
    "--check-shade-approach822": (3,) * 9 + (4, 4),
    "--check-shade-flask822": (),
    "--check-shade-shield822": (),
    "--check-shade-hand822": (),
    "--check-shade-iron822": (),
    "--check-shade-east822": (21,) * 9 + (3,) * 6 + (4,),
    "--check-shade-copper822": (),
    "--check-shade-leather767": (),
    "--check-shade-phase767": (4, 0, 21),
    "--check-shade-adult767": (5,) * 3 + (3, (40, 53), 3, (39, 53), 3, (38, 53), 6, 6) + (7,) * 5 +
        tuple(a for x in range(34, 29, -1) for a in (3, (x, 55))) + (3,),
    "--check-shade-worn767": (),
    "--check-shade-marker767": (3, 3),
    "--check-shade-cross767": (3, 3, 4) + (7,) * 6 + (4, 8, 8, 4, 8, 4, 4, 0, 0, 4),
    "--check-shade-fiend767": (4, 4) + (21,) * 11 + (1,) + (3,) * 9 + (2, 2, 42, 3, 3) +
        (3, (55, 32), 3, (54, 31), 3, (53, 30), 3, (52, 30), 3, (52, 30), 3, (51, 30), 3, (50, 30), 3, (49, 30)) +
        (7, 7, 6, 6) + (7,) * 8 + tuple(a for x in (43, 42, 41, 40, 39, 38) for a in (3, (x, 32))) +
        (8,) + (1,) * 6 + tuple(a for y in (29, 28, 27) for a in (3, (35, y))) +
        (4, 4) + (21,) * 6 + (0,),
    "--check-shade-white692": (0,) * 4 + (4, 3, (23, 21), 3, (22, 21), 3, (21, 21)) +
        (5,) * 7 + (3, (18, 24), 3, (18, 25), 3, (18, 26)) + (3,) * 5 +
        (3, (21, 28), 2, 2, 2, 2, 3, (24, 26), 3, (25, 25), 3, (26, 24)) + (0,) * 4,
    "--check-shade-gas692": (2, 2, 3, (15, 11)),
    **dict.fromkeys(PIT_602, ()),
    "--check-shade-green602": (21,) * 11 + (1,) * 18 + (4,) +
        (7, (13, 11), 7, (12, 12), 7, (11, 13), 7, (10, 13), 6, 6, 7) +
        (7, (8, 14), 7, (7, 15), 7, (6, 15), 2, 2, 3, 3, 3, 3) +
        (7, (8, 13), 7, (9, 13), 7, (10, 13)),
    "--check-shade-south602": (5, 5, 5, 4, 4, 4, 5, 3, 4, 6, 5, 6, 5),
    "--check-shade-glyph367": (5,) * 5 + (1, 5),
    "--check-shade-walk542": (7, 7, 7, 5),
    "--check-shade-book542": (),
    "--check-shade-read542": (),
    "--check-shade-firebook542": (18,) + (21,) * 5 + (6, 7, 6) + (7,) * 6 + (5,) * 5 + (7, (2, 45), 7, (3, 44), 7, (3, 43)) + (7, (3, 42)) * 6 + (21,) * 5 + (0,) * 5,
    "--check-shade-withdraw542": (7,) * 5 + (7, (18, 32)) * 3 + (4, 0),
    "--check-shade-white542": (7,) * 5 + (7, (18, 32)) * 6,
    "--check-shade-search542": (0, 0) + (21,) * 7 + (5, 5, 7, 7, 7, 42) + (7,) * 6,
    "--check-shade-trap542": (0, 0) + (21,) * 7 + (1, 5, 1, 5, 1),
    "--check-shade-elemental482": (1,) * 8 + (7, (32, 37)) * 8,
    "--check-shade-center482": (21,) * 12 + (0,) + (3,) * 3 + (5,) * 7 + (4,) * 3 + (1,) * 3,
    "--check-shade-dust442": (7,) * 6 + (7, (49, 14)) * 7,
    "--check-shade-north442": (7, 7) + (1,) * 18 + (2,) * 6 + (1, 1) + (2,) * 4 + (3,) * 8 + (4,) * 3 + (3,) * 9,
    "--check-shade-northwest442": (0, 0) + (7,) * 18 + (1,) * 7 + (7, 7, 8) + (1,) * 6,
    "--check-shade-trap442": (0, 0) + (7,) * 20 + (1,) * 5,
    "--check-shade-acid442": tuple(map(int, "777888777")) + (21,) * 8 + (7,) * 10 + (8,) + (7,) * 6,
    "--check-shade-gate442": tuple(map(int, "777888777")) + (21,) * 22 + (3, 3, 3, 4) + (7, (51, 61)) * 5,
    "--check-shade-fire367": (4,) * 8 + (21,) * 8 + (7,) * 9 + (1, 1) + (7, (52, 47)) * 9,
    "--check-shade-escape367": (7,) + (7, (52, 47)) * 2 + (5,) * 7 + (21,) * 3 + (7, (52, 47)) * 3,
    "--check-shade-phase367": (4,) * 4 + (0,) * 3 + (1,) * 3,
    "--check-shade-trained367": (0,) + (4,) * 5,
    "--check-shade-red267": (21,) * 4 + tuple(map(int, "3333333433444333111")) +
        tuple(a for y in range(48, 52) for a in (7, (52, y))) + (5,) * 5 +
        tuple(a for y in range(55, 61) for a in (7, (52, y))),
    "--check-shade-return267": (42, 5, 5) + (5,) * 7 + (3, 3, 4, 5, 42, 42, 3, 3, 4) + (3,) * 35,
    "--check-shade-south267": (42, 5, 5) + (5,) * 7 + (3, 3, 4, 5, 42, 42, 3, 3, 4) + (3,) * 27 + (5,) * 11,
    "--check-shade-trained267": (1,) * 5 + (2, 42) + (3,) * 5 + (0,) + (21,) * 6 + (7,) * 5 + (6,) + (5,) * 7 + tuple(map(int, "77777777777777777777777777778887777777766665566666655555555555")) +
        (42,) + (5,) * 7 + (7, (2, 44), 7, (3, 43)) + (1,) * 6 + (7, (3, 39), 7, (3, 38), 7, (3, 37), 7, (3, 37)),
    "--check-shade-trained222": tuple(map(int, "11111111111222222112222333333334443311111111")),
    "--check-shade-wizard222": (21,) * 6 + tuple(map(int, "1111111111122222211222233333333444333333333333333333333333333311")) + (7, (52, 7)) * 5,
    "--check-shade-rank4-27": (5,)*16,
    "--check-shade-statue-rank4-27": (1,) * 4 + (2,) * 7,
    "--check-shade-bolt-rank4-27": (21,) * 6 + (1,) * 4 + (7, (7, 19), 7, (6, 20), 7, (5, 21)) +
        (5,) * 6 + (7, (3, 24), 7, (3, 25), 7, (3, 26)) + (5,) * 5 + (7, (3, 29), 7, (3, 30), 7, (3, 30)),
    "--check-shade-retreat-rank4-27": (1,) * 4 + (2,) * 4 + (6,) * 3 + (5,) * 5,
    "--check-shade-rank4-24": (6, 6) + (3,) * 21 + (5, 5) + (6,) * 4,
    "--check-shade-rank4-23": (3,) * 3 + (1,) * 8 + (7, 7, 8, 10),
    "--check-shade-rank4-22": (4,) * 4 + (5,) * 10 + (3,) * 7 + (10,),
    "--check-shade-stairs-rank4-21": (21, 21, 5, 3, 3, 4, 6) + (5,) * 9 + (0,) + tuple(map(int, "5554444556765")) + (3,) * 16 + (4,) * 6 + (0,) * 3,
    "--check-shade-rank4-escape21": (3, 3, 4, 6) + (5,) * 9 + (0, 5),
    "--check-shade-escape-rank4-21": (4,) * 4 + (5,) * 11 + (4, 3, 0, 0, 0),
    "--check-shade-rank4-21": (3, 4),
    "--check-shade-rank4-20": (5,) * 5 + (1,) * 4,
    "--check-shade-search-rank4-14": RANK_FOUR_DOOR + (42,) * 3,
    "--check-shade-west-rank4-18": tuple(map(int, "23333117777777711")),
    "--check-shade-shield-rank4-19": (5,) + tuple(map(int, "555777755566677")),
    "--check-shade-rank4-19": tuple(map(int, "55577775556667777777666666666666655555533333333333334444")) + (42,) * 4 + (3, 3, 1, 1, 0, 0, 0),
    "--check-shade-rank4-18": tuple(map(int, "2333333331111133334443333111111111111177777777777")),
    "--check-shade-rank4-17": (4,) * 7,
    "--check-shade-rank4-16": tuple(map(int, "15666776766777777777555557888888888888887777776")) + (42,) + (7,) * 5 + (5,) + (42,) * 4 + (5,) * 9,
    "--check-shade-rank4-14": RANK_FOUR_DOOR + (1,) * 4 + (3,) * 22 + (2, 2),
    "--check-shade-rank4-13": tuple(42 if a == "s" else int(a) for a in "22211111ssss11888888888881113333333333111ssss11121111132222222"),
    "--check-shade-rank4-11": (6,) * 4 + (7,) * 3 + (1,) * 26 + (3,) * 4,
    "--check-shade-rank4-10": (1,) * 3 + (6,) * 4 + (7, 7) + (42,) * 4 + (7,) * 9 + (5,) + (6,) * 14
        + (42, 7, 6, 5) + (42,) * 4 + (3,) * 15 + (2,) + (3,) * 10 + (5,) * 6
        + (42,) * 4 + (5,) * 8 + (7,) * 28,
}
RANK_THREE_ROUTES = BLUE_TWENTY_SEVEN | STATUE_SEVEN | WOLF_NINE | GIANT_TWELVE | CREEPER_NINETEEN | WIGHT_TWENTY | RANK_FOUR_ROUTES | {
    "--check-shade-idle21": (1,),
    "--check-shade-interrupt24": (5, 5, 5, 5, 4, 3, 42, 42),
    "--check-shade-acid27": (6,) + (21,) * 6 + (0, 7, 7, 5, 4) + (3,) * 7 + (5,) * 10,
    "--check-shade-giant27": (6, 0, 7, 7, 5, 4) + (3,) * 7 + (5,) * 10 + (42, 5, 5),
    "--check-shade-stair27": (21, 21, 21, 9, 0, 0, 5),
    "--check-shade-escape27": (9, 0, 0, 5, 10, 4, 4, 5) + (7,) * 19,
    "--check-shade-water27-heal": (0, 0, 4, 4, 4),
    "--check-shade-water27": (4, 4, 4),
    "--check-shade-passage26": tuple(map(int, "444444666664544467777776678118")),
    "--check-shade-corridor25": tuple(map(int, "333333333322222233218888881111")) + (42,) + (7,) * 13 + (1,) * 22 + (2, 1, 1, 1),
    "--check-shade-passage24": (5, 6, 0, 5, 6, 6, 6, 6, 6, 7),
    "--check-shade-red24": (5, 6, 6, 6, 6),
    "--check-shade-dragon24": (0, 8) + (7,) * 13 + (0, 0, 0, 8) + (1,) * 8,
    "--check-shade-approach23": (0, 4, 4, 3),
    "--check-shade-passage23": (4, 4, 3),
    "--check-shade-bear23": (1,) * 9,
    "--check-shade-vampire23": tuple(map(int, "3344444333344")) + (42, 42) + tuple(map(int, "5544444444466654444444444")),
    "--check-shade-passage22": tuple(map(int, "222444443333211111")),
    "--check-shade-passage21": tuple(map(int, "11877777776666677888")),
    "--check-shade-gas21": (1, 2, 3),
    "--check-shade-devil17": (1,),
    "--check-shade-exit21": (1, 1, 1),
    "--check-shade-passage18": tuple(map(int, "466666666668888887")) + (42,) + tuple(map(int, "768888888781233211")),
    "--check-shade-giant18": tuple(map(int, "4666666666666666777777777777776686868")),
    "--check-shade-elemental17": (1,),
    "--check-shade-east17": (3,),
    "--check-shade-render14": (1,),
    "--check-shade-wake17": (1,),
    "--check-shade-clock17": (1, 1, 1),
    "--check-shade-idle17": (1,),
    "--check-shade-exit17": (1, 1, 1, 3, 3),
    "--check-shade-berserker16": tuple(map(int, "4233332111111111")),
    "--check-shade-fall14": (2, 1, 1, 1),
    "--check-shade-teleport13": (8, 42, 42) + (7,) * 15,
}
SHADE_TURNS = {
    **RANK_THREE_ROUTES,
    "--check-shade-fall4": (6,),
    "--check-shade-afterfall6": (7, 10),
    "--check-shade-bear7": tuple(map(int, "66766666888888")) + (1,) * 21,
    "--check-shade-slow7": tuple(map(int, "222222222233333333333333333333211111187777777778888777776788887")) + (42, 1, 1, 1, 10),
    "--check-shade-ice8": (5, 5),
    "--check-shade-bat8": (1,) * 4,
    "--check-shade-day6": tuple(map(int, "55567777777777")) + (10,),
    "--check-shade-stairs17": tuple(42 if c == "s" else int(c) for c in STAIRS17),
    "--check-shade-summon26": (15,) * 6,
    **{case: (15, 41 if target else 21) for case, target in COLD_SCROLL.items()},
    "--check-shade-stairs25": tuple(map(int, "88811118768")),
    "--check-shade-east26": tuple(map(int, "2333333333344433333444444543")),
    "--check-shade-stairs26": tuple(map(int, "372333333333344433333444444543333333346677777777777768777777776")),
    "--check-shade-door27": (5, 5, 6, 5, 5, 5, 42, 5),
    "--check-shade-east27": (2, 3, 4, 4, 4, 4, 42, 42, 3, 3, 3, 3, 5, 5, 5, 5, 5, 5, 6),
    "--check-shade-west27": (2, 3, 4, 4, 4, 4, 42, 42, 3, 3, 3, 3, 5, 5, 5, 5, 5, 5, 7),
    "--check-shade-devil26": (3, 3, 3),
    "--check-shade-east24": (3,),
    "--check-shade-safe23": tuple(map(int, "345544566667")),
    "--check-shade-search23": tuple(map(int, "4444556666655")) + (42,),
    "--check-shade-south23": tuple(map(int, "4444556666655")),
    "--check-shade-search24": (42,),
    "--check-shade-up24": (9,),
    "--check-shade-resist24": (21,),
    "--check-shade-north24": (1,),
    "--check-shade-south24": (5,),
    "--check-shade-resist23": (21, 22),
    "--check-shade-stairs23": tuple(map(int, "44445566667")),
    "--check-shade-west22": (2, 1, 8, 8, 8) + (7,) * 5,
    "--check-shade-scroll22": (15,),
    "--check-shade-fall22": (7,),
    "--check-shade-slow22": (6,),
    "--check-shade-acid22": (2,),
    "--check-shade-create22": (15,),
    "--check-shade-search22": (2, 1, 1, 1, 8) + (7,) * 10 + (42,),
    "--check-shade-door22": (2, 1, 1, 1, 8) + (7,) * 10,
    "--check-shade-bump22": tuple(map(int, "262666665555")),
    "--check-shade-rocks22": (2,) + (1,) * 4 + (7,) * 10,
    "--check-shade-ice22": (6,) * 4,
    "--check-shade-fall20": (6,) * 10,
    "--check-shade-stairs18": tuple(map(int, "44445555118866655555")),
    "--check-shade-detour18": tuple(map(int, "444455557777")),
    "--check-shade-blue18": tuple(map(int, "444466666")),
    "--check-shade-fall15": tuple(map(int, "22222434443222222233333333333333211111")),
    "--check-shade-create15": (15,),
    **RESISTANCE_FIFTEEN,
    "--check-shade-north15": (8, 8),
    "--check-shade-east15": (4,) * 13 + (3,) * 7,
    "--check-shade-east14": (3,),
    "--check-shade-search14": (42,) * 4 + (3,) * 15,
    "--check-shade-door14": tuple(42 if c == "s" else int(c) for c in "667777777777777777776555545ss464333333333333333344444s54"),
    "--check-shade-room14": tuple(42 if c == "s" else int(c) for c in "667777777777777777776555545ss464333333333333333344444sssssss5445465555566555555s"),
    "--check-shade-west14": tuple(42 if c == "s" else int(c) for c in "667777777777777777776555545ss464333333333333333344677777777777777776555555567777777ss77777776"),
    **ELEMENTAL_THIRTEEN,
    **{case: (spec[0],) for case, spec in WEST_TWELVE.items()},
    **RESISTANCE_THIRTEEN,
    **WRAITH_MOVES,
    "--check-shade-north13": (1,) * 3,
    "--check-shade-search13": (1, 1, 42, 42),
    "--check-shade-create13": (15,),
    "--check-shade-safe13": (15,),
    "--check-shade-wolf13": (5, 1, 1),
    "--check-shade-ant10": EAST_DOOR10 + (7,),
    "--check-shade-giant10": EAST_DOOR10 + (8,),
    "--check-shade-marker10": (4,) * 4 + (5,) * 4 + (6,) * 4 + (4,) * 3 + (5,) * 5 + (42, 42),
    "--check-shade-bandit10": (4,) * 4 + (5,) * 4 + (6,) * 4 + (5,) * 5 + (4,) * 3 + (42, 42),
    "--check-shade-rat10": (6,) + (7,) * 5 + (1, 6, 7),
    "--check-shade-thief10": (6,) + (7,) * 7,
    "--check-shade-lizard10": (7, 7),
    "--check-shade-acid10": (5, 5),
    "--check-shade-acid11": (8, 1),
    "--check-shade-wolf11": (2,),
    "--check-shade-east11": (4, 3, 3, 4, 3, 3),
    "--check-shade-live11": (1, 1, 1, 1),
    "--check-shade-stair11": tuple(map(int, "444455556666444444443333447677737777373752737516886")),
    "--check-shade-shadow10": (2,) * 6 + (1,) * 3,
    "--check-shade-ogre10": (42, 42, 42),
    "--check-shade-statue10": (8,) * 3 + (7,) * 7,
    "--check-shade-bear9": (42,) * 5 + (4, 3, 3, 3, 3, 3, 4),
    "--check-shade-manticore9": tuple(map(int, "4333334343333443332333333333333333233333333333321111")),
    "--check-shade-corridor9": tuple(map(int, "433333434333344333233333333333333323333333333222117777777777777778")),
    "--check-shade-dragon9": (6, 7, 7, 7, 7),
    "--check-shade-render9": (5,),
    "--check-shade-tile9": tuple(map(int, "4333334343333333")),
    "--check-shade-south8": (5,),
    "--check-shade-door8": tuple(map(int, "3333455555")),
    "--check-shade-bandit7": (3,),
    "--check-shade-search7": (42, 3),
    "--check-shade-glyph6": (5, 5, 7, 7),
    "--check-shade-spider6": (4, 4) + (5,) * 9,
    "--check-shade-south5": (5, 5),
    "--check-shade-wield5": (1, 1, 1, 1, 3),
    "--check-shade-dog5": (42,) * 7 + (1,) * 7,
    "--check-shade-return5": (42,) * 11 + (21,) * 5 + (5, 5) + (3,) * 27 + (1,) + (3,) * 13 +
        (1,) * 5 + (7,) * 15 + (8,) + (7,) * 6 + (5,) * 3,
    "--check-shade-goblin4": (5, 0) + (5,) * 7 + (0, 5, 5, 0, 5, 5, 0, 5, 5, 0, 5, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1) +
        (0, 0) + (1,) * 7 + (8, 1, 1, 1),
    "--check-shade-door4": (5, 5, 5, 4, 42, 42, 42, 5, 1, 42) + (5,) * 14,
    "--check-shade-healed5": tuple(map(int, "67677777768887888888877776878111")),
    "--check-shade-trained6": (1, 1, 1, 1, 8, 7, 7),
    "--check-shade-bat6": (1,) * 20 + (8, 8),
    "--check-shade-pool6": (1,) * 5 + (3,) * 7 + (7,),
    "--check-shade-bear6": (42, 3, 3, 3),
    "--check-shade-watch6": (42, 42),
    "--check-shade-defeated6": (7, 8, 8),
    "--check-shade-bracers6": (1,) * 5,
    "--check-shade-protected6": (4, 4, 4, 4, 5, 5, 6, 6, 7),
    "--check-shade-trained7": (2,) * 5,
    "--check-shade-trained8": tuple(map(int, "2233344333333333333")) + (2,) * 4,
    "--check-shade-avoid8": tuple(map(int, "373737372233344333333333333288822222321111187777777776788")),
    "--check-shade-trained9": tuple(map(int, "566677777777777777778111")),
    "--check-shade-trained10": tuple(map(int, "4445555443333333334444666")),
    "--check-shade-wizard10": (7,) * 3,
    "--check-shade-withdraw10": (2,) + (1,) * 14 + (5,) * 17 + (6, 7),
    "--check-shade-pass10": tuple(map(int, "21111555555567677654333333334434")),
    "--check-shade-trained11": tuple(42 if c == "s" else int(c) for c in "55s43221111112111111811111187811888811111s11118"),
    "--check-shade-trained12": (1,),
    "--check-shade-trained13": tuple(map(int, "566555555546543333444434333333333333333466666")),
    "--check-shade-trained16": (7,) * 9,
    "--check-shade-dust16": (7,) * 7 + (8,),
    "--check-shade-east16": tuple(42 if c == "s" else int(c) for c in "33322s33333355433333223222"),
    "--check-shade-trained18": tuple(map(int, "333311118777")),
    "--check-shade-trained19": (3,),
    "--check-shade-stairs19": (5, 2),
    "--check-shade-trained20": tuple(map(int, STAIRS20)),
    "--check-shade-trained21": tuple(map(int, "22333333321111112232")) + (1,) * 10,
    "--check-shade-trained22": (3,),
    "--check-shade-trained23": STAIRS23,
    "--check-shade-healed25": WEST25 + (3, 2, 2, 3, 4),
    "--check-shade-stairs25-heal": WEST25 + (0, 3, 2, 2, 3, 4, 5, 5),
    "--check-shade-heal24": tuple(map(int, "018777777")),
    "--check-shade-late24": tuple(map(int, "187777770")),
    "--check-shade-trained24": tuple(map(int, "18777777")),
    "--check-shade-trained25": (1, 1, 1),
    "--check-shade-escape25": (2, 1, 1, 8, 1, 8),
    **TRAINED26,
    "--check-shade-healed26": tuple(map(int, "5555555555566667777777777667677878877776877777788881111111124322223")),
    "--check-shade-healed27": (42, 42, 1, 1, 7, 7, 7, 7, 42, 7, 7, 1) + (7,) * 23,
    "--check-shade-trap27-healed": THRONE27 + (42, 3),
    "--check-shade-fiend27": THRONE27 + (0, 42, 42, 3, 2),
    "--check-shade-throne27": THRONE27 + (0, 42, 42, 3, 3),
    "--check-shade-east25": (2, 2, 2),
    "--check-shade-stairs22": tuple(map(int, STAIRS22)),
    "--check-shade-stairs21": tuple(map(int, STAIRS21)),
    "--check-shade-trained17": (2,) + (3,) * 22 + (2,) + (1,) * 8 + (2, 3, 42) + (1,) * 13,
    "--check-shade-dragon17": (6,) * 4 + (7, 8) + (1,) * 7,
    "--check-shade-north5": (1, 2, 2, 8) + (1,) * 8,
    "--check-shade-hiddenstep6": (4, 5, 5, 5, 5, 5, 4, 4, 3, 5, 5, 5, 6, 6, 8),
    "--check-shade-hiddenwest6": (4, 5, 5, 5, 5, 5, 4, 4, 3, 5, 5, 4, 6, 6, 7),
    "--check-shade-poison6": (4, 5, 5, 5, 5, 5, 4, 4, 3, 5, 5, 5, 4, 1, 1),
    "--check-shade-scorpion6": (4, 5, 5, 5, 5, 5, 4, 4, 3, 2),
    "--check-shade-corpse6": (4, 5, 5, 5, 5, 5, 4, 4, 3, 3),
    "--check-shade-west6": (4, 5, 5, 5, 5, 5, 4, 4, 3, 5, 6, 6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 7, 8),
    "--check-shade-search6": (4, 4, 4, 2, 2, 3, 5, 5, 42, 42),
    "--check-shade-turn6": (4, 4, 4, 2, 2, 3, 5, 5),
    "--check-shade-creeper6": (4, 5, 5, 5, 5, 5, 5, 4),
    "--check-shade-east6": (4, 5, 5, 5, 5, 5, 5, 3),
    "--check-shade-exit6": (4, 5, 5, 5, 5, 5, 5, 5, 5),
    "--check-shade-manticore6": (2,),
    "--check-shade-stair6": (9,),
    "--check-shade-thief6": (4, 4, 4, 8),
    "--check-shade-purse6": (4, 4, 4, 3, 7),
}
SAVED_RESISTANCE = {case + "-save": actions[-2:] for case, actions in RESISTANCE_THIRTEEN.items()
                    if len(actions) == 5}
SAVED_RESISTANCE.update({case + "-save": actions for case, actions in RESISTANCE_FIFTEEN.items() if len(actions) == 2})
SHADE_SIX = {
    **dict.fromkeys(SAVED_RESISTANCE, (13, 41, 10, 2, 14876, 11)),
    "--check-shade-stairs9": (9, 44, 24, 11, 10351, 60),
    "--check-shade-north7": (7, 3, 18, 4, 4651, 43),
    "--check-shade-north8": (8, 10, 55, 1, 4701, 46),
    "--check-shade-separated8": (8, 47, 4, 1, 4701, 9),
    **dict.fromkeys(SHADE_TURNS, (6, 2, 18, 3, 3176, 32)),
    "--check-shade-healed5": (5, 47, 56, 18, 7626, 22),
    **dict.fromkeys(("--check-shade-trained6", "--check-shade-bat6", "--check-shade-pool6", "--check-shade-bear6", "--check-shade-watch6"), (6, 45, 30, 18, 7851, 26)),
    "--check-shade-cursed6": (6, 40, 27, 18, 8126, 26),
    "--check-shade-defeated6": (6, 25, 29, 17, 8451, 25),
    "--check-shade-trained7": (7, 62, 9, 17, 8876, 29),
    "--check-shade-trained8": (8, 45, 26, 18, 9026, 6),
    "--check-shade-avoid8": (8, 45, 26, 18, 9026, 6),
    "--check-shade-trained9": (9, 33, 49, 18, 10476, 8),
    "--check-shade-trained10": (10, 21, 17, 18, 11126, 7),
    "--check-shade-wizard10": (10, 53, 31, 16, 12476, 6),
    "--check-shade-withdraw10": (10, 53, 31, 16, 12476, 6),
    "--check-shade-pass10": (10, 53, 31, 16, 12476, 6),
    "--check-shade-trained11": (11, 41, 33, 11, 13689, 3),
    "--check-shade-trained12": (12, 25, 11, 17, 17343, 10),
    "--check-shade-trained13": (13, 1, 13, 18, 17417, 3),
    "--check-shade-trained16": (16, 56, 32, 18, 18951, 18),
    "--check-shade-dust16": (16, 56, 32, 18, 18951, 18),
    "--check-shade-east16": (16, 56, 32, 18, 18951, 18),
    "--check-shade-stairs17": (17, 56, 28, 18, 20751, 12),
    "--check-shade-trained18": (18, 6, 52, 12, 24376, 11),
    "--check-shade-trained19": (19, 6, 16, 13, 24701, 4),
    "--check-shade-stairs19": (19, 6, 16, 13, 24701, 4),
    "--check-shade-trained20": (20, 22, 12, 13, 24776, 15),
    "--check-shade-trained21": (21, 44, 4, 15, 26501, 15),
    "--check-shade-trained22": (22, 47, 51, 9, 28651, 21),
    "--check-shade-trained23": (23, 49, 11, 10, 29826, 10),
    **{case: (24, 36, 25, 10, 31351, 20) for case in ("--check-shade-trained24", "--check-shade-heal24", "--check-shade-late24")},
    "--check-shade-trained25": (25, 58, 27, 10, 31576, 19),
    "--check-shade-escape25": (25, 58, 27, 10, 31576, 19),
    **{case: (26, 13, 59, 2, 31751, 22) for case in TRAINED26},
    "--check-shade-healed26": (26, 36, 55, 18, 33751, 4),
    "--check-shade-healed27": (27, 9, 59, 12, 35451, 22),
    "--check-shade-fiend27": (27, 6, 30, 12, 38126, 22),
    "--check-shade-throne27": (27, 6, 30, 12, 38126, 22),
    "--check-shade-trap27-healed": (27, 6, 30, 12, 38126, 22),
    **{case: (25, 49, 62, 18, 31626, 12) for case in HEALED25},
    "--check-shade-east25": (25, 58, 27, 10, 31576, 19),
    "--check-shade-stairs22": (22, 47, 51, 9, 28651, 21),
    "--check-shade-stairs21": (21, 44, 4, 15, 26501, 15),
    "--check-shade-trained17": (17, 56, 28, 18, 20751, 12),
    "--check-shade-dragon17": (17, 56, 28, 18, 20751, 12),
    **dict.fromkeys(("--check-shade-bracers6", "--check-shade-protected6"), (6, 23, 26, 17, 8626, 25)),
    "--check-shade-ant10": (10, 28, 27, 8, 10401, 73),
    "--check-shade-giant10": (10, 28, 27, 8, 10401, 73),
    "--check-shade-marker10": (10, 28, 27, 8, 10401, 73),
    "--check-shade-bandit10": (10, 28, 27, 8, 10401, 73),
    "--check-shade-rat10": (10, 21, 27, 7, 10726, 73),
    "--check-shade-thief10": (10, 21, 27, 7, 10726, 73),
    "--check-shade-lizard10": (10, 21, 27, 7, 10726, 73),
    "--check-shade-acid10": (10, 28, 27, 8, 10401, 73),
    "--check-shade-stair11": (10, 28, 27, 8, 10401, 73),
    "--check-shade-pile11": (11, 49, 40, 5, 11751, 85),
    "--check-shade-room11": (11, 2, 18, 5, 11751, 85),
    "--check-shade-passage11": (11, 22, 17, 5, 11751, 81),
    "--check-shade-slime11": (11, 28, 28, 2, 11751, 81),
    "--check-shade-acid11": (11, 53, 49, 2, 13501, 79),
    "--check-shade-link11": (11, 46, 59, 2, 13901, 79),
    **{case: (12, row, col, 2, tick, 82) for case, (_, row, col, tick, _) in WEST_TWELVE.items()},
    **dict.fromkeys(WRAITH_MOVES, (12, 34, 29, 2, 13926, 90)),
    "--check-shade-wraith12": (12, 34, 29, 2, 13926, 90),
    "--check-shade-scroll13": (13, 24, 45, 2, 14701, 14),
    "--check-shade-stairs13": (13, 14, 11, 2, 17226, 14),
    "--check-shade-landing14": (14, 15, 50, 2, 17251, 17),
    "--check-shade-live14": (14, 25, 36, 2, 17251, 6),
    **dict.fromkeys(COLD_SCROLL, (26, 21, 4, 11, 29126, 17)),
    **dict.fromkeys(TROLL_SCROLL, (26, 12, 21, 11, 29126, 17)),
    "--check-shade-adjacent26": (26, 11, 21, 11, 29126, 17),
    "--check-shade-indirect26": (26, 12, 21, 3, 29126, 17),
    "--check-shade-mutual26": (26, 12, 21, 2, 29126, 17),
    "--check-shade-lethal26": (26, 21, 4, 8, 29126, 17),
    "--check-shade-summon26": (26, 17, 8, 11, 29076, 17),
    "--check-shade-staff26": (26, 17, 8, 11, 29076, 17),
    "--check-shade-scroll26": (26, 21, 4, 11, 29126, 17),
    "--check-shade-armor14": (14, 54, 16, 11, 24901, 6),
    "--check-shade-picked14": (14, 54, 16, 11, 24901, 6),
    "--check-shade-equipped14": (14, 54, 16, 11, 25001, 6),
    "--check-shade-removed14": (14, 54, 16, 11, 25051, 6),
    "--check-shade-corridor14": (14, 25, 51, 3, 20051, 6),
    "--check-shade-south14": (14, 61, 53, 5, 27376, 6),
    "--check-shade-stairs14": (14, 50, 16, 11, 24751, 6),
    **{case + "-save": (15, 25, 13, 11, 24876, 5) for case, actions in RESISTANCE_FIFTEEN.items() if len(actions) == 2},
    "--check-shade-live15": (15, 25, 13, 11, 24776, 5),
    "--check-shade-fall15": (15, 59, 20, 11, 26051, 5),
    "--check-shade-blue18": (18, 4, 56, 11, 27001, 14),
    "--check-shade-fall20": (20, 40, 28, 11, 27676, 20),
    "--check-shade-ice22": (22, 10, 54, 9, 27926, 23),
    "--check-shade-slow22": (22, 10, 54, 9, 28026, 23),
    "--check-shade-acid22": (22, 10, 54, 9, 28026, 23),
    "--check-shade-create22": (22, 10, 54, 9, 27926, 23),
    "--check-shade-west22": (22, 10, 54, 9, 27926, 23),
    "--check-shade-scroll22": (22, 5, 47, 10, 28201, 23),
    "--check-shade-fall22": (22, 5, 47, 10, 28301, 23),
    "--check-shade-resist23": (23, 6, 32, 10, 28326, 16),
    "--check-shade-stairs23": (23, 6, 32, 10, 28326, 16),
    "--check-shade-safe23": (23, 6, 32, 10, 28326, 16),
    "--check-shade-search23": (23, 6, 32, 10, 28326, 16),
    "--check-shade-south23": (23, 6, 32, 10, 28326, 16),
    "--check-shade-resist24": (24, 20, 28, 2, 28626, 14),
    "--check-shade-north24": (24, 20, 28, 2, 28626, 14),
    "--check-shade-east24": (24, 3, 53, 10, 28651, 22),
    "--check-shade-stairs25": (25, 22, 17, 10, 28701, 13),
    "--check-shade-east26": (26, 16, 5, 11, 29001, 17),
    "--check-shade-stairs26": (26, 16, 5, 11, 29001, 17),
    "--check-shade-door27": (27, 32, 5, 11, 30651, 22),
    "--check-shade-east27": (27, 32, 5, 11, 30651, 22),
    "--check-shade-west27": (27, 32, 5, 11, 30651, 22),
    "--check-shade-devil26": (26, 26, 32, 11, 29726, 17),
    "--check-shade-search24": (24, 20, 28, 2, 28626, 14),
    "--check-shade-up24": (24, 20, 28, 2, 28626, 14),
    "--check-shade-south24": (24, 20, 28, 2, 28626, 14),
    "--check-shade-door22": (22, 10, 54, 9, 27926, 23),
    "--check-shade-search22": (22, 10, 54, 9, 27926, 23),
    "--check-shade-bump22": (22, 10, 54, 9, 27926, 23),
    "--check-shade-rocks22": (22, 10, 54, 9, 27926, 23),
    "--check-shade-stairs18": (18, 4, 56, 11, 27001, 14),
    "--check-shade-detour18": (18, 4, 56, 11, 27001, 14),
    "--check-shade-create15": (15, 25, 13, 11, 24776, 5),
    **dict.fromkeys(RESISTANCE_FIFTEEN, (15, 25, 13, 11, 24776, 5)),
    "--check-shade-north15": (15, 25, 13, 11, 24776, 5),
    "--check-shade-east15": (15, 25, 13, 11, 24776, 5),
    "--check-shade-door14": (14, 25, 51, 3, 20051, 6),
    "--check-shade-room14": (14, 25, 51, 3, 20051, 6),
    "--check-shade-west14": (14, 25, 51, 3, 20051, 6),
    "--check-shade-east14": (14, 25, 36, 2, 17251, 6),
    "--check-shade-search14": (14, 25, 36, 2, 17251, 6),
    "--check-shade-secret13": (13, 34, 4, 2, 16926, 14),
    "--check-shade-live13": (13, 38, 10, 2, 14701, 11),
    "--check-shade-north13": (13, 38, 10, 2, 14701, 11),
    "--check-shade-search13": (13, 38, 10, 2, 14701, 11),
    "--check-shade-spent13": (13, 41, 10, 2, 14876, 11),
    "--check-shade-safe13": (13, 41, 10, 2, 14776, 11),
    **dict.fromkeys(ELEMENTAL_THIRTEEN, (13, 24, 45, 2, 14701, 14)),
    **dict.fromkeys(RESISTANCE_THIRTEEN, (13, 38, 10, 2, 14701, 11)),
    "--check-shade-create13": (13, 38, 10, 2, 14701, 11),
    "--check-shade-wolf13": (13, 38, 10, 2, 14701, 11),
    "--check-shade-live12": (12, 38, 41, 2, 13976, 82),
    "--check-shade-east12": (12, 40, 27, 2, 13926, 83),
    "--check-shade-ant11": (11, 56, 11, 5, 11976, 79),
    "--check-shade-wolf11": (11, 57, 10, 5, 11901, 79),
    "--check-shade-east11": (11, 55, 4, 5, 11751, 79),
    "--check-shade-live11": (11, 55, 4, 5, 11751, 79),
    "--check-shade-mirror11": (11, 29, 21, 5, 11751, 80),
    "--check-shade-arrival11": (11, 62, 54, 5, 11751, 80),
    "--check-shade-shadow10": (10, 28, 27, 8, 10401, 73),
    "--check-shade-ogre10": (10, 12, 38, 11, 10401, 68),
    "--check-shade-statue10": (10, 12, 38, 11, 10401, 68),
    "--check-shade-terrain61-8": (8, 2, 4, 11, 10301, 10),
    "--check-shade-south8": (8, 61, 53, 11, 10301, 50),
    "--check-shade-slime8": (8, 37, 27, 11, 10301, 50),
    "--check-shade-south37": (8, 34, 36, 11, 10301, 15),
    "--check-shade-south38": (8, 15, 33, 11, 10301, 15),
    "--check-shade-cache9": (9, 52, 44, 11, 10351, 7),
    "--check-shade-south9": (9, 62, 54, 11, 10351, 62),
    "--check-shade-render9": (9, 47, 4, 11, 10351, 55),
    "--check-shade-tile9": (9, 55, 1, 11, 10351, 59),
    "--check-shade-bear9": (9, 55, 1, 11, 10351, 59),
    "--check-shade-manticore9": (9, 55, 1, 11, 10351, 59),
    "--check-shade-corridor9": (9, 55, 1, 11, 10351, 59),
    "--check-shade-dragon9": (9, 17, 41, 11, 10351, 55),
    "--check-shade-door8": (8, 22, 24, 11, 10301, 46),
    "--check-shade-bandit7": (7, 58, 45, 6, 5926, 38),
    "--check-shade-search7": (7, 59, 19, 4, 4651, 38),
    "--check-shade-glyph6": (6, 23, 53, 8, 4501, 31),
    "--check-shade-heal6": SHADE_POTIONS["--check-shade-heal6"][0],
    "--check-shade-spider6": SHADE_POTIONS["--check-shade-heal6"][0],
    "--check-shade-south5": (5, 42, 24, 3, 3101, 26),
    "--check-shade-north5": SHADE_POTIONS["--check-shade-heal5"][0],
    "--check-shade-cache6-1": (6, 7, 28, 3, 3176, 16),
    "--check-shade-cache6-9": (6, 3, 53, 3, 3176, 13),
    "--check-shade-cache6-23": (6, 21, 20, 3, 3176, 9),
    "--check-shade-cache6-27": (6, 53, 14, 3, 3176, 17),
    "--check-shade-cache6-31": (6, 38, 38, 3, 3176, 12),
    "--check-shade-visible6": (6, 9, 22, 3, 3176, 37),
    "--check-shade-hidden6": (6, 9, 22, 3, 3176, 31),
    "--check-shade-follower6": (6, 14, 33, 3, 3176, 32),
    "--check-shade-render6": (6, 25, 52, 3, 3176, 29),
    "--check-shade-passage6": (6, 57, 45, 3, 3176, 35),
}
SHADE_MELEE = tuple(f"--check-shade-melee{i}" for i in range(3, 7))
IMPORT_WALK_RESISTANCE = {f"--check-import-walk23-{spell}": (spell,) + (7,)*10 + ("H", 8) for spell in (21, 22)}
IMPORT_RESISTANCE = {f"--check-import-resist23-{a}-{b}": (a, b) for a in (21, 22) for b in (21, 22)}
IMPORT_RESISTANCE.update({"--check-import-resist23-many": (21, 21, 21, 22, 22)})
IMPORT_RESISTANCE["--check-import-resist23-search"] = IMPORT_RESISTANCE["--check-import-resist23-many"] + ("S",)
IMPORT_RESISTANCE_SAVES = {case + "-save": casts for case, casts in IMPORT_RESISTANCE.items()}
IMPORT_RESISTANCE_SAVES.update({case + "-save": commands[:1] for case, commands in IMPORT_WALK_RESISTANCE.items()})
IMPORT_RESISTANCE_SAVES["--check-import-pursuit23-save"] = (21,)*4
IMPORT_WALK_RESISTANCE["--check-import-pursuit23"] = (21,)*4 + (7,)*10 + ("H",) + (3,)*10
LEVEL_UP_SPELL = {"--check-shade-phase5": 4, "--check-shade-shield5": 5}.get(sys.argv[1] if len(sys.argv) == 3 else None, 0)
RESUME_SAVE = Path(sys.argv[2]) if len(sys.argv) == 3 and sys.argv[1] in ("--check-ogre-pile", "--check-ogre-splash", "--check-west-sign", "--check-east-sign", "--check-town-signs", "--check-returned-fight", "--check-returned-round", "--check-returned-stair", "--check-returned-arch", "--check-returned-keep", "--check-shade-slow-resist8", "--check-shade-phase5", "--check-shade-shield5", *SHADE_SIX, *LOWER_ROUTES, *TWENTY_TWO_ROUTES, *TWENTY_ONE_ROUTES, "--check-twenty-stair", "--check-twenty-staff", *TWENTY_ROUTES, *NINETEEN_ROUTES, *EIGHTEEN_ROUTES, "--check-level-two-resume", "--check-fresh-staff", "--check-level-three", "--check-fresh-town", "--check-fresh-corridor", "--check-fresh-encounter", "--check-ice-devil", "--check-wraith", "--check-ascent", "--check-import-southwest", "--check-import-yearfight23", "--check-import-yearwalk23", "--check-import-year23", "--check-import-door23", "--check-import-up23", *IMPORT_WALK_RESISTANCE, *IMPORT_RESISTANCE, *IMPORT_RESISTANCE_SAVES, "--check-import-east23", "--check-import-dragon23", "--check-import-freeze23", "--check-import-search23", "--check-import-direct23", "--check-import-glyph22", "--check-import-ridge22", "--check-import-east22", "--check-import-up23-save", "--check-import-expiry22", "--check-import-expired22", "--check-import-hall22", "--check-import-cloak22", "--check-import-escape22", "--check-import-pursuit22", "--check-import-berserker22", "--check-import-direct22", "--check-import-direct19", "--check-import-direct20", "--check-import-direct21", "--check-import-west21", "--check-import-west19", "--check-import-west20", "--check-import-giant20", "--check-import-fall20", "--check-import-room20", "--check-import-south20", "--check-import-year20", "--check-import-yearsearch20", "--check-import-mana20", "--check-import-rest20", "--check-import-twenty", "--check-import-stairs19", "--check-import-nineteen", "--check-import-stairs18", "--check-import-eighteen", "--check-import-west17", "--check-import-seventeen", "--check-import-slow17", "--check-import-dragon17", "--check-import-search17", "--check-import-sixteen", "--check-import-blade", "--check-import-north15", "--check-import-fifteen", "--check-import-bear-man", "--check-import-fourteen", "--check-import-escape14", "--check-import-door14", "--check-import-pursuit", "--check-import-glyph", "--check-import-far", "--check-import-creeper", "--check-import-west", "--check-import-heal", "--check-import-fatal-heal", "--check-import-month", "--check-import-counter", "--check-import-buffet", "--check-import-thirteen", "--check-import-twelve", "--check-import-eleven", "--check-import-east", "--check-import-ten", "--check-import-alternate", "--check-import-lightning", "--check-import-nine", "--check-import-eight", "--check-import-door", "--check-import-north", "--check-import-seven", "--check-import-six", "--check-import-five", "--check-import-four", *SHADE_POTIONS, *SHADE_MELEE, "--check-shade-five", "--check-shade-wield5", "--check-shade-dog5", "--check-shade-lizard5", "--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES, "--check-shade-render5", "--check-shade-four", "--check-shade-fall4", "--check-shade-afterfall6", "--check-shade-bear7", "--check-shade-slow7", "--check-shade-bat8", "--check-shade-ice8", "--check-shade-day6", "--check-fresh-four", "--check-four-return", "--check-five", "--check-five-search", "--check-five-loot", "--check-six-entry", "--check-six-day", "--check-six-return", "--check-six-shield", "--check-six-occupied", "--check-seven-entry", "--check-helm-shade", "--check-helm-town", "--check-eight-helm", "--check-eight-entry", "--check-eight-day", "--check-nine-entry", "--check-ten-entry", "--check-ten-healed", "--check-eleven-entry", "--check-twelve-entry", "--check-twelve-east", "--check-twelve-wight", "--check-thirteen-entry", "--check-twelve-follower", "--check-twelve-full", "--check-twenty-seven-entry", "--check-twenty-six-entry", "--check-twenty-five-entry", "--check-twenty-three-entry", "--check-twenty-four-entry", "--check-twenty-two-entry", "--check-twenty-one-entry", "--check-twenty-stair", "--check-twenty-staff", "--check-twenty-entry", "--check-nineteen-entry", "--check-eighteen-entry", "--check-seventeen-berserker", "--check-seventeen-bear", "--check-seventeen-entry", "--check-sixteen-entry", "--check-fifteen-entry", "--check-fifteen-west", "--check-fourteen-entry", "--check-fourteen-creeper", "--check-fourteen-glyph") else None
FRESH_CASE = sys.argv[1] if RESUME_SAVE else None
if FRESH_CASE == "--check-shade-slow-resist8":
    FRESH_CASE = "--check-shade-bat8"
    SHADE_TURNS[FRESH_CASE] = (9, 21, 22) + (42,) * 18
if LEVEL_UP_SPELL:
    FRESH_CASE = "--check-shade-dog5"
    SHADE_TURNS[FRESH_CASE] += (LEVEL_UP_SPELL,) * (4 if LEVEL_UP_SPELL == 4 else 1)
    if LEVEL_UP_SPELL == 5:
        SHADE_TURNS[FRESH_CASE] += (42,)*12
DEEP_ACTIONS = (LOWER_ROUTES | TWENTY_TWO_ROUTES | TWENTY_ONE_ROUTES | TWENTY_ROUTES | NINETEEN_ROUTES | EIGHTEEN_ROUTES).get(FRESH_CASE, (9,))
gate_attack = FRESH_CASE == "--check-twenty-seven-gates"
direct_attack = {f"--check-twenty-seven-{case}": case for case in ("direct", "hit", "defeat")}.get(FRESH_CASE)
giant_route = FRESH_CASE == "--check-twenty-four-giant"
throne_route = FRESH_CASE == "--check-twenty-four-throne"
gold_pickup = FRESH_CASE == "--check-twenty-six-gold"
alternate_stair = FRESH_CASE in ("--check-twenty-four-alternate", "--check-twenty-six-alternate")
if FRESH_CASE in LOWER_ROUTES:
    FRESH_CASE = FRESH_CASE.rsplit("-", 1)[0] + "-entry"
if FRESH_CASE in TWENTY_TWO_ROUTES:
    FRESH_CASE = "--check-twenty-two-entry"
if FRESH_CASE in TWENTY_ONE_ROUTES:
    FRESH_CASE = "--check-twenty-one-entry"
if FRESH_CASE in TWENTY_ROUTES:
    FRESH_CASE = "--check-twenty-entry"
if FRESH_CASE in NINETEEN_ROUTES:
    FRESH_CASE = "--check-nineteen-entry"
if FRESH_CASE in EIGHTEEN_ROUTES:
    FRESH_CASE = "--check-eighteen-entry"
ENCOUNTER = FRESH_CASE if FRESH_CASE in ("--check-seventeen-berserker", "--check-seventeen-bear") else None
if ENCOUNTER:
    FRESH_CASE = "--check-seventeen-entry"
MULTICACHE_PROBE = sys.argv[1:] == ["--native-multicache"]
ACTIVE_LEVEL_PROBE = sys.argv[1:] in (["--native-active-floor"], ["--native-active-floor-cold"],
    ["--native-active-level-six"], ["--native-active-level-six-cold"],
    ["--native-active-level-seven"], ["--native-active-level-seven-cold"],
    ["--native-active-level-eight"], ["--native-active-level-eight-cold"],
    ["--native-active-level-nine"], ["--native-active-level-nine-cold"],
    ["--native-active-level-ten"], ["--native-active-level-ten-cold"],
    ["--native-active-level-eleven"], ["--native-active-level-eleven-cold"],
    ["--native-active-level-twelve"], ["--native-active-level-twelve-cold"],
    ["--native-active-level-thirteen"], ["--native-active-level-thirteen-cold"],
    ["--native-active-level-fourteen"], ["--native-active-level-fourteen-cold"],
    ["--native-active-level-fifteen"], ["--native-active-level-fifteen-cold"],
    ["--native-active-level-sixteen"], ["--native-active-level-sixteen-cold"],
    ["--native-active-level-seventeen"], ["--native-active-level-seventeen-cold"],
    ["--native-active-level-eighteen"], ["--native-active-level-eighteen-cold"],
    ["--native-active-level-nineteen"], ["--native-active-level-nineteen-cold"],
    ["--native-active-level-twenty"], ["--native-active-level-twenty-cold"])
ACTIVE_LEVEL = 20 if sys.argv[1:] in (["--native-active-level-twenty"], ["--native-active-level-twenty-cold"]) else \
    19 if sys.argv[1:] in (["--native-active-level-nineteen"], ["--native-active-level-nineteen-cold"]) else \
    18 if sys.argv[1:] in (["--native-active-level-eighteen"], ["--native-active-level-eighteen-cold"]) else \
    17 if sys.argv[1:] in (["--native-active-level-seventeen"], ["--native-active-level-seventeen-cold"]) else \
    16 if sys.argv[1:] in (["--native-active-level-sixteen"], ["--native-active-level-sixteen-cold"]) else \
    15 if sys.argv[1:] in (["--native-active-level-fifteen"], ["--native-active-level-fifteen-cold"]) else \
    14 if sys.argv[1:] in (["--native-active-level-fourteen"], ["--native-active-level-fourteen-cold"]) else \
    13 if sys.argv[1:] in (["--native-active-level-thirteen"], ["--native-active-level-thirteen-cold"]) else \
    12 if sys.argv[1:] in (["--native-active-level-twelve"], ["--native-active-level-twelve-cold"]) else \
    11 if sys.argv[1:] in (["--native-active-level-eleven"], ["--native-active-level-eleven-cold"]) else \
    10 if sys.argv[1:] in (["--native-active-level-ten"], ["--native-active-level-ten-cold"]) else \
    9 if sys.argv[1:] in (["--native-active-level-nine"], ["--native-active-level-nine-cold"]) else \
    8 if sys.argv[1:] in (["--native-active-level-eight"], ["--native-active-level-eight-cold"]) else \
    7 if sys.argv[1:] in (["--native-active-level-seven"], ["--native-active-level-seven-cold"]) else \
    6 if sys.argv[1:] in (["--native-active-level-six"], ["--native-active-level-six-cold"]) else 5
ACTIVE_FLOOR_COLD_PROBE = sys.argv[1:] in (["--native-active-floor-cold"], ["--native-active-level-six-cold"],
    ["--native-active-level-seven-cold"], ["--native-active-level-eight-cold"], ["--native-active-level-nine-cold"])
ACTIVE_FLOOR_COLD_PROBE = ACTIVE_FLOOR_COLD_PROBE or sys.argv[1:] in (["--native-active-level-ten-cold"], ["--native-active-level-eleven-cold"], ["--native-active-level-twelve-cold"], ["--native-active-level-thirteen-cold"], ["--native-active-level-fourteen-cold"], ["--native-active-level-fifteen-cold"], ["--native-active-level-sixteen-cold"], ["--native-active-level-seventeen-cold"], ["--native-active-level-eighteen-cold"], ["--native-active-level-nineteen-cold"], ["--native-active-level-twenty-cold"])
from unicorn import UC_HOOK_CODE, UC_HOOK_MEM_WRITE

root = Path(__file__).resolve().parents[2]
source_path = root / 'CastleOfTheWinds/analysis/check_episode_two_part_one_import.py'
source = source_path.read_text()
old_kernel_assert = '        assert old_kernel_end in source, "Episode Two kernel API dispatch changed."'
new_kernel_assert = '''        global_kernel_markers = (
            '    elif ordinal == 15:', '    elif ordinal == 16:', '    elif ordinal == 17:',
            '    elif ordinal == 18:', '    elif ordinal == 19:', '    elif ordinal == 20:',
        )
        assert all(marker in source for marker in global_kernel_markers), "Episode Two Global* kernel API dispatch changed."'''
assert source.count(old_kernel_assert) == 1
source = source.replace(old_kernel_assert, new_kernel_assert, 1)
# shortcut: the 4 KiB file buffer stays opaque because all native reads and writes are intercepted.
assert source.count('        source = HARNESS.read_text()\n') == 1
source = source.replace(
    '        source = HARNESS.read_text()\n',
    '        source = HARNESS.read_text()\n'
    '        source = source.replace(\'    if ordinal == 5:\\n        length, flags = struct.unpack("<HH", cpu.mem_read(args, 4))\\n        assert flags == 0x42 and length > 0 and (next_handle >= 0x6060 or length <= 512), (length, flags)\', '
    '                           \'    if ordinal == 5:\\n        length, flags = struct.unpack("<HH", cpu.mem_read(args, 4))\\n        if flags == 0x20 and length == 0x1000:\\n            ret(4, 0x7700)\\n            return\\n        assert flags == 0x42 and length > 0 and (next_handle >= 0x6060 or length <= 512), (length, flags)\', 1)\n'
    '        source = source.replace(\'    else:\\n        raise AssertionError(("unexpected KERNEL import", ordinal))\', '
    '                           \'    elif ordinal in (23, 24):\\n        (segment,) = struct.unpack("<H", cpu.mem_read(args, 2))\\n        assert segment == 0xffff, (ordinal, segment)\\n        ret(2, 0)\\n    else:\\n        raise AssertionError(("unexpected KERNEL import", ordinal))\', 1)\n',
    1)
assert source.count('NATIVE_PAGE15_PROBE = sys.argv[1:] == ["--native-page15-save"]') == 1
source = source.replace(
    'NATIVE_PAGE15_PROBE = sys.argv[1:] == ["--native-page15-save"]',
    'NATIVE_PAGE15_PROBE = sys.argv[1:] == ["--native-page15-save"]\nC2_WRITER_PROBE = True\nACTIVE_FLOOR_PROBE = ' + repr(ACTIVE_LEVEL_PROBE) +
    '\nACTIVE_FLOOR_COLD_PROBE = ' + repr(ACTIVE_FLOOR_COLD_PROBE) + '\nACTIVE_LEVEL = ' + str(ACTIVE_LEVEL), 1)
anchor = '        def shim(cpu, address, size, user):\n'
writer_hook = '''        writer_active = [False]
        writer_output = bytearray()
        writer_position = [0]
        writer_calls = []
        writer_return_site = code19 + 0x0be0
        def c2_writer_hook(cpu, address, size, user):
            if address == writer_return_site:
                writer_calls.append(("return", cpu.reg_read(namespace["UC_X86_REG_AX"])) )
                cpu.emu_stop()
                return True
            if address == code2 + 0x097a:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                path, flags = struct.unpack("<2H", cpu.mem_read(data_base + sp + 4, 4))
                writer_calls.append(("path-check", path, flags))
                namespace["ret"](0, 2)
                return True
            if address == code2 + 0x2308:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                path, flags, mode, permissions = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                raw = bytearray()
                for i in range(260):
                    byte = cpu.mem_read((cpu.reg_read(namespace["UC_X86_REG_DS"]) << 4) + path + i, 1)[0]
                    if byte == 0: break
                    raw.append(byte)
                else: raise AssertionError("C2 save path is unterminated")
                assert raw.decode("ascii") == "C2SAVE.SAV", (raw, flags, mode, permissions)
                writer_calls.append(("open", raw.decode("ascii"), flags, mode, permissions))
                cpu.reg_write(namespace["UC_X86_REG_EFLAGS"], cpu.reg_read(namespace["UC_X86_REG_EFLAGS"]) & ~(1 | 0x80 | 0x800))
                namespace["ret"](0, 3)
                return True
            if address == code2 + 0x02ea:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                pointer, unit, count, handle = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                fd = cpu.mem_read(data_base + handle + 7, 1)[0]
                assert fd == 3, ("write file descriptor", hex(handle), fd)
                length = unit * count
                raw = bytes(cpu.mem_read((cpu.reg_read(namespace["UC_X86_REG_DS"]) << 4) + pointer, length))
                start = writer_position[0]
                end = start + len(raw)
                if end > len(writer_output): writer_output.extend(bytes(end - len(writer_output)))
                writer_output[start:end] = raw
                writer_position[0] = end
                writer_calls.append(("write", start, end, unit, count, pointer))
                namespace["ret"](0, count)
                return True
            if address == code2 + 0x05a4:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                (handle,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                assert cpu.mem_read(data_base + handle + 7, 1)[0] == 3, ("tell file descriptor", hex(handle))
                current = writer_position[0]
                writer_calls.append(("tell", current))
                namespace["ret"](0, current & 0xffff)
                cpu.reg_write(namespace["UC_X86_REG_DX"], current >> 16)
                return True
            if address == code2 + 0x0522:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                handle, low, high, origin = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                assert cpu.mem_read(data_base + handle + 7, 1)[0] == 3, ("seek file descriptor", hex(handle))
                raw = low | high << 16
                signed = raw - 0x100000000 if raw & 0x80000000 else raw
                if origin == 0: target = signed
                elif origin == 1: target = writer_position[0] + signed
                elif origin == 2: target = len(writer_output) + signed
                else: raise AssertionError(("seek origin", origin))
                assert 0 <= target <= 0x100000, ("seek target", target, origin)
                writer_position[0] = target
                writer_calls.append(("seek", target, origin))
                namespace["ret"](0, 0)
                return True
            if address == code2 + 0x00bc:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                (handle,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                assert cpu.mem_read(data_base + handle + 7, 1)[0] == 3, ("close file descriptor", hex(handle))
                writer_calls.append(("close", handle))
                namespace["ret"](0, 0)
                return True
            if address == code2 + 0x09dc:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                (path,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                writer_calls.append(("delete", path))
                namespace["ret"](0, 2)
                return True
            if address == code2 + 0x09b0:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                args = struct.unpack("<2H", cpu.mem_read(data_base + sp + 4, 4))
                raise AssertionError(("unexpected save backup rename", args))
            if address == segments[4]["address"] + 0x0298:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                args = struct.unpack("<2H", cpu.mem_read(data_base + sp + 4, 4))
                assert args == (0, 0x042e), ("status", args)
                writer_calls.append(("success-status", args))
                namespace["ret"](4, 0)
                return True
            return False

'''
assert source.count(anchor) == 1
source = source.replace(anchor, writer_hook + anchor + '            if writer_active[0] and c2_writer_hook(cpu, address, size, user):\n                return\n', 1)
run_anchor = '        namespace["story_page_mode"] = False\n'
run_code = '''        if C2_WRITER_PROBE:
            if ACTIVE_FLOOR_PROBE:
                if ACTIVE_LEVEL == 5:
                    movement = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-movement-oracle.json.gz", "rt"))
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-transition-oracle.json.gz", "rt"))
                    active, global_source = movement["initial"], transition["level5"]
                elif ACTIVE_LEVEL == 6:
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-transition-episode-2.json.gz", "rt"))
                    active = global_source = transition["level6"]
                elif ACTIVE_LEVEL == 7:
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz", "rt"))
                    active = global_source = transition["level7"]["state"]
                elif ACTIVE_LEVEL == 8:
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz", "rt"))
                    active = global_source = transition["level8Descent"]["state"]
                elif ACTIVE_LEVEL == 9:
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz", "rt"))
                    active = global_source = transition["level9Descent"]["state"]
                elif ACTIVE_LEVEL == 10:
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz", "rt"))
                    active = global_source = transition["level10Descent"]["state"]
                elif ACTIVE_LEVEL == 11:
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-eleven-transition-oracle.json.gz", "rt"))
                    active = global_source = transition["state"]
                elif ACTIVE_LEVEL == 12:
                    transition = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-twelve-transition-oracle.json.gz", "rt"))
                    active = global_source = transition["state"]
                elif ACTIVE_LEVEL >= 13:
                    previous = {13: "twelve", 14: "thirteen", 15: "fourteen", 16: "fifteen",
                                17: "sixteen", 18: "seventeen", 19: "eighteen", 20: "nineteen"}[ACTIVE_LEVEL]
                    current = {13: "thirteen", 14: "fourteen", 15: "fifteen", 16: "sixteen",
                               17: "seventeen", 18: "eighteen", 19: "nineteen", 20: "twenty"}[ACTIVE_LEVEL]
                    transition_path = ROOT / f"CastleOfTheWinds/evidence/ghidra/episode-2-level-{previous}-to-{current}-oracle.json.gz"
                    transition = json.load(gzip.open(transition_path, "rt"))
                    active = global_source = transition["stair"]["state"] if ACTIVE_LEVEL == 13 else transition["state"] if ACTIVE_LEVEL < 20 else transition["result"]
                assert transition.get("nativeSourceSha256", transition.get("sourceSha256")) == namespace["SOURCE_HASH"]
                active_data = bytes.fromhex(active["dataSegment"])
                assert struct.unpack_from("<H", active_data, 0x0096)[0] == ACTIVE_LEVEL
                cpu.mem_write(data_base, active_data)
                heap.clear()
                for allocation in active["allocations"]:
                    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
                    pointer = struct.unpack_from("<H", active_data, handle)[0]
                    assert len(raw) == allocation["length"]
                    heap[handle] = (pointer, len(raw))
                    cpu.mem_write(data_base + pointer, raw)
                namespace["next_handle"], namespace["next_pointer"] = active["nextHandle"], active["nextPointer"]
                namespace["global_blocks"].clear()
                for block in global_source["globalAllocations"]:
                    namespace["global_blocks"][block["handle"]] = {key: block[key] for key in ("offset", "length", "segment")}
                    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
                namespace["next_global_handle"][0] = global_source["nextGlobalHandle"]
                namespace["next_global_offset"][0] = global_source["nextGlobalOffset"]
                namespace["next_global_segment"][0] = global_source["nextGlobalSegment"]
                if ACTIVE_LEVEL >= 8:
                    # 4000 overlaps loaded code; preserve later native selectors and move earlier ones to 5000.
                    namespace["next_global_segment"][0] = max(namespace["next_global_segment"][0], 0x5000)
            pre_save_data = bytes(cpu.mem_read(data_base, 0x10000))
            pre_save_global_data = bytes(cpu.mem_read(0xE0000, 0x10000))
            pre_save_heap = heap.copy()
            pre_save_allocations = [{"handle": handle, "length": length,
                                     "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
                                    for handle, (pointer, length) in sorted(heap.items())]
            pre_save_global_blocks = {handle: values.copy() for handle, values in namespace["global_blocks"].items()}
            pre_save_global_allocations = [{"handle": handle, "length": block["length"],
                                            "offset": block["offset"], "segment": block["segment"],
                                            "bytes": bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex()}
                                           for handle, block in sorted(namespace["global_blocks"].items())]
            pre_save_counters = (namespace["next_handle"], namespace["next_global_handle"][0], namespace["next_global_offset"][0])
            multi_cache_input = []
            if MULTICACHE_PROBE:
                cache_fixture = json.load(gzip.open(ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-six-transition-episode-2.json.gz", "rt"))
                cache_data = bytes.fromhex(cache_fixture["level6"]["dataSegment"])
                native_caches = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                                 for allocation in cache_fixture["level6"]["globalAllocations"]}
                for level in (3, 4, 5):
                    descriptor = 0x3d96 + level * 36
                    cache_handle = struct.unpack_from("<H", cache_data, descriptor + 6)[0]
                    cache_bytes = native_caches[cache_handle]
                    assert cache_handle not in namespace["global_blocks"], hex(cache_handle)
                    cache_offset = namespace["next_global_offset"][0]
                    cache_end = cache_offset + ((len(cache_bytes) + 15) & ~15)
                    assert cache_end <= 0x10000, (level, len(cache_bytes), hex(cache_offset))
                    namespace["global_blocks"][cache_handle] = {"offset": cache_offset, "length": len(cache_bytes), "segment": 0xE000}
                    cpu.mem_write(0xE0000 + cache_offset, cache_bytes)
                    namespace["next_global_offset"][0] = cache_end
                    cpu.mem_write(data_base + descriptor, cache_data[descriptor:descriptor + 36])
                    multi_cache_input.append({"level": level, "handle": cache_handle, "bytes": len(cache_bytes),
                                              "sha256": hashlib.sha256(cache_bytes).hexdigest()})
            save_path = (0xc000 if ACTIVE_LEVEL >= 6 else 0xf000) if ACTIVE_FLOOR_PROBE else 0xe300
            cpu.mem_write(data_base + save_path, b"C2SAVE.SAV\\0")
            for handle, (pointer, length) in heap.items():
                assert save_path + 11 <= pointer or pointer + length <= save_path, ("save path overlaps heap", hex(handle), hex(pointer), length)
            current_sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
            call_sp = 0xe000 if ACTIVE_LEVEL >= 6 else current_sp - 6
            if ACTIVE_LEVEL >= 6:
                assert all(pointer + length <= 0xc800 or pointer >= 0xe000
                           for pointer, length in heap.values()), "level-six native stack range overlaps the captured local heap"
            cpu.mem_write(data_base + call_sp, struct.pack("<3H", 0x0be0, code19 >> 4, save_path))
            writer_active[0] = True
            for register, value in (
                (namespace["UC_X86_REG_CS"], code19 >> 4),
                (namespace["UC_X86_REG_DS"], data_selector),
                (namespace["UC_X86_REG_SS"], data_selector),
                (namespace["UC_X86_REG_ES"], data_selector),
                (namespace["UC_X86_REG_SP"], call_sp),
            ):
                cpu.reg_write(register, value)
            cpu.emu_start(code19 + 0x01fe, 0, count=100_000_000)
            if not any(call[0] == "return" for call in writer_calls):
                raise AssertionError(("Native C2 writer did not return", hex(cpu.reg_read(namespace["UC_X86_REG_CS"])), hex(cpu.reg_read(namespace["UC_X86_REG_IP"])), writer_calls[-20:]))
            stream = bytes(writer_output)
            assert stream[:6] == b"\\x77\\x77\\x01\\x01\\x00C", stream[:8]
            save_hash = hashlib.sha256(stream).hexdigest()
            if not (MULTICACHE_PROBE or ACTIVE_FLOOR_PROBE):
                assert save_hash == "55e52fd9e8888f91bce5b7bbe3d7cddd60b36d82649e3facc8539c77cdb4e7e5", save_hash
            save_status_calls = namespace["status_calls"].copy()
            assert save_status_calls == [[0, "Game Saved."]], save_status_calls
            if ACTIVE_FLOOR_PROBE:
                suffix = "active-floor" if ACTIVE_LEVEL == 5 else f"active-level-{ACTIVE_LEVEL}"
                fixture = ROOT / f"CastleOfTheWinds/evidence/ghidra/episode-2-application-save-{suffix}.bin"
                oracle = ROOT / f"CastleOfTheWinds/evidence/ghidra/episode-2-application-save-{suffix}-oracle.json"
                fixture.write_bytes(stream)
                oracle.write_text(json.dumps({
                    "episodeTwoExecutableSha256": namespace["SOURCE_HASH"],
                    "writer": f"CASTLE2 1098:01fe; direct native writer from the captured level-{ACTIVE_LEVEL} state",
                    "activeLevel": ACTIVE_LEVEL,
                    "movementOracleResultSha256": movement["resultSha256"] if ACTIVE_LEVEL == 5 else None,
                    "transitionOracleResultSha256": transition.get("resultSha256"),
                    "transitionOracleFileSha256": hashlib.sha256(transition_path.read_bytes()).hexdigest() if ACTIVE_LEVEL >= 13 else None,
                    "sourceDataSha256": hashlib.sha256(pre_save_data).hexdigest(),
                    "sourceHeap": pre_save_allocations,
                    "sourceGlobalBlocks": pre_save_global_allocations,
                    "nativeSave": {"bytes": len(stream), "sha256": save_hash, "header": stream[:128].hex()},
                    "writerCalls": writer_calls,
                    "statusCalls": save_status_calls,
                    "limitations": [f"One generated level-{ACTIVE_LEVEL} constructor or transition state only; this does not establish arbitrary active-floor saves.",
                                     "The source is a captured native state, not a naturally played or cold-loaded save."],
                }, indent=2) + "\\n")
                print(json.dumps({"nativeSaveBytes": len(stream), "nativeSaveSha256": save_hash,
                                  "fixture": str(fixture.relative_to(ROOT)),
                                  "oracle": str(oracle.relative_to(ROOT))}))
            cpu.mem_write(data_base, pre_save_data)
            cpu.mem_write(0xE0000, pre_save_global_data)
            heap.clear()
            heap.update(pre_save_heap)
            loader_heap_relocations = []
            if ACTIVE_LEVEL >= 7:
                # The WNDPROC stack grows down through this captured heap's F000 high-water area.
                stack_start, stack_end = 0xF000, 0x10000
                next_pointer = 0x8000
                for handle, (pointer, length) in sorted(heap.items()):
                    if pointer >= stack_end or pointer + length <= stack_start:
                        continue
                    raw = bytes(cpu.mem_read(data_base + pointer, length))
                    while any(handle != other and next_pointer < other_pointer + other_length and
                              other_pointer < next_pointer + length
                              for other, (other_pointer, other_length) in heap.items()):
                        next_pointer = (next_pointer + 15) & ~15
                    cpu.mem_write(data_base + next_pointer, raw)
                    cpu.mem_write(data_base + handle, struct.pack("<H", next_pointer))
                    heap[handle] = (next_pointer, length)
                    loader_heap_relocations.append({"handle": handle, "from": pointer, "to": next_pointer,
                                                    "length": length, "record": raw.hex()})
                    next_pointer += (length + 15) & ~15
                remaining_overlaps = [(hex(handle), hex(pointer), length)
                                      for handle, (pointer, length) in heap.items()
                                      if pointer < stack_end and pointer + length > stack_start]
                assert not remaining_overlaps, (
                    "captured movable heap still overlaps the live WNDPROC stack",
                    hex(stack_start), hex(stack_end), remaining_overlaps)
                namespace["next_pointer"] = next_pointer
            namespace["global_blocks"].clear()
            namespace["global_blocks"].update(pre_save_global_blocks)
            namespace["next_handle"], namespace["next_global_handle"][0], namespace["next_global_offset"][0] = pre_save_counters
            imported_save = bytearray(stream)
            file_position[0] = 0 if ACTIVE_LEVEL >= 7 else 128
            writer_active[0] = False
            namespace["user_calls"].clear()
            namespace["kernel_calls"].clear()
            namespace["common_dialog_calls"].clear()
            namespace["status_calls"].clear()
            reads.clear(); seeks.clear(); presentation_shims.clear(); stopped.clear()
            result.clear(); imported_story[:] = [{"kind": "C2 native save load"}]
            story_history_before.clear()
            namespace["story_page_mode"] = False
            if ACTIVE_LEVEL >= 7:
                namespace["dos_file"].update(data=stream, path=None, position=0, opened=False)
                namespace["dos_calls"].clear()
            loader_bp = bp - 0x72 if ACTIVE_LEVEL >= 7 else bp
            cpu.mem_write(data_base + loader_bp - 0x300, stream[:128])
            cpu.mem_write(data_base + loader_bp - 0x0e, struct.pack("<H", 1))
            if ACTIVE_LEVEL >= 7:
                cpu.mem_write(data_base + bp - 2, struct.pack("<H", data_selector))
                cpu.mem_write(data_base + bp, struct.pack("<3H", bp - 1, 0, 0))
                cpu.mem_write(data_base + bp - 0x6C, bytes(0x6C))
            for register, value in (
                (namespace["UC_X86_REG_CS"], (code0 if ACTIVE_LEVEL >= 7 else code19) >> 4),
                (namespace["UC_X86_REG_DS"], data_selector),
                (namespace["UC_X86_REG_SS"], data_selector),
                (namespace["UC_X86_REG_ES"], data_selector),
                (namespace["UC_X86_REG_BP"], bp),
                (namespace["UC_X86_REG_SP"], bp - (0x6A if ACTIVE_LEVEL >= 7 else 0x3CE)),
            ):
                cpu.reg_write(register, value)
            map_writes = {}
            position_writes = []
            loader_target_writes = []
            map_build_calls = []
            current_map_build = [None]
            def trace_map_write(cpu, _access, address, size, value, _user):
                for i in range(size):
                    offset = address + i - data_base
                    if 0x4A94 <= offset < 0x4A98 or 0x6206 <= offset < 0x620A or 0xEF80 <= offset < 0xEFC0:
                        segment = cpu.reg_read(namespace["UC_X86_REG_CS"])
                        instruction = cpu.reg_read(namespace["UC_X86_REG_IP"])
                        segment_index = next(index for index, item in enumerate(segments) if item["address"] >> 4 == segment)
                        loader_target_writes.append({
                            "offset": offset, "before": cpu.mem_read(address + i, 1)[0],
                            "after": (value >> (i * 8)) & 0xff, "segmentIndex": segment_index,
                            "instruction": instruction,
                            "instructionBytes": bytes(cpu.mem_read((segment << 4) + instruction, 8)).hex(),
                        })
                    if not 0x0CF2 <= offset < 0x3CF2:
                        continue
                    old = cpu.mem_read(address + i, 1)[0]
                    new = (value >> (i * 8)) & 0xff
                    if old != new:
                        segment = cpu.reg_read(namespace["UC_X86_REG_CS"])
                        instruction = cpu.reg_read(namespace["UC_X86_REG_IP"])
                        segment_index = next(index for index, item in enumerate(segments) if item["address"] >> 4 == segment)
                        write = {
                            "before": old, "after": new,
                            "segment": segment, "segmentIndex": segment_index,
                            "instruction": instruction,
                            "instructionBytes": bytes(cpu.mem_read((segment << 4) + instruction, 8)).hex(),
                        }
                        if offset in (0x4e22, 0x4e23):
                            position_writes.append({"offset": offset, **write})
                        if 0x0CF2 <= offset < 0x3CF2:
                            map_writes[offset] = write
            cpu.hook_add(UC_HOOK_MEM_WRITE, trace_map_write)
            area_builder = segments[21]["address"]
            def trace_area_builder(cpu, address, _size, _user):
                bp0 = cpu.reg_read(namespace["UC_X86_REG_BP"])
                if address == area_builder + 0x35:
                    current_map_build[0] = {"iterations": [], "allocations": []}
                    map_build_calls.append(current_map_build[0])
                elif address == area_builder + 0x3a:
                    bx0, cs0 = struct.unpack("<2H", cpu.mem_read(data_base + bp0 - 8, 4))
                    iteration = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0c, 2))[0]
                    row = bytes(cpu.mem_read((cs0 << 4) + bx0, 13))
                    current_map_build[0]["iterations"].append({"number": iteration, "row": row.hex()})
                elif address == area_builder + 0x77:
                    map_cell = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0a, 2))[0]
                    row_offset, row_segment = struct.unpack("<2H", cpu.mem_read(data_base + bp0 - 8, 4))
                    row = bytes(cpu.mem_read((row_segment << 4) + row_offset, 13))
                    slot = cpu.reg_read(namespace["UC_X86_REG_AX"]) & 0xff
                    local_handle = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 4, 2))[0]
                    iteration = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0c, 2))[0]
                    current_map_build[0]["allocations"].append({"iteration": iteration, "slot": slot,
                        "handle": local_handle, "mapCell": map_cell, "record": row[5:13].hex()})
                elif address == area_builder + 0xa7:
                    current_map_build[0]["loopCounter"] = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0c, 2))[0]
            cpu.hook_add(UC_HOOK_CODE, trace_area_builder)
            cache_restore_trace = []
            cache_restore_phase = ["preloaded"]
            cache_restore_steps = {"preloaded": {"count": 0, "lastOffset": None},
                                   "cold": {"count": 0, "lastOffset": None}}
            cache_restore_tail = []
            def trace_cache_restore(cpu, address, _size, _user):
                if cache_restore_phase[0] == "cold":
                    cache_restore_tail.append([cpu.reg_read(namespace["UC_X86_REG_CS"]),
                                               cpu.reg_read(namespace["UC_X86_REG_IP"]),
                                               cpu.reg_read(namespace["UC_X86_REG_AX"]),
                                               cpu.reg_read(namespace["UC_X86_REG_SP"])])
                    if len(cache_restore_tail) > 32:
                        del cache_restore_tail[0]
                if code19 + 0x1ffc <= address < code19 + 0x225a:
                    step = cache_restore_steps[cache_restore_phase[0]]
                    step["count"] += 1
                    step["lastOffset"] = address - code19
                if address in (code19 + 0x1ffc, code19 + 0x2876):
                    level = struct.unpack("<H", cpu.mem_read(data_base + 0x0096, 2))[0]
                    descriptor = 0x3d9c + level * 36
                    sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                    cache_restore_trace.append({
                        "phase": cache_restore_phase[0],
                        "event": "enter-memory-cache" if address == code19 + 0x1ffc else "enter-disk-cache",
                        "level": level,
                        "memoryHandle": struct.unpack("<H", cpu.mem_read(data_base + descriptor, 2))[0],
                        "diskToken": struct.unpack("<H", cpu.mem_read(data_base + descriptor + 2, 2))[0],
                        "nextLocalHandle": namespace["next_handle"],
                        "returnAddress": [struct.unpack("<H", cpu.mem_read(data_base + sp + 2, 2))[0],
                                          struct.unpack("<H", cpu.mem_read(data_base + sp, 2))[0]],
                    })
                elif address in (code19 + 0x1708, code19 + 0x170b, code19 + 0x1710, code19 + 0x1713,
                                 code19 + 0x1745, code19 + 0x2259, code19 + 0x2c67):
                    if address in (code19 + 0x1708, code19 + 0x1710):
                        event = "call-memory-cache" if address == code19 + 0x1708 else "call-disk-cache"
                    elif address == code19 + 0x1745:
                        event = "cache-restore-fallback-complete"
                    elif address in (code19 + 0x2259, code19 + 0x2c67):
                        event = "exit-memory-cache" if address == code19 + 0x2259 else "exit-disk-cache"
                    else:
                        event = "return-memory-cache" if address == code19 + 0x170b else "return-disk-cache"
                    cache_restore_trace.append({
                        "phase": cache_restore_phase[0],
                        "event": event,
                        "ax": cpu.reg_read(namespace["UC_X86_REG_AX"]),
                        "dx": cpu.reg_read(namespace["UC_X86_REG_DX"]),
                        "sp": cpu.reg_read(namespace["UC_X86_REG_SP"]),
                        "returnFrame": bytes(cpu.mem_read(data_base + cpu.reg_read(namespace["UC_X86_REG_SP"]), 4)).hex(),
                        "nextLocalHandle": namespace["next_handle"],
                        "mapObjectHandles23_24": bytes(cpu.mem_read(data_base + 0x4a94, 4)).hex(),
                        "handleSlots6206_6208": bytes(cpu.mem_read(data_base + 0x6206, 4)).hex(),
                    })
            cpu.hook_add(UC_HOOK_CODE, trace_cache_restore)
            if ACTIVE_LEVEL >= 7:
                loader_return_address = import_return_address
                import_return_address = -1
                try:
                    cpu.emu_start(code0 + 0x07CE, code0 + 0x07D3, count=100_000_000)
                except Exception as error:
                    raise AssertionError(("loader callback failed", str(error),
                        hex(cpu.reg_read(namespace["UC_X86_REG_CS"])),
                        hex(cpu.reg_read(namespace["UC_X86_REG_IP"])),
                        hex(cpu.reg_read(namespace["UC_X86_REG_SP"])),
                        hex(cpu.reg_read(namespace["UC_X86_REG_BP"])),
                        bytes(cpu.mem_read(data_base + cpu.reg_read(namespace["UC_X86_REG_SP"]), 16)).hex(), stopped)) from error
                finally:
                    import_return_address = loader_return_address
                assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == code0 >> 4 and cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0x07D3
            else:
                cpu.emu_start(code19 + 0x0e0c, 0, count=100_000_000)
            preloaded_map_build_calls = map_build_calls.copy()
            post_load_data = bytes(cpu.mem_read(data_base, 0x10000))
            if ACTIVE_FLOOR_PROBE:
                assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == code0 >> 4 and cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0x07D3
                suffix = "active-floor" if ACTIVE_LEVEL == 5 else f"active-level-{ACTIVE_LEVEL}"
                oracle_path = ROOT / f"CastleOfTheWinds/evidence/ghidra/episode-2-application-save-{suffix}-oracle.json"
                record = json.loads(oracle_path.read_text())
                record["loader"] = {
                    "nativeReturn": cpu.reg_read(namespace["UC_X86_REG_AX"]),
                    "readCalls": len(reads), "reads": reads,
                    "seekCalls": len(seeks), "seeks": seeks,
                    "level": struct.unpack_from("<H", post_load_data, 0x0096)[0],
                    "position": [post_load_data[0x4e23], post_load_data[0x4e22]],
                    "dataSha256": hashlib.sha256(post_load_data).hexdigest(),
                    "dataSegment": post_load_data.hex(),
                    "allocations": [{"handle": handle, "pointer": pointer, "length": length,
                                     "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
                                    for handle, (pointer, length) in sorted(heap.items())],
                    "globalBlocks": [{"handle": handle, "offset": block["offset"], "length": block["length"],
                                      "segment": block["segment"],
                                      "bytes": bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex()}
                                     for handle, block in sorted(namespace["global_blocks"].items())],
                    "statusCalls": namespace["status_calls"],
                    "kernelCalls": namespace["kernel_calls"],
                    "commonDialogCalls": namespace["common_dialog_calls"],
                    "dosCalls": namespace["dos_calls"],
                    "userCalls": namespace["user_calls"],
                    "mapBuildCalls": preloaded_map_build_calls,
                    "loaderHeapRelocations": loader_heap_relocations,
                    "limitations": [f"Original loader replay from one captured generated level-{ACTIVE_LEVEL} state.",
                                     "Managed replay compares actor payloads and recursively compares player/floor inventory graphs by ownership, slots, names and payloads; quantity upper nibbles and container capacity word +0x26 are normalized because raw representations remain unresolved."],
                }
                oracle_path.write_text(json.dumps(record, indent=2) + "\\n")
                print(json.dumps({"nativeReturn": record["loader"]["nativeReturn"],
                                  "loadedLevel": record["loader"]["level"],
                                  "loadedDataSha256": record["loader"]["dataSha256"],
                                  "readCalls": record["loader"]["readCalls"],
                                  "statusCalls": record["loader"]["statusCalls"],
                                  "allocations": len(record["loader"]["allocations"])}))
                if ACTIVE_FLOOR_COLD_PROBE:
                    cache_restore_phase[0] = "cold"
                    cold_restore_trace_start = len(cache_restore_trace)
                    cold_baseline = bytes(namespace["initial_data"])
                    cpu.mem_write(data_base, bytes(0x10000))
                    cpu.mem_write(data_base, cold_baseline)
                    cpu.mem_write(0xE0000, bytes(0x10000))
                    heap.clear(); namespace["global_blocks"].clear()
                    # Keep emulator-only overflow allocations below the live native stack.
                    namespace["next_handle"], namespace["next_pointer"] = 0x6000, 0xD000
                    namespace["next_global_handle"][0], namespace["next_global_offset"][0] = 0xA000, 0x1000
                    writer_active[0] = False; file_position[0] = 128
                    reads.clear(); seeks.clear(); presentation_shims.clear(); stopped.clear(); result.clear()
                    namespace["user_calls"].clear(); namespace["status_calls"].clear()
                    namespace["kernel_calls"].clear()
                    namespace["common_dialog_calls"].clear()
                    map_writes.clear(); position_writes.clear(); loader_target_writes.clear(); map_build_calls.clear(); current_map_build[0] = None
                    cpu.mem_write(data_base + bp - 0x300, stream[:128])
                    cpu.mem_write(data_base + bp - 0x0e, struct.pack("<H", 1))
                    for register, value in (
                        (namespace["UC_X86_REG_CS"], code19 >> 4),
                        (namespace["UC_X86_REG_DS"], data_selector),
                        (namespace["UC_X86_REG_SS"], data_selector),
                        (namespace["UC_X86_REG_ES"], data_selector),
                        (namespace["UC_X86_REG_BP"], bp),
                        (namespace["UC_X86_REG_SP"], bp - 0x3CE),
                        (namespace["UC_X86_REG_EFLAGS"], 0x202),
                    ):
                        cpu.reg_write(register, value)
                    cpu.emu_start(code19 + 0x0e0c, 0, count=100_000_000)
                    assert all(pointer + length <= 0xF000 for handle, (pointer, length) in heap.items()
                               if handle >= 0x6060), "synthetic local allocations overlapped the measured stack region"
                    cold_data = bytes(cpu.mem_read(data_base, 0x10000))
                    cold_records = [{"handle": handle, "pointer": pointer, "length": length,
                                     "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
                                    for handle, (pointer, length) in sorted(heap.items())]
                    record["coldLoader"] = {
                        "nativeReturn": cpu.reg_read(namespace["UC_X86_REG_AX"]),
                        "nativeRegisters": {
                            "ax": cpu.reg_read(namespace["UC_X86_REG_AX"]),
                            "dx": cpu.reg_read(namespace["UC_X86_REG_DX"]),
                            "cs": cpu.reg_read(namespace["UC_X86_REG_CS"]),
                            "ip": cpu.reg_read(namespace["UC_X86_REG_IP"]),
                            "sp": cpu.reg_read(namespace["UC_X86_REG_SP"]),
                        },
                        "completed": bool(stopped) and
                                     cpu.reg_read(namespace["UC_X86_REG_CS"]) == code19 >> 4 and
                                     cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0x1819,
                        "returnHookCalls": len(stopped),
                        "nextLocalHandle": namespace["next_handle"],
                        "nextLocalPointer": namespace["next_pointer"],
                        "readCalls": len(reads), "seekCalls": len(seeks),
                        "level": struct.unpack_from("<H", cold_data, 0x0096)[0],
                        "position": [cold_data[0x4e23], cold_data[0x4e22]],
                        "dataSha256": hashlib.sha256(cold_data).hexdigest(), "dataSegment": cold_data.hex(),
                        "targetWrites": loader_target_writes,
                        "cacheRestoreTrace": cache_restore_trace[cold_restore_trace_start:],
                        "memoryCacheInstructions": cache_restore_steps["cold"],
                        "finalInstructionTrace": cache_restore_tail,
                        "baselineBytes": {"handleSlots6206_6208": cold_baseline[0x6206:0x620A].hex(),
                                         "referencedMemory": cold_baseline[0xEF80:0xEFC0].hex()},
                        "targetBytes": {"mapObjectHandles23_24": cold_data[0x4A94:0x4A98].hex(),
                                        "handleSlots6206_6208": cold_data[0x6206:0x620A].hex(),
                                        "referencedMemory": cold_data[0xEF80:0xEFC0].hex()},
                        "allocations": cold_records,
                        "globalBlocks": [{"handle": handle, "offset": block["offset"], "length": block["length"],
                                          "segment": block["segment"],
                                          "bytes": bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex()}
                                         for handle, block in sorted(namespace["global_blocks"].items())],
                        "statusCalls": namespace["status_calls"],
                        "limitations": [f"Original cold loader replay from one captured generated level-{ACTIVE_LEVEL} state.",
                                        f"The cold restore allocates {len(cold_records)} local records; emulator GlobalAlloc storage uses selector 0x5000, checked not to overlap loaded segments or other blocks.",
                                        "Cold 1098:0e0c reaches the traced 1098:1819 return hook after 1098:1ffc restores the active memory cache."]
                    }
                    oracle_path.write_text(json.dumps(record, indent=2) + "\\n")
                    assert record["coldLoader"]["completed"], (record["coldLoader"]["nativeRegisters"], stopped)
                    print(json.dumps({"coldLoadedLevel": record["coldLoader"]["level"],
                                      "coldLoadedPosition": record["coldLoader"]["position"],
                                      "coldLoadedDataSha256": record["coldLoader"]["dataSha256"],
                                      "readCalls": record["coldLoader"]["readCalls"],
                                      "allocations": len(cold_records),
                                      "statusCalls": record["coldLoader"]["statusCalls"]}))
                raise SystemExit(0)
            comparable = {name: pre_save_data[offset:offset + length] == post_load_data[offset:offset + length]
                          for name, (offset, length) in namespace["MOVEMENT_RANGES"].items()}

            def object_records(data, allocation_map):
                found = {}
                for index in range(1, 256):
                    handle = struct.unpack_from("<H", data, 0x4a66 + index * 2)[0]
                    if handle:
                        pointer, length = allocation_map[handle]
                        found[index] = {"handle": handle, "record": bytes(data[pointer:pointer + length])}
                return found

            old_records = object_records(pre_save_data, pre_save_heap)
            new_records = object_records(post_load_data, heap)
            old_indexes, new_indexes = sorted(old_records), sorted(new_records)
            same_records = [index for index in sorted(old_records.keys() & new_records.keys())
                            if old_records[index]["record"] == new_records[index]["record"]]
            map_before, map_after = pre_save_data[0x0cf2:0x3cf2], post_load_data[0x0cf2:0x3cf2]
            map_differences = [[index + 0x0cf2, before, after]
                               for index, (before, after) in enumerate(zip(map_before, map_after)) if before != after]
            map_write_sites = [{"offset": offset, **map_writes[offset]} for offset, _, _ in map_differences]
            assert all(site["after"] == value for site, (_, _, value) in zip(map_write_sites, map_differences)), map_write_sites
            c2_path = ROOT / "castwind/castle2/CASTLE2.EXE"
            c1_path = ROOT / "castwind/castle1/CASTLE1.EXE"
            import_script = ROOT / "CastleOfTheWinds/analysis/check_episode_two_part_one_import.py"
            writer_asm = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-list-consumers/1098_01fe-FUN_1098_01fe.asm"
            loader_asm = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-route/1098_0ba6-FUN_1098_0ba6.asm"
            save_fixture = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-application-save-page15.bin"
            oracle_fixture = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-application-save-page15-oracle.json"
            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == 0 and cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0
            assert file_position[0] == len(stream) and (MULTICACHE_PROBE or (len(reads) == 42 and len(seeks) == 9))
            assert not namespace["status_calls"]
            assert all(value for name, value in comparable.items() if name != "objectHandles")
            assert old_indexes == list(range(1, 34)) and new_indexes == list(range(1, 61))
            assert same_records == old_indexes
            assert len(map_differences) == 33
            pre_hash = hashlib.sha256(pre_save_data).hexdigest()
            post_hash = hashlib.sha256(post_load_data).hexdigest()
            pre_map_hash = hashlib.sha256(map_before).hexdigest()
            post_map_hash = hashlib.sha256(map_after).hexdigest()
            c1_hash = hashlib.sha256(c1_path.read_bytes()).hexdigest()
            c2_hash = hashlib.sha256(c2_path.read_bytes()).hexdigest()
            import_hash = hashlib.sha256(import_script.read_bytes()).hexdigest()
            part_one_save_hash = hashlib.sha256(SAVE_PATH.read_bytes()).hexdigest()
            writer_hash = hashlib.sha256(writer_asm.read_bytes()).hexdigest()
            loader_hash = hashlib.sha256(loader_asm.read_bytes()).hexdigest()
            assert c1_hash == "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0"
            assert c2_hash == "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
            assert import_hash == "de0f463369d941ebfbce90ec3c17ee6192d6f6f96aae52213fb1845165d26022"
            assert part_one_save_hash == "26a9230a3f53f958091ed996afb4b30ba7a438f1e8a366a553febbb1a1e72953"
            assert writer_hash == "d68e2821c3cb1a4b9fecc3ebdf1f777f33385b008e2f6386b73414a27631c020"
            assert loader_hash == "437df8d9c96b05b5138bdb259b98b0988be1a4d608742cdf994aad1970abf059"
            if not MULTICACHE_PROBE:
                assert pre_hash == "33befa3542c22185a4f0592f758d08f4e4ac92a6f742a8a28cd3bef98b4c5ba3", pre_hash
            if not MULTICACHE_PROBE:
                assert post_hash == "bbdd353f3376552c9101ef928be6fb6708cbe0fcb2d4c0ef78ff740d3a9693fb", post_hash
            if not MULTICACHE_PROBE:
                assert pre_map_hash == "eade287c552871154e83cec29fa02d9f6b01a552e92857b12a9fd739446b3d10"
            assert post_map_hash == "ddd60b9804138761e60c667b0e987019c848915a3f6319c51a91f653db936bf9"
            record = {
                "episodeOneExecutableSha256": c1_hash,
                "episodeTwoExecutableSha256": c2_hash,
                "partOneImportHarnessSha256": import_hash,
                "partOneSaveSha256": part_one_save_hash,
                "writerInstructionSha256": writer_hash,
                "loaderInstructionSha256": loader_hash,
                "writer": "CASTLE2 1098:01fe; bounded in-memory file and Win16 memory shims",
                "preSaveDataSha256": pre_hash,
                "nativeSave": {"bytes": len(stream), "sha256": save_hash, "header": stream[:128].hex(),
                               "statusCalls": save_status_calls},
                "loader": {
                    "entry": "CASTLE2 1098:0e0c after the 128-byte native header read",
                    "return": "far return to 0000:0000",
                    "bytesConsumed": file_position[0], "readCalls": len(reads), "seekCalls": len(seeks),
                    "readRanges": reads, "seekTrace": seeks,
                    "statusCalls": namespace["status_calls"],
                    "preservedMovementRanges": sorted(name for name, value in comparable.items() if value),
                    "objectHandlesReallocated": not comparable["objectHandles"],
                    "floorObjectRecordsBefore": len(old_indexes), "objectRecordsAfterLoad": len(new_indexes),
                    "unchangedOriginalObjectRecords": len(same_records),
                    "floorObjectsBefore": [{"index": index, "handle": old_records[index]["handle"],
                                            "record": old_records[index]["record"].hex()} for index in old_indexes],
                    "map": {"beforeSha256": pre_map_hash, "afterSha256": post_map_hash,
                            "changedBytes": len(map_differences), "changes": map_differences,
                            "instructionWrites": map_write_sites},
                    "startAreaRebuilds": preloaded_map_build_calls,
                    "loadedDataSha256": post_hash,
                },
                "loadedData": post_load_data.hex(),
                "loadedObjects": [{"index": index, "handle": new_records[index]["handle"],
                                   "record": new_records[index]["record"].hex()} for index in new_indexes],
                "loadedAllocations": [
                    {"handle": handle, "pointer": pointer, "length": length,
                     "record": bytes(post_load_data[pointer:pointer + length]).hex()}
                    for handle, (pointer, length) in sorted(heap.items())
                ],
            }
            if MULTICACHE_PROBE:
                cache_table = struct.unpack_from("<I", stream, 28)[0]
                descriptors = cache_table + 29 * 4
                cache_offsets = [struct.unpack_from("<I", stream, cache_table + level * 4)[0] for level in range(29)]
                for item in multi_cache_input:
                    level = item["level"]
                    next_offset = next(offset for offset in cache_offsets[level + 1:] if offset)
                    start = cache_offsets[level]
                    raw = stream[start:next_offset]
                    assert hashlib.sha256(raw).hexdigest() == item["sha256"], (level, len(raw), item)
                    assert stream[descriptors + level * 36 + 6:descriptors + level * 36 + 8] == struct.pack("<H", item["handle"])
                record["multiCacheInput"] = multi_cache_input
                record["cacheOffsets"] = cache_offsets
                record["cacheDescriptorOffset"] = descriptors
                record["cachePayloadsMatchNativeSources"] = True
                save_fixture = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-application-save-multicache.bin"
                oracle_fixture = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-application-save-multicache-oracle.json"

            if RESUME_SAVE:
                stream = RESUME_SAVE.read_bytes()
                imported_save = bytearray(stream)
            cold_baseline = bytes(namespace["initial_data"])
            cpu.mem_write(data_base, cold_baseline)
            cpu.mem_write(0xE0000, bytes(0x10000))
            heap.clear(); namespace["global_blocks"].clear()
            # Use the generated-floor cold probe heap for the larger fresh Level 3 object graph.
            namespace["next_handle"], namespace["next_pointer"] = 0x6000, 0xD000 if FRESH_CASE in ("--check-returned-fight", "--check-returned-round", "--check-returned-stair", "--check-returned-arch", "--check-returned-keep", "--check-fresh-staff", "--check-ice-devil", "--check-wraith", "--check-ascent", *SHADE_POTIONS, *SHADE_MELEE, "--check-shade-five", "--check-shade-wield5", "--check-shade-dog5", "--check-shade-lizard5", "--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES, "--check-shade-render5", "--check-shade-four", "--check-shade-fall4", "--check-shade-afterfall6", "--check-shade-bear7", "--check-shade-slow7", "--check-shade-bat8", "--check-shade-ice8", "--check-shade-day6", "--check-fresh-four", "--check-four-return", "--check-five", "--check-five-search", "--check-five-loot", "--check-six-entry", "--check-six-day") else 0xF000
            if FRESH_CASE in (*SHADE_SIX, "--check-import-southwest", "--check-import-yearfight23", "--check-import-yearwalk23", "--check-import-year23", "--check-import-door23", "--check-import-up23", *IMPORT_WALK_RESISTANCE, *IMPORT_RESISTANCE, *IMPORT_RESISTANCE_SAVES, "--check-import-east23", "--check-import-dragon23", "--check-import-freeze23", "--check-import-search23", "--check-import-direct23", "--check-import-glyph22", "--check-import-ridge22", "--check-import-east22", "--check-import-up23-save", "--check-import-expiry22", "--check-import-expired22", "--check-import-hall22", "--check-import-cloak22", "--check-import-escape22", "--check-import-pursuit22", "--check-import-berserker22", "--check-import-direct22", "--check-import-direct19", "--check-import-direct20", "--check-import-direct21", "--check-import-west21", "--check-import-west19", "--check-import-west20", "--check-import-giant20", "--check-import-fall20", "--check-import-room20", "--check-import-south20", "--check-import-year20", "--check-import-yearsearch20", "--check-import-mana20", "--check-import-rest20", "--check-import-twenty", "--check-import-stairs19", "--check-import-nineteen", "--check-import-stairs18", "--check-import-eighteen", "--check-import-west17", "--check-import-seventeen", "--check-import-slow17", "--check-import-dragon17", "--check-import-search17", "--check-import-sixteen", "--check-import-blade", "--check-import-north15", "--check-import-fifteen", "--check-import-bear-man", "--check-import-fourteen", "--check-import-escape14", "--check-import-door14", "--check-import-pursuit", "--check-import-glyph", "--check-import-far", "--check-import-creeper", "--check-import-west", "--check-import-heal", "--check-import-fatal-heal", "--check-import-month", "--check-import-counter", "--check-import-buffet", "--check-import-thirteen", "--check-import-twelve", "--check-import-eleven", "--check-import-east", "--check-import-ten", "--check-import-alternate", "--check-import-lightning", "--check-import-nine", "--check-import-eight", "--check-import-door", "--check-import-north", "--check-import-seven", "--check-import-six", "--check-import-five", "--check-import-four", "--check-six-return", "--check-six-shield", "--check-six-occupied", "--check-seven-entry", "--check-helm-shade", "--check-helm-town", "--check-eight-helm", "--check-eight-entry", "--check-eight-day", "--check-nine-entry", "--check-ten-entry", "--check-ten-healed", "--check-eleven-entry", "--check-twelve-entry", "--check-twelve-east", "--check-twelve-wight", "--check-thirteen-entry", "--check-twelve-follower", "--check-twelve-full", "--check-twenty-seven-entry", "--check-twenty-six-entry", "--check-twenty-five-entry", "--check-twenty-three-entry", "--check-twenty-four-entry", "--check-twenty-two-entry", "--check-twenty-one-entry", "--check-twenty-stair", "--check-twenty-staff", "--check-twenty-entry", "--check-nineteen-entry", "--check-eighteen-entry", "--check-seventeen-entry", "--check-sixteen-entry", "--check-fifteen-entry", "--check-fifteen-west", "--check-fourteen-entry", "--check-fourteen-creeper", "--check-fourteen-glyph"):
                # Use packed allocations from the first record. The fixed 512-byte slots
                # for handles below 0x6060 leave too little space for these larger floors.
                namespace["next_handle"], namespace["next_pointer"] = 0x6060, 0x7000
            if FRESH_CASE in ("--check-helm-town", "--check-helm-shade"):
                # Reserve enough far memory for all 27 cached floors plus the active town.
                namespace["next_global_segment"][0] = 0x5000
            namespace["next_global_handle"][0], namespace["next_global_offset"][0] = 0xA000, 0x1000
            writer_active[0] = False
            file_position[0] = 128
            reads.clear(); seeks.clear(); presentation_shims.clear(); stopped.clear(); result.clear()
            namespace["user_calls"].clear(); namespace["status_calls"].clear()
            namespace["story_page_calls"].clear(); namespace["story_page_mode"] = False
            imported_story[:] = [{"kind": "C2 application save from initial data segment"}]
            story_history_before.clear(); map_writes.clear(); position_writes.clear()
            map_build_calls.clear(); current_map_build[0] = None
            cpu.mem_write(data_base + bp - 0x300, stream[:128])
            cpu.mem_write(data_base + bp - 0x0e, struct.pack("<H", 1))
            for register, value in (
                (namespace["UC_X86_REG_CS"], code19 >> 4),
                (namespace["UC_X86_REG_DS"], data_selector),
                (namespace["UC_X86_REG_SS"], data_selector),
                (namespace["UC_X86_REG_ES"], data_selector),
                (namespace["UC_X86_REG_BP"], bp),
                (namespace["UC_X86_REG_SP"], bp - 0x3CE),
                (namespace["UC_X86_REG_EFLAGS"], 0x202),
            ):
                cpu.reg_write(register, value)
            cold_rng_writes = []
            cold_rng_calls = []
            rng_start, rng_end = data_base + 0x4FCA, data_base + 0x4FCE
            def trace_cold_rng_write(cpu, _access, address, size, value, _user):
                if address >= rng_end or address + size <= rng_start:
                    return
                cs = cpu.reg_read(namespace["UC_X86_REG_CS"])
                ip = cpu.reg_read(namespace["UC_X86_REG_IP"])
                segment_index = next(index for index, item in enumerate(segments) if item["address"] >> 4 == cs)
                old = bytes(cpu.mem_read(address, size))
                new = bytes((value >> (i * 8)) & 0xff for i in range(size))
                start, end = max(address, rng_start), min(address + size, rng_end)
                cold_rng_writes.append({"segmentIndex": segment_index, "offset": ip,
                    "instructionBytes": bytes(cpu.mem_read((cs << 4) + ip, 8)).hex(),
                    "addressOffset": start - data_base,
                    "before": old[start - address:end - address].hex(),
                    "after": new[start - address:end - address].hex()})
            random_entry = segments[8]["address"] + 0x031A
            def trace_cold_rng_call(cpu, address, _size, _user):
                if address != random_entry:
                    return
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                return_offset, return_segment = struct.unpack("<HH", cpu.mem_read(data_base + sp, 4))
                segment_index = next(index for index, item in enumerate(segments) if item["address"] >> 4 == return_segment)
                (bound,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                cold_rng_calls.append({"callerSegmentIndex": segment_index, "callerOffset": return_offset,
                    "bound": bound, "state": bytes(cpu.mem_read(data_base + 0x4FCA, 4)).hex()})
            cold_rng_hook = cpu.hook_add(UC_HOOK_MEM_WRITE, trace_cold_rng_write)
            cold_rng_call_hook = cpu.hook_add(UC_HOOK_CODE, trace_cold_rng_call)
            cpu.emu_start(code19 + 0x0e0c, 0, count=100_000_000)
            cpu.hook_del(cold_rng_hook)
            cpu.hook_del(cold_rng_call_hook)
            cold_map_build_calls = map_build_calls.copy()
            cold_data = bytes(cpu.mem_read(data_base, 0x10000))
            if RESUME_SAVE:
                assert stopped and file_position[0] == len(stream) and not namespace["status_calls"], (stopped, file_position[0], len(stream), namespace["status_calls"])
                if FRESH_CASE in ("--check-import-four", "--check-import-five", "--check-import-six", "--check-import-seven", "--check-import-north", "--check-import-door", "--check-import-eight", "--check-import-nine", "--check-import-lightning", "--check-import-alternate", "--check-import-ten", "--check-import-east", "--check-import-eleven", "--check-import-twelve", "--check-import-southwest", "--check-import-yearfight23", "--check-import-yearwalk23", "--check-import-year23", "--check-import-door23", "--check-import-up23", *IMPORT_WALK_RESISTANCE, *IMPORT_RESISTANCE, *IMPORT_RESISTANCE_SAVES, "--check-import-east23", "--check-import-dragon23", "--check-import-freeze23", "--check-import-search23", "--check-import-direct23", "--check-import-glyph22", "--check-import-ridge22", "--check-import-east22", "--check-import-up23-save", "--check-import-expiry22", "--check-import-expired22", "--check-import-hall22", "--check-import-cloak22", "--check-import-escape22", "--check-import-pursuit22", "--check-import-berserker22", "--check-import-direct22", "--check-import-direct19", "--check-import-direct20", "--check-import-direct21", "--check-import-west21", "--check-import-west19", "--check-import-west20", "--check-import-giant20", "--check-import-fall20", "--check-import-room20", "--check-import-south20", "--check-import-year20", "--check-import-yearsearch20", "--check-import-mana20", "--check-import-rest20", "--check-import-twenty", "--check-import-stairs19", "--check-import-nineteen", "--check-import-stairs18", "--check-import-eighteen", "--check-import-west17", "--check-import-seventeen", "--check-import-slow17", "--check-import-dragon17", "--check-import-search17", "--check-import-sixteen", "--check-import-blade", "--check-import-north15", "--check-import-fifteen", "--check-import-bear-man", "--check-import-fourteen", "--check-import-escape14", "--check-import-door14", "--check-import-pursuit", "--check-import-glyph", "--check-import-far", "--check-import-creeper", "--check-import-west", "--check-import-heal", "--check-import-fatal-heal", "--check-import-month", "--check-import-counter", "--check-import-buffet", "--check-import-thirteen"):
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    def ptr(offset):
                        return heap[struct.unpack_from("<H", cold_data, offset)[0]][0]
                    roster = ptr(0x4fd2)
                    count = struct.unpack_from("<H", cold_data, roster)[0]
                    actors = [ptr(roster + 4 + 2*i) for i in range(count)]
                    lightning = FRESH_CASE == "--check-import-lightning"
                    alternate = FRESH_CASE == "--check-import-alternate"
                    east = FRESH_CASE == "--check-import-east"
                    direct = FRESH_CASE.startswith("--check-import-direct")
                    if FRESH_CASE in ("--check-import-yearfight23", "--check-import-yearwalk23", "--check-import-year23", "--check-import-door23", "--check-import-up23", *IMPORT_WALK_RESISTANCE, *IMPORT_RESISTANCE, *IMPORT_RESISTANCE_SAVES, "--check-import-east23", "--check-import-dragon23", "--check-import-freeze23", "--check-import-search23", "--check-import-direct23"):
                        year_boundary = FRESH_CASE in ("--check-import-yearfight23", "--check-import-year23", "--check-import-yearwalk23")
                        level, position, tick, stats, size = 23, (55, 27), 71625 if year_boundary else 37425, (17 if year_boundary else 15, 17, 0, 9), 15
                        digest = "c81be9c6b6f95d64eda6603814e612dcf83e6212401cf8188a5854b5cd60f119"
                        if FRESH_CASE in IMPORT_RESISTANCE_SAVES:
                            casts = IMPORT_RESISTANCE_SAVES[FRESH_CASE]
                            if len(casts) == 1:
                                position, tick, stats = (54, 16), 37800, (7, 17, 1, 9)
                                digest = "8d52ff13c317bb34e352bb4cde9fd93460ec086caa889ae361a16f90d7e15f77"
                                assert struct.unpack_from("<HHh", cold_data, 0x4f1e) == (11, casts[0]+17, -1)
                                assert cold_data[0x4dec:0x4dee] == bytes(2)
                            elif len(casts) == 4:
                                position, tick, stats = (55, 27), 38175, (17, 17, 7, 9)
                                digest = "83b9803e7c15658b31b1ef0055dff40682d6763275c417ee08a1a5d69b553b1f"
                                assert struct.unpack_from("<HHh", cold_data, 0x4f1e) == (11, 38, -1)
                                assert struct.unpack_from("<H", cold_data, ptr(0x4dec))[0] == 3
                            elif len(casts) >= 5:
                                searched = casts[-1] == "S"
                                if searched:
                                    casts = casts[:-1]
                                    tick, stats = 38275, (16, 17, 10, 9)
                                    digest = "eb2ebd2b2abeecfc8e676374233d880d56ed1aab3402dd77c704dadde81b2995"
                                else:
                                    tick, stats = 37675, (15, 17, 10, 9)
                                    digest = "21e5f30342b4a1472ccb211b682bdbb521ff2b220dc12b85dded0636cf2bc698"
                                assert struct.unpack_from("<HHh", cold_data, 0x4f1e) == (12 - searched, casts[0]+17, -1)
                                queue = ptr(0x4dec)
                                assert struct.unpack_from("<H", cold_data, queue)[0] == 4
                                for n, spell in enumerate(reversed(casts[1:])):
                                    assert struct.unpack_from("<HHhHH", cold_data, queue+4+n*10) == (0, spell+17, -1, 0, 0)
                            else:
                                tick, stats = 37525, (15, 17, 4, 9)
                                digest = "11ba3001136a036f857a5c6c341960397e01e6742f516f56bc8f28d086fd0dd7"
                                assert struct.unpack_from("<HHh", cold_data, 0x4f1e) == (12, casts[0]+17, -1)
                                assert struct.unpack_from("<HHHHh", cold_data, ptr(0x4dec)) == (1, 1, 0, casts[1]+17, -1)
                            assert struct.unpack_from("<HH", cold_data, 0x4a24) == (casts.count(21), casts.count(22))
                    elif FRESH_CASE in ("--check-import-up23-save", "--check-import-expiry22", "--check-import-expired22"):
                        level, position, size = 22, (16, 18), 25
                        if FRESH_CASE == "--check-import-up23-save":
                            tick, stats = 37800, (16, 17, 4, 9)
                            digest = "170308f3eea7486913b665488e7cf0082aa3e29a242b1783e9d1651847774cfc"
                            assert struct.unpack_from("<HHh", cold_data, 0x4f1e) == (11, 38, -1)
                            assert struct.unpack_from("<HHHHh", cold_data, ptr(0x4dec)) == (1, 1, 0, 39, -1)
                            assert struct.unpack_from("<HH", cold_data, 0x4a24) == (1, 1)
                        elif FRESH_CASE == "--check-import-expiry22":
                            tick, stats = 37550, (15, 17, 4, 9)
                            digest = "0bc28a8d797abd00099080f0b87fcedd7634b527681ac88cf4adb3cd1606e133"
                            assert struct.unpack_from("<HHh", cold_data, 0x4f1e) == (12, 38, -1)
                            assert struct.unpack_from("<HHHHh", cold_data, ptr(0x4dec)) == (1, 1, 0, 39, -1)
                            assert struct.unpack_from("<HH", cold_data, 0x4a24) == (1, 1)
                        else:
                            tick, stats = 44750, (17, 17, 4, 9)
                            digest = "6485c772969c16c1e97d43de3fc909884b864ef887f3ff6b416e7b2f13ad0d52"
                            assert cold_data[0x4dec:0x4dee] == cold_data[0x4f1e:0x4f20] == bytes(2)
                            assert cold_data[0x4a24:0x4a28] == bytes(4)
                    elif FRESH_CASE in ("--check-import-ridge22", "--check-import-east22", "--check-import-hall22", "--check-import-cloak22", "--check-import-escape22", "--check-import-pursuit22", "--check-import-glyph22", "--check-import-direct22", "--check-import-berserker22"):
                        level, position, tick, stats, size = 22, (44, 56), 35425, (13, 17, 0, 9), 25
                        digest = "73e317812981a9dba430ba060525693eb7c1044817f17dd5d5d525e01ca4282e"
                    elif FRESH_CASE in ("--check-import-direct21", "--check-import-west21"):
                        level, position, tick, stats, size = 21, (57, 45), 35250, (17 if direct else 4, 17, 0, 9), 12
                        digest = "4c24d3f6141c0cdc41a69ef5e1e88f85433c6abcecfa679f836b8e996a9192b5"
                    elif FRESH_CASE in ("--check-import-direct20", "--check-import-west20"):
                        level, position, tick, stats, size = 20, (45, 51), 35125, (17 if direct else 4, 17, 0, 9), 11
                        digest = "7c88802503c4d76b8d065c0dc3600e47315249fba3d67120d59057826abf73bf"
                    elif FRESH_CASE in ("--check-import-room20", "--check-import-south20", "--check-import-year20", "--check-import-yearsearch20", "--check-import-mana20", "--check-import-rest20"):
                        level, position, tick, stats, size = 20, (7, 13), 34090, (17, 17, 0, 9), 20
                        digest = "45a6a8291b34a310b7d5424aa0f991059fade72519328a35d888293d8f1d03e7"
                    elif FRESH_CASE == "--check-import-fall20":
                        level, position, tick, stats, size = 20, (50, 32), 34090, (17, 17, 0, 9), 20
                        digest = "780252c8e0e50d63a1da9b8dac311fa3eda7a8e6688903500e50a792e6c8fc2e"
                    elif FRESH_CASE in ("--check-import-twenty", "--check-import-giant20"):
                        level, position, tick, stats, size = 20, (24, 60), 34650, (17, 17, 0, 9), 10
                        digest = "734c622dd1951931bfa4027353971a95004783a608132700a47ba85598e0e502"
                    elif FRESH_CASE in ("--check-import-direct19", "--check-import-west19", "--check-import-nineteen", "--check-import-stairs19"):
                        level, position, tick, stats, size = 19, (54, 23), 33625, (17, 17, 0, 9), 6
                        digest = "8e702313110607485d2146caeab02746de5b7d242ef3980fd3ad433c18eaa517"
                    elif FRESH_CASE in ("--check-import-eighteen", "--check-import-stairs18"):
                        level, position, tick, stats, size = 18, (45, 51), 33500, (17, 17, 0, 9), 11
                        digest = "a539aae99c920bc6f4e06b6233a8d28afd178fe184b85d94737bde16c50f10f5"
                    elif FRESH_CASE in ("--check-import-west17", "--check-import-seventeen", "--check-import-slow17", "--check-import-dragon17", "--check-import-search17"):
                        level, position, tick, stats, size = 17, (52, 44), 31350, (5, 17, 2, 9), 10
                        digest = "bcfe4ca239bde1b0a52c74d1957f3311b7a1d20c5eef9fa812d92fb3362aa11c"
                    elif FRESH_CASE in ("--check-import-sixteen", "--check-import-blade"):
                        level, position, tick, stats, size = 16, (4, 20), 30100, (17, 17, 2, 9), 9
                        digest = "f72230aabc5230ef844352e85b48f134c1d68c4490a7e08a0f45fc2d6608d631"
                    elif FRESH_CASE in ("--check-import-fifteen", "--check-import-bear-man", "--check-import-north15"):
                        level, position, tick, stats, size = 15, (24, 45), 28225, (2, 17, 4, 9), 9
                        digest = "bf247ec264a6e4e72ffb37ac40ab1d598d5c3e885e236862e410ce3a53535798"
                    elif FRESH_CASE in ("--check-import-fourteen", "--check-import-escape14", "--check-import-door14", "--check-import-pursuit"):
                        level, position, tick, stats, size = 14, (41, 60), 27250, (17, 17, 5, 9), 11
                        digest = "9bedc2b53a7e8572ed702e0ead77d30d012cdcf5d8558f047b36317132f49296"
                    elif FRESH_CASE in ("--check-import-far", "--check-import-glyph"):
                        level, position, tick, stats, size = 13, (24, 45), 24100, (17, 17, 7, 9), 13
                        digest = "a68eb814043e72a0f3fc5fd048be9e207ff1c4ba43f1aa1c8db6ba4408f32842"
                    elif FRESH_CASE in ("--check-import-thirteen", "--check-import-buffet", "--check-import-heal", "--check-import-fatal-heal", "--check-import-month", "--check-import-counter"):
                        level, position, tick, stats, size = 13, (52, 44), 23700, (7, 17, 7, 9), 13
                        digest = "0b3a4395b401b01b06bd728d3bdd9f9a121a6347de7592e29b98a3e53b6d07f0"
                    elif FRESH_CASE in ("--check-import-twelve", "--check-import-southwest", "--check-import-creeper", "--check-import-west"):
                        level, position, tick, stats, size = 12, (29, 29), 22800, (17, 17, 7, 9), 6
                        digest = "254b43c8e4f60303f715d3cc47d779238526df6ef0bc30eb9573ab98028c48ab"
                    elif FRESH_CASE == "--check-import-eleven":
                        level, position, tick, stats, size = 11, (24, 45), 20125, (17, 17, 9, 9), 9
                        digest = "d6430dcc5631410fc7bf19bc0b7900732a3cc508b9585d1a40bf24d95186bd97"
                    elif east:
                        level, position, tick, stats, size = 10, (41, 60), 19525, (17, 17, 9, 9), 12
                        digest = "a9732663888aabe9bc8b018fa5765ae471d3158f7a8c9e624b867ce023daeb8e"
                    elif FRESH_CASE == "--check-import-ten":
                        level, position, tick, stats, size = 10, (3, 6), 18625, (17, 17, 9, 9), 12
                        digest = "91298d20eb3529fe0b0b300ca311e29bb5d4b2c5bffb705a460fdb08a11bb48c"
                    elif alternate:
                        level, position, tick, stats, size = 9, (24, 45), 16550, (15, 17, 9, 9), 7
                        digest = "4ae682f07c56fbfab9618479f74070d2585bc9592a3ee530df249891ee0a84ad"
                    elif lightning:
                        level, position, tick, stats, size = 8, (10, 36), 14775, (13, 17, 9, 9), 9
                        digest = "1341245555a348e80bd499c681c20af2d7d1329fcf5daf83d217a32f4bf85563"
                    elif FRESH_CASE == "--check-import-nine":
                        level, position, tick, stats, size = 9, (52, 44), 14375, (12, 17, 9, 9), 7
                        digest = "0ee6e2b7d78c0b28df699e3c5c206d592f4ae7f010fc941c6174d0e531318602"
                    elif FRESH_CASE == "--check-import-eight":
                        level, position, tick, stats, size = 8, (47, 4), 11375, (7, 17, 9, 9), 8
                        digest = "95daa89d162414f0783eb52dc4b5117ff0db525515373d0b3e0eb99c15fadace"
                    elif FRESH_CASE in ("--check-import-seven", "--check-import-north", "--check-import-door"):
                        level, position, tick, stats, size = 7, (24, 45), 8650, (14, 17, 9, 9), 8
                        digest = "16acf70ebd5dd58e9dfd0512543f67b20af68edb27afdd9a61ed9ae2c2e8575c"
                    elif FRESH_CASE == "--check-import-six":
                        level, position, tick, stats, size = 6, (3, 53), 8600, (17, 17, 9, 9), 12
                        digest = "67988da109c018d02605452bc68ddec9602cfb080cf26301d6d7056c48dbf462"
                    elif FRESH_CASE == "--check-import-five":
                        level, position, tick, stats, size = 5, (24, 45), 5950, (17, 17, 9, 9), 4
                        digest = "4ccd24b9b3a168f995f2da514e5397bf97418877a8f7e06be3016a8ff61fdee2"
                    else:
                        level, position, tick, stats, size = 4, (42, 36), 3125, (7, 10, 5, 5), 13
                        digest = "9448e45ad9e108fe72897bc316fcf613e381f8e61a67f1a04fbd02110caa0be6"
                    assert cold_data[0x96:0x98] == bytes((level, 0)) and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes(position)
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == tick
                    assert struct.unpack_from("<HHHH", cold_data, 0x4e02) == stats
                    assert hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest() == digest
                    floors = 24 if FRESH_CASE in ("--check-import-up23-save", "--check-import-expiry22", "--check-import-expired22") else 10 if lightning else level
                    if FRESH_CASE in ("--check-import-fall20", "--check-import-room20", "--check-import-south20", "--check-import-year20", "--check-import-yearsearch20", "--check-import-mana20", "--check-import-rest20"):
                        floors = 18
                        assert all(not struct.unpack_from("<H", cold_data, 0x3d9c + i * 36)[0] for i in (18, 19))
                    caches = {struct.unpack_from("<H", cold_data, 0x3d9c + i * 36)[0] for i in range(floors) if i != level}
                    assert len(caches) == floors - (level < floors) and caches == set(namespace["global_blocks"])
                    assert len(set(actors)) == count == size, count
                    for actor in actors:
                        y, x = cold_data[actor + 22:actor + 24]
                        index = cold_data[0xcf4 + (64 * y + x) * 3]
                        assert index and ptr(ptr(0x4a66 + 2 * index)) == actor
                    if level == 6 or FRESH_CASE == "--check-import-up23-save" or FRESH_CASE in IMPORT_RESISTANCE_SAVES:
                        print(json.dumps({"nativeLevel": level, "actors": count, "sha256": hashlib.sha256(stream).hexdigest()}))
                        raise SystemExit(0)
                    if level == 5 or lightning:
                        offset = struct.unpack_from("<H", stream, 12)[0]
                        assert stream[offset+52:offset+60] == bytes(4) + b"C2R1"
                        cpu.mem_write(data_base + 0x4fca, stream[offset+60:offset+64])
                        for command in "66S77" if lightning else "1111877677777777777777776687777777788888SS77777781111111":
                            action = 42 if command == "S" else int(command)
                            segment = segments[4 if action == 42 else 5]["address"]
                            cpu.mem_write(data_base + 0xf800, struct.pack("<3H", 0xfff0, data_selector, action))
                            for reg, value in (("CS", segment >> 4), ("DS", data_selector),
                                               ("SS", data_selector), ("BP", 0xfc00), ("SP", 0xf800)):
                                cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                            cpu.emu_start(segment + (0x4a4 if action == 42 else 0), data_base + 0xfff0, count=30000000)
                            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                            assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                        after = bytes(cpu.mem_read(data_base, 65536))
                        print(json.dumps({"nativeLevel": level, "sha256": hashlib.sha256(stream).hexdigest(),
                                          "clock": struct.unpack_from("<I", after, 0x3d0a)[0],
                                          "health": struct.unpack_from("<h", after, 0x4e02)[0],
                                          "calendar": after[0x4d58:0x4d5f].hex(), "position": list(after[0x4e22:0x4e24]),
                                          "rng": after[0x4fca:0x4fce].hex(),
                                          "map": hashlib.sha256(after[0xcf2:0x3cf2]).hexdigest()}))
                        raise SystemExit(0)
                    if level in (4, 7):
                        actor = next(a for a in actors if cold_data[a+22:a+24] == bytes(position))
                        assert cold_data[actor+1] == (8 if level == 7 else 2)
                    # Only after verifying the original load, restore managed turn order and RNG.
                    offset = struct.unpack_from("<H", stream, 12)[0]
                    if FRESH_CASE == "--check-import-south20":
                        namespace["story_page_mode"] = True
                        namespace["story_page_data"][16] = namespace["source"][0xec7e0:0xec900]
                    ordered = level not in (15, 17, 18, 20, 21) or FRESH_CASE in ("--check-import-fall20", "--check-import-room20", "--check-import-south20", "--check-import-year20", "--check-import-yearsearch20", "--check-import-mana20", "--check-import-rest20")
                    assert stream[offset+52:offset+60] == (b"C2O1" if ordered else bytes(4)) + b"C2R1"
                    cpu.mem_write(data_base + 0x4fca, stream[offset+60:offset+64])
                    if ordered:
                        order = struct.unpack_from("<H", stream, 20)[0] - 256
                        assert stream[order] == count
                        handles = [struct.pack("<H", struct.unpack_from("<H", cold_data, ptr(0x4a66+i*2))[0] & 0xfffe) for i in stream[order+1:order+1+count]]
                        assert {heap[int.from_bytes(h, "little")][0] for h in handles} == set(actors)
                        cpu.mem_write(data_base + roster + 4, b"".join(handles))
                    north = FRESH_CASE == "--check-import-north"
                    door = FRESH_CASE == "--check-import-door"
                    if 17 <= level <= 23:
                        commands = {"--check-import-slow17": "HH1187887767777777777777778222287777777788888S777111111111111111111111111",
                                    "--check-import-giant20": "1187777787878111111111",
                                    "--check-import-yearfight23": "S7777777777H81",
                                    "--check-import-yearwalk23": "373737373737373",
                                    "--check-import-year23": "S",
                                    "--check-import-door23": "773737373737777777778113",
                                    "--check-import-up23": (21, 22) + (7, 3)*5 + (9,),
                                    **IMPORT_WALK_RESISTANCE, **IMPORT_RESISTANCE,
                                    "--check-import-east23": "3SSSS",
                                    "--check-import-dragon23": "77373737373777777777811S7",
                                    "--check-import-freeze23": "77373737373777777777811S",
                                    "--check-import-direct23": "777777777781",
                                    "--check-import-search23": "773737373737377777777781S",
                                    "--check-import-ridge22": "4654856667877777776888888888888H811111111111111122222222222222222",
                                    "--check-import-east22": "447442111111111111SH5",
                                    "--check-import-expiry22": "S" * 12,
                                    "--check-import-expired22": (22, 21),
                                    "--check-import-hall22": "4654856667877777776888888888888H3333333222333237S1111112333333",
                                    "--check-import-cloak22": "4654856667877777776888888888888H81111111111111112222222287777777766777777777",
                                    "--check-import-escape22": "465485666787777777688888888H888881111111111111",
                                    "--check-import-pursuit22": "555566777",
                                    "--check-import-berserker22": "66666",
                                    "--check-import-glyph22": "11111S",
                                    "--check-import-direct22": "443",
                                    "--check-import-direct19": "2234433333211112333321877777777777777777777777777787777777",
                                    "--check-import-fall20": "1",
                                    "--check-import-room20": "554343333333333334",
                                    "--check-import-south20": "554655433333433333333",
                                    "--check-import-yearsearch20": "SSS",
                                    "--check-import-mana20": "M",
                                    "--check-import-rest20": "55434333333333333R",
                                    "--check-import-year20": "51" * 26,
                                    "--check-import-direct20": "4566",
                                    "--check-import-direct21": "288811",
                                    "--check-import-west19": "2234433333211112333321877777777777777777777777777787666888",
                                    "--check-import-west21": "11",
                                    "--check-import-west20": "4566",
                                    "--check-import-stairs19": "22344333332111123333211118888888888111",
                                    "--check-import-stairs18": "4566",
                                    "--check-import-west17": "HH1187887767777777777777778222287777777788888S7777777111111",
                                    "--check-import-dragon17": "55",
                                    "--check-import-search17": "HH118777SS"}.get(FRESH_CASE, "5")
                    elif level == 16:
                        commands = "333333434443333333333333333346666666666666666668" if FRESH_CASE == "--check-import-blade" else "5"
                    elif level == 15:
                        commands = {"--check-import-north15": "HH11111111878S87777777777777777877777887776665",
                                    "--check-import-bear-man": "HH566"}.get(FRESH_CASE, "5")
                    elif level == 14:
                        commands = {"--check-import-escape14": "555562235677113H56778776678877776445",
                                    "--check-import-door14": "1" * 11,
                                    "--check-import-pursuit": "5555622356772235"}.get(FRESH_CASE, "546666")
                    elif level == 13:
                        commands = {"--check-import-glyph": "566677777777777765555555555666687777777788888SS7771111111111111111111111112345",
                                    "--check-import-far": "566677777777777765555555555666687777777788888SS777777711", "--check-import-heal": "H", "--check-import-fatal-heal": "1H",
                                    "--check-import-buffet": "11", "--check-import-month": "55556655437777",
                                    "--check-import-counter": "555566554311"}.get(FRESH_CASE, "5")
                    elif level == 12:
                        commands = {"--check-import-southwest": "555555555555555777777777777777777767765555555443344",
                                    "--check-import-creeper": "55555555546555546555",
                                    "--check-import-west": "5555555567767777778887877811111111"}.get(FRESH_CASE, "1")
                    elif level == 11:
                        commands = "566677777777777765555555555666687777777788888SS777777811111"
                    elif east:
                        commands = "5466678776678877776445"
                    elif level == 10:
                        commands = "22333333434433333333333333333333333333333333334667766666"
                    elif alternate:
                        commands = "566677777777777765555555555666687777777788888S777777811111"
                    elif level == 9:
                        actor = next(a for a in actors if cold_data[a+22:a+24] == bytes((51, 44)))
                        assert cold_data[actor+1] == 83
                        commands = "1111"
                        health_trace = []
                    elif level == 8:
                        commands = "12333333333333332S332233321233333333333211222S218887777781111822222222"
                    else:
                        commands = "111111111887S444SS" if door else "111111111" if north else "9"
                    if FRESH_CASE == "--check-import-slow17":
                        commands += "2"
                    combat = []
                    for index, command in enumerate(commands):
                        if FRESH_CASE == "--check-import-slow17" and index == len(commands)-1:
                            before_fall = bytes(cpu.mem_read(data_base, 65536))
                        if level == 10 and not east and index == len(commands) - 3:
                            before_combat = bytes(cpu.mem_read(data_base, 65536))
                        action = int(command) if isinstance(command, int) or command.isdigit() else {"H": 0, "S": 42, "R": 59, "M": 80}[command]
                        spell = command == "H" or action in (21, 22)
                        segment = segments[18 if spell else 4 if action in (42, 59, 80) else 5]["address"]
                        cpu.mem_write(data_base + 0xf800, struct.pack("<3H", 0xfff0, data_selector, action))
                        for reg, value in (("CS", segment >> 4), ("DS", data_selector),
                                           ("SS", data_selector), ("BP", 0xfc00), ("SP", 0xf800)):
                            cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                        cpu.emu_start(segment + (0xe4 if spell else 0x4a4 if action in (42, 59, 80) else 0), data_base + 0xfff0, count=30000000)
                        assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                        assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                        if level == 14 and index == 0:
                            landing_step = bytes(cpu.mem_read(data_base, 65536))
                        if (13 <= level <= 23 or FRESH_CASE == "--check-import-creeper" and index >= 18 or
                                level == 10 and not east and index >= len(commands) - 3):
                            turn = bytes(cpu.mem_read(data_base, 65536))
                            if FRESH_CASE == "--check-import-east22" and command == "S":
                                assert struct.unpack_from("<H", turn, 0x4e06)[0] == 1
                            combat.append(dict(clock=struct.unpack_from("<I", turn, 0x3d0a)[0],
                                               health=struct.unpack_from("<h", turn, 0x4e02)[0],
                                               rng=turn[0x4fca:0x4fce].hex(),
                                               map=hashlib.sha256(turn[0xcf2:0x3cf2]).hexdigest()))
                        if level == 9 and not alternate:
                            health_trace.append(int.from_bytes(cpu.mem_read(data_base + 0x4e02, 2), "little", signed=True))
                    after = bytes(cpu.mem_read(data_base, 65536))
                    if FRESH_CASE == "--check-import-slow17":
                        assert after[0x96] == 20 and after[0x4e22:0x4e24] == bytes((50, 32))
                        fall = combat.pop()
                        after = before_fall
                    assert after[0x96] == (22 if FRESH_CASE == "--check-import-up23" else level)
                    if FRESH_CASE == "--check-import-up23":
                        level = 22
                        assert after[0x4e22:0x4e24] == bytes((16, 18))
                        assert struct.unpack_from("<HHh", after, 0x4f1e) == (11, 38, -1)
                        assert struct.unpack_from("<HH", after, 0x4a24) == (1, 1)
                        assert namespace["status_calls"] == [[0, "You feel more resistant to Acid!"],
                                                             [0, "You feel more resistant to Fear!"]]
                    elif FRESH_CASE == "--check-import-blade":
                        glyph = [0, "You trigger a hidden glyph!"]
                        assert namespace["status_calls"] == [[1, "You see a door open!"],
                            [0, "You are hit by a scything blade!"], glyph, glyph,
                            [0, "You feel frailer!"], [0, "You lose  Constitution"]]
                        assert after[0x4e22:0x4e24] == bytes((26, 30))
                        assert after[0x4df4] == 32
                        for x, y in ((44, 14), (40, 18)):
                            cell = 0xcf2 + (64*y+x)*3
                            assert after[cell:cell+3] == bytes((37, 2, 0))
                    elif FRESH_CASE == "--check-import-giant20":
                        assert after[0x4e22:0x4e24] == bytes((10, 49))
                        assert namespace["status_calls"] == [[1, "The Stone Giant throws a boulder at you and hits!"],
                            [0, "You missed the Stone Giant!"], [1, "The Stone Giant hits you!"]]
                        assert [t["health"] for t in combat[-3:]] == [17, 2, -12]
                    elif FRESH_CASE == "--check-import-yearfight23":
                        assert [turn["health"] for turn in combat[-4:]] == [7, 15, 15, -1]
                        assert namespace["status_calls"] == [[0, "You feel hardier!"], [1, "The Ice Devil freezes you!"],
                            [1, "You feel healthier!"], [0, "The Ice Devil blocks your clumsy blow!"],
                            [1, "The Ice Devil bites you!"], [1, "The Ice Devil lashes you!"],
                            [1, "The Ice Devil attacks you 2 times and claws you 1 time!"]]
                    elif FRESH_CASE in ("--check-import-year23", "--check-import-yearwalk23"):
                        assert namespace["status_calls"] == [[0, "You feel hardier!"]]
                        assert struct.unpack_from("<H", after, 0x4e06)[0] == 1
                        assert combat[-1]["clock"] == (72225 if commands == "S" else 72025)
                    elif FRESH_CASE == "--check-import-door23":
                        assert after[0x4e22:0x4e24] == bytes((52, 16))
                        assert after[0xcf2 + (52 * 64 + 17) * 3] == 25
                        assert combat[-1] == combat[-2]
                        assert namespace["status_calls"] == [[1, "The Ice Devil freezes you!"]]
                    elif FRESH_CASE == "--check-import-pursuit23":
                        assert namespace["status_calls"] == [[0, "You feel more resistant to Acid!"]]*4 + [[1, "You feel healthier!"]]
                        assert after[0x4e22:0x4e24] == bytes((55, 27))
                        assert struct.unpack_from("<HHHH", after, 0x4e02) == (17, 17, 7, 9)
                    elif FRESH_CASE in IMPORT_WALK_RESISTANCE:
                        effect = "Acid" if commands[0] == 21 else "Fear"
                        assert namespace["status_calls"] == [[0, f"You feel more resistant to {effect}!"],
                            [1, "You feel healthier!"], [1, "The Ice Devil freezes you!"]]
                        assert after[0x4e22:0x4e24] == bytes((54, 16))
                        assert struct.unpack_from("<HH", after, 0x4e06) == (1, 9)
                        assert struct.unpack_from("<HHh", after, 0x4f1e) == (11, commands[0]+17, -1)
                        assert struct.unpack_from("<HH", after, 0x4a24) == (commands.count(21), commands.count(22))
                    elif FRESH_CASE in IMPORT_RESISTANCE:
                        searched = commands[-1] == "S"
                        if searched:
                            commands = commands[:-1]
                        assert namespace["status_calls"] == [
                            [0, "You feel more resistant to " + ("Acid" if spell == 21 else "Fear") + "!"]
                            for spell in commands]
                        queue = heap[struct.unpack_from("<H", after, 0x4dec)[0]][0]
                        assert struct.unpack_from("<HH", after, queue) == (len(commands)-1, 1 if len(commands)==2 else 5)
                        for n, spell in enumerate(reversed(commands[1:])):
                            assert struct.unpack_from("<HHhHH", after, queue+4+n*10) == (0, spell+17, -1, 0, 0)
                        assert struct.unpack_from("<HH", after, 0x4e06) == (2*len(commands), 9)
                        assert struct.unpack_from("<HHh", after, 0x4f1e) == (12 - searched, commands[0]+17, -1)
                        assert struct.unpack_from("<HH", after, 0x4a24) == (commands.count(21), commands.count(22))
                    elif FRESH_CASE == "--check-import-east23":
                        assert after[0x4e22:0x4e24] == bytes((55, 28))
                        assert namespace["status_calls"] == [[1, "The Ice Devil freezes you!"], [0, "You are interrupted!"]]
                        assert (combat[-1]["clock"], combat[-1]["health"]) == (39425, 6)
                    elif FRESH_CASE == "--check-import-dragon23":
                        assert after[0x4e22:0x4e24] == bytes((52, 16))
                        assert namespace["status_calls"][-4:] == [[0, "The Very Old Green Dragon avoids your blow."],
                            [1, "The Ice Devil bites you!"], [1, "The Ice Devil lashes you!"],
                            [1, "The Ice Devil attacks you 2 times and claws you 1 time!"]]
                    elif FRESH_CASE == "--check-import-freeze23":
                        assert after[0x4e22:0x4e24] == bytes((52, 16))
                        assert namespace["status_calls"] == [[1, "The Ice Devil freezes you!"], [0, "You are interrupted!"]]
                    elif level == 23:
                        assert after[0x4e22:0x4e24] == bytes((53, 16))
                        hits = [[1, "The Ice Devil bites you!"], [1, "The Ice Devil lashes you!"],
                                [1, "The Ice Devil attacks you 2 times and claws you 1 time!"]]
                        if FRESH_CASE == "--check-import-search23":
                            hits.append([0, "You are interrupted!"])
                        assert namespace["status_calls"] == hits
                    elif FRESH_CASE == "--check-import-ridge22":
                        assert after[0x4e22:0x4e24] == bytes((6, 47))
                        assert namespace["status_calls"][-2:] == [[1, "The Ice Devil freezes you!"],
                            [1, "The Frost Giant throws an iceball at you and hits!"]]
                        assert [turn["health"] for turn in combat[-3:]] == [14, 2, -6]
                    elif FRESH_CASE == "--check-import-east22":
                        assert after[0x4e22:0x4e24] == bytes((35, 60))
                        assert namespace["status_calls"] == [[1, "The Very Old Blue Dragon lashes you!"],
                            [1, "The Very Old Blue Dragon tramples you!"], [0, "You feel hardier!"], [0, "You are interrupted!"],
                            [1, "You feel healthier!"], [0, "You missed the Water Elemental!"], [1, "The Water Elemental buffets you!"]]
                        assert [turn["health"] for turn in combat[-3:]] == [2, 10, -9]
                    elif FRESH_CASE == "--check-import-expired22":
                        assert namespace["status_calls"] == [[0, "You feel more resistant to Fear!"],
                                                             [0, "You feel more resistant to Acid!"]]
                        assert struct.unpack_from("<HH", after, 0x4e06) == (8, 9)
                        assert struct.unpack_from("<HHh", after, 0x4f1e) == (12, 39, -1)
                        assert struct.unpack_from("<HH", after, 0x4a24) == (1, 1)
                    elif FRESH_CASE == "--check-import-expiry22":
                        assert namespace["status_calls"] == [[1, "You feel less resistant to Acid!"],
                                                             [1, "You feel less resistant to Fear!"]]
                        assert after[0x4dec:0x4dee] == after[0x4f1e:0x4f20] == bytes(2)
                        assert after[0x4a24:0x4a28] == bytes(4)
                    elif FRESH_CASE == "--check-import-hall22":
                        assert after[0x4e22:0x4e24] == bytes((28, 51))
                        cell = 0xcf2 + (34*64+44)*3
                        assert cold_data[cell] == 25 and after[cell] == 17
                        assert namespace["status_calls"][-1] == [0, "You find a secret door!"]
                    elif FRESH_CASE == "--check-import-cloak22":
                        assert after[0x4e22:0x4e24] == bytes((16, 18))
                        assert namespace["status_calls"] == [[0, "You feel hardier!"], [0, "You trigger a hidden glyph!"],
                            [0, "You are hit by Lightning!"], [0, "You are hit by a dart!"], [1, "You feel healthier!"],
                            [0, "You trigger a hidden glyph!"], [0, "You are hit by Cold!"]]
                        cell = 0xcf2 + (18*64+35)*3
                        assert after[cell:cell+3] == bytes((37, 2, 24))
                        obj = ptr(0x4a66 + 24*2)
                        assert cold_data[obj+2:obj+4] == after[obj+2:obj+4] != bytes(2)
                        assert (cold_data[obj+4], after[obj+4]) == (17, 128)
                    elif FRESH_CASE == "--check-import-escape22":
                        assert after[0x4e22:0x4e24] == bytes((25, 30))
                        assert namespace["status_calls"] == [[0, "You feel hardier!"], [0, "You trigger a hidden glyph!"],
                            [0, "You are hit by Lightning!"], [0, "You are hit by a dart!"], [1, "You feel healthier!"],
                            [1, "The Ice Devil freezes you!"], [1, "The Ice Devil bites you!"], [1, "The Ice Devil lashes you!"],
                            [1, "The Ice Devil attacks you 2 times and claws you 1 time!"]]
                        assert cold_data[0x4df4] == 32 and after[0x4df4] == 37
                        assert [t["health"] for t in combat[21:28]] == [14, 14, 14, 14, 6, 5, 13]
                        assert [t["health"] for t in combat[-5:]] == [4, 4, 4, 5, -18]
                    elif FRESH_CASE == "--check-import-pursuit22":
                        dragon = next(a for a in actors if after[a+1] == 45)
                        assert after[dragon+22:dragon+26] == bytes((50, 55, 50, 53))
                        assert after[0x4e22:0x4e24] == bytes((50, 51))
                        assert namespace["status_calls"] == [[1, "The Berserker attacks you 2 times and hits you 2 times!"]]
                        assert combat[-1]["health"] == -3
                    elif FRESH_CASE == "--check-import-berserker22":
                        miss = [0, "You missed the Berserker!"]
                        assert namespace["status_calls"] == [miss, [1, "The Berserker attacks you 2 times and hits you 2 times!"],
                            miss, [1, "The Berserker attacks you 2 times and hits you 1 time!"]]
                        assert [t["health"] for t in combat] == [13, 13, 13, 4, -6]
                    elif FRESH_CASE == "--check-import-glyph22":
                        assert after[0x4e22:0x4e24] == bytes((39, 56))
                        assert namespace["status_calls"] == [[0, "You trigger a hidden glyph!"], [0, "You feel weaker!"], [0, "You lose  Strength"], [0, "You are interrupted!"]]
                        assert cold_data[0x4df2] == 45 and after[0x4df2] == 33
                        cell = 0xcf2 + (43 * 64 + 56) * 3
                        assert after[cell:cell+3] == bytes((37, 2, 0))
                    elif level == 22:
                        assert after[0x4e22:0x4e24] == bytes((46, 59))
                        assert namespace["status_calls"] == [[1, "The Very Old Blue Dragon lashes you!"], [1, "The Very Old Blue Dragon tramples you!"]]
                        assert [t["health"] for t in combat] == [13, 13, -3]
                    elif FRESH_CASE == "--check-import-direct21":
                        assert after[0x4e22:0x4e24] == bytes((51, 43))
                        assert namespace["status_calls"] == [[1, "The Ice Devil freezes you!"]]
                        assert [t["health"] for t in combat] == [17, 12, 12, 12, 12, 13]
                    elif level == 21:
                        assert after[0x4e22:0x4e24] == bytes((55, 45))
                        assert namespace["status_calls"] == [[1, "The Ice Devil freezes you!"]]
                        assert [t["health"] for t in combat] == [4, -1]
                    elif FRESH_CASE in ("--check-import-direct20", "--check-import-west20"):
                        assert after[0x4e22:0x4e24] == bytes((49, 50)) and not namespace["status_calls"]
                    elif FRESH_CASE == "--check-import-yearsearch20":
                        assert after[0x4e02:0x4e0a] == bytes.fromhex("1100110001000900")
                        assert after[0x4d58:0x4d5f] == bytes.fromhex("00010000050400")
                        assert namespace["status_calls"] == [[0, "You find a trap!"], [0, "You feel hardier!"],
                            [0, "You are interrupted!"]]
                    elif FRESH_CASE == "--check-import-mana20":
                        assert after[0x4e02:0x4e0a] == bytes.fromhex("1100110002000900")
                        assert not after[0x4fcf] & 0x40
                        assert namespace["status_calls"] == [[0, "You feel hardier!"], [0, "You are interrupted!"]]
                    elif FRESH_CASE == "--check-import-rest20":
                        assert namespace["status_calls"] == [[1, "The Hill Giant throws a boulder at you and hits!"],
                            [1, "The Hill Giant hits you!"], [0, "You are interrupted!"]]
                    elif FRESH_CASE == "--check-import-year20":
                        assert after[0x4e02:0x4e0a] == bytes.fromhex("1100110001000900")
                        assert after[0x4d58:0x4d5f] == bytes.fromhex("00010000000104")
                        assert namespace["status_calls"] == [[0, "You feel hardier!"]]
                    elif FRESH_CASE == "--check-import-south20":
                        assert after[0x4e22:0x4e24] == bytes((15, 27))
                        assert after[0x4e94:0x4ee4].split(bytes(1), 1)[0] == b"Killed by Rungnir, The Stone Giant King"
                        assert [c["arguments"][2] for c in namespace["story_page_calls"] if c["name"] == "FINDRESOURCE"] == [16]
                        assert namespace["status_calls"] == [[0, "Rungnir blocks your attack!"],
                            [1, "Rungnir throws a boulder at you and hits!"], [1, "Rungnir hits you!"]]
                    elif FRESH_CASE == "--check-import-room20":
                        assert after[0x4e22:0x4e24] == bytes((12, 29))
                        assert namespace["status_calls"] == [[1, "The Hill Giant throws a boulder at you and hits!"],
                            [1, "The Adult White Dragon lashes you!"], [1, "The Adult White Dragon tramples you!"]]
                    elif FRESH_CASE == "--check-import-fall20":
                        assert after[0x4e22:0x4e24] == bytes((49, 32)) and not namespace["status_calls"]
                    elif level == 20:
                        assert after[0x4e22:0x4e24] == bytes((25, 60)) and not namespace["status_calls"]
                    elif FRESH_CASE == "--check-import-direct19":
                        assert after[0x4e22:0x4e24] == bytes((44, 4))
                        assert namespace["status_calls"] == [[0, "You are hit by a dart!"]]
                    elif FRESH_CASE == "--check-import-west19":
                        assert after[0x4e22:0x4e24] == bytes((44, 4))
                        assert namespace["status_calls"] == [[0, "You are hit by a dart!"], [1, "The Water Elemental buffets you!"]]
                    elif FRESH_CASE == "--check-import-stairs19":
                        assert after[0x4e22:0x4e24] == bytes((30, 30))
                        assert namespace["status_calls"] == [[0, "You are hit by a dart!"]]
                        assert combat[14]["health"] == 16
                    elif level == 19:
                        assert after[0x4e22:0x4e24] == bytes((55, 23)) and not namespace["status_calls"]
                    elif FRESH_CASE == "--check-import-stairs18":
                        assert after[0x4e22:0x4e24] == bytes((49, 50)) and not namespace["status_calls"]
                    elif level == 18:
                        assert after[0x4e22:0x4e24] == bytes((46, 51))
                    elif FRESH_CASE == "--check-import-west17":
                        healed = [1, "You feel healthier!"]
                        assert namespace["status_calls"] == [healed, healed, [0, "You trigger a hidden glyph!"], [0, "You find a secret door!"]]
                        assert after[0x4e22:0x4e24] == bytes((31, 4))
                    elif FRESH_CASE == "--check-import-slow17":
                        healed = [1, "You feel healthier!"]
                        glyph = [0, "You trigger a hidden glyph!"]
                        assert namespace["status_calls"] == [healed, healed, glyph, [0, "You find a secret door!"],
                            glyph, [0, "You feel slower"], [0, "You fall through a trap door!"]]
                        assert after[0x4e22:0x4e24] == bytes((13, 8))
                        assert after[0xcf2 + (31*64+8)*3] == 37
                        assert [t["clock"] for t in combat[-19:]] == list(range(33387, 34054, 37))
                    elif level == 17:
                        hits = [[1, "The Very Old Red Dragon lashes you!"], [1, "The Very Old Red Dragon tramples you!"]]
                        if commands == "55":
                            assert namespace["status_calls"] == [[0, "You missed the Very Old Red Dragon!"], *hits]
                            assert [turn["health"] for turn in combat] == [5, -18]
                        elif commands.endswith("SS"):
                            healed = [1, "You feel healthier!"]
                            interrupted = [0, "You are interrupted!"]
                            assert namespace["status_calls"] == [healed, healed, [0, "You trigger a hidden glyph!"],
                                interrupted, *hits, interrupted]
                            assert after[0xcf2 + (50*64+44)*3:0xcf5 + (50*64+44)*3] == bytes((37, 2, 0))
                            assert [turn["health"] for turn in combat][-2:] == [16, 0]
                        if commands != "5":
                            assert after[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by a Very Old Red Dragon"
                        else:
                            assert after[0x4e22:0x4e24] == bytes((53, 44))
                    elif level == 16:
                        assert after[0x4e22:0x4e24] == bytes((5, 20))
                    elif FRESH_CASE == "--check-import-north15":
                        healed = [1, "You feel healthier!"]
                        assert namespace["status_calls"] == [healed, healed, [0, "You find a secret door!"]]
                        assert after[0x4e22:0x4e24] == bytes((14, 11))
                        assert after[0xcf2 + (13*64 + 41)*3] == 17
                    elif FRESH_CASE == "--check-import-bear-man":
                        healed = [1, "You feel healthier!"]
                        assert namespace["status_calls"] == [healed, healed, [1, "The Bear-Man hits you!"],
                            [0, "You hit the Bear-Man!"], [1, "The Bear-Man attacks you 2 times and claws you 2 times!"]]
                        assert [turn["health"] for turn in combat] == [10, 17, 17, 6, -4]
                        assert after[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by a Bear-Man"
                    elif level == 15:
                        assert after[0x4e22:0x4e24] == bytes((25, 45))
                    elif FRESH_CASE == "--check-import-escape14":
                        hit = [1, "The Animated Iron Statue hits you!"]
                        assert namespace["status_calls"] == [hit, [1, "You feel healthier!"], hit, hit]
                        assert after[0x4e22:0x4e24] == bytes((49, 46))
                        assert min(t["health"] for t in combat) == 1
                    elif FRESH_CASE == "--check-import-door14":
                        assert after[0x4e22:0x4e24] == bytes((30, 60))
                        assert after[0xcf2 + (30*64 + 60)*3] == 17
                        assert not namespace["status_calls"]
                    elif FRESH_CASE == "--check-import-pursuit":
                        statue = next(a for a in actors if after[a+1] == 127)
                        assert after[statue+22:statue+26] == bytes((46, 58, 255, 59))
                        assert after[0x4e22:0x4e24] == bytes((45, 62))
                        assert namespace["status_calls"] == [[1, "The Animated Iron Statue hits you!"]]
                    elif level == 14:
                        assert namespace["status_calls"] == [
                            [0, "You hit the Animated Iron Statue!"], [1, "The Animated Iron Statue hits you!"],
                            [0, "The Animated Iron Statue barely deflects your strike."], [1, "The Animated Iron Statue hits you!"]]
                        assert [turn["health"] for turn in combat] == [17, 17, 17, 17, 11, -4]
                        assert after[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by an Animated Iron Statue"
                        after = landing_step
                        assert after[0x4e22:0x4e24] == bytes((42, 60))
                        for species in (0, 118):
                            actor = next(a for a in actors if after[a+1] == species)
                            assert after[actor+10] == 14 and struct.unpack_from("<I", after, actor+14)[0] == 27275
                    elif level == 13:
                        if FRESH_CASE == "--check-import-glyph":
                            assert after[0x4e22:0x4e24] == bytes((14, 11))
                            assert namespace["status_calls"] == [[0, "You find a secret door!"],
                                [0, "You trigger a hidden glyph!"], [0, "You lose  Mana"]]
                            assert after[0xcf2 + (31*64 + 8)*3] == 37
                        elif FRESH_CASE == "--check-import-far":
                            assert after[0x4e22:0x4e24] == bytes((35, 4))
                            assert namespace["status_calls"] == [[0, "You find a secret door!"]]
                            shadow = next(a for a in actors if after[a+1] == 83)
                            assert after[shadow+24:shadow+26] == bytes((255, 25))
                            assert after[0xcf2 + (37*64 + 10)*3] == 17
                        elif commands.endswith("H"):
                            buffet = [1, "The Air Elemental buffets you!"]
                            healed = [1, "You feel healthier!"]
                            assert after[0x4e06:0x4e08] == bytes((6, 0))
                            if commands == "H":
                                assert namespace["status_calls"] == [healed, buffet]
                                assert combat[0]["health"] == 9
                            else:
                                assert namespace["status_calls"] == [buffet, healed, buffet, buffet]
                                assert [t["health"] for t in combat] == [1, -19]
                                assert after[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by an Air Elemental"
                        elif FRESH_CASE == "--check-import-month":
                            assert after[0x4e22:0x4e24] == bytes((61, 40))
                            assert [t["health"] for t in combat] == [7]*11 + [8]*3
                            assert not namespace["status_calls"]
                        elif FRESH_CASE == "--check-import-counter":
                            assert after[0x4e22:0x4e24] == bytes((60, 44))
                            assert namespace["status_calls"] == [
                                [0, "You missed the Air Elemental!"], [1, "The Air Elemental buffets you!"]]
                            assert [t["health"] for t in combat] == [7]*11 + [-3]
                        elif FRESH_CASE == "--check-import-buffet":
                            assert after[0x4e22:0x4e24] == bytes((51, 44))
                            buffet = [1, "The Air Elemental buffets you!"]
                            assert namespace["status_calls"] == [
                                buffet, [0, "You stumble and miss the Air Elemental, cleaving the air."], buffet, buffet]
                            assert after[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by an Air Elemental"
                            assert [t["health"] for t in combat] == [1, -27]
                        else:
                            assert after[0x4e22:0x4e24] == bytes((53, 44))
                    elif level == 12:
                        if FRESH_CASE == "--check-import-southwest":
                            assert after[0x4e22:0x4e24] == bytes((57, 12))
                        elif FRESH_CASE == "--check-import-creeper":
                            assert after[0x4e22:0x4e24] == bytes((48, 29))
                            assert namespace["status_calls"] == [
                                [1, "The Carrion Creeper attacks you 6 times and hits you 6 times!"],
                                [0, "You missed the Carrion Creeper!"],
                                [1, "The Carrion Creeper attacks you 6 times and hits you 3 times!"]]
                            assert [t["health"] for t in combat] == [5, 0]
                            assert after[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by a Carrion Creeper"
                        else:
                            assert after[0x4e22:0x4e24] == bytes((26, 11) if FRESH_CASE == "--check-import-west" else (28, 29))
                    elif level == 11:
                        assert after[0x4e22:0x4e24] == bytes((31, 4))
                    elif east:
                        assert after[0x4e22:0x4e24] == bytes((49, 46))
                    elif level == 10:
                        assert after[0x4e22:0x4e24] == bytes((9, 47))
                        assert [t["health"] for t in combat] == [11, 1, -5]
                        assert any(after[a+1] == 16 and after[a+22:a+24] == bytes((10, 46)) for a in actors)
                    elif alternate:
                        assert after[0x4e22:0x4e24] == bytes((31, 4))
                    elif level == 8:
                        assert after[0x4e22:0x4e24] == bytes((14, 43))
                    else:
                        assert after[0x4e22:0x4e24] == bytes((13, 42) if door else (15, 45) if north else position)
                    if alternate:
                        assert after[0xcf2 + (37*64 + 10)*3] == 17
                    elif level == 9:
                        assert health_trace == [10, 6, 1, -4], health_trace
                        assert struct.unpack_from("<H", after, actor+10)[0] == (0x87 | ((cold_data[actor+11] & 1) << 8))
                    elif level == 8:
                        assert all(after[0xcf2 + (y*64 + x)*3] == 17 for x, y in ((21, 44), (45, 32)))
                    elif door:
                        assert after[0xcf2 + (13*64 + 41)*3] == 16
                        assert struct.unpack_from("<H", after, roster)[0] == count - 1
                    elif north:
                        assert after[actor+22:actor+26] == bytes((20, 45, 15, 45))
                    elif level == 4:
                        assert struct.unpack_from("<HH", after, actor+2) == (24, 24)
                        assert struct.unpack_from("<H", after, actor+10)[0] == 0x487
                    elif level == 7:
                        assert struct.unpack_from("<HH", after, actor+2) == (2, 4)
                        assert struct.unpack_from("<H", after, actor+10)[0] == 0x587
                    if level == 10 and not east:
                        after = before_combat
                    print(json.dumps({"nativeLevel": level, "combat": combat,
                                      **({"fall": fall} if FRESH_CASE == "--check-import-slow17" else {}), "sha256": hashlib.sha256(stream).hexdigest(),
                                      "clock": struct.unpack_from("<I", after, 0x3d0a)[0],
                                      "mana": struct.unpack_from("<H", after, 0x4e06)[0], "health": struct.unpack_from("<h", after, 0x4e02)[0],
                                      "rng": after[0x4fca:0x4fce].hex(),
                                      "map": hashlib.sha256(after[0xcf2:0x3cf2]).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-helm-shade":
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert cold_data[0x96:0x98] == bytes((2, 0)) and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes((5, 3))
                    assert cold_data[0x4e4c:0x4e4f] == bytes((1, 1, 1))
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 104840
                    assert struct.unpack_from("<HHHH", cold_data, 0x4e02) == (23, 500, 21, 21)
                    assert hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest() == (
                        "49e3eac95e8ef2270e052ec42a7b69a84ebb1115497622b380992d95a3fb3682")
                    caches = {struct.unpack_from("<H", cold_data, 0x3d9c + i * 36)[0] for i in range(28) if i != 2}
                    assert len(caches) == 27 and caches == set(namespace["global_blocks"])
                    print(json.dumps({"nativeLevel": 2, "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-helm-town":
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert cold_data[0x96:0x98] == bytes(2) and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes((22, 27))
                    assert cold_data[0x4e4c:0x4e4e] == bytes((1, 1))
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 102315
                    assert struct.unpack_from("<HHHH", cold_data, 0x4e02) == (19, 500, 21, 21)
                    assert hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest() == (
                        "eade287c552871154e83cec29fa02d9f6b01a552e92857b12a9fd739446b3d10")
                    caches = {struct.unpack_from("<H", cold_data, 0x3d9c + i * 36)[0] for i in range(1, 28)}
                    assert len(caches) == 27 and caches == set(namespace["global_blocks"])
                    print(json.dumps({"nativeLevel": 0, "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if gold_pickup:
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert struct.unpack_from("<H", cold_data, 0x96)[0] == 26
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 40954
                    def inventory_pointer(offset):
                        return heap[struct.unpack_from("<H", cold_data, offset)[0]][0]
                    player = inventory_pointer(0x4ef0)
                    purse = inventory_pointer(player + 43 + 14 * 5)
                    gold = inventory_pointer(purse + 43 + 2 * 5)
                    assert cold_data[gold:gold + 2] == bytes((18, 3))
                    assert struct.unpack_from("<I", cold_data, gold + 18)[0] == 44
                    assert struct.unpack_from("<I", cold_data, 0x4d68)[0] == 0
                    print(json.dumps({"nativeGold": 44, "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                floors = {
                    "--check-four-return": (3, 2, 38, 9, 5026, 20),
                    **{key: spec[0] for key, spec in SHADE_POTIONS.items()},
                    **dict.fromkeys(SHADE_MELEE, (4, 1, 50, 11, 3001, 25)),
                    **SHADE_SIX,
                    "--check-shade-render5": (5, 42, 24, 3, 3101, 26),
                    "--check-shade-five": (5, 51, 56, 7, 3126, 24),
                    "--check-shade-wield5": (5, 51, 56, 7, 3226, 24),
                    "--check-shade-dog5": (5, 47, 56, 2, 3376, 23),
                    "--check-shade-lizard5": (5, 47, 56, 12, 7576, 22),
                    "--check-shade-passage18": (18, 32, 51, 11, 52426, 24),
                    "--check-shade-giant18": (18, 32, 51, 11, 52426, 24),
                    "--check-shade-elemental17": (17, 58, 44, 11, 52201, 5),
                    "--check-shade-east17": (17, 58, 44, 11, 52201, 5),
                    "--check-shade-render14": (14, 59, 33, 17, 49851, 15),
                    "--check-shade-wake17": (17, 33, 31, 11, 52201, 16),
                    "--check-shade-clock17": (17, 16, 14, 11, 52201, 16),
                    "--check-shade-idle17": (17, 40, 35, 11, 52201, 7),
                    "--check-shade-devil17": (17, 52, 34, 11, 52201, 12),
                    "--check-shade-gas21": (21, 17, 14, 25, 59901, 18),
                    "--check-shade-exit17": (17, 58, 11, 11, 52201, 9),
                    "--check-shade-berserker16": (16, 29, 29, 20, 51776, 13),
                    "--check-shade-fall14": (14, 42, 28, 17, 49851, 8),
                    "--check-shade-teleport13": (13, 13, 36, 14, 48201, 11),
                    "--check-shade-approach23": (23, 6, 19, 25, 60901, 16),
                    "--check-shade-passage23": (23, 6, 19, 25, 60901, 16),
                    "--check-shade-idle21": (21, 32, 9, 25, 59901, 25),
                    "--check-shade-interrupt24": (24, 45, 19, 8, 61001, 13),
                    **dict.fromkeys(BLUE_TWENTY_SEVEN, (27, 49, 28, 2, 67151, 31)),
                    "--check-shade-acid27": (27, 34, 23, 16, 65851, 31),
                    "--check-shade-giant27": (27, 34, 23, 16, 65851, 31),
                    "--check-shade-stair27": (27, 31, 40, 8, 65101, 30),
                    "--check-shade-escape27": (27, 31, 40, 8, 65101, 30),
                    "--check-shade-water27-heal": (27, 31, 40, 8, 65101, 30),
                    "--check-shade-water27": (27, 31, 40, 8, 65101, 30),
                    "--check-shade-passage26": (26, 5, 13, 7, 64301, 4),
                    "--check-shade-corridor25": (25, 55, 18, 12, 61326, 6),
                    "--check-shade-passage24": (24, 54, 27, 8, 61001, 17),
                    "--check-shade-red24": (24, 54, 27, 8, 61001, 17),
                    "--check-shade-dragon24": (24, 19, 45, 8, 61001, 16),
                    "--check-shade-bear23": (23, 33, 24, 25, 60901, 10),
                    "--check-shade-vampire23": (23, 9, 5, 25, 60901, 22),
                    "--check-shade-passage22": (22, 16, 12, 25, 60426, 13),
                    "--check-shade-passage21": (21, 42, 27, 25, 59901, 23),
                    "--check-shade-exit21": (21, 60, 19, 25, 59901, 15),
                    **dict.fromkeys(WIGHT_TWENTY, (20, 3, 11, 3, 58476, 24)),
                    **dict.fromkeys(CREEPER_NINETEEN, (19, 9, 45, 14, 54026, 8)),
                    **dict.fromkeys(GIANT_TWELVE, (12, 38, 49, 25, 46801, 14)),
                    "--check-shade-search-rank4-14": (14, 40, 13, 26, 70176, 17),
                    "--check-shade-west-rank4-18": (18, 60, 31, 34, 76851, 11),
                    "--check-shade-shield-rank4-19": (19, 2, 54, 34, 78101, 9),
                    "--check-shade-pursuit1362": (26, 8, 37, 36, 138249, 5),
                    "--check-shade-pair1362": (26, 4, 41, 36, 137311, 5),
                    "--check-shade-plate1297": (26, 37, 40, 26, 135917, 6),
                    "--check-shade-gate1362": (26, 4, 41, 36, 137311, 5),
                    "--check-shade-spent1362": (26, 4, 41, 36, 137311, 5),
                    "--check-shade-fiend1362": (26, 4, 41, 36, 137311, 5),
                    "--check-shade-vamp1297": (26, 4, 41, 22, 136561, 6),
                    "--check-shade-trap1297": (26, 8, 37, 27, 136417, 6),
                    "--check-shade-heavy1297": (26, 8, 37, 27, 136417, 6),
                    "--check-shade-bull1297": (26, 37, 40, 26, 135917, 6),
                    "--check-shade-lightning1297": (26, 37, 40, 26, 135917, 6),
                    "--check-shade-rank7-26": (26, 36, 37, 47, 135409, 7),
                    "--check-shade-marble1245": (26, 36, 9, 47, 133693, 7),
                    "--check-shade-wolf1217": (26, 36, 9, 47, 132893, 8),
                    "--check-shade-dark1167": (26, 36, 9, 47, 131993, 9),
                    "--check-shade-up1167": (27, 34, 32, 47, 131057, 10),
                    "--check-shade-hammer1092": (27, 34, 32, 47, 130185, 11),
                    "--check-shade-east1092": (27, 23, 3, 47, 128445, 11),
                    "--check-shade-gate1092": (27, 33, 3, 47, 128085, 7),
                    "--check-shade-ice1032": (27, 49, 9, 47, 126669, 8),
                    "--check-shade-corridor957": (27, 29, 18, 47, 125337, 9),
                    "--check-shade-step957": (27, 28, 18, 47, 125308, 9),
                    "--check-shade-pile957": (27, 29, 18, 47, 125337, 9),
                    "--check-shade-sword882": (27, 31, 18, 47, 123533, 10),
                    "--check-shade-identify882": (27, 31, 18, 47, 123533, 10),
                    "--check-shade-escape-rank4-21": (21, 7, 6, 34, 82451, 25),
                    "--check-shade-crash882": (27, 31, 18, 47, 123633, 10),
                    "--check-shade-west882": (27, 34, 55, 47, 122083, 10),
                    "--check-shade-ember822": (27, 40, 47, 47, 121083, 11),
                    "--check-shade-stairs-rank4-21": (21, 23, 12, 34, 83051, 25),
                    "--check-shade-stand822": (27, 40, 47, 47, 121083, 11),
                    "--check-shade-giant822": (27, 41, 56, 47, 120383, 11),
                    "--check-shade-eastgate822": (27, 43, 46, 47, 120058, 11),
                    "--check-shade-ne822": (27, 43, 46, 47, 120058, 11),
                    "--check-shade-lure822": (27, 52, 52, 47, 119808, 10),
                    "--check-shade-drink822": (27, 58, 48, 47, 119408, 10),
                    "--check-shade-cancel822": (27, 52, 52, 47, 119708, 10),
                    "--check-shade-use822": (27, 52, 52, 47, 119708, 10),
                    "--check-shade-north822": (27, 55, 51, 47, 119633, 10),
                    "--check-shade-rank4-escape21": (21, 23, 12, 34, 83051, 25),
                    "--check-shade-search542": (27, 22, 32, 28, 106858, 13),
                    "--check-shade-south822": (27, 58, 48, 47, 119408, 10),
                    "--check-shade-staff822": (27, 55, 51, 47, 119633, 10),
                    "--check-shade-approach822": (27, 56, 37, 47, 119133, 10),
                    "--check-shade-flask822": (27, 58, 48, 47, 119408, 10),
                    "--check-shade-shield822": (27, 56, 37, 47, 119133, 10),
                    **PIT_602,
                    "--check-shade-hand822": (27, 56, 37, 47, 119033, 10),
                    "--check-shade-iron822": (27, 56, 37, 47, 119033, 10),
                    "--check-shade-east822": (27, 55, 30, 47, 118408, 10),
                    "--check-shade-copper822": (27, 55, 30, 47, 118408, 10),
                    "--check-shade-leather767": (27, 43, 44, 40, 117483, 11),
                    "--check-shade-phase767": (27, 43, 44, 40, 117483, 11),
                    "--check-shade-adult767": (27, 50, 36, 47, 117733, 11),
                    "--check-shade-worn767": (27, 50, 36, 47, 117733, 11),
                    "--check-shade-marker767": (27, 43, 44, 40, 117483, 11),
                    "--check-shade-cross767": (27, 39, 38, 47, 116908, 11),
                    "--check-shade-fiend767": (27, 24, 27, 47, 113508, 11),
                    "--check-shade-white692": (27, 13, 11, 20, 112158, 12),
                    "--check-shade-gas692": (27, 13, 11, 20, 112158, 12),
                    "--check-shade-walk542": (27, 33, 15, 39, 108583, 14),
                    "--check-shade-book542": (27, 34, 12, 38, 108683, 14),
                    "--check-shade-firebook542": (27, 34, 12, 38, 108783, 14),
                    "--check-shade-read542": (27, 34, 12, 38, 108683, 14),
                    "--check-shade-withdraw542": (27, 24, 23, 37, 108208, 14),
                    "--check-shade-white542": (27, 24, 23, 37, 108208, 14),
                    "--check-shade-trap542": (27, 22, 32, 28, 106858, 13),
                    "--check-shade-elemental482": (27, 30, 32, 38, 106258, 14),
                    "--check-shade-center482": (27, 14, 27, 34, 105108, 14),
                    "--check-shade-dust442": (27, 14, 33, 35, 104608, 15),
                    "--check-shade-north442": (27, 41, 5, 37, 103308, 15),
                    "--check-shade-northwest442": (27, 55, 26, 28, 102358, 15),
                    "--check-shade-trap442": (27, 55, 26, 28, 102358, 15),
                    "--check-shade-acid442": (27, 59, 52, 37, 101283, 15),
                    "--check-shade-gate442": (27, 59, 52, 37, 101283, 15),
                    "--check-shade-fire367": (27, 53, 53, 39, 99958, 16),
                    "--check-shade-glyph367": (27, 53, 53, 39, 99958, 16),
                    "--check-shade-escape367": (27, 53, 53, 39, 99958, 16),
                    "--check-shade-phase367": (27, 52, 52, 39, 99533, 16),
                    "--check-shade-trained367": (27, 61, 52, 32, 99233, 16),
                    "--check-shade-red267": (27, 55, 36, 29, 97933, 17),
                    "--check-shade-return267": (27, 34, 3, 34, 94321, 17),
                    "--check-shade-south267": (27, 34, 3, 34, 94321, 17),
                    "--check-shade-trained267": (27, 12, 52, 29, 89676, 17),
                    "--check-shade-trained222": (27, 34, 3, 34, 87426, 18),
                    "--check-shade-wizard222": (27, 34, 3, 34, 87426, 18),
                    "--check-shade-rank4-27": (27,27,3,34,86301,19),
                    "--check-shade-statue-rank4-27": (27,27,3,34,86301,19),
                    "--check-shade-bolt-rank4-27": (27,27,3,34,86301,19),
                    "--check-shade-retreat-rank4-27": (27,27,3,34,86301,19),
                    "--check-shade-rank4-24": (24, 7, 27, 34, 85576, 26),
                    "--check-shade-rank4-23": (23, 58, 39, 34, 85201, 11),
                    "--check-shade-rank4-22": (22, 1, 7, 34, 84626, 12),
                    "--check-shade-rank4-21": (21, 7, 6, 34, 82451, 25),
                    "--check-shade-rank4-20": (20, 43, 4, 34, 82201, 23),
                    "--check-shade-rank4-19": (19, 2, 54, 34, 78101, 9),
                    "--check-shade-rank4-18": (18, 60, 31, 34, 76851, 11),
                    "--check-shade-rank4-17": (17, 21, 17, 34, 76651, 5),
                    "--check-shade-rank4-16": (16, 16, 56, 30, 72026, 15),
                    "--check-shade-rank4-14": (14, 40, 13, 26, 70176, 17),
                    "--check-shade-rank4-13": (13, 59, 38, 24, 64401, 11),
                    "--check-shade-rank4-11": (11, 29, 62, 34, 63276, 9),
                    "--check-shade-rank4-10": (10, 25, 41, 27, 50151, 5),
                    **dict.fromkeys(WOLF_NINE, (9, 48, 34, 24, 44401, 10)),
                    **dict.fromkeys(STATUE_SEVEN, (7, 10, 57, 25, 36551, 10)),
                    "--check-shade-return5": (5, 57, 9, 24, 27126, 20),
                    "--check-shade-goblin4": (4, 46, 24, 14, 25401, 10),
                    "--check-shade-door4": (4, 42, 23, 18, 22626, 16),
                    "--check-shade-afterfall6": (6, 2, 27, 11, 3126, 15),
                    "--check-shade-bear7": (7, 53, 20, 11, 3951, 3),
                    "--check-shade-slow7": (7, 53, 20, 11, 3951, 3),
                    "--check-shade-ice8": (8, 19, 39, 11, 7034, 13),
                    "--check-shade-bat8": (8, 19, 39, 11, 7034, 13),
                    "--check-shade-day6": (6, 21, 29, 11, 3576, 14),
                    "--check-shade-fall4": (4, 4, 35, 11, 3101, 19),
                    "--check-shade-four": (4, 4, 41, 11, 3001, 16),
                    "--check-fresh-four": (4, 24, 26, 10, 5001, 16),
                    "--check-five": (5, 23, 25, 10, 5301, 22),
                    "--check-five-loot": (5, 21, 34, 10, 5526, 22),
                    "--check-six-entry": (6, 52, 31, 3, 7301, 28),
                    "--check-six-day": (6, 58, 39, 1, 7776, 28),
                    "--check-six-return": (5, 62, 50, 10, 7476, 39),
                    "--check-six-shield": (5, 8, 12, 8, 7476, 33),
                    "--check-six-occupied": (5, 2, 38, 6, 7476, 32),
                    "--check-seven-entry": (7, 62, 49, 4, 9176, 34),
                    "--check-eight-helm": (8, 11, 14, 18, 89865, 8),
                    "--check-eight-entry": (8, 46, 50, 4, 9226, 46),
                    "--check-eight-day": (8, 49, 36, 3, 9701, 46),
                    "--check-nine-entry": (9, 62, 51, 3, 10426, 50),
                    "--check-ten-entry": (10, 46, 51, 3, 10601, 54),
                    "--check-ten-healed": (10, 46, 51, 10, 18276, 54),
                    "--check-eleven-entry": (11, 56, 12, 2, 19151, 58),
                    "--check-twelve-full": (12, 59, 13, 2, 19251, 78),
                    "--check-twelve-follower": (12, 56, 5, 2, 19251, 73),
                    "--check-twenty-seven-entry": (27, 24, 38, 4, 36019, 16) if not DEEP_ACTIONS else (27, 38, 42, 3, 35501, 14),
                    "--check-twenty-six-entry": (26, 6, 15, 2, 34945, 11) if alternate_stair else (26, 4, 39, 5, 31368, 11),
                    "--check-twenty-five-entry": (25, 18, 26, 3, 30076, 6),
                    "--check-twenty-three-entry": (23, 49, 45, 10, 28351, 17),
                    "--check-twenty-four-entry": (24, 10, 35, 1, 29251, 20) if giant_route else (24, 44, 52, 10, 29876, 20) if throne_route else (24, 31, 38, 1, 29251, 14) if alternate_stair else (24, 34, 24, 10, 29876, 14),
                    "--check-twenty-two-entry": (22, 49, 51, 6, 25326, 16),
                    "--check-twenty-one-entry": (21, 19, 13, 5, 24651, 21),
                    "--check-twenty-stair": (20, 44, 20, 5, 24626, 18),
                    "--check-twenty-staff": (20, 34, 38, 3, 23751, 18),
                    "--check-twenty-entry": (20, 31, 38, 3, 23676, 18),
                    "--check-nineteen-entry": (19, 20, 19, 2, 23376, 6),
                    "--check-eighteen-entry": (18, 5, 35, 2, 23176, 25),
                    "--check-seventeen-entry": (17, 18, 26, 2, 21801, 17),
                    "--check-sixteen-entry": (16, 13, 44, 2, 20451, 14),
                    "--check-fifteen-entry": (15, 50, 5, 2, 19576, 12),
                    "--check-fifteen-west": (15, 28, 37, 2, 19676, 10),
                    "--check-fourteen-entry": (14, 23, 7, 2, 19526, 10),
                    "--check-thirteen-entry": (13, 48, 54, 2, 19451, 7),
                    "--check-twelve-entry": (12, 23, 41, 2, 19251, 68),
                    "--check-twelve-east": (12, 23, 43, 2, 19301, 68),
                    "--check-twelve-wight": (12, 25, 38, 2, 19326, 68),
                    "--check-five-search": (5, 23, 25, 10, 5901, 22),
                }
                for encounter in ("--check-fourteen-creeper", "--check-fourteen-glyph"):
                    floors[encounter] = floors["--check-fourteen-entry"]
                if FRESH_CASE in floors:
                    level, row, column, health, clock, count = floors[FRESH_CASE]
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert namespace["next_pointer"] <= 0xf000
                    assert cold_data[0x96:0x98] == bytes([level, 0]) and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes([row, column])
                    stats = (500, 21, 21) if FRESH_CASE == "--check-eight-helm" else (10, 5, 5)
                    if FRESH_CASE in ("--check-shade-four", "--check-shade-fall4", "--check-shade-afterfall6", "--check-shade-bear7", "--check-shade-slow7", "--check-shade-bat8", "--check-shade-ice8", "--check-shade-day6", "--check-shade-five", "--check-shade-wield5", "--check-shade-dog5", "--check-shade-lizard5", "--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES, "--check-shade-render5", *SHADE_SIX, *SHADE_POTIONS, *SHADE_MELEE):
                        after_wight = FRESH_CASE in (*BLUE_TWENTY_SEVEN, "--check-shade-acid27", "--check-shade-giant27", "--check-shade-stair27", "--check-shade-escape27", "--check-shade-water27-heal", "--check-shade-water27", "--check-shade-passage26", "--check-shade-corridor25", "--check-shade-approach23", "--check-shade-interrupt24", "--check-shade-dragon24", "--check-shade-passage24", "--check-shade-red24", "--check-shade-passage23", "--check-shade-bear23", "--check-shade-vampire23", "--check-shade-gas21", "--check-shade-passage22", "--check-shade-passage21", "--check-shade-exit21", "--check-shade-idle21")
                        current = [55, 46, 60, 50] if FRESH_CASE in (*BLUE_TWENTY_SEVEN, "--check-shade-passage26", "--check-shade-acid27", "--check-shade-giant27", "--check-shade-stair27", "--check-shade-escape27", "--check-shade-water27-heal", "--check-shade-water27") else [55, 60, 60, 50] if after_wight else [60, 60, 60, 50]
                        if FRESH_CASE in RANK_FOUR_ROUTES and FRESH_CASE not in (*PIT_602, "--check-shade-plate1297", "--check-shade-pair1362", "--check-shade-pursuit1362", "--check-shade-gate1362", "--check-shade-spent1362", "--check-shade-fiend1362", "--check-shade-vamp1297", "--check-shade-trap1297", "--check-shade-heavy1297", "--check-shade-bull1297", "--check-shade-lightning1297", "--check-shade-rank7-26", "--check-shade-marble1245", "--check-shade-wolf1217", "--check-shade-dark1167", "--check-shade-up1167", "--check-shade-hammer1092", "--check-shade-east1092", "--check-shade-gate1092", "--check-shade-ice1032", "--check-shade-corridor957", "--check-shade-step957", "--check-shade-pile957", "--check-shade-crash882", "--check-shade-sword882", "--check-shade-identify882", "--check-shade-west882", "--check-shade-ember822", "--check-shade-stand822", "--check-shade-giant822", "--check-shade-eastgate822", "--check-shade-ne822", "--check-shade-lure822", "--check-shade-cancel822", "--check-shade-use822", "--check-shade-north822", "--check-shade-south822", "--check-shade-staff822", "--check-shade-drink822", "--check-shade-approach822", "--check-shade-flask822", "--check-shade-shield822", "--check-shade-hand822", "--check-shade-iron822", "--check-shade-east822", "--check-shade-copper822", "--check-shade-adult767", "--check-shade-leather767", "--check-shade-phase767", "--check-shade-worn767", "--check-shade-marker767", "--check-shade-cross767", "--check-shade-fiend767", "--check-shade-white692", "--check-shade-gas692", "--check-shade-firebook542", "--check-shade-walk542", "--check-shade-read542", "--check-shade-book542", "--check-shade-withdraw542", "--check-shade-white542"):
                            current = [58, 60, 60, 47] if level >= 16 else [53, 60, 60, 42]
                        if FRESH_CASE in ("--check-shade-plate1297", "--check-shade-pair1362", "--check-shade-pursuit1362", "--check-shade-gate1362", "--check-shade-spent1362", "--check-shade-fiend1362", "--check-shade-vamp1297", "--check-shade-trap1297", "--check-shade-heavy1297", "--check-shade-bull1297", "--check-shade-lightning1297", "--check-shade-rank7-26", "--check-shade-marble1245", "--check-shade-wolf1217"):
                            current = [60, 57, 60, 50]
                        assert cold_data[0x4dee:0x4df6] == bytes([60, 60, 60, 50] + current)
                        stats = (11, (7 if level == 15 else 9) if FRESH_CASE in SAVED_RESISTANCE else 5, 5)
                        if FRESH_CASE in ("--check-shade-fall4", "--check-shade-afterfall6", "--check-shade-bear7", "--check-shade-slow7", "--check-shade-bat8", "--check-shade-ice8", "--check-shade-day6"):
                            stats = (11, 7, 5)
                        if FRESH_CASE in WRAITH_MOVES or FRESH_CASE in ("--check-shade-link11", "--check-shade-east12", "--check-shade-wraith12"):
                            stats = (11, 3, 5)  # Pale Wraith drained two mana.
                        if FRESH_CASE in (*COLD_SCROLL, "--check-shade-summon26", "--check-shade-stairs13", "--check-shade-landing14", "--check-shade-live14", "--check-shade-staff26", "--check-shade-scroll26", "--check-shade-armor14", "--check-shade-picked14", "--check-shade-equipped14", "--check-shade-removed14", "--check-shade-corridor14", "--check-shade-south14", "--check-shade-stairs14", "--check-shade-live15", "--check-shade-fall15", "--check-shade-blue18", "--check-shade-fall20", "--check-shade-ice22", "--check-shade-acid22", "--check-shade-slow22", "--check-shade-door22", "--check-shade-search22", "--check-shade-west22", "--check-shade-fall22", "--check-shade-resist23", "--check-shade-stairs23", "--check-shade-safe23", "--check-shade-search23", "--check-shade-south23", "--check-shade-resist24", "--check-shade-north24", "--check-shade-east24", "--check-shade-stairs25", "--check-shade-east26", "--check-shade-stairs26", "--check-shade-door27", "--check-shade-east27", "--check-shade-west27", "--check-shade-devil26", "--check-shade-search24", "--check-shade-up24", "--check-shade-south24", "--check-shade-bump22", "--check-shade-rocks22", "--check-shade-stairs18", "--check-shade-detour18", "--check-shade-create15", "--check-shade-create22", "--check-shade-scroll22", *RESISTANCE_FIFTEEN, "--check-shade-west14", "--check-shade-room14", "--check-shade-door14", "--check-shade-east14", "--check-shade-search14", "--check-shade-north15", "--check-shade-east15"):
                            stats = (11, 3, 5)  # Mana glyph in the northern corridor.
                    if FRESH_CASE in ("--check-shade-lizard5", "--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES, "--check-shade-healed5", "--check-shade-trained6", "--check-shade-bat6", "--check-shade-pool6", "--check-shade-bear6", "--check-shade-watch6", "--check-shade-cursed6", "--check-shade-defeated6", "--check-shade-bracers6", "--check-shade-protected6", "--check-shade-trained7", "--check-shade-trained8", "--check-shade-avoid8", "--check-shade-trained9", "--check-shade-trained10", "--check-shade-wizard10", "--check-shade-withdraw10", "--check-shade-pass10", "--check-shade-trained11", "--check-shade-trained12", "--check-shade-trained13", "--check-shade-trained16", "--check-shade-dust16", "--check-shade-east16", *TRAINED_DEEP):
                        stats = (18, 9 if FRESH_CASE == "--check-shade-lizard5" else 8, 9)
                        experience = 15 if FRESH_CASE in ("--check-shade-defeated6", "--check-shade-bracers6", "--check-shade-protected6", "--check-shade-trained7", "--check-shade-trained8", "--check-shade-avoid8", "--check-shade-trained9", "--check-shade-trained10") else 13
                        if FRESH_CASE in ("--check-shade-wizard10", "--check-shade-withdraw10", "--check-shade-pass10", "--check-shade-trained11", "--check-shade-trained12", "--check-shade-trained13", "--check-shade-trained16", "--check-shade-dust16", "--check-shade-east16", *TRAINED_DEEP):
                            mana = 0 if FRESH_CASE in ("--check-shade-healed26", "--check-shade-healed27") else 1 if FRESH_CASE in (*HEALED25, "--check-shade-trap27-healed", "--check-shade-fiend27", "--check-shade-throne27") else 3 if FRESH_CASE in TRAINED_DEEP else 4
                            stats, experience = (18, 2 if FRESH_CASE in ("--check-shade-trained21", "--check-shade-stairs21", "--check-shade-trained22", "--check-shade-stairs22", "--check-shade-trained23", "--check-shade-trained24", "--check-shade-heal24", "--check-shade-late24", "--check-shade-trained25", "--check-shade-escape25", "--check-shade-east25", *TRAINED26) else mana, 9), 16
                        if FRESH_CASE == "--check-shade-door4":
                            stats, experience = (18, 0, 9), 30
                        if FRESH_CASE in WIGHT_TWENTY or after_wight:
                            stats = (25, 0 if FRESH_CASE in BLUE_TWENTY_SEVEN else 1 if FRESH_CASE in ("--check-shade-acid27", "--check-shade-giant27") else 4 if FRESH_CASE in ("--check-shade-corridor25", "--check-shade-passage26", "--check-shade-stair27", "--check-shade-escape27", "--check-shade-water27-heal", "--check-shade-water27") else 5 if after_wight else 0, 12)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (3, 105)
                        elif FRESH_CASE in CREEPER_NINETEEN or FRESH_CASE in ("--check-shade-teleport13", "--check-shade-fall14", "--check-shade-berserker16",
                                          "--check-shade-elemental17", "--check-shade-east17",
                                          "--check-shade-clock17", "--check-shade-render14", "--check-shade-wake17",
                                          "--check-shade-devil17", "--check-shade-idle17", "--check-shade-exit17", "--check-shade-passage18", "--check-shade-giant18"):
                            stats = (25, 3, 12)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (3, 89)
                        elif FRESH_CASE == "--check-shade-pursuit1362":
                            stats = (36, 18, 24)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (7, 1362)
                        elif FRESH_CASE in ("--check-shade-fiend1362", "--check-shade-pair1362", "--check-shade-gate1362", "--check-shade-spent1362"):
                            stats = (36, 2, 24)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (7, 1362)
                        elif FRESH_CASE == "--check-shade-vamp1297":
                            stats = (53, 14, 24)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (7, 1297)
                        elif FRESH_CASE in ("--check-shade-trap1297", "--check-shade-heavy1297"):
                            stats = (53, 14, 24)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (7, 1297)
                        elif FRESH_CASE in ("--check-shade-lightning1297", "--check-shade-plate1297", "--check-shade-bull1297"):
                            stats = (53, 24, 24)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (7, 1297)
                        elif FRESH_CASE in ("--check-shade-marble1245", "--check-shade-rank7-26"):
                            stats = (47, 13 if FRESH_CASE == "--check-shade-rank7-26" else 12, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 1245)
                        elif FRESH_CASE == "--check-shade-wolf1217":
                            stats = (47, 0, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 1217)
                        elif FRESH_CASE in ("--check-shade-dark1167", "--check-shade-up1167"):
                            stats = (47, 2, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 1167)
                        elif FRESH_CASE == "--check-shade-hammer1092":
                            stats = (47, 19, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 1092)
                        elif FRESH_CASE in ("--check-shade-east1092", "--check-shade-gate1092"):
                            stats = (47, 10, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 1092)
                        elif FRESH_CASE == "--check-shade-ice1032":
                            stats = (47, 3, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 1032)
                        elif FRESH_CASE in ("--check-shade-corridor957", "--check-shade-step957", "--check-shade-pile957"):
                            stats = (47, 2, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 957)
                        elif FRESH_CASE in ("--check-shade-crash882", "--check-shade-west882", "--check-shade-sword882", "--check-shade-identify882"):
                            stats = (47, 2 if FRESH_CASE == "--check-shade-west882" else 17, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 882)
                        elif FRESH_CASE in ("--check-shade-ember822", "--check-shade-stand822", "--check-shade-giant822"):
                            stats = (47, 12 if FRESH_CASE in ("--check-shade-ember822", "--check-shade-stand822") else 16, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 822)
                        elif FRESH_CASE in ("--check-shade-eastgate822", "--check-shade-ne822", "--check-shade-lure822", "--check-shade-cancel822", "--check-shade-use822", "--check-shade-north822", "--check-shade-south822", "--check-shade-staff822", "--check-shade-drink822", "--check-shade-approach822", "--check-shade-flask822", "--check-shade-shield822", "--check-shade-hand822", "--check-shade-copper822", "--check-shade-iron822", "--check-shade-east822"):
                            stats = (47, 17 if FRESH_CASE in ("--check-shade-eastgate822", "--check-shade-ne822") else 22 if FRESH_CASE in ("--check-shade-lure822", "--check-shade-cancel822", "--check-shade-use822", "--check-shade-north822", "--check-shade-south822", "--check-shade-staff822", "--check-shade-drink822", "--check-shade-approach822", "--check-shade-flask822", "--check-shade-shield822", "--check-shade-iron822", "--check-shade-hand822") else 4, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 822)
                        elif FRESH_CASE in ("--check-shade-adult767", "--check-shade-marker767", "--check-shade-leather767", "--check-shade-phase767", "--check-shade-worn767"):
                            stats = (47, 12, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 767)
                        elif FRESH_CASE == "--check-shade-cross767":
                            stats = (47, 15, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 767)
                        elif FRESH_CASE == "--check-shade-fiend767":
                            stats = (47, 3, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 767)
                        elif FRESH_CASE in ("--check-shade-white692", "--check-shade-gas692"):
                            stats = (47, 22, 22)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (6, 692)
                            assert struct.unpack_from("<H", cold_data, 0x40e)[0]
                        elif FRESH_CASE in PIT_602:
                            stats = (39, 5, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 602)
                        elif FRESH_CASE in ("--check-shade-firebook542", "--check-shade-walk542", "--check-shade-read542", "--check-shade-book542"):
                            stats = (39, 11, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 542)
                        elif FRESH_CASE in ("--check-shade-withdraw542", "--check-shade-white542"):
                            stats = (39, 19, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 542)
                        elif FRESH_CASE in ("--check-shade-search542", "--check-shade-trap542"):
                            stats = (39, 7, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 542)
                        elif FRESH_CASE == "--check-shade-elemental482":
                            stats = (39, 23, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 482)
                        elif FRESH_CASE == "--check-shade-center482":
                            stats = (39, 3, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 482)
                        elif FRESH_CASE in ("--check-shade-dust442", "--check-shade-north442"):
                            stats = (39, 17, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 442)
                        elif FRESH_CASE in ("--check-shade-northwest442", "--check-shade-trap442"):
                            stats = (39, 19, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 442)
                        elif FRESH_CASE in ("--check-shade-gate442", "--check-shade-acid442"):
                            stats = (39, 3, 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 442)
                        elif FRESH_CASE in ("--check-shade-fire367", "--check-shade-glyph367", "--check-shade-escape367", "--check-shade-trained367", "--check-shade-phase367"):
                            stats = (39, {"--check-shade-fire367": 5, "--check-shade-glyph367": 5, "--check-shade-escape367": 5, "--check-shade-phase367": 12}.get(FRESH_CASE, 18), 18)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (5, 367)
                        elif FRESH_CASE == "--check-shade-red267":
                            stats = (34, 12, 14)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (4, 267)
                        elif FRESH_CASE in ("--check-shade-trained267", "--check-shade-return267", "--check-shade-south267"):
                            stats = (34, 3 if FRESH_CASE == "--check-shade-trained267" else 14, 14)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (4, 267)
                        elif FRESH_CASE in ("--check-shade-trained222", "--check-shade-wizard222"):
                            stats = (34, 1, 14)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (4, 222)
                        elif FRESH_CASE in RANK_FOUR_ROUTES:
                            stats = (34, 7 if level in (22, 23, 24, 27) else 8 if FRESH_CASE in ("--check-shade-rank4-escape21", "--check-shade-stairs-rank4-21") else 11 if level in (20, 21) else 14, 14)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (4, 170)
                        elif FRESH_CASE in WOLF_NINE or FRESH_CASE in GIANT_TWELVE:
                            stats = (25, 2 if FRESH_CASE in WOLF_NINE else 12, 12)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (3, 89)
                        elif FRESH_CASE in STATUE_SEVEN:
                            stats = (25, 12, 12)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (3, 72)
                        elif FRESH_CASE == "--check-shade-return5":
                            stats = (25, 2, 12)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (3, 72)
                        elif FRESH_CASE == "--check-shade-goblin4":
                            stats = (25, 12, 12)
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (3, 50)
                        else:
                            assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (2, experience) and cold_data[0x55c] == 1
                    assert struct.unpack_from("<HHHH", cold_data, 0x4e02) == (health, *stats)
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == clock

                    def pointer_at(offset):
                        return heap[struct.unpack_from("<H", cold_data, offset)[0]][0]

                    if FRESH_CASE in ("--check-shade-bracers6", "--check-shade-protected6", "--check-shade-trained7", "--check-shade-trained8", "--check-shade-avoid8", "--check-shade-trained9", "--check-shade-trained10", "--check-shade-wizard10", "--check-shade-withdraw10", "--check-shade-pass10", "--check-shade-trained11", "--check-shade-trained12", "--check-shade-trained13", "--check-shade-trained16", "--check-shade-dust16", "--check-shade-east16", *TRAINED_DEEP):
                        player = pointer_at(0x4ef0)
                        assert cold_data[pointer_at(player + 48)] == 10 and cold_data[pointer_at(player + 53)] == 6
                    if FRESH_CASE == "--check-shade-cursed6":
                        armor = pointer_at(pointer_at(0x4ef0) + 43)
                        assert cold_data[armor] == 7 and cold_data[armor + 9] & 6 == 4
                    roster = pointer_at(0x4fd2)
                    if FRESH_CASE in ("--check-shade-wield5", "--check-shade-dog5"):
                        assert struct.unpack_from("<HI", cold_data, 0x4e0a) == (1, 3 if FRESH_CASE == "--check-shade-dog5" else 0)
                        player = pointer_at(0x4ef0)
                        assert cold_data[pointer_at(player + 43 + 2 * 5)] == 6
                        assert cold_data[player + 43 + 7 * 5:player + 45 + 7 * 5] == bytes(2)
                    assert struct.unpack_from("<H", cold_data, roster)[0] == count
                    if FRESH_CASE in ("--check-six-return", "--check-six-shield", "--check-six-occupied"):
                        assert namespace["next_handle"] <= 0x7000 and namespace["next_pointer"] <= 0xd000
                    if FRESH_CASE in ("--check-seven-entry", "--check-eight-entry", "--check-eight-day", "--check-nine-entry", "--check-ten-entry", "--check-eleven-entry", "--check-twelve-entry", "--check-twelve-east", "--check-twelve-wight", "--check-thirteen-entry", "--check-twelve-follower", "--check-twelve-full", "--check-seventeen-entry", "--check-sixteen-entry", "--check-fifteen-entry", "--check-fifteen-west", "--check-fourteen-entry", "--check-fourteen-creeper", "--check-fourteen-glyph"):
                        poison = pointer_at(0x040c)
                        remaining = {"--check-eight-day": 7, "--check-nine-entry": 6, "--check-ten-entry": 6, "--check-eleven-entry": 7, "--check-twelve-entry": 6, "--check-twelve-east": 6, "--check-twelve-wight": 6, "--check-thirteen-entry": 6, "--check-twelve-follower": 6, "--check-twelve-full": 6, "--check-seventeen-entry": 2, "--check-sixteen-entry": 4, "--check-fifteen-entry": 6, "--check-fifteen-west": 6, "--check-fourteen-entry": 6, "--check-fourteen-creeper": 6, "--check-fourteen-glyph": 6}.get(FRESH_CASE, 8)
                        assert cold_data[poison:poison + 14] == bytes.fromhex(f"01000100{remaining:02x}002000010000000000")
                    if FRESH_CASE == "--check-ten-healed":
                        assert cold_data[0x040c:0x040e] == bytes(2)
                    if 12 <= level <= 27 or FRESH_CASE in ("--check-eight-helm", "--check-shade-four", "--check-shade-fall4", "--check-shade-afterfall6", "--check-shade-bear7", "--check-shade-slow7", "--check-shade-bat8", "--check-shade-ice8", "--check-shade-day6", "--check-shade-five", "--check-shade-wield5", "--check-shade-dog5", "--check-shade-lizard5", "--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES, "--check-shade-render5", *SHADE_SIX, *SHADE_POTIONS, *SHADE_MELEE):
                        actors = [pointer_at(roster + 4 + i * 2) for i in range(count)]
                        assert len(set(actors)) == count
                        for actor in actors:
                            y, x = cold_data[actor + 22:actor + 24]
                            index = cold_data[0xcf4 + (64 * y + x) * 3]
                            assert index and pointer_at(pointer_at(0x4a66 + 2 * index)) == actor
                    if FRESH_CASE == "--check-shade-north822":
                        bag = pointer_at(pointer_at(0x4ef0) + 108)
                        assert struct.unpack_from("<H", cold_data, bag + 36)[0] == 1
                        staff = pointer_at(bag + 43)
                        assert cold_data[staff:staff+32].hex() == "0402fc21000000006402220000002400000000000000691000000a0000000000"
                    if FRESH_CASE == "--check-shade-shield822":
                        player = pointer_at(0x4ef0)
                        assert cold_data[player + 78:player + 80] == bytes(2)
                        shield = pointer_at(player + 68)
                        assert cold_data[shield:shield+32].hex() == "080794110000000083032200380c00000c0000000000030c0000050000000000"
                        print(json.dumps(dict(nativeLevel=level, sha256=hashlib.sha256(stream).hexdigest(),
                                              map=hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest())))
                        raise SystemExit(0)
                    if FRESH_CASE in ("--check-shade-worn602", "--check-shade-worn767"):
                        player = pointer_at(0x4ef0)
                        assert struct.unpack_from("<H", cold_data, pointer_at(player + 108) + 36)[0] == 0
                        armor = pointer_at(player + 43)
                        expected = ("070500000000000083052200380c00001e0000000000030c0000f1ff00000000"
                                    if FRESH_CASE == "--check-shade-worn602" else "0702b80b0000000083011100380c00000c0000000000")
                        assert cold_data[armor:armor+len(expected)//2].hex() == expected
                        print(json.dumps(dict(nativeLevel=level, sha256=hashlib.sha256(stream).hexdigest(),
                                              map=hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest())))
                        raise SystemExit(0)
                    if FRESH_CASE in ("--check-shade-heavy1297", "--check-shade-pile957", "--check-shade-sword882", "--check-shade-staff822", "--check-shade-flask822", "--check-shade-hand822", "--check-shade-iron822", "--check-shade-copper822", "--check-shade-leather767", "--check-shade-mail602", "--check-shade-book542", "--check-shade-staff26", "--check-shade-scroll26", "--check-shade-armor14", "--check-shade-picked14", "--check-shade-equipped14", "--check-shade-removed14"):
                        bag_handle = struct.unpack_from("<H", cold_data, pointer_at(0x4ef0) + 108)[0]
                        if level in (26, 27) or FRESH_CASE == "--check-shade-armor14":
                            assert struct.unpack_from("<HH", cold_data, heap[bag_handle][0] + 36) == ((6, 6) if FRESH_CASE == "--check-shade-heavy1297" else (3, 3) if FRESH_CASE == "--check-shade-pile957" else (2, 2) if FRESH_CASE == "--check-shade-sword882" else (0, 0) if level in (26, 27) else (1, 1))
                            namespace["status_calls"].clear()
                            segment = segments[4]["address"]
                            cpu.mem_write(data_base + 0xf800, struct.pack("<HH", 0xfff0, data_selector))
                            for reg, value in (("CS", segment >> 4), ("DS", data_selector), ("SS", data_selector),
                                               ("BP", 0xfc00), ("SP", 0xf800)):
                                cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                            cpu.emu_start(segment + (0xe2e if FRESH_CASE == "--check-shade-hand822" else 0xaf6), data_base + 0xfff0, count=2000000)
                            assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                            if level in (26, 27):
                                after = bytes(cpu.mem_read(data_base, 65536))
                                bag = heap[bag_handle][0]
                                if FRESH_CASE in ("--check-shade-iron822", "--check-shade-heavy1297"):
                                    if FRESH_CASE == "--check-shade-heavy1297":
                                        assert struct.unpack_from("<HH", cold_data, pointer_at(0x4dec)) == (42, 42)
                                    assert struct.unpack_from("<HH", after, bag + 36) == ((6, 6) if FRESH_CASE == "--check-shade-heavy1297" else (0, 0))
                                    assert after[0xcf2:0x3cf2] == cold_data[0xcf2:0x3cf2]
                                    assert struct.unpack_from("<I", after, 0x3d0a)[0] == clock
                                    print(json.dumps(dict(nativeLevel=level, sha256=hashlib.sha256(stream).hexdigest(),
                                                          messages=[text for _, text in namespace["status_calls"]])))
                                    raise SystemExit(0)
                                if FRESH_CASE == "--check-shade-hand822":
                                    assert struct.unpack_from("<HH", after, bag + 36) == (0, 0)
                                    ptr, size = heap[struct.unpack_from("<H", after, pointer_at(0x4ef0) + 78)[0]]
                                elif FRESH_CASE == "--check-shade-copper822":
                                    assert struct.unpack_from("<HH", after, bag + 36) == (0, 0)
                                    purse = pointer_at(pointer_at(0x4ef0) + 113)
                                    ptr, size = heap[struct.unpack_from("<H", after, purse + 43)[0]]
                                    assert struct.unpack_from("<I", after, ptr + 18)[0] == 2169
                                elif FRESH_CASE == "--check-shade-pile957":
                                    assert struct.unpack_from("<HH", after, bag + 36) == (6, 7)
                                    records = [heap[struct.unpack_from("<H", after, bag + slot)[0]] for slot in (58, 63, 68)]
                                    ptr, size = records[0]
                                elif FRESH_CASE == "--check-shade-sword882":
                                    assert struct.unpack_from("<HH", after, bag + 36) == (3, 4)
                                    ptr, size = heap[struct.unpack_from("<H", after, bag + 53)[0]]
                                else:
                                    assert struct.unpack_from("<HH", after, bag + 36) == (1, 2)
                                    ptr, size = heap[struct.unpack_from("<H", after, bag + 43)[0]]
                                assert after[0xcf4 + (64*row + column)*3] == 0
                                assert struct.unpack_from("<I", after, 0x3d0a)[0] == clock
                                print(json.dumps(dict(nativeLevel=level, sha256=hashlib.sha256(stream).hexdigest(),
                                                      messages=[text for _, text in namespace["status_calls"]],
                                                      item=after[ptr:ptr+size].hex(),
                                                      loot=[after[pos:pos+n].hex() for pos, n in records] if FRESH_CASE == "--check-shade-pile957" else [],
                                                      map=hashlib.sha256(after[0xcf2:0x3cf2]).hexdigest())))
                                raise SystemExit(0)
                            assert namespace["status_calls"] == [[0, "Suit of Rusty Armor"]]
                        after = bytes(cpu.mem_read(data_base, 65536))
                        bag = heap[bag_handle][0]
                        equipped = FRESH_CASE == "--check-shade-equipped14"
                        capacity = 3 if FRESH_CASE == "--check-shade-armor14" else 2
                        assert struct.unpack_from("<HH", after, bag + 36) == ((1, 1) if equipped else (2, capacity))
                        player = pointer_at(0x4ef0)
                        assert bool(struct.unpack_from("<H", after, player + 43)[0]) == equipped
                        for pos, expected in ((43, "020d0000000000005402110069100000200000000000"),
                                              (48, "070000000000000083011100380c0000000000000000")):
                            container = player if equipped and pos == 48 else bag
                            pointer, size = heap[struct.unpack_from("<H", after, container + (43 if container == player else pos))[0]]
                            assert after[pointer:pointer+size].hex() == expected
                        assert after[0xcf4 + (64*row + column)*3] == 0
                        assert struct.unpack_from("<I", after, 0x3d0a)[0] == clock
                        print(json.dumps(dict(nativeLevel=level, sha256=hashlib.sha256(stream).hexdigest(),
                                              map=hashlib.sha256(after[0xcf2:0x3cf2]).hexdigest())))
                        raise SystemExit(0)
                    import unicorn
                    import unicorn.x86_const as regs
                    def install_clock(hour_minute, second, year=1993, month_day=0x0807):
                        def generation_clock(uc, interrupt, _):
                            assert interrupt == 0x21
                            function = uc.reg_read(regs.UC_X86_REG_AX) >> 8
                            if function == 0x2a:
                                uc.reg_write(regs.UC_X86_REG_AX, 0x2a06)
                                uc.reg_write(regs.UC_X86_REG_CX, year)
                                uc.reg_write(regs.UC_X86_REG_DX, month_day)
                            else:
                                assert function == 0x2c
                                uc.reg_write(regs.UC_X86_REG_CX, hour_minute)
                                uc.reg_write(regs.UC_X86_REG_DX, second)
                        cpu.hook_add(unicorn.UC_HOOK_INTR, generation_clock)
                    if FRESH_CASE in SHADE_MELEE or FRESH_CASE in SHADE_TURNS or FRESH_CASE in SHADE_POTIONS:
                        offset = struct.unpack_from("<H", stream, 12)[0]
                        if FRESH_CASE in RESISTANCE_THIRTEEN or FRESH_CASE in ("--check-shade-marble1245", "--check-shade-wolf1217", "--check-shade-dark1167") or FRESH_CASE in ("--check-shade-phase367", "--check-shade-trained367", "--check-shade-red267", "--check-shade-south267", "--check-shade-return267", "--check-shade-trained267", "--check-shade-wizard222", "--check-shade-trained222", "--check-shade-bolt-rank4-27", "--check-shade-retreat-rank4-27", "--check-shade-statue-rank4-27", "--check-shade-rank4-27", "--check-shade-rank4-22", "--check-shade-rank4-17", "--check-shade-rank4-10", "--check-shade-passage26", "--check-shade-interrupt24", "--check-shade-bear23", "--check-shade-passage22", "--check-shade-idle17", "--check-shade-exit17", "--check-shade-fall14", "--check-shade-return5", "--check-shade-afterfall6", "--check-shade-bear7", "--check-shade-slow7", "--check-shade-bat8", "--check-shade-ice8", "--check-shade-trained8", "--check-shade-avoid8", "--check-shade-trained10", "--check-shade-trained11", "--check-shade-trained12", "--check-shade-trained13", *TRAINED_NO_ORDER, "--check-shade-north13", "--check-shade-search13", "--check-shade-wolf13", "--check-shade-create13", "--check-shade-safe13", "--check-shade-east14", "--check-shade-search14"):
                            assert stream[offset+52:offset+60] == bytes(4) + b"C2R1"
                            indices = sorted(cold_data[0xcf4 + (64*cold_data[a+22]+cold_data[a+23])*3] for a in actors)
                        else:
                            assert stream[offset+52:offset+60] == b"C2O1C2R1"
                            order = struct.unpack_from("<H", stream, 20)[0] - 256
                            assert stream[order] == count
                            indices = stream[order+1:order+1+count]
                        handles = [struct.unpack_from("<H", cold_data, pointer_at(0x4a66 + i*2))[0] & 0xfffe
                                   for i in indices]
                        assert {heap[h][0] for h in handles} == set(actors)
                        cpu.mem_write(data_base + roster + 4, struct.pack(f"<{count}H", *handles))
                        cpu.mem_write(data_base + 0x4fca, stream[offset+60:offset+64])
                        create_scroll = FRESH_CASE in ("--check-shade-create15", "--check-shade-create22", "--check-shade-scroll22", "--check-shade-create13", "--check-shade-safe13")
                        cold_scroll = FRESH_CASE in COLD_SCROLL
                        sword = FRESH_CASE == "--check-shade-identify882"
                        use_staff = sword or FRESH_CASE in ("--check-shade-cancel822", "--check-shade-use822")
                        summon_staff = FRESH_CASE == "--check-shade-summon26"
                        drink = FRESH_CASE == "--check-shade-drink822"
                        read_book = FRESH_CASE == "--check-shade-read542"
                        if use_staff or drink or read_book or summon_staff or cold_scroll or create_scroll or FRESH_CASE in SHADE_POTIONS:
                            # Select the open bag as in the original inventory window.
                            player = pointer_at(0x4ef0)
                            bag = pointer_at(player + 108)
                            assert struct.unpack_from("<H", cold_data, bag + 36)[0] == (3 if sword else 2 if use_staff else 1)
                            consumable = pointer_at(bag + 43)
                            assert cold_data[consumable:consumable+2] == (bytes([4, 2]) if use_staff else bytes([1, 37]) if drink else bytes([2, 1]) if read_book else bytes([4, 3]) if summon_staff else bytes([2, 21]) if cold_scroll else bytes([2, 13]) if create_scroll else bytes([1, 10]))
                            if use_staff:
                                # Bound only the Win16 selector, returning the chosen bag item or cancel.
                                slot = bag + (53 if sword else 48)
                                target = pointer_at(slot)
                                assert cold_data[target] == (6 if sword else 1) and not cold_data[target+9] & 1
                                choice = bytes(2) if FRESH_CASE == "--check-shade-cancel822" else cold_data[slot:slot+2]
                                selector, = [seg["address"] for seg in segments if seg["original"][0x1b2:0x1b7] == bytes.fromhex("1e58904555")]
                                cpu.mem_write(selector + 0x1b2, bytes([0xb8]) + choice + bytes([0xca, 2, 0]))
                            cpu.mem_write(data_base + player + 63, cold_data[player+108:player+110])
                            seen = set() if use_staff or drink or read_book or summon_staff or cold_scroll or create_scroll else SHADE_POTIONS[FRESH_CASE][1]  # 1088:03e0 after reload
                            actions = SHADE_TURNS[FRESH_CASE] if summon_staff or cold_scroll else (15,)
                            if summon_staff:
                                charges = struct.unpack_from("<H", cold_data, consumable + 14)[0]
                                assert charges in (0, 4, 32)
                                if charges <= 4:
                                    actions = (15, 15)
                        elif FRESH_CASE in ("--check-shade-lizard10", "--check-shade-thief10", "--check-shade-rat10"):
                            # CASTLE2 1088:03e0 after loading the Firefox corridor download.
                            seen = {(47, 34), (29, 21), (51, 33), (27, 36), (26, 21), (27, 38), (27, 33),
                                    (29, 22), (25, 42), (30, 21), (20, 36), (27, 28), (35, 30), (28, 21),
                                    (29, 34), (51, 29), (29, 24), (30, 23), (29, 23), (29, 25), (30, 20)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in ("--check-shade-acid10", "--check-shade-shadow10", "--check-shade-bandit10",
                                            "--check-shade-marker10", "--check-shade-ant10", "--check-shade-giant10", "--check-shade-stair11"):
                            # Seen actors from CASTLE2 1088:03e0 on the Level 10 Slime landing.
                            seen = {(50, 37), (26, 31), (33, 19), (30, 26), (26, 24), (27, 27), (27, 36),
                                    (26, 21), (27, 38), (26, 30), (55, 26), (27, 33), (18, 45), (32, 32),
                                    (6, 27), (50, 27), (13, 43), (63, 29), (27, 28), (11, 37), (41, 36),
                                    (25, 28), (27, 39), (56, 38), (56, 35)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in ("--check-shade-ogre10", "--check-shade-statue10"):
                            seen = {(38, 12)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in ("--check-shade-render9", "--check-shade-tile9", "--check-shade-corridor9", "--check-shade-dragon9",
                                            "--check-shade-bear9", "--check-shade-manticore9"):
                            seen = {(4, 25)} if FRESH_CASE == "--check-shade-render9" else set()
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-south8":
                            seen = {(53, 60)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-door8":
                            seen = {(27, 36), (27, 38), (17, 43), (11, 41), (9, 35)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-bandit7":
                            seen = {(46, 58)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-search7":
                            seen = set()  # No visible creatures after 1088:03e0
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-glyph6":
                            seen = {(59, 38)}  # 1088:03e0 after loading the corridor save
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-spider6":
                            seen = SHADE_POTIONS["--check-shade-heal6"][1]
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in ("--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES, "--check-shade-wield5", "--check-shade-dog5", "--check-shade-healed5", "--check-shade-trained6", "--check-shade-bat6", "--check-shade-pool6", "--check-shade-bear6", "--check-shade-watch6", "--check-shade-defeated6", "--check-shade-bracers6", "--check-shade-protected6", "--check-shade-trained7", "--check-shade-trained8", "--check-shade-avoid8", "--check-shade-trained9", "--check-shade-trained10", "--check-shade-wizard10", "--check-shade-withdraw10", "--check-shade-pass10", "--check-shade-trained11", "--check-shade-trained12", "--check-shade-trained13", "--check-shade-trained16", "--check-shade-dust16", "--check-shade-east16", *TRAINED_DEEP):
                            seen = set()
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-south5":
                            # Seen flags from the original 1088:03e0 on shade-render5.
                            seen = {(30, 26), (25, 36), (28, 38), (26, 36), (30, 29),
                                    (25, 37), (31, 27), (30, 30), (24, 42), (29, 28)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-north5":
                            seen = SHADE_POTIONS["--check-shade-heal5"][1]
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in (*RESISTANCE_FIFTEEN, "--check-shade-fall4", "--check-shade-afterfall6", "--check-shade-bear7", "--check-shade-slow7", "--check-shade-bat8", "--check-shade-ice8", "--check-shade-day6", "--check-shade-fall15", "--check-shade-blue18", "--check-shade-fall20", "--check-shade-ice22", "--check-shade-acid22", "--check-shade-slow22", "--check-shade-door22", "--check-shade-search22", "--check-shade-west22", "--check-shade-fall22", "--check-shade-resist23", "--check-shade-stairs23", "--check-shade-safe23", "--check-shade-search23", "--check-shade-south23", "--check-shade-resist24", "--check-shade-north24", "--check-shade-east24", "--check-shade-stairs25", "--check-shade-east26", "--check-shade-stairs26", "--check-shade-door27", "--check-shade-east27", "--check-shade-west27", "--check-shade-devil26", "--check-shade-search24", "--check-shade-up24", "--check-shade-south24", "--check-shade-bump22", "--check-shade-rocks22", "--check-shade-stairs18", "--check-shade-detour18", "--check-shade-west14", "--check-shade-room14", "--check-shade-door14", "--check-shade-east14", "--check-shade-search14", "--check-shade-north15", "--check-shade-east15") or FRESH_CASE in ELEMENTAL_THIRTEEN or FRESH_CASE in WEST_TWELVE or FRESH_CASE in RESISTANCE_THIRTEEN or FRESH_CASE in ("--check-shade-north13", "--check-shade-search13", "--check-shade-wolf13"):
                            seen = set()
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in WRAITH_MOVES:
                            # Actors marked seen by 1088:03e0 on the Firefox landing.
                            seen = {(33, 19), (30, 26), (27, 36), (26, 21), (27, 38), (52, 33), (42, 45),
                                    (46, 43), (34, 29), (14, 40), (27, 28), (50, 26), (48, 43), (27, 47),
                                    (51, 43), (42, 47), (29, 34), (26, 20), (27, 40), (20, 34), (24, 34),
                                    (29, 30), (15, 41), (17, 39), (52, 38), (53, 44), (44, 43), (29, 35),
                                    (15, 37), (16, 34), (51, 44), (30, 34), (27, 45), (6, 34)}
                            actions = WRAITH_MOVES[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-acid11":
                            seen = {(43, 42), (44, 47), (41, 45), (41, 42), (45, 47)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE == "--check-shade-wolf11":
                            # CASTLE2 1088:03e0 after the eastern passage download.
                            seen = {(12, 56)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in ("--check-shade-live11", "--check-shade-east11"):
                            # CASTLE2 1088:03e0 on the Level 11 Firefox download.
                            seen = {(4, 52)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        elif FRESH_CASE in SHADE_TURNS:
                            # Seen bits from original 1088:03e0 at the Level 6 landing.
                            assert hashlib.sha256(stream).hexdigest() == "68ab95f71e0adf3874ab034a5e082b32fa4b0b16079ee19363b744c067877e3f"
                            seen = {(19, 1), (18, 1), (18, 2)}
                            actions = SHADE_TURNS[FRESH_CASE]
                        else:
                            # CASTLE2 1088:03e0 marks these actors seen on the recorded landing.
                            assert hashlib.sha256(stream).hexdigest() == "88a25f278899e3681c3fe3068afb90bec74f51bc2831b2df6c7ef9c4b37dbc97"
                            seen = {(52,7), (51,1), (50,5), (51,4), (52,1), (53,6), (51,2),
                                    (49,2), (50,2), (52,2), (53,2), (48,3), (50,1)}
                            actions = (int(FRESH_CASE[-1]),)
                        for actor in actors:
                            if (cold_data[actor+23], cold_data[actor+22]) in seen:
                                cpu.mem_write(data_base + actor + 11, bytes([cold_data[actor+11] | 1]))
                        turns = []
                        if FRESH_CASE in ("--check-shade-lure822", "--check-shade-throne27", "--check-shade-gate442"):
                            namespace["story_page_mode"] = True
                            namespace["story_page_data"][23] = namespace["source"][0xed1b0:0xed4c0]
                        if FRESH_CASE in ("--check-shade-up1167", "--check-shade-rank4-22", "--check-shade-rank4-23", "--check-shade-rank4-24"):
                            # Match the restart server clock for floor generation.
                            if FRESH_CASE == "--check-shade-up1167":
                                install_clock(0x062e, 0x0400, 2026, 0x0c13)
                                namespace["next_global_offset"][0] = 0x1000
                            else:
                                install_clock(0x0e16, 0x0900)
                            namespace["next_global_segment"][0] = 0x6000
                        for action in actions:
                            namespace["status_calls"].clear()
                            # Dispatch the full stairs route so CASTLE2 consumes the sleep trap wait.
                            entry = (10, 0x1538) if use_staff or drink or read_book or summon_staff or create_scroll or FRESH_CASE in SHADE_POTIONS else (4, 0x4a4) if action == 42 or FRESH_CASE in ("--check-shade-up1167", *BLUE_TWENTY_SEVEN, "--check-shade-acid27", "--check-shade-giant27", "--check-shade-stair27", "--check-shade-escape27", "--check-shade-water27-heal", "--check-shade-water27", "--check-shade-passage26", "--check-shade-corridor25", "--check-shade-stairs17", "--check-shade-trained26-up") else (5, 0)
                            bolt = isinstance(action, tuple)
                            if bolt:
                                x, y = action
                                action = 41
                            if cold_scroll or bolt:
                                entry = (10, 0x1538) if action == 15 else (4, 0x4a4)
                                if action == 41:
                                    if cold_scroll:
                                        x, y = COLD_SCROLL[FRESH_CASE]
                                    cpu.mem_write(data_base + 0x4232, struct.pack("<2H", 2048, 2048))
                                    namespace["hook"].__globals__["cursor_position"][:] = [32*x + 16, 32*y + 16]
                            heal = action == 0 and FRESH_CASE in ("--check-shade-acid27", "--check-shade-giant27", "--check-shade-stair27", "--check-shade-escape27", "--check-shade-water27-heal", "--check-shade-approach23", "--check-shade-dragon24", "--check-shade-passage24", "--check-shade-fiend27", "--check-shade-throne27", "--check-shade-stairs25-heal", "--check-shade-heal24", "--check-shade-late24", "--check-shade-trained26-heal")
                            resistance = action in (21, 22) and (FRESH_CASE in RESISTANCE_THIRTEEN or
                                FRESH_CASE in RESISTANCE_FIFTEEN or FRESH_CASE in ("--check-shade-acid27", "--check-shade-resist23", "--check-shade-resist24", "--check-shade-bat8"))
                            casting = heal or resistance or (LEVEL_UP_SPELL != 0 and action == LEVEL_UP_SPELL)
                            if FRESH_CASE == "--check-shade-goblin4":
                                # Only the opening 5 casts Shield. Later 5s move south.
                                casting = not turns or action == 0
                            elif FRESH_CASE == "--check-shade-return5":
                                casting = action == 21
                            elif FRESH_CASE in WIGHT_TWENTY or FRESH_CASE == "--check-shade-blue27-heal":
                                casting = action in (0, 21)
                            elif FRESH_CASE in GIANT_TWELVE or FRESH_CASE in CREEPER_NINETEEN or FRESH_CASE in ("--check-shade-rank4-19", "--check-shade-escape-rank4-21", "--check-shade-rank4-escape21"):
                                casting = action == 0
                            elif FRESH_CASE in ("--check-shade-return267", "--check-shade-south267"):
                                casting = len(turns) in (1, 2)
                            elif FRESH_CASE == "--check-shade-center482":
                                casting = action in (0, 21, 4)
                            elif FRESH_CASE in ("--check-shade-trained367", "--check-shade-phase367"):
                                casting = action in (0, 4)
                            elif FRESH_CASE == "--check-shade-north442":
                                casting = False
                            elif FRESH_CASE in ("--check-shade-search542", "--check-shade-trap542"):
                                casting = action in (0, 21)
                            elif FRESH_CASE in ("--check-shade-northwest442", "--check-shade-trap442"):
                                casting = action == 0
                            elif FRESH_CASE == "--check-shade-acid442":
                                casting = action == 21
                            elif FRESH_CASE == "--check-shade-adult767":
                                casting = action == 3 and len(turns) + 1 < len(actions)
                            elif FRESH_CASE in ("--check-shade-fiend1362", "--check-shade-pair1362", "--check-shade-pursuit1362", "--check-shade-gate1362", "--check-shade-spent1362"):
                                casting = action in (4, 21, 16)
                            elif FRESH_CASE == "--check-shade-vamp1297":
                                casting = not bolt
                            elif FRESH_CASE in ("--check-shade-lightning1297", "--check-shade-plate1297", "--check-shade-bull1297"):
                                casting = action in (4, 16)
                            elif FRESH_CASE == "--check-shade-rank7-26":
                                casting = action in (21, 7)
                            elif FRESH_CASE == "--check-shade-marble1245":
                                casting = len(turns) < 10 or action == 7 and len(turns) in (37, 39)
                            elif FRESH_CASE in ("--check-shade-wolf1217", "--check-shade-dark1167"):
                                casting = not bolt
                            elif FRESH_CASE == "--check-shade-up1167":
                                casting = False
                            elif FRESH_CASE == "--check-shade-hammer1092":
                                casting = action in (21, 0) or action == 7 and len(turns) < 17
                            elif FRESH_CASE == "--check-shade-east1092":
                                casting = action == 21 or action == 4 and len(turns) == 40
                            elif FRESH_CASE == "--check-shade-gate1092":
                                casting = False
                            elif FRESH_CASE == "--check-shade-ice1032":
                                casting = action in (21, 4, 7, 0)
                            elif FRESH_CASE == "--check-shade-corridor957":
                                casting = action in (21, 4, 0) or action == 7 and len(turns) >= 20
                            elif FRESH_CASE == "--check-shade-step957":
                                casting = False
                            elif FRESH_CASE == "--check-shade-crash882":
                                casting = action in (7, 21, 0)
                            elif FRESH_CASE == "--check-shade-west882":
                                casting = action in (21, 4)
                            elif FRESH_CASE in ("--check-shade-ember822", "--check-shade-stand822", "--check-shade-giant822"):
                                casting = not bolt
                            elif FRESH_CASE == "--check-shade-eastgate822":
                                casting = action == 0
                            elif FRESH_CASE == "--check-shade-ne822":
                                casting = False
                            elif FRESH_CASE == "--check-shade-lure822":
                                casting = action in (18, 5, 4)
                            elif sword or FRESH_CASE in ("--check-shade-cancel822", "--check-shade-use822", "--check-shade-north822", "--check-shade-south822", "--check-shade-drink822", "--check-shade-approach822"):
                                casting = False
                            elif FRESH_CASE == "--check-shade-east822":
                                casting = action == 21
                            elif FRESH_CASE == "--check-shade-phase767":
                                casting = True
                            elif FRESH_CASE == "--check-shade-marker767":
                                casting = False
                            elif FRESH_CASE == "--check-shade-cross767":
                                casting = action == 0 or len(turns) == 9
                            elif FRESH_CASE in ("--check-shade-fiend767", "--check-shade-white692", "--check-shade-gas692"):
                                casting = action in (0, 4, 21) or action == 3 and isinstance(actions[len(turns)+1], tuple)
                            elif FRESH_CASE == "--check-shade-green602":
                                casting = action == 21 or len(turns) == 29 or action == 7 and isinstance(actions[len(turns)+1], tuple)
                            elif FRESH_CASE in ("--check-shade-south602", "--check-shade-walk542", "--check-shade-firebook542"):
                                casting = action in (0, 18, 21) or action == 7 and isinstance(actions[len(turns)+1], tuple)
                            elif FRESH_CASE == "--check-shade-withdraw542":
                                casting = action in (4, 0) or action == 7 and isinstance(actions[len(turns)+1], tuple)
                            elif FRESH_CASE in ("--check-shade-white542", "--check-shade-elemental482", "--check-shade-dust442", "--check-shade-gate442", "--check-shade-fire367", "--check-shade-escape367", "--check-shade-trained267"):
                                casting = action in (0, 21) or action == 7 and isinstance(actions[len(turns)+1], tuple)
                            elif FRESH_CASE in ("--check-shade-red267", "--check-shade-bolt-rank4-27", "--check-shade-wizard222"):
                                casting = action in (7, 21)
                            elif FRESH_CASE in BOLT_NINE:
                                casting = action in (0, 21) or action == 5 and len(turns) in (7, 29, 30, 31) or (action == 7 and isinstance(actions[len(turns)+1], tuple))
                            elif FRESH_CASE == "--check-shade-stairs-rank4-21":
                                casting = len(turns) < 3 or action == 0
                            elif FRESH_CASE == "--check-shade-shield-rank4-19":
                                casting = not turns
                            elif FRESH_CASE in STATUE_SEVEN:
                                casting = action == 0 or action == 5 and len(turns) == 6
                            if FRESH_CASE in ("--check-shade-stair27", "--check-shade-escape27"):
                                casting = action in (0, 21) or action == 5 and len(turns) == (6 if FRESH_CASE == "--check-shade-stair27" else 3)
                                if not turns:
                                    # Leave room for the two cached floors in the synthetic Win16 heap.
                                    namespace["next_global_segment"][0] = 0x6000
                                    namespace["next_global_offset"][0] = 0x1000
                            if casting:
                                entry = (18, 0xe4)
                            segment = segments[entry[0]]["address"]
                            cpu.mem_write(data_base + 0xf800, struct.pack("<3H", 0xfff0, data_selector, action))
                            for reg, value in (("CS", segment >> 4), ("DS", data_selector),
                                               ("SS", data_selector), ("BP", 0xfc00), ("SP", 0xf800)):
                                cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                            if FRESH_CASE in WEST_TWELVE or FRESH_CASE == "--check-shade-wolf11" or FRESH_CASE in WRAITH_MOVES and action in (1, 2, 4, 7):
                                # Bound native stalls separately from completed turns.
                                retries = []
                                def track_retry(cpu, address, size, user):
                                    sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                                    retries.append(bytes(cpu.mem_read(data_base + sp, 24)))
                                site = segments[15]["address"] + 0x3c69
                                cpu.hook_add(UC_HOOK_CODE, track_retry, begin=site, end=site)
                                cpu.emu_start(segment + entry[1], data_base + 0xfff0, count=500000)
                                assert cpu.reg_read(namespace["UC_X86_REG_CS"]) != data_selector
                                assert len(retries) >= 100
                                if FRESH_CASE == "--check-shade-wolf11":
                                    assert len(set(retries[-100:])) == 1
                                    assert struct.unpack_from("<HH", retries[-1], 8) == (37, 40)
                                else:
                                    origin = WEST_TWELVE[FRESH_CASE][-1] if FRESH_CASE in WEST_TWELVE else (27, 36) if action == 7 else (30, 52)
                                    assert all(struct.unpack_from("<HH", sample, 8) == origin
                                               for sample in retries[-100:])
                                print(json.dumps(dict(sha256=hashlib.sha256(stream).hexdigest(),
                                                      messages=[text for _, text in namespace["status_calls"]],
                                                      allocationRetries=len(retries), completed=False)))
                                raise SystemExit(0)
                            learning = FRESH_CASE == "--check-shade-dog5" and len(turns) == 13
                            if FRESH_CASE in TROLL_KILLS and action == 41:
                                learning = True
                            # The doorway uses action 5 for south, including the killing blow.
                            # Keep its spell choice separate from the spell-casting action codes.
                            choice_index = LEVEL_UP_SPELL
                            if FRESH_CASE == "--check-shade-door4":
                                learning = len(turns) == 23
                                choice_index = 5
                            if FRESH_CASE in BOLT_NINE:
                                learning = len(turns) == 40
                                choice_index = 7
                            if FRESH_CASE == "--check-shade-red267":
                                learning = len(turns) == len(actions) - 1
                                choice_index = 4
                            if FRESH_CASE in ("--check-shade-green602", "--check-shade-rank7-26"):
                                learning = len(turns) == len(actions) - 1
                                choice_index = 16 if FRESH_CASE == "--check-shade-rank7-26" else 3
                            if learning:
                                # Stop at the spell dialog, run the original learn routine and resume the kill.
                                dialog = segments[8]["address"] + 0x14aa
                                choice = cpu.hook_add(UC_HOOK_CODE, lambda uc, *_: uc.emu_stop(), begin=dialog, end=dialog)
                            cpu.emu_start(segment + entry[1], data_base + 0xfff0, count=30000000)
                            if learning:
                                cpu.hook_del(choice)
                                assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0x14aa
                                context = cpu.context_save()
                                cpu.mem_write(data_base + 0xf000, struct.pack("<3H", 0xfff0, data_selector, choice_index))
                                cpu.reg_write(namespace["UC_X86_REG_SP"], 0xf000)
                                cpu.reg_write(namespace["UC_X86_REG_CS"], segments[18]["address"] >> 4)
                                cpu.emu_start(segments[18]["address"], data_base + 0xfff0, count=3000000)
                                assert cpu.reg_read(namespace["UC_X86_REG_SP"]) == 0xf006
                                cpu.context_restore(context)
                                cpu.emu_start(segments[8]["address"] + 0x14e7, data_base + 0xfff0, count=30000000)
                            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                            assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                            after = bytes(cpu.mem_read(data_base, 65536))
                            if FRESH_CASE == "--check-shade-glyph13":
                                assert struct.unpack_from("<H", after, 0x4e06)[0] == (5 if len(turns) < 54 else 3)
                            if cold_scroll:
                                assert struct.unpack_from("<H", after, bag + 36)[0] == 0
                                assert struct.unpack_from("<H", after, 0x74e)[0] == (13 if action == 15 else 65535)
                                assert struct.unpack_from("<I", after, 0x23c)[0] == 100
                            if FRESH_CASE == "--check-shade-cross767" and len(turns) in (2, 11):
                                trap_cell = 0xcf2 + 3 * (40 * 64 + 41)
                                assert after[trap_cell:trap_cell+3] == bytes.fromhex("22132c" if len(turns) == 2 else "230200")
                            turns.append(dict(action=action, x=after[0x4e23], y=after[0x4e22], nativeLevel=struct.unpack_from("<H", after, 0x96)[0], sha256=hashlib.sha256(stream).hexdigest(),
                                clock=struct.unpack_from("<I", after, 0x3d0a)[0], health=struct.unpack_from("<h", after, 0x4e02)[0],
                                messages=[text for _, text in namespace["status_calls"]], rng=after[0x4fca:0x4fce].hex(),
                                map=hashlib.sha256(after[0xcf2:0x3cf2]).hexdigest()))
                            if FRESH_CASE in ("--check-shade-pursuit1362", "--check-shade-fiend1362", "--check-shade-gate1362", "--check-shade-pair1362", "--check-shade-spent1362"):
                                fiend = next(h for h in actors if cold_data[h+1] == 121 and cold_data[h+23] > 30)
                                turns[-1]["fiend"] = [after[fiend+23], after[fiend+22], struct.unpack_from("<H", after, fiend+2)[0]]
                            if bolt and action == 41:
                                turns[-1]["target"] = dict(x=x, y=y)
                                if FRESH_CASE == "--check-shade-fiend767":
                                    fiend = next(h for h in actors if cold_data[h+1] == 121 and cold_data[h+22:h+24] == bytes([32, 55]))
                                    turns[-1]["fiend"] = [after[fiend+23], after[fiend+22], struct.unpack_from("<H", after, fiend+2)[0]]
                            if FRESH_CASE in ("--check-shade-gate1362", "--check-shade-pair1362") and "The Abyss Fiend opens a gate!" in turns[-1]["messages"]:
                                roster_after = heap[struct.unpack_from("<H", after, 0x4fd2)[0]][0]
                                expected = [(121, 104, 44)] if FRESH_CASE == "--check-shade-gate1362" else [(118, 67, 44), (118, 72, 45)]
                                assert struct.unpack_from("<H", after, roster_after)[0] == count + len(expected)
                                handles = struct.unpack_from(f"<{len(expected)}H", after, roster_after + 4 + count * 2)
                                summons = [heap[h][0] for h in handles]
                                assert [(after[a+1], after[a+2], after[a+23]) for a in summons] == expected
                                assert all(after[a+22] == 3 and after[a+30:a+32] == bytes([1, 0]) for a in summons)
                                turns[-1]["summons"] = [after[a:a+32].hex() for a in summons]
                            if FRESH_CASE in TROLL_KILLS and action == 41:
                                turns[-1]["experience"] = struct.unpack_from("<I", after, 0x4e0c)[0]
                            elif FRESH_CASE in TROLL_SCROLL:
                                def dereference(offset):
                                    handle = struct.unpack_from("<H", after, offset)[0]
                                    return struct.unpack_from("<H", after, handle)[0]
                                troll = dereference(dereference(0x4fd2) + 4 + 15 * 2)
                                assert after[troll:troll+2] == bytes([2, 20])
                                turns[-1]["troll"] = after[troll:troll+28].hex()
                            if cold_scroll and action == 41 and struct.unpack_from("<h", after, 0x4e02)[0] <= 0:
                                assert after[0x4fce] == 4
                                turns[-1]["deathReason"] = after[0x4e94:0x4ee4].split(bytes(1))[0].decode("latin1")
                            if FRESH_CASE == "--check-shade-vampire23" and len(turns) == len(actions):
                                assert after[0x4fce] == 1 and not after[0x4e94]
                            if FRESH_CASE in ("--check-shade-gate442", "--check-shade-lure822"):
                                introduction = 3 if FRESH_CASE == "--check-shade-lure822" else 41
                                pages = [c["arguments"][2] for c in namespace["story_page_calls"] if c["name"] == "FINDRESOURCE"]
                                assert pages == ([23] if len(turns) >= introduction else [])
                                if len(turns) == introduction:
                                    turns[-1]["storyPage"] = 23
                            if FRESH_CASE == "--check-shade-throne27" and len(turns) == len(actions):
                                assert [c["arguments"][2] for c in namespace["story_page_calls"] if c["name"] == "FINDRESOURCE"] == [23]
                                turns[-1]["storyPage"] = 23
                            if learning:
                                turns[-1]["learn"] = choice_index
                                if FRESH_CASE in BOLT_NINE:
                                    assert after[0x55c + 7 * 12] == 2
                                if FRESH_CASE == "--check-shade-door4":
                                    assert struct.unpack_from("<HI", after, 0x4e0a) == (3, 50)
                                    assert "You learn the spell of Shield" in turns[-1]["messages"]
                            if casting:
                                turns[-1]["spell"] = action
                            if FRESH_CASE in ("--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES):
                                turns[-1]["experience"] = struct.unpack_from("<I", after, 0x4e0c)[0]
                            if casting or FRESH_CASE in ("--check-shade-trained20", "--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES):
                                turns[-1]["mana"] = struct.unpack_from("<H", after, 0x4e06)[0]
                            if FRESH_CASE in ("--check-shade-east16", "--check-shade-door4", "--check-shade-goblin4", "--check-shade-return5", *RANK_THREE_ROUTES):
                                turns[-1]["attributes"] = after[0x4dee:0x4df6].hex()
                                turns[-1]["maximumHealth"] = struct.unpack_from("<H", after, 0x4e04)[0]
                            if use_staff:
                                assert after[consumable+14] == (28 if sword else 32)
                                assert bool(after[target+9] & 1) == (FRESH_CASE != "--check-shade-cancel822")
                                turns[-1]["staff"] = after[consumable:consumable+32].hex()
                            if summon_staff:
                                assert after[0x3d91] & 8
                                assert struct.unpack_from("<H", after, bag + 36)[0] == 1
                                assert struct.unpack_from("<H", after, consumable + 14)[0] == max(0, charges - 4 * len(turns))
                                turns[-1].update(mana=struct.unpack_from("<h", after, 0x4e06)[0],
                                                 staff=after[consumable:consumable+32].hex())
                        if FRESH_CASE in RESISTANCE_THIRTEEN or FRESH_CASE in RESISTANCE_FIFTEEN:
                            casts = [i for i in actions if i in (21, 22)]
                            assert struct.unpack_from("<HH", after, 0x4e06) == ((3 if level == 15 else 5) + 2*len(casts), 5)
                            assert struct.unpack_from("<HHh", after, 0x4f1e) == (11, casts[0] + 17, -1)
                            if len(casts) == 2:
                                queue = heap[struct.unpack_from("<H", after, 0x4dec)[0]][0]
                                assert struct.unpack_from("<HHHHh", after, queue) == (1, 1, 0, casts[1] + 17, -1)
                                assert struct.unpack_from("<HH", after, 0x4a24) == (casts.count(21), casts.count(22))
                        if create_scroll:
                            kinds = (1, 8) if FRESH_CASE == "--check-shade-safe13" else (5, 6)
                            if level == 15:
                                kinds = (17, 4)
                            if level == 22:
                                kinds = (9, 18)
                            placements = enumerate(kinds, {15: 29, 22: 44}.get(level, 42))
                            if FRESH_CASE == "--check-shade-scroll22":
                                placements = [(46, 11), (35, 10)]
                            for index, kind in placements:
                                obj = heap[struct.unpack_from("<H", after, 0x4a66 + index*2)[0]][0]
                                assert after[obj+4] == kind
                        result = turns[-1].copy()
                        if drink:
                            assert struct.unpack_from("<H", after, bag + 36)[0] == 0
                        if read_book:
                            assert struct.unpack_from("<H", after, bag + 36)[0] == 0
                            assert struct.unpack_from("<5h", after, 0x73a) == (0, 5, 7, 4, 18)
                            result["learnedSpell"] = after[0x630:0x63c].hex()
                        if FRESH_CASE in SHADE_TURNS:
                            result["turns"] = turns
                        print(json.dumps(result))
                        raise SystemExit(0)
                    if FRESH_CASE == "--check-eight-helm":
                        assert sorted((cold_data[a+1], cold_data[a+23], cold_data[a+22]) for a in actors) == [
                            (3, 27, 12), (14, 56, 7), (96, 55, 3), (97, 8, 26), (97, 54, 3),
                            (98, 52, 5), (98, 53, 7), (129, 29, 5)]
                        assert hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest() == (
                            "b6400fa69c3d32f8f3bd4cf22c4e2b12e136f02ea50a235d73417f512d247025")
                        print(json.dumps({"nativeLevel": level, "sha256": hashlib.sha256(stream).hexdigest()}))
                        raise SystemExit(0)
                    if level == 27 and not DEEP_ACTIONS:
                        assert cold_data[0x4d58:0x4d5f].hex() == "00010000000108"
                        assert cold_data[0x4df5] == 45 and cold_data[0x4dfd] == 0
                        assert hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest() == "e6c870711e094924a7f364bdee8e2fcfc6b36ced901b0a35867a627dbdb15c65"
                        for actor, species, pos, deadline in zip(actors[-2:], (25, 52), ((11, 49), (34, 39)), (36074, 36069)):
                            assert cold_data[actor+1] == species and cold_data[actor+22:actor+24] == bytes(pos)
                            assert struct.unpack_from("<I", cold_data, actor + 14)[0] == deadline
                            assert pointer_at(actor + 8)
                        print(json.dumps({"nativeLevel": level, "sha256": hashlib.sha256(stream).hexdigest()}))
                        raise SystemExit(0)
                    if level == 21:
                        # Template 9 places a single kind-19 item at offset (5, 5).
                        obj = pointer_at(0x4a66 + 2 * cold_data[0xcf4 + (64*9+40)*3])
                        pile = pointer_at(obj + 2)
                        assert struct.unpack_from("<H", cold_data, pile + 36)[0] == 1
                        item = pointer_at(pile + 43)
                        assert cold_data[item:item+12].hex() == "130000000000000024002200"
                    if FRESH_CASE == "--check-twenty-staff":
                        bag = pointer_at(pointer_at(0x4ef0) + 43 + 13 * 5)
                        assert struct.unpack_from("<H", cold_data, bag + 36)[0] == 1
                        staff = pointer_at(bag + 43)
                        assert cold_data[staff:staff+22].hex() == "0401e81c000000006402220000002000000000000000"
                        assert cold_data[0xcf4 + (64 * row + column) * 3] == 0
                    if level == 18:
                        assert cold_data[0x40c:0x40e] == bytes(2)
                        for x, y, species in ((35, 5, 23), (35, 7, 132), (35, 4, 15)):
                            obj = pointer_at(0x4a66 + 2 * cold_data[0xcf4 + (64*y+x)*3])
                            assert cold_data[pointer_at(obj)+1] == species
                            if species == 15:
                                pile = pointer_at(obj + 2)
                                assert struct.unpack_from("<H", cold_data, pile + 36)[0] == 1
                                item = pointer_at(pile + 43)
                                assert cold_data[item:item+8].hex() == "0401e81c00000000"
                    if FRESH_CASE in SAVED_RESISTANCE:
                        casts = SAVED_RESISTANCE[FRESH_CASE]
                        assert struct.unpack_from("<HHh", cold_data, 0x4f1e) == (11, casts[0] + 17, -1)
                        assert struct.unpack_from("<HHHHh", cold_data, pointer_at(0x4dec)) == (1, 1, 0, casts[1] + 17, -1)
                        assert struct.unpack_from("<HH", cold_data, 0x4a24) == (casts.count(21), casts.count(22))
                    if FRESH_CASE in SAVED_RESISTANCE or FRESH_CASE in ("--check-shade-scroll13", "--check-shade-live13", "--check-shade-secret13", "--check-shade-stairs13", "--check-shade-landing14", "--check-shade-live14", "--check-shade-corridor14", "--check-shade-south14", "--check-shade-stairs14", "--check-shade-live15", "--check-shade-fall15", "--check-shade-blue18", "--check-shade-fall20", "--check-shade-ice22", "--check-shade-acid22", "--check-shade-slow22", "--check-shade-door22", "--check-shade-search22", "--check-shade-west22", "--check-shade-fall22", "--check-shade-resist23", "--check-shade-stairs23", "--check-shade-safe23", "--check-shade-search23", "--check-shade-south23", "--check-shade-resist24", "--check-shade-north24", "--check-shade-east24", "--check-shade-stairs25", "--check-shade-east26", "--check-shade-stairs26", "--check-shade-door27", "--check-shade-east27", "--check-shade-west27", "--check-shade-devil26", "--check-shade-search24", "--check-shade-up24", "--check-shade-south24", "--check-shade-bump22", "--check-shade-rocks22", "--check-shade-stairs18", "--check-shade-detour18", "--check-shade-create15", "--check-shade-create22", "--check-shade-scroll22", *RESISTANCE_FIFTEEN, "--check-shade-west14", "--check-shade-room14", "--check-shade-door14", "--check-shade-east14", "--check-shade-search14", "--check-shade-north15", "--check-shade-east15"):
                        bag = pointer_at(pointer_at(0x4ef0) + 108)
                        assert struct.unpack_from("<H", cold_data, bag + 36)[0] == 1
                        scroll = pointer_at(bag + 43)
                        assert cold_data[scroll:scroll+12].hex() == "020d00000000000054021100"
                    elif FRESH_CASE == "--check-shade-spent13":
                        bag = pointer_at(pointer_at(0x4ef0) + 108)
                        assert struct.unpack_from("<H", cold_data, bag + 36)[0] == 0
                        north = pointer_at(0x4a66 + 42*2)
                        south = pointer_at(0x4a66 + 43*2)
                        assert cold_data[pointer_at(north)+1] == 99
                        assert cold_data[north+2:north+8] == bytes.fromhex("000001000000")
                        assert cold_data[south:south+8] == bytes.fromhex("0000000008000000")
                    elif level == 13:
                        obj = pointer_at(0x4a66 + 2 * cold_data[0xcf4 + (64 * row + column) * 3])
                        assert cold_data[pointer_at(obj) + 1] == 100
                    for cached in range(12, level) if 13 <= level <= 27 else ():
                        handle = struct.unpack_from("<H", cold_data, 0x3d9c + cached * 36)[0]
                        block = namespace["global_blocks"][handle]
                        table = struct.unpack_from("<I", stream, 28)[0]
                        start, end = struct.unpack_from("<II", stream, table + cached * 4)
                        assert bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])) == stream[start:end]
                    if FRESH_CASE in ("--check-fourteen-creeper", "--check-fourteen-glyph", "--check-seventeen-entry", "--check-eighteen-entry", "--check-nineteen-entry", "--check-twenty-entry", "--check-twenty-one-entry", "--check-twenty-two-entry", "--check-twenty-seven-entry", "--check-twenty-six-entry", "--check-twenty-five-entry", "--check-twenty-three-entry", "--check-twenty-four-entry"):
                        # Compare turns only after checking the unmodified native load above.
                        assert cold_data[0x4fca:0x4fce] == cold_baseline[0x4fca:0x4fce]
                        offset = struct.unpack_from("<H", stream, 12)[0]
                        if level == 26 and not alternate_stair:
                            assert stream[offset+52:offset+64] == bytes(4) + b"C2R1" + bytes.fromhex("4323b0aa")
                            assert [cold_data[a+1] for a in actors] == [121, 40, 127, 45, 127, 52, 24, 115, 119, 15, 119]
                            obj = pointer_at(0x4a66 + 2 * cold_data[0xcf4 + (64*8+39)*3])
                            pile = pointer_at(obj + 2)
                            assert struct.unpack_from("<H", cold_data, pile + 36)[0] == 1
                            item = pointer_at(pile + 43)
                            assert cold_data[item:item+12].hex() == "061130750000000083023300"
                            actions = DEEP_ACTIONS
                        elif level == 25:
                            assert stream[offset+52:offset+64] == bytes(4) + b"C2R1" + bytes.fromhex("c2181a8a")
                            assert [cold_data[a+1] for a in actors] == [111, 127, 45, 119, 44, 119]
                            actions = DEEP_ACTIONS
                        elif level == 20:
                            # This roster already follows the original loader's map-object order.
                            assert stream[offset+52:offset+64] == bytes(4) + b"C2R1" + bytes.fromhex("590f3606")
                            assert [cold_data[a+1] for a in actors] == [133] + [24]*6 + [113, 111, 46, 82, 51, 119, 43, 119, 120, 37, 35]
                            actions = DEEP_ACTIONS
                        elif level == 27:
                            assert stream[offset+52:offset+64] == bytes(4) + b"C2R1" + bytes.fromhex("2a6d8a72")
                            assert [cold_data[a+1] for a in actors] == [131] + [21]*4 + [111]*4 + [121]*2 + [114, 39, 5]
                            assert cold_data[0x3da2+27*36:0x3da2+27*36+16] == bytes.fromhex("362e1a02262a1a030000000000000000")
                            assert hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest() == "646509b7318f0271e1ad3549f5796f5f0a554c5c0f0efeb164f67efb9563997d"
                            inventory = pointer_at(actors[0]+8)
                            assert struct.unpack_from("<H", cold_data, inventory+36)[0] == 1
                            item = pointer_at(inventory+43)
                            throne_item = bytes.fromhex("090840420f00000083025500380c00001900000000005d0c0000010000000000"
                                                        "230c0000010000000000240c0000010000000000250c0000010000000000")
                            assert cold_data[item:item+62] == throne_item
                            actions = DEEP_ACTIONS
                        elif level in (17, 18, 19, 21, 22, 23, 24, 26):
                            if level == 26:
                                assert [cold_data[a+1] for a in actors] == [121, 39, 40, 119, 127, 45, 44, 119, 75, 48, 5]
                            # The original rebuilds its roster in map order and ignores both extensions.
                            assert stream[offset+52:offset+64] == b"C2O1C2R1" + bytes.fromhex(
                                {17: "bf267527", 18: "f769a8f3", 19: "4cb51d76", 21: "b18e8561", 22: "b18e8561",
                                 23: "18dc9400", 24: "ad915147" if giant_route else "c79ab88a" if throne_route else "46cf6ac7" if alternate_stair else "0f8954ec", 26: "1a286e0b"}[level])
                            order = stream[offset+76:offset+77+count]
                            handles = {}
                            for i, actor in enumerate(actors):
                                y, x = cold_data[actor + 22:actor + 24]
                                handles[cold_data[0xcf4 + (64*y+x)*3]] = cold_data[roster+4+i*2:roster+6+i*2]
                            assert order[0] == count and set(order[1:]) == set(handles)
                            cpu.mem_write(data_base + roster + 4, b"".join(handles[n] for n in order[1:]))
                            actions = (1, 1) if level == 17 else DEEP_ACTIONS
                            if level == 18 and actions == (5, 5):
                                namespace["story_page_mode"] = True
                                namespace["story_page_data"][14] = namespace["source"][0xec520:0xec700]
                            if ENCOUNTER:
                                berserker = ENCOUNTER == "--check-seventeen-berserker"
                                actions = map(int, "2233333334443333333322222287777778111888" if berserker else "2233333334443333333322222287777778187887")
                        else:
                            assert stream[offset+56:offset+64] == b"C2R1" + bytes.fromhex("6e129dce")
                            creeper = FRESH_CASE == "--check-fourteen-creeper"
                            actions = (1, 1, 1) if creeper else (5,)
                        cpu.mem_write(data_base + 0x4fca, stream[offset+60:offset+64])
                        crosses_year = level == 27 and actions[0] == 8
                        if crosses_year:
                            cpu.hook_add(UC_HOOK_CODE, trace_cold_rng_call)
                            before = len(cold_rng_calls)
                        generators = hashlib.sha256()
                        for step_number, action in enumerate(actions, 1):
                            if level == 27 and actions == THRONE_SURVIVAL and not direct_attack and step_number == len(actions) - 1:
                                # Controlled combat fixture only. Match the managed copy just before the cast.
                                assert cpu.mem_read(data_base + 0x4e02, 4) == struct.pack("<hh", 7, 10)
                                cpu.mem_write(data_base + 0x4e02, struct.pack("<hh", 60, 60))
                            if level == 27 and (actions == THRONE_ESCAPE or direct_attack) and step_number == len(actions) - 1:
                                assert cpu.mem_read(data_base + actors[0] + 2, 4) == struct.pack("<HH", 250, 250)
                                if gate_attack:
                                    assert cpu.mem_read(data_base + actors[0] + 10, 1) == bytes([6])
                                    cpu.mem_write(data_base + actors[0] + 10, bytes([0x86]))
                                    cpu.mem_write(data_base + 0x4e02, struct.pack("<HH", 60, 60))
                                else:
                                    cpu.mem_write(data_base + actors[0] + 2, struct.pack("<H", 10))
                                if direct_attack:
                                    namespace["story_page_mode"] = True
                                    namespace["story_page_data"][23] = namespace["source"][0xed1b0:0xed4c0]
                                    if direct_attack in ("hit", "defeat"):
                                        cpu.mem_write(data_base + 0x4e16, struct.pack("<H", 100))
                                    if direct_attack == "defeat":
                                        # Isolate the death handler from the spell-choice dialog.
                                        cpu.mem_write(data_base + 0x4e0a, struct.pack("<H", 29))
                                        cpu.mem_write(data_base + 0x4e18, struct.pack("<H", 12))
                                        namespace["story_page_data"][24] = namespace["source"][0xed4c0:0xed700]
                            # Search goes through the command dispatcher. The movement entry treats 42 as a wait.
                            segment = segments[4 if action == 42 else 5]["address"]
                            cpu.mem_write(data_base + 0xf800, struct.pack("<3H", 0xfff0, data_selector, action))
                            for reg, value in (("CS", segment >> 4), ("DS", data_selector),
                                               ("SS", data_selector), ("BP", 0xfc00), ("SP", 0xf800)):
                                cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                            cpu.emu_start(segment + (0x4a4 if action == 42 else 0), data_base + 0xfff0,
                                          count=30000000 if action == 42 else 3000000)
                            generators.update(cpu.mem_read(data_base + 0x4fca, 4))
                            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                            assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                            if level == 27 and actions == THRONE_SURVIVAL and not direct_attack and step_number == len(actions) - 1:
                                alive = bytes(cpu.mem_read(data_base, 65536))
                                assert alive[0x4fce] == 1 and struct.unpack_from("<h", alive, 0x4e02)[0] == 33
                                assert struct.unpack_from("<I", alive, 0x3d0a)[0] == 38388
                                assert alive[0x4fca:0x4fce].hex() == "990ff172"
                                assert hashlib.sha256(alive[0xcf2:0x3cf2]).hexdigest() == "090e2a345a99bd190f732a83fc9fadfac3ef533ebefa156a075f1d9f892b8854"
                            if gate_attack and step_number == len(actions) - 1:
                                gated = bytes(cpu.mem_read(data_base, 65536))
                                assert struct.unpack_from("<h", gated, 0x4e02)[0] == 45
                                assert gated[0x4fca:0x4fce].hex() == "6d561b73"
                                assert hashlib.sha256(gated[0xcf2:0x3cf2]).hexdigest() == "2e458f8cc974b87d8214522990049c15ab551b786d9238d7a437b8a0560c555a"
                                assert struct.unpack_from("<HH", gated, actors[0]+30) == (3, 1)
                                roster_after = heap[struct.unpack_from("<H", gated, 0x4fd2)[0]][0]
                                assert struct.unpack_from("<H", gated, roster_after)[0] == 19
                                summons = [heap[h][0] for h in struct.unpack_from("<3H", gated, roster_after+4+16*2)]
                                assert [(gated[a+1], gated[a+2], gated[a+22], gated[a+23]) for a in summons] == [
                                    (118, 67, 6, 36), (118, 71, 7, 36), (121, 108, 8, 36)]
                            if level == 27 and actions == THRONE_INSIDE and step_number == len(actions) - 1:
                                room = bytes(cpu.mem_read(data_base, 65536))
                                assert struct.unpack_from("<I", room, 0x3d0a)[0] == 38055
                                assert room[0x4fca:0x4fce].hex() == "8261955f"
                                assert room[actors[9]+22:actors[9]+26] == bytes((9, 35, 10, 35))
                                assert hashlib.sha256(room[0xcf2:0x3cf2]).hexdigest() == "4f44b77623dadc2c1529b3f66adf3818b7ae7d356a66c4c1ba57099c3855d17e"
                            if level == 27 and step_number == 27 and action == 1:
                                doorway = bytes(cpu.mem_read(data_base, 65536))
                                assert struct.unpack_from("<I", doorway, 0x3d0a)[0] == 36538
                                assert doorway[0x4fca:0x4fce].hex() == "561d25e6"
                                assert doorway[actors[10]+22:actors[10]+26] == bytes((10, 35, 11, 35))
                                assert hashlib.sha256(doorway[0xcf2:0x3cf2]).hexdigest() == "d9ab74ab2ab254fb3f9ad082293461647ae497fb5c81a0c300c9f5e428d70954"
                        end = bytes(cpu.mem_read(data_base, 65536))
                        if level == 26 and alternate_stair or level == 25 and 42 in actions:
                            # Segment 8:07e3 only caches and clears the departing floor in play mode.
                            # Run the original dispatcher for generation and cached stairs.
                            install_clock(0x0e17, 0x1100)
                            cpu.hook_add(UC_HOOK_CODE, trace_cold_rng_call)
                            # Leave the loaded caches intact. New allocations need a free 64 KiB
                            # selector because the last selector of the import arena is nearly full.
                            namespace["next_global_segment"][0] = 0x6000
                            namespace["next_global_offset"][0] = 0x1000
                            assert end[0x4fce] == 1

                            def stair(action, source_level, tick, health):
                                segment = segments[4]["address"]
                                cpu.mem_write(data_base+0xf800, struct.pack("<3H", 0xfff0, data_selector, action))
                                for reg, value in (("CS", segment >> 4), ("DS", data_selector),
                                                   ("SS", data_selector), ("BP", 0xfc00), ("SP", 0xf800)):
                                    cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                                cpu.emu_start(segment+0x4a4, data_base+0xfff0, count=30000000)
                                assert cpu.reg_read(regs.UC_X86_REG_CS) == data_selector
                                assert cpu.reg_read(regs.UC_X86_REG_IP) == 0xfff0
                                result_data = bytes(cpu.mem_read(data_base, 65536))
                                cache = struct.unpack_from("<H", result_data, 0x3d9c+36*source_level)[0]
                                assert cache in namespace["global_blocks"]
                                assert struct.unpack_from("<I", result_data, 0x3d0a)[0] == tick
                                assert struct.unpack_from("<h", result_data, 0x4e02)[0] == health
                                assert result_data[0x4fce] == 1
                                return result_data

                        if ENCOUNTER:
                            assert end[0x4fce] == 4 and end[0x4e22:0x4e24] == bytes([5, 41] if berserker else [7, 39])
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == (-10 if berserker else -5)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 22851
                            assert end[0x4fca:0x4fce].hex() == ("c59157f3" if berserker else "aeb47582")
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == (
                                b"Killed by a Berserker" if berserker else b"Killed by a Bear-Man")
                            assert namespace["status_calls"] == [[1,
                                "The Berserker attacks you 2 times and hits you 1 time!" if berserker else "The Bear-Man hits you!"]]
                        elif crosses_year and direct_attack == "defeat":
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((11, 35))
                            assert end[0x4e4b:0x4e4d] == bytes((1, 1))
                            assert [c["arguments"][2] for c in namespace["story_page_calls"] if c["name"] == "FINDRESOURCE"] == [24]
                            assert struct.unpack_from("<II", end, 0x4e0c) == (344, 344)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 38463
                            assert end[0x4fca:0x4fce].hex() == "d36e59e7"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "8cfa27b10807ae6ce45031d174c1e8757a7d4a4529e7de0df58fe4d35831ce04"
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"], [0, "You hit Surtur!"]]
                        elif crosses_year and direct_attack:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((11, 35))
                            assert end[0x4e4b] == 1 and end[actors[0]+10] == 0x87
                            assert [c["arguments"][2] for c in namespace["story_page_calls"] if c["name"] == "FINDRESOURCE"] == [23]
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 8
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 38463
                            assert end[actors[0]+21:actors[0]+26] == bytes((5, 38, 2, 11, 35))
                            assert end[0x4fca:0x4fce].hex() == "f875113c"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "079ea22d1794167b4a2a88e857a87d0fd4c4362b23ab2cbb91076ac4d0bac428"
                            hit = direct_attack == "hit"
                            assert struct.unpack_from("<H", end, actors[0]+2)[0] == (12 if hit else 14)
                            text = "You hit Surtur!" if hit else "Surtur evades your clumsy blow!"
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"], [0, text], [1, "Surtur Vanishes!"]]
                        elif crosses_year and gate_attack:
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 46
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 38425
                            assert end[0x4fca:0x4fce].hex() == "a8a319c4"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "da3b5b1f78ff2cbeb83235847399719db16de4014c260b25b2533f14128a37dd"
                            assert [tuple(end[a+22:a+24]) for a in summons] == [(7, 37), (8, 35), (9, 36)]
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"], [1, "Surtur opens a gate!"],
                                [1, "Surtur opens a gate!"], [1, "Surtur calls lightning down on you!"]]
                        elif crosses_year and actions == THRONE_ESCAPE:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((12, 35))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 8
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 38425
                            assert end[actors[0]+2:actors[0]+6] == struct.pack("<HH", 14, 250)
                            assert struct.unpack_from("<I", end, actors[0]+14)[0] == 38446
                            assert end[actors[0]+21:actors[0]+26] == bytes((5, 46, 8, 11, 35))
                            assert end[0x4fca:0x4fce].hex() == "7d176198"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "e76e14cd3897060329874013667c435d645292a1ac026133085ba24ae8b926c8"
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"], [1, "Surtur Vanishes!"]]
                        elif crosses_year and actions == THRONE_SURVIVAL:
                            assert end[0x4fce] == 4 and end[0x4e22:0x4e24] == bytes((11, 35))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == -6
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 38463
                            assert end[0x4fca:0x4fce].hex() == "e24d2b4d"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "035ca6066b2be364412a1b643da647ecb861ee48d6de10140dc73c1f4dcfffa2"
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"], [1, "Surtur calls lightning down on you!"],
                                [0, "You miss the Abyss Fiend by a league!"], [1, "Surtur burns you!"]] + [[1, "The Abyss Fiend hits you!"]] * 2
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by an Abyss Fiend"
                        elif crosses_year and actions == THRONE_PURSUIT:
                            assert end[0x4fce] == 4 and end[0x4e22:0x4e24] == bytes((11, 35))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == -4
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 42310
                            assert end[actors[13]+21:actors[13]+26] == bytes((0, 12, 35, 255, 35))
                            assert end[0x4fca:0x4fce].hex() == "2b6868fe"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "a9e329d4e77026cda41445c7e53c071ae4ad755877c66ae5eddf9fcff1daa0bc"
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"]] + [[1, "The Necromancer hits you!"]] * 3
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by a Necromancer"
                        elif crosses_year and actions == THRONE_INSIDE:
                            assert end[0x4fce] == 4 and end[0x4e22:0x4e24] == bytes((10, 35))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == -10
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 38130
                            assert end[0x4fca:0x4fce].hex() == "1a286e0b"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "af729b0d877c38d3c1c3aa5e862b8d43cf0505344674aafa16d46f599dca06d4"
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"],
                                [0, "The Abyss Fiend blocks your swing!"], [1, "Surtur hits you!"]]
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by The Demon Lord Surtur"
                        elif crosses_year and len(actions) > 28:
                            tick, hp, rng, text, digest = {
                                77: (38388, -20, "178c3721", "Surtur calls lightning down on you!",
                                     "002c5800284ceb63a753c3a166a37f8bd614165847694921c4a8bdf2467e2d1f"),
                                83: (38610, -20, "44793a0c", "Surtur summons a whirlwind around you!",
                                     "72c8b3708061ada5b8cee78cbe7699959cf0e5a82fd185a782a2b14fb484834e"),
                                137: (40608, -15, "720a761a", "Surtur burns you!",
                                      "36d5519ec6feae8d2f0bb16d61f1d0286fecc3cbc9f3f1084ecdcbf8f7e8283c")
                            }[len(actions)]
                            assert end[0x4fce] == 4 and end[0x4e22:0x4e24] == bytes((11, 35))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == hp
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == tick
                            assert end[0x4fca:0x4fce].hex() == rng
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == digest
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"], [1, text]]
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by The Demon Lord Surtur"
                        elif crosses_year and len(actions) == 28 and actions[-1] == 42:
                            assert end[0x4fce] == 4 and end[0x4e22:0x4e24] == bytes((11, 35))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == -10
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 36588
                            assert end[0x4fca:0x4fce].hex() == "178c3721"
                            assert end[0xcf2:0x3cf2] == doorway[0xcf2:0x3cf2]
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"], [1, "The Abyss Fiend hits you!"],
                                [1, "The Abyss Fiend hits you!"], [0, "You are interrupted!"]]
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by an Abyss Fiend"
                        elif crosses_year and len(actions) == 28:
                            attack = actions[-1] == 1
                            assert end[0x4fce] == (4 if attack else 1)
                            assert end[0x4e22:0x4e24] == bytes((11 if attack else 12, 35))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == (-12 if attack else 4)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (36613 if attack else 36575)
                            assert end[0x4fca:0x4fce].hex() == ("7d176198" if attack else "dfdb8b4b")
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == (
                                "d95f29ec436e547fd4a62f20245714ddfde3d9f2dfa3f43a224c68a371f7f25d" if attack else
                                "e0581cb49e1759f71b8fe5384387a140b0e9d4e58dff8fd00f3640e0f9e680fe")
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"]] + (
                                [[0, "You missed the Abyss Fiend!"], [1, "The Abyss Fiend hits you!"],
                                 [1, "The Abyss Fiend hits you!"]] if attack else [])
                            if attack:
                                assert end[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by an Abyss Fiend"
                        elif crosses_year and actions[-1] == 42:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((25, 38))
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 36882
                            assert end[0x4d58:0x4d5f].hex() == "00010001050301"
                            assert end[0x4df5] == 45 and end[0x4dfd] == 0 and end[0x4e02] == 5
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"]]
                            assert len(cold_rng_calls) - before == 59
                            assert end[0x4fca:0x4fce].hex() == "319fe685"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "355597b2209d36c4fb6ba58e37d617ff890084a287fcedf211833a56180e2550"
                        elif crosses_year:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((24, 38))
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 36019
                            assert end[0x4d58:0x4d5f].hex() == "00010000000108"
                            assert end[0x4df5] == 45 and end[0x4dfd] == 0 and end[0x4e02] == 4
                            assert namespace["status_calls"] == [[0, "You feel nimbler!"]]
                            assert len(cold_rng_calls) - before == 63
                            assert end[0x4fca:0x4fce].hex() == "8d94f81d"
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == "e6c870711e094924a7f364bdee8e2fcfc6b36ced901b0a35867a627dbdb15c65"
                        elif level == 27:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((42, 38) if actions[0] == 6 else (34, 46))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 3
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 35649
                            assert end[0x4fca:0x4fce].hex() == "2a6d8a72"
                            assert not namespace["status_calls"]
                        elif level == 26 and alternate_stair:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((10, 6))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 3
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 35464
                            assert end[0x4fca:0x4fce].hex() == "590f3606"
                            assert end[0xcf2 + (64*11+10)*3] == 42
                            assert namespace["status_calls"] == [[1, "You see a door smashed open!"]]
                            before = len(cold_rng_calls)
                            generated = stair(10, 26, 35501, 3)
                            assert len(cold_rng_calls) - before == 633
                            assert generated[0x96:0x98] == bytes((27, 0))
                            assert generated[0x4e22:0x4e24] == bytes((38, 42))
                            assert generated[0x4fca:0x4fce].hex() == "2a6d8a72"
                            assert hashlib.sha256(generated[0xcf2:0x3cf2]).hexdigest() == "646509b7318f0271e1ad3549f5796f5f0a554c5c0f0efeb164f67efb9563997d"
                            def generated_pointer(offset):
                                return heap[struct.unpack_from("<H", generated, offset)[0]][0]
                            boss = generated_pointer(generated_pointer(0x4fd2)+4)
                            assert generated[boss+1] == 131
                            treasure = generated_pointer(generated_pointer(boss+8)+43)
                            assert generated[treasure:treasure+62] == bytes.fromhex(
                                "090840420f00000083025500380c00001900000000005d0c0000010000000000"
                                "230c0000010000000000240c0000010000000000250c0000010000000000")
                            returned = stair(9, 27, 35538, 3)
                            assert returned[0x96:0x98] == bytes((26, 0))
                            assert returned[0x4e22:0x4e24] == bytes((10, 6))
                            assert hashlib.sha256(returned[0xcf2:0x3cf2]).hexdigest() == "7009e7211cd7754720f96ae6e8ae6bbb9cbf7c5fa6083864752c349e0405549e"
                            revisited = stair(10, 26, 35575, 3)
                            assert revisited[0x96:0x98] == bytes((27, 0))
                            assert revisited[0x4e22:0x4e24] == bytes((38, 42))
                            assert hashlib.sha256(revisited[0xcf2:0x3cf2]).hexdigest() == "211502610f260f5aa10dd108b95fd2f796305811ebb189f94ec33c8d376c6f60"
                            assert namespace["status_calls"] == [[1, "You see a door smashed open!"]]
                        elif level == 26:
                            west = actions[0] == 6
                            assert hashlib.sha256(end[0xcf2:0x3cf2]).hexdigest() == (
                                "88c9c2e5b34e0d946d747a16683c2c92af1385831c8c990eca69e87efb9fc6c4" if west else
                                "5c1f1288d15290d4afe3678a8c26cd710949a6d7ce8fc965a5d6bb5fd98ba80d")
                            assert end[0x4fce] == (1 if west else 4)
                            assert end[0x4e22:0x4e24] == bytes((8, 35) if west else (6, 39))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == (5 if west else -7)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (31516 if west else 31517)
                            assert end[0x4fca:0x4fce].hex() == ("554511fb" if west else "f1366e6f")
                            assert namespace["status_calls"] == ([] if west else [
                                [0, "You missed the Abyss Fiend!"], [1, "The Abyss Fiend hits you!"],
                                [1, "The Abyss Fiend hits you!"]])
                            if not west:
                                assert end[0x4e94:0x4ee4].split(bytes(1))[0] == b"Killed by an Abyss Fiend"
                        elif level == 25 and 42 in actions:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((16, 4))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 3
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 34908
                            assert generators.hexdigest() == "4a180d5c30abfc67e7a0eb24fdaff9583bd26e657c8917813a620dd580eb5d51"
                            assert namespace["status_calls"] == [[0, "A cloud of gas surrounds you!"],
                                [0, "You feel slower"], [0, "You find a secret door!"], [1, "The Horned Devil burns you!"]]
                            arrival = stair(10, 25, 34945, 2)
                            assert arrival[0x96:0x98] == bytes((26, 0))
                            assert arrival[0x4e22:0x4e24] == bytes((6, 15))
                            assert arrival[0x4fca:0x4fce].hex() == "1a286e0b"
                            assert hashlib.sha256(arrival[0xcf2:0x3cf2]).hexdigest() == "d1e5789ab2ce58939549d8ebc7c7db690351a853e601da540a20863a9e3f998f"
                            assert namespace["status_calls"][4:] == [[1, "The Necromancer hits you!"]]
                        elif level == 25:
                            east = actions[0] == 2
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((7, 39) if east else (21, 26))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == (5 if east else 3)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (31331 if east else 30151)
                            assert end[0x4fca:0x4fce].hex() == ("dfdb8b4b" if east else "13b56f99")
                            assert namespace["status_calls"] == ([[0, "A cloud of gas surrounds you!"],
                                [0, "You feel slower"]] if east else [])
                            if east:
                                assert generators.hexdigest() == "a90be9a97030b3a8314e27a6136d2d09a7ff9678bc9c7d9ed61bb1be24d781c7"
                        elif level in (23, 24):
                            if level == 23:
                                assert [cold_data[a+1] for a in actors][:3] == [39, 111, 111]
                            else:
                                assert [cold_data[a+1] for a in actors][:7] == [135] + [21]*6
                            if giant_route:
                                expected = (11, 35, -16, 29301, "ff17e1cf", b"Killed by a Fire Giant",
                                            [[1, "The Fire Giant throws a boulder at you and hits!"]])
                            elif throne_route:
                                assert generators.hexdigest() == "01b129ff9ad4b3299039d166b0ebe66d7e5f9bb0a6f47c374532bb307eb984c0"
                                expected = (41, 20, 10, 31001, "f769a8f3", b"", [])
                            elif alternate_stair:
                                assert generators.hexdigest() == "4a25b45940682f78cc19a5fa2818354678f57205be2532743111793a2408a2c6"
                                expected = (44, 20, 3, 30051, "8c2d8926", b"", [])
                            elif level == 23 and actions[0] == 4:
                                assert generators.hexdigest() == "5b0d56d54cf12e44ec66e6e7beef9bd4ff1fea223c9f0b84076617016ec68dbe"
                                expected = (62, 47, 10, 29851, "ff17e1cf", b"", [])
                            elif level == 23 and actions[1] == 7:
                                assert generators.hexdigest() == "8097d9956e2e8c311e01e94954b99ddabbab6aeee42035dad6b4567ec6e51d44"
                                expected = (28, 44, 1, 29226, "e08b5dc0", b"",
                                    [[1, "The Horned Devil burns you!"], [0, "You are barely missed by an arrow!"]])
                            elif level == 23 and actions[2] == 2:
                                expected = (43, 47, -8, 28526, "14da5daa", b"Killed by a Horned Devil",
                                    [[1, "The Horned Devil bites you!"], [1, "The Horned Devil lashes you!"],
                                     [1, "The Horned Devil attacks you 2 times and claws you 1 time!"]])
                            elif level == 23:
                                expected = (55, 51, -5, 28576, "9bf2d7ad", b"Killed by a Very Old Green Dragon",
                                    [[1, "The Very Old Green Dragon lashes you!"], [1, "The Very Old Green Dragon tramples you!"]])
                            else:
                                east = actions == (3,)
                                messages = [[0, "You miss the Old Blue Dragon by a league!"]] if east else []
                                messages.extend([[1, "The Old Blue Dragon lashes you!"], [1, "The Old Blue Dragon tramples you!"]])
                                expected = (34 if east else 33, 24, -14 if east else -4, 29926 if east else 29901,
                                            "dc0683d8" if east else "d1ea6bfd", b"Killed by an Old Blue Dragon", messages)
                            y, x, hp, tick, rng, reason, messages = expected
                            assert end[0x4fce] == (4 if reason else 1) and end[0x4e22:0x4e24] == bytes((y, x))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == hp
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == tick
                            assert end[0x4fca:0x4fce].hex() == rng
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == reason
                            assert namespace["status_calls"] == messages
                        elif level == 22:
                            assert [cold_data[a+1] for a in actors][:7] == [134] + [22]*6
                            stair = 42 in actions
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((41, 26) if stair else (46, 51))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == (10 if stair else 6)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (28326 if stair else 25401)
                            assert end[0x4fca:0x4fce].hex() == ("ef424447" if stair else "d6967e83")
                            assert namespace["status_calls"] == ([[0, "You find a secret door!"]] if stair else [])
                            if stair:
                                assert generators.hexdigest() == "442a8d24a07ed9ac3607fb880623757825669d5222ed5cf106c0172c79ad3ccd"
                        elif level == 21 and actions[0] == 3:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes((23, 38))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 6
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 25301
                            assert end[0x4fca:0x4fce].hex() == "3fb2f4d2"
                            assert not namespace["status_calls"]
                        elif level == 21:
                            assert [cold_data[a+1] for a in actors][:6] == [109]*3 + [112]*3
                            north = actions == (1,)
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes([18 if north else 21, 13])
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 5
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (24676 if north else 24701)
                            assert end[0x4fca:0x4fce].hex() == ("3c008e8b" if north else "29e5e796")
                            assert not namespace["status_calls"]
                        elif level == 20 and DEEP_ACTIONS[-1] in (4, 8):
                            white = DEEP_ACTIONS[-1] == 4
                            dragon = "Very Old White Dragon" if white else "Adult Blue Dragon"
                            assert end[0x4fce] == 4
                            assert end[0x4e22:0x4e24] == bytes((33, 38) if white else (32, 26))
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == (-13 if white else -5)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (23776 if white else 24101)
                            assert end[0x4fca:0x4fce].hex() == ("a2b67fdb" if white else "5fa7dd50")
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == (
                                "Killed by " + ("a " if white else "an ") + dragon).encode()
                            assert namespace["status_calls"] == [[0, f"You missed the {dragon}!"],
                                [1, f"The {dragon} lashes you!"], [1, f"The {dragon} tramples you!"]]
                        elif level == 20:
                            north = DEEP_ACTIONS[0] == 1
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes([29 if north else 34, 38])
                            assert struct.unpack_from("<HHH", end, 0x4e02) == (3, 10, 1 if north else 5)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (23776 if north else 23751)
                            assert end[0x4fca:0x4fce].hex() == ("8c2d8926" if north else "68922cee")
                            touch, resist = [1, "The Abyss Wraith touches you!"], [0, "You resist the attack!"]
                            assert namespace["status_calls"] == ([touch, [1, "You lose  Mana"], resist,
                                [0, "You missed the Abyss Wraith!"], touch, [1, "You feel stupider!"], resist] if north else [])
                        elif level == 19:
                            assert cold_data[0x40c:0x40e] == bytes(2)
                            hp, rng, reason, messages = {
                                (1,) * 10: (3, "d50d0839", b"", []),
                                (9,): (-5, "24915537", b"Killed by a Bear-Man",
                                       [[0, "You missed the Bear-Man!"], [1, "The Bear-Man hits you!"]]),
                                (5,): (-15, "eb72e3e5", b"Killed by a Very Old Red Dragon",
                                       [[0, "You missed the Very Old Red Dragon!"], [1, "The Very Old Red Dragon lashes you!"],
                                        [1, "The Very Old Red Dragon tramples you!"]]),
                            }[DEEP_ACTIONS]
                            assert end[0x4fce] == (4 if reason else 1)
                            assert end[0x4e22:0x4e24] == bytes([20 if reason else 10, 19])
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == hp
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (23426 if reason else 23651)
                            assert end[0x4fca:0x4fce].hex() == rng
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == reason
                            assert namespace["status_calls"] == messages
                        elif level == 18 and len(DEEP_ACTIONS) == 7:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes([8, 35])
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 2
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 23351
                            assert end[0x4fca:0x4fce].hex() == "726d6692"
                        elif level == 18:
                            giant = b"Killed by a Hill Giant"
                            hit = [1, "The Hill Giant throws a boulder at you and hits!"]
                            row, column, hp, rng, reason, messages = {
                                (9,): (5, 35, -6, "7996e252", giant, [[0, "You hit the Hill Giant!"], hit]),
                                (1,): (5, 35, -8, "2fed3ead", giant, [[0, "You hit the Bear-Man!"], hit]),
                                (3, 3): (5, 37, -9, "6b1d855f", giant, [hit]),
                                (4, 5): (7, 36, -13, "6b1d855f", b"Killed by Utgardhalok, The Hill Giant King",
                                         [[1, "Utgardhalok throws a boulder at you and hits!"]]),
                                (5, 5): (6, 35, -8, "f115aa78", b"Killed by Utgardhalok, The Hill Giant King",
                                         [[0, "Utgardhalok blocks your swing!"], [1, "Utgardhalok throws a boulder at you and hits!"]]),
                                (4, 4, 4, 4): (9, 39, 2, "2edeabad", b"", []),
                            }[DEEP_ACTIONS]
                            assert end[0x4fce] == (4 if reason else 1) and end[0x4e22:0x4e24] == bytes([row, column])
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == hp
                            speech = DEEP_ACTIONS == (5, 5)
                            assert end[0x4e42] == int(speech)
                            if speech:
                                assert [call["arguments"][2] for call in namespace["story_page_calls"]
                                        if call["name"] == "FINDRESOURCE"] == [14]
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (23251 if speech else 23226 if reason else 23276)
                            assert end[0x4fca:0x4fce].hex() == rng
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == reason
                            assert namespace["status_calls"] == messages
                        elif level == 17:
                            assert end[0x4fce] == 1 and end[0x4e22:0x4e24] == bytes([16, 26])
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == 2
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == 21851
                            assert end[0x4fca:0x4fce].hex() == "b3f3ccfd"
                            assert namespace["status_calls"] == [[0, "You trigger a hidden glyph!"],
                                [0, "You feel stupider!"], [0, "You lose  Intelligence"]]
                        else:
                            assert end[0x4fce] == 4 and end[0x4e22:0x4e24] == bytes([21 if creeper else 24, 7])
                            assert struct.unpack_from("<h", end, 0x4e02)[0] == (0 if creeper else -11)
                            assert struct.unpack_from("<I", end, 0x3d0a)[0] == (19626 if creeper else 19551)
                            assert end[0x4e94:0x4ee4].split(bytes(1))[0] == (
                                b"Killed by a Carrion Creeper" if creeper else b"Killed by a glyph of warding")
                            assert namespace["status_calls"] == (
                                [[0, "You barely hit the Carrion Creeper."],
                                 [1, "The Carrion Creeper attacks you 6 times and hits you 1 time!"]]
                                if creeper else [[0, "You trigger a hidden glyph!"]])
                    if FRESH_CASE in ("--check-twelve-follower", "--check-twelve-full", "--check-shade-east12", "--check-shade-live12", "--check-shade-wraith12"):
                        piles = {
                            "--check-twelve-follower": [(1, 53, 115, "0800000000000000")],
                            "--check-twelve-full": [(24, 23, 8, "020b900100000000"), (56, 2, 115, "0105e80300000000")],
                            "--check-shade-wraith12": [(53, 3, 73, "0d04581b00000000"), (58, 3, 22, "0c01190000000000")],
                            "--check-shade-live12": [(55, 3, 115, "0d04581b00000000"), (44, 4, 65, "0105e80300000000")],
                            "--check-shade-east12": [(55, 3, 115, "0d04581b00000000"), (53, 3, 73, "0d04581b00000000")],
                        }[FRESH_CASE]
                        for x, y, species, prefix in piles:
                            obj = pointer_at(0x4a66 + 2 * cold_data[0xcf4 + (64 * y + x) * 3])
                            actor = pointer_at(obj)
                            assert actor in actors and cold_data[actor + 1] == species
                            contents = pointer_at(obj + 2)
                            assert struct.unpack_from("<H", cold_data, contents + 36)[0] == 1
                            item = pointer_at(contents + 43)
                            assert cold_data[item:item + 8].hex() == prefix
                    elif level == 12:
                        # This creature shares a tile with an item when the table fills.
                        obj = pointer_at(0x4a66 + 2 * cold_data[0xcf4 + (64 * 29 + 43) * 3])
                        actor = pointer_at(obj)
                        assert cold_data[actor + 1] == 30
                        if FRESH_CASE == "--check-twelve-wight":
                            assert cold_data[0x4dee:0x4df6] == bytes([45] * 4 + [44, 45, 45, 45])
                            assert struct.unpack_from("<I", cold_data, actor + 14)[0] == clock
                        else:
                            assert struct.unpack_from("<I", cold_data, actor + 14)[0] == clock + 25
                        contents = pointer_at(obj + 2)
                        assert struct.unpack_from("<H", cold_data, contents + 36)[0] == 1
                        item = pointer_at(contents + 43)
                        assert cold_data[item:item + 8].hex() == "0c02c40900000000"
                        if FRESH_CASE == "--check-twelve-entry":
                            # Isolate the overlapping actor. A complete native turn stalls
                            # when the map allocator exhausts its 255 usable slots.
                            stair = pointer_at(0x4a66 + 2 * cold_data[0xcf4 + (64 * row + column) * 3])
                            handle = struct.unpack_from("<H", cold_data, stair)[0]
                            dust = pointer_at(stair)
                            assert cold_data[dust + 1] == 115
                            assert cold_data[dust + 22:dust + 24] == bytes([row, column])
                            cpu.mem_write(data_base + 0x3d0a, struct.pack("<I", clock + 50))
                            cpu.mem_write(data_base + 0xf800, struct.pack("<7H", 0xfff0, data_selector, 0, 0, 0, 1, handle))
                            for reg, value in (("CS", segments[15]["address"] >> 4), ("DS", data_selector),
                                               ("SS", data_selector), ("BP", 0xfc00), ("SP", 0xf800)):
                                cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                            cpu.emu_start(segments[15]["address"] + 0xed4, data_base + 0xfff0, count=3_000_000)
                            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                            assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                            assert namespace["status_calls"] == [[1, "The Dust Elemental buffets you!"]]
                            assert bytes(cpu.mem_read(data_base + 0x4e02, 2)) == bytes(2)
                            assert struct.unpack("<I", cpu.mem_read(data_base + dust + 14, 4))[0] == 19307
                    if FRESH_CASE == "--check-six-occupied":
                        actors = [pointer_at(roster + 4 + i * 2) for i in range(count)]
                        positions = {(cold_data[a + 1], cold_data[a + 22], cold_data[a + 23]) for a in actors}
                        assert {(93, 2, 38), (94, 3, 38)} <= positions
                        for actor in actors:
                            y, x = cold_data[actor + 22:actor + 24]
                            index = cold_data[0xcf4 + (64 * y + x) * 3]
                            assert index and pointer_at(pointer_at(0x4a66 + 2 * index)) == actor
                    if level == 5 and FRESH_CASE not in ("--check-shade-healed5", "--check-shade-five", "--check-shade-wield5", "--check-shade-dog5", "--check-shade-lizard5", "--check-shade-render5", "--check-six-return", "--check-six-shield", "--check-six-occupied"):
                        actors = [pointer_at(roster + 4 + i * 2) for i in range(count)]
                        glob, = [actor for actor in actors if cold_data[actor + 1] == 66]
                        loot = pointer_at(glob + 8)
                        expected = ['0704c832', '0a020000']
                        if clock == 5526:
                            expected.extend(['0701e803', '07000000', '020eb004', '0e011900'])
                        if clock == 5901:
                            expected.extend(['0701e803', '021adc05'])
                        assert struct.unpack_from("<H", cold_data, loot + 36)[0] == len(expected)
                        children = [pointer_at(loot + 43 + 5 * i) for i in range(len(expected))]
                        assert [cold_data[item:item + 4].hex() for item in children] == expected
                    print(json.dumps({"nativeLevel": level, "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-ascent":
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert namespace["next_pointer"] <= 0xf000
                    assert cold_data[0x96:0x98] == bytes([2, 0]) and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes([14, 9])
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 4776
                    assert struct.unpack_from("<HHHH", cold_data, 0x4e02) == (10, 10, 5, 5)
                    def loaded_pointer(offset):
                        return heap[struct.unpack_from("<H", cold_data, offset)[0]][0]
                    assert struct.unpack_from("<H", cold_data, loaded_pointer(0x4fd2))[0] == 4
                    tile = 0xcf2 + (14 * 64 + 9) * 3
                    assert cold_data[tile] == 20
                    follower = loaded_pointer(loaded_pointer(0x4a66 + 2 * cold_data[tile + 2]))
                    assert cold_data[follower + 1] == 80
                    assert cold_data[follower + 22:follower + 24] == bytes([14, 9])
                    assert struct.unpack_from("<I", cold_data, follower + 14)[0] == 4801
                    print(json.dumps({"nativeAscent": True, "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-wraith":
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert namespace["next_pointer"] <= 0xf000
                    assert cold_data[0x96:0x98] == bytes([3, 0]) and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes([1, 24])
                    assert cold_data[0x4df3] == 43 and cold_data[0x4df7] == 0xfe
                    assert struct.unpack_from("<HHHH", cold_data, 0x4e02) == (3, 10, 4, 5)
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 4901
                    print(json.dumps({"nativeWraith": True, "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-ice-devil":
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert namespace["next_pointer"] <= 0xf000
                    assert cold_data[0x96:0x98] == bytes([18, 0])
                    assert cold_data[0x4e22:0x4e24] == bytes([39, 8])
                    assert struct.unpack_from("<H", cold_data, 0x4e02)[0] == 12
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 0x12da
                    # Only the managed loader restores the C2R1 generator extension.
                    assert cold_data[0x4fca:0x4fce] == cold_baseline[0x4fca:0x4fce]
                    state_offset = struct.unpack_from("<H", stream, 12)[0]
                    assert stream[state_offset+56:state_offset+64] == b"C2R1" + bytes.fromhex("6a247ed8")
                    assert hashlib.sha256(cold_data[0xcf2:0x3cf2]).hexdigest() == "0cdcf15d04cb2ada0f7e9518adb5ecee588aceee6df9902aaa76820f51a6eafc"
                    def record_at(offset):
                        pointer, size = heap[struct.unpack_from("<H", cold_data, offset)[0]]
                        return cold_data[pointer:pointer+size], pointer
                    index = cold_data[0xcf4 + (40 * 64 + 8) * 3]
                    _, obj = record_at(0x4a66 + index * 2)
                    devil, _ = record_at(obj)
                    # Rendering marks the creature seen. Its self handle is rebound on load.
                    assert devil[28:30] == cold_data[obj:obj+2]
                    assert devil[:28].hex() == "0e785a005a003232000087010000f312000003000300280827080000"
                    assert devil[30:].hex() == "00000100022800a2042a014106380051"
                    print(json.dumps({"nativeIceDevil": True, "bytes": len(stream), "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-fresh-staff":
                    assert struct.unpack_from("<H", cold_data, 0x96)[0] == 3 and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes([20, 28])
                    staff_clock = struct.unpack_from("<I", cold_data, 0x3d0a)[0]
                    assert staff_clock in range(3026, 3977, 50) or staff_clock == 4826
                    def loaded_record(offset):
                        pointer, _ = heap[struct.unpack_from("<H", cold_data, offset)[0]]
                        return pointer
                    player = loaded_record(0x4ef0)
                    bag = loaded_record(player + 43 + 13 * 5)
                    assert struct.unpack_from("<H", cold_data, bag + 36)[0] == 1
                    staff = loaded_record(bag + 43)
                    assert cold_data[staff:staff+2] == bytes([4, 1]), cold_data[staff:staff+22].hex()
                    assert namespace["next_pointer"] < 0x10000
                    print(json.dumps({"staffClock": staff_clock}))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-level-three":
                    assert struct.unpack_from("<H", cold_data, 0x96)[0] == 3 and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes([41, 26])
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 2350
                    print(json.dumps({"nativeLevelThree": 3, "bytes": len(stream), "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE in ("--check-fresh-corridor", "--check-fresh-encounter"):
                    level, y, x, clock = (1, 39, 51, 626) if FRESH_CASE == "--check-fresh-corridor" else (2, 14, 3, 2151)
                    assert struct.unpack_from("<H", cold_data, 0x96)[0] == level and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes([y, x])
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == clock
                    assert len(heap) == (43 if level == 1 else 64)
                    if level == 2:
                        actors = [cold_data[p:p+n] for p, n in heap.values() if n == 38]
                        assert sorted(actor[1] for actor in actors) == [13, 19, 95]
                        ogre = next(actor for actor in actors if actor[1] == 19)
                        assert ogre[22:26] == bytes([14, 2, 14, 3])
                        assert struct.unpack_from("<I", ogre, 14)[0] == 0x87c
                    print(json.dumps({"nativeFreshFloor": level, "bytes": len(stream), "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                if FRESH_CASE in ("--check-returned-stair", "--check-returned-round", "--check-returned-fight"):
                    def stair_command(action):
                        segment = segments[4]["address"]
                        cpu.mem_write(data_base + 0xf800, struct.pack("<3H", 0xfff0, data_selector, action))
                        for reg, value in (("CS", segment >> 4), ("DS", data_selector), ("SS", data_selector),
                                           ("SP", 0xf800), ("BP", 0xfc00)):
                            cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                        cpu.emu_start(segment + 0x4a4, data_base + 0xfff0, count=30000000)
                        assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                        assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                        after = bytes(cpu.mem_read(data_base, 65536))
                        return after
                    if FRESH_CASE == "--check-returned-fight":
                        assert cold_data[0x96] == 4
                        offset = struct.unpack_from("<H", stream, 12)[0]
                        assert stream[offset+56:offset+60] == b"C2R1"
                        # Compare the same continuation. CASTLE2 alone ignores the saved C# random state.
                        cpu.mem_write(data_base + 0x4fca, bytes(stream[offset+60:offset+64]))
                        digest = hashlib.sha256(stream).hexdigest()
                        count = {"d204b47a6a0b122ef1becdf60dd1ab5afc68d2c6c23c57d03362489b80a48e36": 4,
                                 "9189e131a12139a7708196dd4f7646bcd6f80f3da5243a3832cf0bb1494fdbe9": 3}[digest]
                        turns = []
                        for _ in range(count):
                            after = stair_command(1)
                            turns.append([after[0x4e22], struct.unpack_from("<h", after, 0x4e02)[0],
                                          struct.unpack_from("<I", after, 0x3d0a)[0],
                                          hex(struct.unpack_from("<I", after, 0x4fca)[0])])
                        assert turns[-1][1:3] == ([-4, 5751] if count == 4 else [-2, 5751])
                        print(json.dumps(dict(sha256=digest, restoredC2R1=True, turns=turns)))
                        raise SystemExit(0)
                    if FRESH_CASE == "--check-returned-round":
                        assert cold_data[0x96] == 3 and struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 5601
                        assert cold_data[0x23a:0x23e] == bytes([5, 0, 0, 0])
                        for action, level, position, tick in [(9, 2, bytes([15, 9]), 5651),
                                                              (1, 2, bytes([14, 9]), 5676),
                                                              (10, 3, cold_data[0x4e22:0x4e24], 5701)]:
                            after = stair_command(action)
                            assert after[0x96] == level and after[0x4e22:0x4e24] == position
                            assert struct.unpack_from("<I", after, 0x3d0a)[0] == tick
                            assert after[0x23a:0x23e] == bytes(4)
                            if level == 2:
                                assert hashlib.sha256(after[0xcf2:0x3cf2]).hexdigest() == "cd954358cfe405eb57a3212a73c459c2a0b5c6b1554324d33152a765c05c0f55"
                        print(json.dumps(dict(sha256=hashlib.sha256(stream).hexdigest(), level=3, clock=5701)))
                        raise SystemExit(0)
                    assert cold_data[0x96] == 2 and cold_data[0x4e22:0x4e24] == bytes([14, 9])
                    after = stair_command(10)
                    assert after[0x96] == 3 and after[0x4e22:0x4e24] == bytes([32, 29])
                    assert struct.unpack_from("<I", after, 0x3d0a)[0] == 5601
                    assert after[0x4fca:0x4fce].hex() == "0e4b70b9"
                    assert hashlib.sha256(after[0xcf2:0x3cf2]).hexdigest() == "969a5c3e997812e5392fe7d046939051442a27d5255150fdb4ef24a6bf41fef9"
                    print(json.dumps(dict(sha256=hashlib.sha256(stream).hexdigest(), level=3, clock=5601)))
                    raise SystemExit(0)
                if FRESH_CASE in ("--check-west-sign", "--check-east-sign", "--check-town-signs", "--check-returned-arch", "--check-returned-keep"):
                    keep = FRESH_CASE == "--check-returned-keep"
                    arch = FRESH_CASE == "--check-returned-arch"
                    if arch:
                        assert cold_data[0x96:0x98] == bytes([2, 0]) and cold_data[0x4e22:0x4e24] == bytes([24, 12])
                    else:
                        assert cold_data[0x96:0x98] == bytes(2) and cold_data[0x4e22:0x4e24] == bytes([23, 27 if keep else 28])
                    turns = []
                    actions = (3,) * 5 + (2, 5, 5) + (1, 1, 3, 3, 3, 5, 5) * 4
                    if keep or arch:
                        assert cold_data[0x4e36] == 1
                        actions = (1,) if arch else (1, 4)
                    elif FRESH_CASE != "--check-town-signs":
                        exit_steps = (7, 2) if FRESH_CASE == "--check-west-sign" else (3, 8)
                        actions = (1,) * 7 + (8, 7, 7) + (8,) * 5 + (1,) * 9 + exit_steps
                    for action in actions:
                        namespace["status_calls"].clear()
                        segment = segments[5]["address"]
                        cpu.mem_write(data_base + 0xf800, struct.pack("<3H", 0xfff0, data_selector, action))
                        for reg, value in (("CS", segment >> 4), ("DS", data_selector), ("SS", data_selector),
                                           ("BP", 0xfc00), ("SP", 0xf800)):
                            cpu.reg_write(namespace["UC_X86_REG_" + reg], value)
                        cpu.emu_start(segment, data_base + 0xfff0, count=30000000)
                        assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == data_selector
                        assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0xfff0
                        after = bytes(cpu.mem_read(data_base, 65536))
                        assert namespace["status_calls"] == (
                            [[0, "You feel a chill run down your spine as you pass under the archway!"]] if arch else [])
                        if after[0x96] == 0:
                            assert after[0xcf2:0x3cf2] == cold_data[0xcf2:0x3cf2]
                        turns.append([action, after[0x4e23], after[0x4e22], struct.unpack_from("<I", after, 0x3d0a)[0]])
                    if arch:
                        assert turns == [[1, 12, 23, 4301]], turns
                    elif keep:
                        assert turns == [[1, 27, 22, 1676], [4, 28, 23, 1701]], turns
                    print(json.dumps(dict(sha256=hashlib.sha256(stream).hexdigest(), turns=turns)))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-ogre-pile":
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert struct.unpack_from("<H", cold_data, 0x96)[0] == 2
                    assert cold_data[0x4e22:0x4e24] == bytes((15, 1))
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 1776
                    slot = cold_data[0xcf2 + (14 * 64 + 1) * 3 + 2]
                    handle = struct.unpack_from("<H", cold_data, 0x4a66 + slot * 2)[0]
                    actor, contents = struct.unpack_from("<HH", cold_data, heap[handle][0])
                    assert cold_data[heap[actor][0] + 1] == 19
                    assert struct.unpack_from("<H", cold_data, heap[contents][0] + 0x24)[0] > 0
                    print(json.dumps(dict(ogrePile=slot, sha256=hashlib.sha256(stream).hexdigest())))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-ogre-splash":
                    assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
                    assert struct.unpack_from("<H", cold_data, 0x96)[0] == 2
                    assert cold_data[0x4e22:0x4e24] == bytes((13, 2))
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 1676
                    hp, maximum, mana = struct.unpack_from("<3h", cold_data, 0x4e02)
                    assert maximum == 36
                    ogre, = [cold_data[p:p+n] for p, n in heap.values() if n == 38 and cold_data[p+1] == 19]
                    assert ogre[22:24] == bytes((13, 1))
                    print(json.dumps(dict(health=hp, mana=mana, ogre=struct.unpack_from("<H", ogre, 2)[0],
                                          sha256=hashlib.sha256(stream).hexdigest())))
                    raise SystemExit(0)
                if FRESH_CASE == "--check-fresh-town":
                    assert struct.unpack_from("<H", cold_data, 0x96)[0] == 0 and cold_data[0x4fce] == 1
                    assert cold_data[0x4e22:0x4e24] == bytes([23, 28])
                    assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 1
                    assert cold_data[0x4dee:0x4df6] == bytes([45]) * 8
                    assert len(heap) == 41
                    print(json.dumps({"nativeFreshTown": len(stream), "sha256": hashlib.sha256(stream).hexdigest()}))
                    raise SystemExit(0)
                assert struct.unpack_from("<H", cold_data, 0x96)[0] == 2
                assert struct.unpack_from("<I", cold_data, 0x3d0a)[0] == 1800
                assert struct.unpack_from("<h", cold_data, 0x4e02)[0] == 4
                assert cold_data[0x4e22:0x4e24] == bytes([11, 2])
                records = [cold_data[p:p+n] for p, n in heap.values()]
                assert any(len(r) == 38 and r[1] == 19 and r[2] == 28 and r[22:24] == bytes([12, 2]) for r in records)
                assert any(len(r) == 32 and r[:2] == bytes([3, 5]) and r[10] == 0x22 for r in records)
                assert any(len(r) == 22 and r[:2] == bytes([18, 2]) and r[10] == 0 and r[18] == 14 for r in records)
                print(json.dumps({"nativeLevelTwoResume": len(stream), "sha256": hashlib.sha256(stream).hexdigest()}))
                raise SystemExit(0)
            cold_objects = object_records(cold_data, heap)
            cold_indexes = sorted(cold_objects)
            cold_map = cold_data[0x0cf2:0x3cf2]
            cold_map_changes = [[index + 0x0cf2, before, after]
                                for index, (before, after) in enumerate(zip(cold_baseline[0x0cf2:0x3cf2], cold_map))
                                if before != after]
            cold_map_sites = [{"offset": offset, **map_writes[offset]} for offset, _, _ in cold_map_changes]
            cold_hash = hashlib.sha256(cold_data).hexdigest()
            cold_map_hash = hashlib.sha256(cold_map).hexdigest()
            assert stopped and file_position[0] == len(stream) and (MULTICACHE_PROBE or (len(reads) == 42 and len(seeks) == 9))
            assert not namespace["status_calls"] and cold_indexes == list(range(1, 67)) and len(heap) == 74
            if not MULTICACHE_PROBE:
                assert cold_hash == "984eff7520071c30e525340775d84a25499207a5edc672ac6510d1302a3a7f67", cold_hash
                assert cold_map_hash == "e1ab12123e614abee4e4959755e692b40c12d6c93b4c2b19db4900582216487d", cold_map_hash
            record["coldLoad"] = {
                "entry": "CASTLE2 1098:0e0c after the 128-byte header read from the executable's initial data segment",
                "baselineDataSha256": hashlib.sha256(cold_baseline).hexdigest(),
                "loadedDataSha256": cold_hash,
                "readCalls": len(reads), "seekCalls": len(seeks), "bytesConsumed": file_position[0],
                "statusCalls": namespace["status_calls"],
                "map": {"beforeSha256": hashlib.sha256(cold_baseline[0x0cf2:0x3cf2]).hexdigest(),
                        "afterSha256": cold_map_hash, "changedBytes": len(cold_map_changes),
                        "changes": cold_map_changes, "instructionWrites": cold_map_sites},
                "position": {"before": [cold_baseline[0x4e23], cold_baseline[0x4e22]],
                             "after": [cold_data[0x4e23], cold_data[0x4e22]], "writes": position_writes},
                "startAreaRebuilds": cold_map_build_calls,
                "generationRng": cold_data[0x4FCA:0x4FCE].hex(),
                "generationRngWrites": cold_rng_writes,
                "generationRandomCalls": cold_rng_calls,
                "objectRecordsAfterLoad": len(cold_indexes),
                "loadedData": cold_data.hex(),
                "loadedObjects": [{"index": index, "handle": cold_objects[index]["handle"],
                                   "record": cold_objects[index]["record"].hex()} for index in cold_indexes],
                "loadedAllocations": [
                    {"handle": handle, "pointer": pointer, "length": length,
                     "record": bytes(cold_data[pointer:pointer + length]).hex()}
                    for handle, (pointer, length) in sorted(heap.items())
                ],
            }
            save_fixture.write_bytes(stream)
            oracle_fixture.write_text(json.dumps(record, indent=2) + "\\n")
            print(json.dumps({"nativeSaveBytes": len(stream), "nativeSaveSha256": save_hash,
                              "loadReadCalls": len(reads), "loadedDataSha256": post_hash,
                              "mapBytesRebuilt": len(map_differences),
                              "fixture": str(save_fixture.relative_to(ROOT)),
                              "oracle": str(oracle_fixture.relative_to(ROOT))}))
            raise SystemExit(0)

'''
assert source.count(run_anchor) == 1
source = source.replace(run_anchor, run_anchor + run_code, 1)
sys.argv[:] = [str(source_path), "--native-page15-save"]
exec(compile(source, str(source_path), "exec"), {
    "BLUE_TWENTY_SEVEN": BLUE_TWENTY_SEVEN,
    "__file__": str(source_path), "__name__": "__main__", "UC_HOOK_MEM_WRITE": UC_HOOK_MEM_WRITE,
    "UC_HOOK_CODE": UC_HOOK_CODE, "MULTICACHE_PROBE": MULTICACHE_PROBE, "RESUME_SAVE": RESUME_SAVE, "FRESH_CASE": FRESH_CASE, "ENCOUNTER": ENCOUNTER, "DEEP_ACTIONS": DEEP_ACTIONS, "THRONE_INSIDE": THRONE_INSIDE, "THRONE_PURSUIT": THRONE_PURSUIT, "THRONE_SURVIVAL": THRONE_SURVIVAL, "THRONE_ESCAPE": THRONE_ESCAPE, "direct_attack": direct_attack, "gate_attack": gate_attack,
    "alternate_stair": alternate_stair,
    "gold_pickup": gold_pickup,
    "SHADE_MELEE": SHADE_MELEE,
    "SHADE_SIX": SHADE_SIX,
    "ELEMENTAL_THIRTEEN": ELEMENTAL_THIRTEEN,
    "WEST_TWELVE": WEST_TWELVE, "WRAITH_MOVES": WRAITH_MOVES, "RESISTANCE_THIRTEEN": RESISTANCE_THIRTEEN,
    "RESISTANCE_FIFTEEN": RESISTANCE_FIFTEEN,
    "SAVED_RESISTANCE": SAVED_RESISTANCE,
    "WIGHT_TWENTY": WIGHT_TWENTY, "CREEPER_NINETEEN": CREEPER_NINETEEN,
    "GIANT_TWELVE": GIANT_TWELVE, "WOLF_NINE": WOLF_NINE, "BOLT_NINE": BOLT_NINE, "RANK_THREE_ROUTES": RANK_THREE_ROUTES, "PIT_602": PIT_602, "RANK_FOUR_ROUTES": RANK_FOUR_ROUTES,
    "STATUE_SEVEN": STATUE_SEVEN, "SHADE_TURNS": SHADE_TURNS, "LEVEL_UP_SPELL": LEVEL_UP_SPELL,
    "HEALED25": HEALED25,
    "TRAINED26": TRAINED26,
    "TRAINED_DEEP": TRAINED_DEEP,
    "TRAINED_NO_ORDER": TRAINED_NO_ORDER,
    "COLD_SCROLL": COLD_SCROLL, "TROLL_SCROLL": TROLL_SCROLL, "TROLL_KILLS": TROLL_KILLS,
    "SHADE_POTIONS": SHADE_POTIONS,
    "throne_route": throne_route,
    "giant_route": giant_route,
    "IMPORT_WALK_RESISTANCE": IMPORT_WALK_RESISTANCE,
    "IMPORT_RESISTANCE": IMPORT_RESISTANCE, "IMPORT_RESISTANCE_SAVES": IMPORT_RESISTANCE_SAVES,
})

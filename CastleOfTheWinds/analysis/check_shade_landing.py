"""Fixed-clock companion to the live Firefox descent from the Level 3 download."""
import base64
import gzip
import hashlib
import json
import struct
from pathlib import Path

from check_episode_two_staff_restart import check_native_floor, load_floor
from check_public_save_restart import TEST_NOW, request, start_server, stop_server


def check_blue_twenty_seven():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-blue27.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "88e8d9693b76626ca34b844f9ac0817186d8c247cdb4a5423438d370388c5dd2"
    healed = check_native_floor(saved, "--check-shade-blue27-heal")["turns"]
    assert tuple(healed[-1][k] for k in ("x", "y", "health", "mana", "clock")) == (52, 51, 25, 9, 68201)
    replay_turns(saved, healed)
    northeast = check_native_floor(saved, "--check-shade-blue27-northeast")["turns"]
    assert northeast[-3]["messages"] == ["You missed the Abyss Fiend!"]
    assert northeast[-1]["messages"] == ["Surtur burns you!"]
    assert (northeast[-1]["health"], northeast[-1]["clock"]) == (-18, 67826)
    replay_turns(saved, northeast)
    for suffix, health, clock in (("-melee", -30, 67201), ("-expiry", -32, 67201), ("", -10, 67801)):
        turns = check_native_floor(saved, "--check-shade-blue27" + suffix)["turns"]
        assert (turns[-1]["health"], turns[-1]["clock"]) == (health, clock)
        if not suffix:
            assert tuple(turns[-2][k] for k in ("x", "y", "health", "clock")) == (52, 51, 3, 67751)
        replay_turns(saved, turns)


def check_giant_twenty_seven():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-giant27.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "364933eb576424e959774075879a5626ced515a3545baf209e859c04da4f5188"
    acid = check_native_floor(saved, "--check-shade-acid27")["turns"]
    assert acid[3]["messages"].count("You feel less resistant to Acid!") == 4
    assert acid[6]["mana"] == 13
    assert tuple(acid[-1][k] for k in ("x", "y", "health", "mana", "clock")) == (28, 47, 25, 12, 66776)
    replay_turns(saved, acid)
    turns = check_native_floor(saved, "--check-shade-giant27")["turns"]
    assert turns[23]["messages"] == ["You find a secret door!"]
    assert tuple(turns[-1][k] for k in ("x", "y", "health", "clock")) == (28, 49, 2, 67151)
    replay_turns(saved, turns)


def check_water_twenty_seven():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-water27.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "83772a955f9094a01281bda6f0b498a9a66560288b55164fe7918c2c7b1ad953"
    escape = check_native_floor(saved, "--check-shade-escape27")["turns"]
    assert [escape[i]["nativeLevel"] for i in (0, 4)] == [26, 27]
    assert tuple(escape[-1][k] for k in ("x", "y", "health", "mana", "clock")) == (23, 34, 16, 1, 65851)
    replay_turns(saved, escape)
    stair = check_native_floor(saved, "--check-shade-stair27")["turns"]
    assert [turn["health"] for turn in stair[-3:]] == [16, 8, -9]
    assert stair[-1]["nativeLevel"] == 26 and stair[-1]["clock"] == 65426
    assert stair[-1]["messages"][-1] == "The Water Elemental buffets you!"
    replay_turns(saved, stair)
    turns = check_native_floor(saved, "--check-shade-water27")["turns"]
    assert (turns[-1]["health"], turns[-1]["clock"]) == (-9, 65201)
    assert turns[-1]["messages"][-1] == "The Water Elemental buffets you!"
    replay_turns(saved, turns)
    turns = check_native_floor(saved, "--check-shade-water27-heal")["turns"]
    assert turns[1]["health"] == 24
    assert (turns[-1]["health"], turns[-1]["clock"]) == (-14, 65326)
    replay_turns(saved, turns)


def check_passage_twenty_six():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-passage26.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "e4f6defaf4ecfe81f97a0e43f2c6318346cddd18c82f50d8765e49db1fd4b19d"
    turns = check_native_floor(saved, "--check-shade-passage26")["turns"]
    assert tuple(turns[-1][k] for k in ("x", "y", "health", "clock")) == (6, 20, 8, 65076)
    stairs = replay_turns(saved, turns)
    # CASTLE2 action 10 after the 30 moves above, sampled across arrival wake checks.
    cases = json.loads(Path(__file__).with_name("fixtures").joinpath("shade-passage26-arrivals.json").read_text())
    assert set(map(int, cases)) == {0, 3, 13, 20, 34, 36, 46}
    for second, arrival in cases.items():
        assert arrival["action"] == 10 and arrival["nativeLevel"] == 27
        replay_turns(stairs, [arrival], clock=f"2026-12-17T23:18:{int(second):02d}Z")


def check_corridor_twenty_five():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-corridor25.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "fe2958e15f501a2d7d928d1c9421b175a63594b732da1139e94a56ba40d525a8"
    turns = check_native_floor(saved, "--check-shade-corridor25")["turns"]
    assert turns[10]["attributes"] == "3c3c3c32372e3c32"
    assert turns[10]["clock"] == 61601
    assert turns[30]["messages"] == ["You find a secret door!"]
    assert turns[50]["clock"] - turns[49]["clock"] == 625
    assert turns[56]["messages"] == ["You are hit by a scything blade!"]
    assert tuple(turns[-1][k] for k in ("x", "y", "health", "clock")) == (19, 11, 7, 64276)
    replay_turns(saved, turns)


def check_passage_twenty_four():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-passage24.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "25cb313a1ae21ae2f0403c2e7e9571321786195cd987beff3a29ddbcf7f1c4d2"
    direct = check_native_floor(saved, "--check-shade-red24")["turns"]
    assert (direct[-1]["health"], direct[-1]["clock"]) == (-12, 61176)
    assert direct[-1]["messages"][0] == "You missed the Old Red Dragon!"
    replay_turns(saved, direct)
    turns = check_native_floor(saved, "--check-shade-passage24")["turns"]
    assert tuple(turns[-1][k] for k in ("x", "y", "health", "mana", "clock")) == (20, 62, 12, 4, 61301)
    stairs = replay_turns(saved, turns)
    replay_arrivals(stairs, 24, '18:27', {0, 2, 3, 5, 7, 8, 11, 14, 16, 17, 25, 39, 55})


def check_pursuit_twenty_four():
    for name, digest, clock, health in (
        ("interrupt24", "6ea669186da2a0d0f58c112677a96e3ce135069901de39771e3f6e5720305c5e", 61351, -10),
        ("dragon24", "7998c6ce635856e031b9d652359f434b0539178834bd3bd6ebc4dd9d5b941663", 61826, -24),
    ):
        saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath(f"shade-{name}.sav.gz").read_bytes())
        assert hashlib.sha256(saved).hexdigest() == digest
        turns = check_native_floor(saved, "--check-shade-" + name)["turns"]
        assert (turns[-1]["clock"], turns[-1]["health"]) == (clock, health)
        replay_turns(saved, turns)


def check_passage_twenty_three():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-passage23.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "f4703804d867a8a25a4243b227e60166921385918228ce8809a9dfdcf7f06785"
    approach = check_native_floor(saved, "--check-shade-approach23")["turns"]
    assert (approach[-1]["health"], approach[-1]["clock"]) == (5, 61026)
    replay_turns(saved, approach)
    turns = check_native_floor(saved, "--check-shade-passage23")["turns"]
    assert (turns[-1]["health"], turns[-1]["clock"]) == (8, 60976)
    stairs = replay_turns(saved, turns)
    # CASTLE2 action 10 with terrain 31 visible from the stair.
    arrival = dict(action=10, x=54, y=37, clock=61001, health=8, mana=5, experience=105,
                   messages=[], rng='cf8117d1', attributes='3c3c3c32373c3c32', maximumHealth=25,
                   map='9655b5bcdedcb594a606fcf31bb927bae098c1f2825d00b086c947114bb9774a')
    replay_turns(stairs, [arrival], clock='2026-12-17T18:27:25Z')


def check_bear_twenty_three():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-bear23.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "70b39b075daa5ed7d5941e52c91c75396391972b8dd84e495cfb2714a439ea20"
    turns = check_native_floor(saved, "--check-shade-bear23")["turns"]
    assert (turns[-1]["health"], turns[-1]["clock"]) == (-3, 61226)
    replay_turns(saved, turns)


def check_vampire_twenty_three():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-vampire23.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'f5b047a402a3ea8994f374635306fd08acf4be0344be544ffe8f049601a7aa2a'
    turns = check_native_floor(saved, '--check-shade-vampire23')['turns']
    assert turns[14]['messages'] == ['You find a secret door!']
    assert (turns[30]['health'], turns[30]['maximumHealth']) == (17, 23)
    assert (turns[-1]['health'], turns[-1]['maximumHealth'], turns[-1]['clock']) == (-1, 4, 63351)
    # CASTLE2 leaves death unrecorded after lethal drain.
    turns[-1]['deathReason'] = 'Killed by a Vampire'
    checkpoint = replay_turns(saved, turns[:31])
    replay_turns(checkpoint, turns[31:])


def check_firefox_landings():
    for name, digest, clock, health in (
        ('render14', 'd9b1ea7e348d2efd4805ec5b375376b5eb2bfb20b9531bcf33e92b0bf975e45b', 49876, 17),
        ('wake17', 'b9eec4f2c675041244786f8d1cca82f430a80cc9ed8bea0f296d63aad8a71f00', 52226, 11),
        ('devil17', 'bf880f756e82ed4c142aa5c5063f96e1dbc4244bdda8e23d8a8f83fbaa8e26ad', 52226, -4),
        ('gas21', 'e0cf6f659e7a4595961e8225df78ceba4fd65562b0dd087deadcb6f778048d24', 59926, 25),
    ):
        saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-{name}.sav.gz').read_bytes())
        assert hashlib.sha256(saved).hexdigest() == digest
        turns = check_native_floor(saved, '--check-shade-' + name)['turns']
        assert (turns[-1]['clock'], turns[-1]['health']) == (clock, health)
        replay_turns(saved, turns)


def check_passage_twenty_two():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-passage22.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "30428273fe5a5505b1820e1bea4d843b02cc2378d94e9984141ea67ca0fac62f"
    turns = check_native_floor(saved, "--check-shade-passage22")["turns"]
    assert (turns[-1]["x"], turns[-1]["y"], turns[-1]["clock"]) == (25, 12, 60876)
    stairs = replay_turns(saved, turns)
    replay_arrivals(stairs, 22, '18:27', {2, 4, 7, 10, 27, 28, 30, 34, 36, 42, 43, 50, 55, 59})


def check_passage_twenty_one():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-passage21.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "8573d3f319b9a057f7ce3687eb770938964ec4f19563c31d7fb3e876558bc279"
    turns = check_native_floor(saved, "--check-shade-passage21")["turns"]
    assert (turns[-1]["x"], turns[-1]["y"], turns[-1]["clock"]) == (9, 41, 60401)
    stairs = replay_turns(saved, turns)
    # CASTLE2 leaves the awake creature's future deadline intact on arrival.
    arrival = dict(action=10, x=29, y=42, rng='703ad2df', health=25, mana=5,
                   map='7be5800a8c5466b12c482138bcd6295ba5fce3ea6a744d9aa650e676b6f9ac29',
                   experience=105, clock=60426, messages=[], attributes='3c3c3c32373c3c32', maximumHealth=25)
    replay_turns(stairs, [arrival], clock='2026-12-17T18:27:32Z')

    for second, x, y, rng, terrain in (
        (45, 14, 51, 'd06d4332', '84295f568d429c826089076fb291d3ef855b5a8dfd0970415a6bc74006b13c31'),
        (58, 51, 30, '5e7e80f7', '02f988ae4aff3e4cf94d319fc66271cb74e13fee8cb591e3af4c34339adfcdd8'),
    ):
        replay_turns(stairs, [dict(arrival, x=x, y=y, rng=rng, map=terrain)],
                     clock=f'2026-12-17T18:27:{second:02d}Z')

    # CASTLE2 overwrites the resident on the stairs. Preserve both links across reload.
    clock = '2026-12-17T18:27:14Z'
    collision = dict(arrival, x=8, y=31, rng='e894b8be',
                     map='4eaf2e7fe144a50f97b1472f063bee4e68365c1ae27258428a30ea5c0a8be35f')
    saved = replay_turns(stairs, [collision], clock=clock)
    process, base = start_server(clock)
    try:
        game, state = load_floor(base, saved)
        terrain = bytearray(base64.b64decode(state['map']))
        links = [terrain[3 * (64 * y + 8) + 2] for y in (31, 32)]
        assert links == [9, 44]
        actors = {base64.b64decode(o['state'])[:2] for o in state['objects'] if o['index'] in links}
        assert len(actors) == 2 and bytes(2) not in actors
        terrain[3 * (64 * 32 + 8) + 2] = 0
        assert hashlib.sha256(terrain).hexdigest() == '754899687600d8e3fe29c8884a86dbd11ad0d0bd79f01d31225f8d2d9772d510'
        assert request(base, game + '/scene')['operations']
    finally:
        stop_server(process)


def check_exit_twenty_one():
    idle = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-idle21.sav.gz").read_bytes())
    assert hashlib.sha256(idle).hexdigest() == "02aafe0bd3f92543d6135334e3d254a77a9715ccd1705b4c91c711a0eb59a52a"
    turns = check_native_floor(idle, "--check-shade-idle21")["turns"]
    assert (turns[0]["x"], turns[0]["y"], turns[0]["clock"]) == (9, 31, 59926)
    replay_turns(idle, turns)

    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-exit21.sav.gz").read_bytes())
    assert hashlib.sha256(saved).hexdigest() == "f7f4a7c7e76ee0e2cc068edb02864c2bcc9cd60d4012b63e15ebb3ad05dbf958"
    turns = check_native_floor(saved, "--check-shade-exit21")["turns"]
    assert (turns[-1]["x"], turns[-1]["y"], turns[-1]["clock"]) == (19, 57, 59976)
    replay_turns(saved, turns)


def check_wight_twenty():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wight20.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '74f735f6e5b9f45c285c94d1fceba8286e4adea021da06b7b31e6f77e14ac0c3'
    direct = check_native_floor(saved, '--check-shade-wight20-direct')['turns']
    assert direct[-1]['maximumHealth'] == 22 and 'You feel frailer!' in direct[-1]['messages']
    replay_turns(saved, direct)
    turns = check_native_floor(saved, '--check-shade-wight20')['turns']
    assert (turns[6]['health'], turns[6]['mana']) == (25, 5)
    assert (turns[-1]['x'], turns[-1]['y'], turns[-1]['clock']) == (43, 14, 59876)
    stairs = replay_turns(saved, turns)
    # CASTLE2 action 10 after the diagonal approach, DOS time 2026-12-17 18:27:ss.
    for second, x, y, rng, terrain in (
        (7, 19, 14, '271effda', '94a52ef7967e5b12fe23aea3e93e9043f910c138d752c6d93afb82f80782ce9b'),
        (16, 54, 50, '9de830c7', '63390c5718f4e4e435de3685fda55de8bc90aa0986d0b3ba7099d508920b0e82'),
    ):
        arrival = dict(action=10, x=x, y=y, rng=rng, map=terrain, health=25, mana=5,
                       experience=105, clock=59901, messages=[])
        replay_turns(stairs, [arrival], clock=f'2026-12-17T18:27:{second:02d}Z')


    # CASTLE2 movement from the downloaded landing saves, including room and trap encounters.
    cases = json.loads(Path(__file__).with_name('fixtures').joinpath('shade-wight20-arrivals.json').read_text())
    assert set(map(int, cases)) == {0, 2, 8, 9, 10, 22, 29, 30, 37, 41, 54, 57}
    for second, expected in cases.items():
        process, base = start_server(f'2026-12-17T18:27:{int(second):02d}Z')
        try:
            loaded = request(base, '/api/2/games/load', stairs, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            assert request(base, game + '/move', {'action': 10})['state']['level'] == 21
            request(base, game + '/scene')
            landing = request(base, game + '/save', binary_response=True)
        finally:
            stop_server(process)
        if second == '30':
            # The original movement oracle started from e5b82c56's save. CASTLE2
            # 4:04a4 schedules the Wizard at (10,5) at 59901 on arrival.
            legacy = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wight21-second30.sav.gz').read_bytes())
            assert hashlib.sha256(legacy).hexdigest() == expected[0]['sha256']
            replay_turns(legacy, expected)
            wizard = bytes.fromhex('0000270027004b322c620f000000fde90000010001ff050affff00002a62fd070a0002000061')
            old_wizard = wizard[:14] + (59909).to_bytes(4, 'little') + wizard[18:]
            assert legacy.count(old_wizard) == 1
            assert landing == legacy.replace(old_wizard, wizard)
        else:
            assert hashlib.sha256(landing).hexdigest() == expected[0]['sha256'], second
        replay_turns(landing, expected)


def check_creeper_nineteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-creeper19.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'd96254babb5473de8adaa0de568aa9d9a3bf746972bccfe3c94d14c94e161773'
    death = check_native_floor(saved, '--check-shade-creeper19-death')['turns']
    assert death[-1]['health'] == -1 and death[-1]['clock'] == 55326
    replay_turns(saved, death)
    turns = check_native_floor(saved, '--check-shade-creeper19')['turns']
    assert turns[0]['messages'] == ['You are hit by a dart!']
    assert turns[37]['messages'] == ['You trigger a hidden glyph!']
    assert turns[58]['messages'][-1] == 'The Carrion Creeper is dead!'
    assert (turns[58]['health'], turns[58]['experience']) == (1, 105)
    last = turns[-1]
    assert (last['x'], last['y'], last['health'], last['clock']) == (31, 53, 3, 58451)
    stairs = replay_turns(saved, turns)
    # CASTLE2 action 10 from this route with DOS time 2026-12-17 18:27:ss.
    for second, x, y, rng, terrain in (
        (7, 31, 11, 'f1b5f5b6', '41065ff1b3a42ed8e43a7b46e8e534fc922799f73941f8171a0244c5ed702723'),
        (8, 27, 5, 'db18dce5', 'b578adec871881e9d3b0c8b89f23306bf9cd2c1dcd76f67b6ab8c5c587e55ece'),
        (45, 4, 46, 'f5137264', '8d6012d77f5d36716455cc5c7773745663384e91664d565588b5bf128a7c68c9'),
    ):
        arrival = dict(action=10, x=x, y=y, rng=rng, map=terrain, health=3, mana=0,
                       experience=105, clock=58476, messages=[])
        replay_turns(stairs, [arrival], clock=f'2026-12-17T18:27:{second:02d}Z')


def check_elemental_seventeen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-elemental17.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'de7e11e09827f568eda61221cb1b00f2090b91e69635ce0e34bf7874546fea68'
    north = check_native_floor(saved, '--check-shade-elemental17')['turns']
    assert north[0]['health'] == -8 and north[0]['messages'] == ['The Water Elemental buffets you!']
    replay_turns(saved, north)
    east = check_native_floor(saved, '--check-shade-east17')['turns']
    assert (east[0]['x'], east[0]['y'], east[0]['health']) == (45, 58, 11)
    replay_turns(saved, east)


def check_exit_seventeen():
    clock = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-clock17.sav.gz").read_bytes())
    assert hashlib.sha256(clock).hexdigest() == "00012c53107d15fef907ef86d0fcbc9b68332720fe9a550f7518aeacf6fa54d0"
    turns = check_native_floor(clock, "--check-shade-clock17")["turns"]
    assert (turns[-1]["x"], turns[-1]["y"], turns[-1]["clock"]) == (14, 13, 52276)
    replay_turns(clock, turns)

    idle = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-idle17.sav.gz").read_bytes())
    assert hashlib.sha256(idle).hexdigest() == "6fae01edf969016320619797fbc3e548cfe69319f70bfa0cfc290237efa5cf26"
    turns = check_native_floor(idle, "--check-shade-idle17")["turns"]
    assert (turns[0]["x"], turns[0]["y"], turns[0]["clock"]) == (35, 39, 52226)
    replay_turns(idle, turns)
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-exit17.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'e3ed0cd245eba4ecaafa4c0de288a530397069292e77af0564ff0a2381320272'
    turns = check_native_floor(saved, '--check-shade-exit17')['turns']
    last = turns[-1]
    assert (last['x'], last['y'], last['clock']) == (13, 55, 52326)
    replay_turns(saved, turns)


def check_passage_eighteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-passage18.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '6079f8a1f44648977c4843c340919fabc49398c1996c59f919e27be43fe4dcab'
    giant = check_native_floor(saved, '--check-shade-giant18')['turns']
    assert giant[-1]['health'] == -7 and giant[-1]['clock'] == 53401
    replay_turns(saved, giant)
    passage = check_native_floor(saved, '--check-shade-passage18')['turns']
    assert passage[18]['messages'] == ['You find a secret door!']
    last = passage[-1]
    assert (last['x'], last['y'], last['health'], last['clock']) == (28, 25, 14, 54001)
    stairs = replay_turns(saved, passage)
    # CASTLE2 descent and first action, including the failed Firefox landing at second 4.
    replay_arrivals(stairs, 18, '19:44', {0, 2, 4, 5, 6, 12, 24, 29, 36, 40, 49, 56})


def replay_arrivals(stairs, level, time, seconds):
    cases = json.loads(Path(__file__).with_name('fixtures').joinpath(f'shade-passage{level}-arrivals.json').read_text())
    assert set(map(int, cases)) == seconds
    for second, (arrival, move) in cases.items():
        clock = f'2026-12-17T{time}:{int(second):02d}Z'
        assert arrival['action'] == 10 and arrival['nativeLevel'] == level + 1
        landing = replay_turns(stairs, [arrival], clock=clock)
        moved = replay_turns(landing, [move], clock=clock)
        if level == 24 and second == "16":
            # The spent mana glyph shares its map object with a potion.
            process, base = start_server(clock)
            try:
                game, state = load_floor(base, moved)
                assert [item["name"] for item in state["ground"]] == ["A Potion"]
                assert request(base, game + "/save", binary_response=True) == moved
            finally:
                stop_server(process)


def check_berserker_sixteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-berserker16.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '67f4427226512620b7a50846f15e6fdc59e1e7b945ef377673863616bee898c8'
    turns = check_native_floor(saved, '--check-shade-berserker16')['turns']
    assert turns[0]['messages'] == ['The Berserker attacks you 2 times and hits you 2 times!']
    last = turns[-1]
    assert (last['x'], last['y'], last['health'], last['clock']) == (36, 19, 10, 52176)
    # Restart after the Berserker reaches its target and clears only the row.
    checkpoint = replay_turns(saved, turns[:6])
    replay_turns(checkpoint, turns[6:])


def check_fall_fourteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-fall14.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'b599d065b854e6e7c89c89dbb4cb373bd1e43c4299fd2c76c657a977fdba91a6'
    turns = check_native_floor(saved, '--check-shade-fall14')['turns']
    last = turns[-1]
    assert last['messages'] == ['You fall through a trap door!']
    assert (last['nativeLevel'], last['x'], last['y'], last['clock']) == (15, 42, 17, 49951)
    replay_turns(saved, turns, clock='2026-10-23T10:20:30+00:00')


def check_teleport_thirteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-teleport13.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '2d9ee8c1f2037e74fb56ca80482d0793b8ecb0748d1a933f437c8a1f6c8dbb92'
    turns = check_native_floor(saved, '--check-shade-teleport13')['turns']
    assert turns[1]['clock'] == 48826 and not turns[1]['messages']
    assert turns[2]['messages'] == ['You find a secret door!']
    last = turns[-1]
    assert last['messages'] == ['You trigger a teleport trap!']
    assert (last['x'], last['y'], last['clock']) == (2, 7, 49826)
    replay_turns(saved, turns)


def check_giant_twelve():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-giant12.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '9194c7d75d2d9b1b83cf1dda5e6f16ea178ebb97289e8517f586ac4e5b14d15a'
    for suffix, health in (('-dragon', -2), ('-boulder', -6), ('', 14)):
        turns = check_native_floor(saved, '--check-shade-giant12' + suffix)['turns']
        last = turns[-1]
        assert last['health'] == health
        if not suffix:
            assert (last['x'], last['y'], last['mana'], last['clock']) == (9, 57, 3, 48176)
        replay_turns(saved, turns)


def check_wolf_nine():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wolf9.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '30ecd58f598bb96542c46b0fd636921b9f1f151f445725d36341a6a2171c15e9'
    win = check_native_floor(saved, "--check-shade-wolf9-win")["turns"]
    assert win[18]["messages"][-1] == "The White Wolf is dead!"
    assert win[40]["messages"][-2:] == ["You learn the spell of Cold Bolt", "The Eerie Ghost is destroyed!"]
    assert tuple(win[44][k] for k in ("x", "y", "health", "mana", "experience", "clock")) == (26, 54, 32, 14, 137, 47926)
    assert win[46]["messages"] == ["The Cold Bolt expodes in midair!"]
    assert win[48]["messages"] == ["The Cold Bolt hit the wall!"]
    assert win[-1]["messages"] == ["The Cold Bolt hit the Spectre!", "The Spectre is immune to the attack!", "The Spectre hits you!"]
    assert (win[-1]["health"], win[-1]["mana"], win[-1]["clock"]) == (15, 6, 48576)
    replay_turns(saved, win[:45])
    download = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-ghost9.sav.gz').read_bytes())
    assert hashlib.sha256(download).hexdigest() == '5e8b810c7e21e89e73f97ebd71b82f548901f14335a22c5defe119c991f6e4a4'
    replay_turns(download, win[45:])
    thief = check_native_floor(saved, "--check-shade-thief9")["turns"]
    assert thief[:45] == win[:45]
    assert thief[-1]["messages"][-1] == "The Smirking Sneak Thief is dead!"
    assert (thief[-1]["experience"], thief[-1]["mana"], thief[-1]["clock"]) == (152, 4, 48451)
    replay_turns(download, thief[45:])
    six = check_native_floor(saved, "--check-shade-six9")["turns"]
    far = check_native_floor(saved, "--check-shade-far9")["turns"]
    assert six[:45] == far[:45] == win[:45]
    # The same roll of five hits at six tiles and misses at seven.
    assert six[-2]["rng"] == far[55]["rng"] == "58c8ad88"
    assert six[-1]["messages"] == far[58]["messages"] == ["The Cold Bolt hit the Smirking Sneak Thief!"]
    assert far[56]["messages"] == ["The Cold Bolt misses the Smirking Sneak Thief!"]
    assert tuple(far[66][k] for k in ("experience", "health", "mana", "clock")) == (152, 33, 2, 48476)
    assert far[82]["messages"][-1] == "The Giant Red Ant is dead!"
    assert far[94]["messages"][-1] == "The Gray Wolf is dead!"
    assert tuple(far[95][k] for k in ("x", "y", "experience", "health", "mana", "clock")) == (16, 55, 170, 26, 2, 49351)
    replay_turns(download, six[45:])
    after_thief = replay_turns(download, far[45:67])
    cleared = replay_turns(after_thief, far[67:96])
    trained = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-trained170.sav.gz').read_bytes())
    assert hashlib.sha256(trained).hexdigest() == 'b997c038cd7124d69645a5300bd5572b74fdc948b551d5d4452ac90a197bc9bf'
    replay_turns(trained, far[96:])
    tenth = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-10.sav.gz').read_bytes())
    assert hashlib.sha256(tenth).hexdigest() == 'cfaa79cbfc5a8da98031d13cffe529916fa0678be6ffb5a734d253d96016846f'
    north = check_native_floor(tenth, "--check-shade-rank4-10")["turns"]
    assert tuple(north[0][k] for k in ("x", "y", "clock")) == (41, 24, 50176)
    assert len(north) == 117 and north[12]["messages"] == ["You find a secret door!"]
    assert tuple(north[-1][k] for k in ("x", "y", "clock", "health")) == (8, 56, 60676, 34)
    replay_turns(tenth, north)
    from check_fresh_episode_two_browser import RANK_THREE_DESCENTS
    eleventh = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-11.sav.gz').read_bytes())
    # Floor generation sampled the local clock just before the Firefox download.
    process, base = start_server('2026-12-18T18:20:13+00:00')
    try:
        game, _ = load_floor(base, tenth)
        for action in RANK_THREE_DESCENTS['east10-rank4'][0]:
            request(base, game + '/scene')
            request(base, game + '/move', {'action': int(action)})
        request(base, game + '/scene')
        assert request(base, game + '/save', binary_response=True) == eleventh
    finally:
        stop_server(process)
    corridor = check_native_floor(eleventh, "--check-shade-rank4-11")["turns"]
    assert corridor[31]['messages'] == ['The Cave Bear bites you!']
    assert tuple(corridor[-1][k] for k in ("x", "y", "clock", "health")) == (59, 7, 64251, 24)
    replay_turns(eleventh, corridor)
    process, base = start_server()
    try:
        _, restored = load_floor(base, cleared)
        cells = base64.b64decode(restored['map'])
        for row in (55, 58):
            index = cells[3 * (row * 64 + 16) + 2]
            record = next(o for o in restored['objects'] if o['index'] == index)
            assert index and base64.b64decode(record['state']) == bytes(8)
        game, state = load_floor(base, download)
        assert next(spell for spell in state['spells'] if spell['index'] == 7)['manaCost'] == 2
        landing = request(base, game + '/move', {'action': 10})['state']
        assert (landing['level'], landing['clock'], landing['characterLevel'], landing['experience']) == (10, 47951, 4, 137)
    finally:
        stop_server(process)
    north = check_native_floor(saved, '--check-shade-wolf9')['turns']
    assert north[-1]['health'] == -3 and north[-1]['messages'][-1] == 'The White Wolf freezes you!'
    replay_turns(saved, north)
    south = check_native_floor(saved, '--check-shade-passage9')['turns']
    assert south[3]['messages'] == ['You find a secret door!']
    assert (south[-1]['x'], south[-1]['y'], south[-1]['clock']) == (26, 54, 45276)
    replay_turns(saved, south)


def check_rank_four_ogre():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-13.sav.gz').read_bytes())
    turns = check_native_floor(saved, "--check-shade-rank4-13")["turns"]
    assert any(turn["messages"] == ["The Huge Ogre hits you!"] for turn in turns)
    assert tuple(turns[-1][k] for k in ("x", "y", "clock", "health")) == (49, 16, 70151, 26)
    replay_turns(saved, turns)


def check_rank_four_landings():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-14.sav.gz').read_bytes())
    for case, end in (("rank4-14", (50, 29, 71951, 29)), ("search-rank4-14", (26, 35, 73026, 31))):
        turns = check_native_floor(saved, "--check-shade-" + case)["turns"]
        assert turns[11]["messages"] == ["You find a secret door!"]
        assert tuple(turns[-1][k] for k in ("x", "y", "clock", "health")) == end
        replay_turns(saved, turns)
    landing = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-16.sav.gz').read_bytes())
    crossing = check_native_floor(landing, "--check-shade-rank4-16")["turns"]
    assert tuple(crossing[0][k] for k in ("x", "y", "clock", "health")) == (56, 15, 72051, 30)
    assert crossing[6]["messages"] == ["You are hit by a dart!"] and crossing[6]["health"] == 27
    assert [t["messages"] for t in crossing[7:] if t["messages"]] == [["You find a secret door!"]] * 2
    assert tuple(crossing[-1][k] for k in ("x", "y", "clock", "health")) == (11, 24, 76626, 34)
    replay_turns(landing, crossing)
    for level, end in ((17, (24, 28, 76826)), (18, (40, 44, 78076)), (19, (46, 32, 82176)), (20, (4, 44, 82426))):
        saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-rank4-{level}.sav.gz').read_bytes())
        turns = check_native_floor(saved, f"--check-shade-rank4-{level}")["turns"]
        assert tuple(turns[-1][k] for k in ("x", "y", "clock")) == end and turns[-1]["health"] == 34
        replay_turns(saved, turns)
        if level == 19:
            shield = check_native_floor(saved, "--check-shade-shield-rank4-19")["turns"]
            assert shield[-1]["health"] == -5
            shield[-1]["deathReason"] = "Killed by a Horned Devil"
            replay_turns(saved, shield, check_death_frame=True)
            assert "The Horned Devil burns you!" in turns[16]["messages"]
            assert [(t["health"], t["mana"]) for t in turns[-3:]] == [(21, 13), (29, 12), (34, 11)]
        if level == 18:
            west = check_native_floor(saved, "--check-shade-west-rank4-18")["turns"]
            assert west[-1]["health"] == 7 and west[-1]["messages"] == [
                "You missed the Hill Giant!", "The Hill Giant throws a boulder at you and hits!", "The Spectre hits you!"]
            replay_turns(saved, west)


def check_rank_four_dragon():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-21.sav.gz').read_bytes())
    fight = check_native_floor(saved, "--check-shade-rank4-21")["turns"]
    assert fight[-1]["health"] == -16 and fight[-1]["messages"][0] == "You hit the Fire Elemental!"
    fight[-1]["deathReason"] = "Killed by a Very Old Blue Dragon"
    replay_turns(saved, fight, check_death_frame=True)
    escape = check_native_floor(saved, "--check-shade-escape-rank4-21")["turns"]
    assert tuple(escape[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (12, 23, 83051, 34, 8)
    replay_turns(saved, escape)
    corridor = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-escape21.sav.gz').read_bytes())
    exposed = check_native_floor(corridor, "--check-shade-rank4-escape21")["turns"]
    assert exposed[12]["messages"] == ["You trigger a hidden glyph!", "You are hit by Cold!"]
    assert [t["health"] for t in exposed[-3:]] == [26, 34, 20]
    assert exposed[-1]["messages"] == ["The Air Elemental buffets you!"]
    replay_turns(corridor, exposed)
    stairs = check_native_floor(corridor, "--check-shade-stairs-rank4-21")["turns"]
    assert tuple(stairs[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (37, 52, 84601, 34, 7)
    replay_turns(corridor, stairs)
    for level, landing in ((22, (23, 27, 55, 85201, 34)), (23, (24, 23, 32, 85576, 34)),
                           (24, (27, 9, 43, 86301, 34))):
        saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-rank4-{level}.sav.gz').read_bytes())
        descent = check_native_floor(saved, f"--check-shade-rank4-{level}")["turns"]
        assert tuple(descent[-1][k] for k in ("nativeLevel", "x", "y", "clock", "health")) == landing
        if level == 24:
            assert descent[-1]["messages"] == ["You fall through a trap door!"]
        replay_turns(saved, descent)
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rank4-27.sav.gz').read_bytes())
    dragon = check_native_floor(saved, "--check-shade-rank4-27")["turns"]
    assert dragon[10]["messages"] == ["You fell into a pit!"]
    assert dragon[-1]["health"] == 12 and dragon[-1]["messages"] == [
        "The Adult White Dragon evades your attack!", "The Adult White Dragon lashes you!",
        "The Adult White Dragon tramples you!"]
    replay_turns(saved, dragon)
    statue = check_native_floor(saved, "--check-shade-statue-rank4-27")["turns"]
    assert [t["health"] for t in statue[-4:]] == [18, 11, 1, -10]
    assert statue[-1]["messages"] == [
        "You missed the Animated Marble Statue!", "The Animated Marble Statue hits you!"]
    statue[-1]["deathReason"] = "Killed by an Animated Marble Statue"
    replay_turns(saved, statue, check_death_frame=True)
    retreat = check_native_floor(saved, "--check-shade-retreat-rank4-27")["turns"]
    assert tuple(retreat[-1][k] for k in ("x", "y", "clock", "health")) == (3, 28, 86726, 18)
    replay_turns(saved, retreat)
    bolts = check_native_floor(saved, "--check-shade-bolt-rank4-27")["turns"]
    assert [t["mana"] for t in bolts[:6]] == [9, 11, 13, 15, 17, 19]
    assert bolts[-1]["messages"][-1] == "The Animated Marble Statue is dead!"
    assert tuple(bolts[-1][k] for k in ("clock", "health", "mana", "experience")) == (87426, 34, 1, 222)
    replay_turns(saved, bolts)
    trained = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-trained222.sav.gz').read_bytes())
    fire = check_native_floor(trained, "--check-shade-trained222")["turns"]
    assert fire[-1]["health"] == 33 and fire[-1]["messages"] == ["You trigger a hidden glyph!", "You are hit by Fire!"]
    replay_turns(trained, fire)
    wizard = check_native_floor(trained, "--check-shade-wizard222")["turns"]
    assert wizard[-5]["messages"][-2:] == ["The Wizard casts Slow!", "You feel slower"]
    assert wizard[-3]["messages"][-1] == "The Wizard hits you!" and wizard[-3]["experience"] == 222
    assert wizard[-1]["messages"][-1] == "The Wizard is dead!"
    assert tuple(wizard[-1][k] for k in ("clock", "health", "mana", "experience")) == (89676, 29, 3, 267)
    replay_turns(trained, wizard)
    east = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-trained267.sav.gz').read_bytes())
    cold = check_native_floor(east, "--check-shade-trained267")["turns"]
    assert cold[6]["messages"] == ["You find a secret door!"]
    assert tuple(cold[93][k] for k in ("x", "y", "clock", "health", "mana")) == (3, 34, 94321, 34, 14)
    assert [t["health"] for t in cold[-5::2]] == [31, 3, -21]
    for turn in cold[-3::2]:
        assert turn["messages"] == ["The Cold Bolt hit the Adult White Dragon!",
                                    "The Adult White Dragon resists the attack!", "The Adult White Dragon breathes Cold!"]
    cold[-1]["deathReason"] = "Killed by an Adult White Dragon"
    replay_turns(east, cold, check_death_frame=True)
    west = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-return267.sav.gz').read_bytes())
    direct = check_native_floor(west, "--check-shade-return267")["turns"]
    assert direct[15]["messages"] == ["You find a secret door!"]
    assert direct[-3]["messages"] == ["Surtur burns you!"]
    assert direct[-1]["health"] == -16 and direct[-1]["messages"] == ["Surtur hits you!"]
    replay_turns(west, direct, check_death_frame=True)
    south = check_native_floor(west, "--check-shade-south267")["turns"]
    assert south[-10]["messages"] == ["A cloud of gas surrounds you!"]
    assert south[-6]["messages"] == ["You trigger a hidden glyph!", "You are hit by Lightning!"]
    assert [t["health"] for t in south[-7:-4]] == [31, 30, 29]
    replay_turns(west, south)
    lower = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-south267.sav.gz').read_bytes())
    red = check_native_floor(lower, "--check-shade-red267")["turns"]
    assert red[-1]["messages"][-3:] == ["Welcome to Level 5", "You learn the spell of Phase Door",
                                       "The Very Old Red Dragon is dead!"]
    assert tuple(red[-1][k] for k in ("experience", "maximumHealth", "health", "mana")) == (367, 39, 32, 18)
    replay_turns(lower, red)
    fifth = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-trained367.sav.gz').read_bytes())
    phase = check_native_floor(fifth, "--check-shade-trained367")["turns"]
    assert [(t["x"], t["y"]) for t in phase[-2:]] == [(51, 44), (52, 52)]
    replay_turns(fifth, phase)
    pile = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-phase367.sav.gz').read_bytes())
    escape = check_native_floor(pile, "--check-shade-phase367")["turns"]
    assert escape[1]["messages"][0] == "Surtur hits you!" and escape[1]["health"] == 20
    assert [(t["x"], t["y"]) for t in escape[:4]] == [(55, 42), (46, 40), (52, 48), (53, 56)]
    assert tuple(escape[-1][k] for k in ("clock", "health", "mana")) == (99958, 39, 5)
    replay_turns(pile, escape)
    corridor = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-escape367.sav.gz").read_bytes())
    giant = check_native_floor(corridor, "--check-shade-escape367")["turns"]
    assert [t["clock"] for t in giant if "The Fire Giant throws a boulder at you and hits!" in t["messages"]] == [100158, 100458]
    assert tuple(giant[-1][k] for k in ("clock", "health", "mana")) == (100558, 15, 1)
    replay_turns(corridor, giant)
    glyph = check_native_floor(corridor, "--check-shade-glyph367")["turns"]
    assert [(t["health"], t["messages"]) for t in glyph if (t["x"], t["y"]) == (53, 58)] == [
        (29, ["You trigger a hidden glyph!"]), (29, [])]
    replay_turns(corridor, glyph)
    fire = check_native_floor(corridor, "--check-shade-fire367")["turns"]
    assert fire[-1]["messages"][-1] == "The Fire Giant falls dead with a mighty crash!"
    assert tuple(fire[-1][k] for k in ("experience", "clock", "health", "mana")) == (442, 101283, 37, 3)
    saved = replay_turns(corridor, fire)
    assert saved == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-fire442.sav.gz").read_bytes())
    gate = check_native_floor(saved, "--check-shade-gate442")["turns"]
    assert [t["clock"] for t in gate if "Surtur opens a gate!" in t["messages"]] == [102858, 102908, 102958]
    assert gate[-1]["health"] == -9 and gate[-1]["messages"][-1] == "Surtur calls lightning down on you!"
    replay_turns(saved, gate, check_death_frame=True)
    acid = check_native_floor(saved, "--check-shade-acid442")["turns"]
    assert acid[-1]["messages"] == ["You are sprayed with acid!"]
    assert tuple(acid[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (26, 55, 102358, 28, 19)
    west = replay_turns(saved, acid)
    assert west == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-acid442.sav.gz").read_bytes())
    trap = check_native_floor(west, "--check-shade-trap442")["turns"]
    assert trap[-3]["messages"] == ["You are hit by a dart!"]
    assert trap[-1]["messages"] == ["You trigger a teleport trap!"]
    assert tuple(trap[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (35, 54, 103083, 35, 17)
    replay_turns(west, trap)
    detour = check_native_floor(west, "--check-shade-northwest442")["turns"]
    assert tuple(detour[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (5, 41, 103308, 37, 17)
    northwest = replay_turns(west, detour)
    assert northwest == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-northwest442.sav.gz").read_bytes())
    north = check_native_floor(northwest, "--check-shade-north442")["turns"]
    assert north[4]["messages"] == ["You carefully skirt the pit."]
    assert tuple(north[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (33, 14, 104608, 35, 17)
    crossing = replay_turns(northwest, north)
    assert crossing == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-north442.sav.gz").read_bytes())
    dust = check_native_floor(crossing, "--check-shade-dust442")["turns"]
    assert dust[-1]["messages"][-1] == "The Dust Elemental is dead!"
    assert tuple(dust[-1][k] for k in ("experience", "clock", "health", "mana")) == (482, 105108, 34, 3)
    cleared = replay_turns(crossing, dust)
    assert cleared == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-dust482.sav.gz").read_bytes())
    center = check_native_floor(cleared, "--check-shade-center482")["turns"]
    assert tuple(center[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (32, 30, 106258, 38, 23)
    landing = replay_turns(cleared, center, final_icons=(32, 33, [28, 339]))
    assert landing == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-center482.sav.gz").read_bytes())
    elemental = check_native_floor(landing, "--check-shade-elemental482")["turns"]
    assert elemental[-1]["messages"][-1] == "The Fire Elemental is dead!"
    assert tuple(elemental[-1][k] for k in ("experience", "clock", "health", "mana")) == (542, 106858, 28, 7)
    trained = replay_turns(landing, elemental)
    assert trained == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-trained542.sav.gz").read_bytes())
    blade = check_native_floor(trained, "--check-shade-trap542")["turns"]
    assert [(t["health"], t["messages"]) for t in blade if t["y"] == 21] == [
        (39, ["You are barely missed by a scything blade!"]),
        (39, ["You are barely missed by a scything blade!"]),
        (28, ["You are hit by a scything blade!"])]
    replay_turns(trained, blade)
    search = check_native_floor(trained, "--check-shade-search542")["turns"]
    assert "You find a secret door!" in search[14]["messages"]
    assert tuple(search[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (23, 24, 108208, 37, 19)
    chamber = replay_turns(trained, search)
    assert chamber == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-chamber542.sav.gz").read_bytes())
    white = check_native_floor(chamber, "--check-shade-white542")["turns"]
    assert [t["health"] for t in white if "target" in t] == [37, 37, 37, 29, 3, -11]
    replay_turns(chamber, white, check_death_frame=True)
    withdraw = check_native_floor(chamber, "--check-shade-withdraw542")["turns"]
    assert tuple(withdraw[-1][k] for k in ("x", "y", "clock", "health", "mana")) == (15, 33, 108583, 39, 11)
    refuge = replay_turns(chamber, withdraw)
    assert refuge == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-withdraw542.sav.gz").read_bytes())
    check_fire_book(refuge)


def check_fire_book(refuge):
    floor = replay_turns(refuge, check_native_floor(refuge, "--check-shade-walk542")["turns"])
    pickup = check_native_floor(floor, "--check-shade-book542")
    process, base = start_server()
    try:
        game, _ = load_floor(base, refuge)
        for action in (7, 7, 7, 5):
            request(base, game + "/move", {"action": action})
            request(base, game + "/scene")
        assert request(base, game + "/save", binary_response=True) == floor
        result = request(base, game + "/items/get", {})
        assert result["messages"] == pickup["messages"] == ["A Book of Spells"]
        assert hashlib.sha256(base64.b64decode(result["state"]["map"])).hexdigest() == pickup["map"]
        book, = result["state"]["bag"]
        assert book["canUse"] and result["state"]["clock"] == 108683
        picked = request(base, game + "/save", binary_response=True)
        assert bytes.fromhex(pickup["item"]) in picked
        native = check_native_floor(picked, "--check-shade-read542")
        result = request(base, game + "/items/use", {"handle": book["handle"]})
        state = result["state"]
        assert result["messages"] == native["messages"] == ["You learn the spell of Resist Fire"]
        assert all(state[key] == native[key] for key in ("health", "mana", "clock", "experience", "x", "y"))
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == native["map"]
        saved = request(base, game + "/save", binary_response=True)
        assert not state["bag"]
        assert bytes.fromhex(native["learnedSpell"]) in saved
        offset = int.from_bytes(saved[12:14], "little") + 60
        assert saved[offset:offset+4].hex() == native["rng"]
        assert saved == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-book542.sav.gz").read_bytes())
    finally:
        stop_server(process)
    cast = check_native_floor(saved, "--check-shade-firebook542")["turns"]
    assert cast[0]["mana"] == 8 and cast[0]["messages"] == ["You feel more resistant to Fire!"]
    assert any("You carefully skirt the pit." in t["messages"] for t in cast)
    assert sum("You resist the attack!" in t["messages"] for t in cast) == 5
    kill = next(t for t in cast if "The Fire Elemental is dead!" in t["messages"])
    assert (kill["experience"], kill["health"], kill["mana"]) == (602, 5, 0)
    assert (cast[-1]["clock"], cast[-1]["health"], cast[-1]["mana"]) == (110383, 39, 5)
    recovered = replay_turns(saved, cast)
    assert recovered == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-pit602.sav.gz").read_bytes())
    check_chain_mail(recovered)
    check_green_dragon(recovered)


def check_green_dragon(saved):
    turns = check_native_floor(saved, "--check-shade-green602")["turns"]
    hits = [t for t in turns if "target" in t]
    assert len(hits) == 10
    assert all(t["messages"][0] == "The Cold Bolt hit the Very Old Green Dragon!" for t in hits)
    assert "The Very Old Green Dragon breathes Poison Gas!" in hits[6]["messages"]
    assert hits[-1]["messages"][1:] == [
        "Welcome to Level 6", "You learn the spell of Magic Arrow", "The Very Old Green Dragon is dead!"]
    assert tuple(hits[-1][k] for k in ("clock", "health", "mana", "experience")) == (112158, 20, 22, 692)
    trained = replay_turns(saved, turns)
    assert trained == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-green692.sav.gz").read_bytes())
    check_white_dragon(trained)


def check_white_dragon(saved):
    walk = check_native_floor(saved, "--check-shade-gas692")["turns"]
    assert [t["health"] for t in walk] == [20, 18, 18, 17]
    assert walk[-1]["messages"] == ["The Magic Arrow expodes in midair!"]
    replay_turns(saved, walk)
    turns = check_native_floor(saved, "--check-shade-white692")["turns"]
    assert [t["health"] for t in turns[:4]] == [27, 35, 43, 46]
    hits = [t for t in turns if "target" in t]
    assert len(hits) == 10
    assert all(t["messages"][0] == "The Magic Arrow hit the Old White Dragon!" for t in hits)
    assert "The Old White Dragon breathes Cold!" in hits[5]["messages"]
    assert hits[-1]["messages"][-1] == "The Old White Dragon is dead!"
    assert tuple(turns[-1][k] for k in ("clock", "health", "mana", "experience")) == (113508, 47, 3, 767)
    recovered = replay_turns(saved, turns)
    assert recovered == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-white767.sav.gz").read_bytes())
    check_fiend_pursuit(recovered)


def check_fiend_pursuit(saved):
    turns = check_native_floor(saved, "--check-shade-fiend767")["turns"]
    assert any("You find a secret door!" in t["messages"] for t in turns)
    assert [t["fiend"][2] for t in turns if "fiend" in t] == [
        104, 100, 96, 92, 88, 84, 80, 76, 96, 92, 88, 84, 80, 76, 86, 82, 78]
    assert tuple(turns[-1][k] for k in ("clock", "health", "mana", "experience")) == (116908, 47, 15, 767)
    escaped = replay_turns(saved, turns)
    assert escaped == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-fiend767.sav.gz").read_bytes())
    check_occupied_trap(escaped)


def check_occupied_trap(saved):
    turns = check_native_floor(saved, "--check-shade-cross767")["turns"]
    assert (turns[2]["x"], turns[2]["y"]) == (40, 39)
    assert turns[2]["messages"] == [
        "You hit the Fire Elemental!", "The Fire Elemental burns you!", "You resist the attack!"]
    first, repeat = turns[11], turns[13]
    assert (first["x"], first["y"]) == (repeat["x"], repeat["y"]) == (41, 40)
    assert first["messages"] == ["You are hit by falling rocks!"]
    assert not repeat["messages"] and first["health"] == repeat["health"] == 36
    assert turns[-1]["messages"] == ["You trigger a hidden glyph!"]
    crossed = replay_turns(saved, turns)
    assert crossed == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-cross767.sav.gz").read_bytes())
    marker = check_native_floor(crossed, "--check-shade-marker767")["turns"]
    assert [(t["x"], t["y"], t["health"]) for t in marker] == [(45, 43, 31), (45, 43, 14)]
    assert marker[1]["messages"][0] == "You missed the Abyss Fiend!"
    replay_turns(crossed, marker)
    process, base = start_server()
    try:
        game, state = load_floor(base, crossed)
        armor, = state["ground"]
        assert armor["name"] == "Suit of Studded Leather Armor"
        pickup = check_native_floor(crossed, "--check-shade-leather767")
        result = request(base, game + "/items/get", {})
        assert result["messages"] == pickup["messages"] == [armor["name"]]
        picked = result["state"]
        assert hashlib.sha256(base64.b64decode(picked["map"])).hexdigest() == pickup["map"]
        assert not picked["ground"] and picked["clock"] == state["clock"]
        assert [item["name"] for item in picked["bag"]] == [armor["name"]]
        carried = request(base, game + "/save", binary_response=True)
        assert bytes.fromhex(pickup["item"]) in carried
        turns = check_native_floor(carried, "--check-shade-phase767")["turns"]
        resumed = replay_turns(carried, turns)
        for turn in turns:
            cast = request(base, game + "/spells/cast", {"index": turn["spell"]})
            state = cast["state"]
            assert (state["x"], state["y"], state["clock"], state["health"], state["mana"]) == (
                turn["x"], turn["y"], turn["clock"], turn["health"], turn["mana"])
            assert cast["messages"] == turn["messages"]
        item, = state["bag"]
        equipped = request(base, game + "/items/equip", {"handle": item["handle"], "slot": 0})
        assert equipped["messages"] == ["Equipped."]
        worn = request(base, game + "/save", binary_response=True)
        assert worn == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-armor767.sav.gz").read_bytes())
        native = check_native_floor(worn, "--check-shade-worn767")
        assert hashlib.sha256(base64.b64decode(equipped["state"]["map"])).hexdigest() == native["map"]

        other, restored = load_floor(base, resumed)
        leather, = restored["bag"]
        request(base, other + "/items/equip", {"handle": leather["handle"], "slot": 0})
        restarted = request(base, other + "/save", binary_response=True)
        check_native_floor(restarted, "--check-shade-worn767")
        direct, first = load_floor(base, worn)
        via_restart, second = load_floor(base, restarted)
        assert first == second and not first["bag"]
        # This fixture retains the former handle in the empty bag's unused first slot.
        a = request(base, direct + "/save", binary_response=True)
        b = request(base, via_restart + "/save", binary_response=True)
        assert a[0x4e6:0x4e8] == item["handle"].to_bytes(2, "little")
        assert b[0x4e6:0x4e8] == leather["handle"].to_bytes(2, "little")
        assert a[:0x4e6] == b[:0x4e6] and a[0x4e8:] == b[0x4e8:]
        assert request(base, direct + "/move", {"action": 7}) == request(base, via_restart + "/move", {"action": 7})
    finally:
        stop_server(process)
    check_adult_white_dragon(worn)


def check_adult_white_dragon(saved):
    turns = check_native_floor(saved, "--check-shade-adult767")["turns"]
    assert all(turn["health"] == 47 for turn in turns)
    assert turns[-2]["messages"] == ["The Magic Arrow hit the Adult White Dragon!", "The Adult White Dragon is dead!"]
    assert turns[-1]["experience"] == 822
    floor = replay_turns(saved, turns)
    assert floor == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-adult822.sav.gz").read_bytes())
    pickup = check_native_floor(floor, "--check-shade-copper822")
    process, base = start_server()
    try:
        game, before = load_floor(base, floor)
        result = request(base, game + "/items/get", {})
        assert result["messages"] == pickup["messages"] == ["2169 pieces of Copper"]
        state = result["state"]
        assert state["wallet"] == before["wallet"] + 2169 and not state["bag"] and not state["ground"]
        assert state["clock"] == before["clock"]
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == pickup["map"]
        stream = request(base, game + "/save", binary_response=True)
        assert bytes.fromhex(pickup["item"]) in stream
        _, restored = load_floor(base, stream)
        assert restored["wallet"] == 2169 and not restored["ground"]
        turns = check_native_floor(stream, "--check-shade-east822")["turns"]
        restarted = replay_turns(stream, turns)
        for turn in turns:
            if "spell" in turn:
                request(base, game + "/spells/cast", {"index": turn["spell"]})
            else:
                request(base, game + "/move", {"action": turn["action"]})
        shield = request(base, game + "/save", binary_response=True)
        assert shield == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-iron822.sav.gz").read_bytes())
        native = check_native_floor(shield, "--check-shade-iron822")
        game, before = load_floor(base, shield)
        assert before == load_floor(base, restarted)[1]
        assert [item["name"] for item in before["ground"]] == ["Large Iron Shield"]
        unchanged = request(base, game + "/save", binary_response=True)
        refused = request(base, game + "/items/get", {})
        assert refused["messages"] == native["messages"] == ["There's no room in your Small Pack"]
        assert refused["state"] == before
        assert request(base, game + "/save", binary_response=True) == unchanged

        hand = check_native_floor(shield, "--check-shade-hand822")
        taken = request(base, game + "/items/take-to-free-hand", {})
        assert taken["messages"] == hand["messages"] == ["Large Iron Shield"]
        held = taken["state"]
        assert not held["ground"] and not held["bag"] and held["clock"] == before["clock"]
        assert hashlib.sha256(base64.b64decode(held["map"])).hexdigest() == hand["map"]
        assert bytes.fromhex(hand["item"]) in request(base, game + "/save", binary_response=True)
        equipped = request(base, game + "/items/equip", {"handle": held["freeHand"]["handle"], "slot": 5})
        assert equipped["messages"] == ["You feel protected!", "Equipped."]
        assert equipped["state"]["freeHand"] is None
        worn = request(base, game + "/save", binary_response=True)
        assert worn == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-shield822.sav.gz").read_bytes())
        native = check_native_floor(worn, "--check-shade-shield822")
        assert hashlib.sha256(base64.b64decode(equipped["state"]["map"])).hexdigest() == native["map"]
    finally:
        stop_server(process)
    check_clumsiness_potion(worn)


def check_clumsiness_potion(saved):
    turns = check_native_floor(saved, "--check-shade-approach822")["turns"]
    floor = replay_turns(saved, turns)
    assert floor == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-flask822.sav.gz").read_bytes())
    pickup = check_native_floor(floor, "--check-shade-flask822")
    process, base = start_server()
    try:
        game, _ = load_floor(base, floor)
        result = request(base, game + "/items/get", {})
        assert result["messages"] == pickup["messages"] == ["A Potion"]
        carried = request(base, game + "/save", binary_response=True)
        assert bytes.fromhex(pickup["item"]) in carried
        native = check_native_floor(carried, "--check-shade-drink822")
        game, before = load_floor(base, carried)
        potion, = before["bag"]
        used = request(base, game + "/items/use", {"handle": potion["handle"]})
        assert used["messages"] == native["messages"] == ["You feel clumsier!"]
        state = used["state"]
        assert not state["bag"] and not state["ground"]
        assert state["clock"] == native["clock"] == before["clock"] + 100
        assert base64.b64decode(state["attributes"]).hex() == native["attributes"] == "3c3c3c323c3c3c2e"
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == native["map"]
        stream = request(base, game + "/save", binary_response=True)
        offset = int.from_bytes(stream[12:14], "little") + 60
        assert stream[offset:offset+4].hex() == native["rng"]
        _, restored = load_floor(base, stream)
        assert restored["attributes"] == state["attributes"] and not restored["bag"]
    finally:
        stop_server(process)
    check_southern_staff(floor)


def check_southern_staff(saved):
    turns = check_native_floor(saved, "--check-shade-south822")["turns"]
    floor = replay_turns(saved, turns)
    pickup = check_native_floor(floor, "--check-shade-staff822")
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        for turn in turns:
            request(base, game + "/move", {"action": turn["action"]})
        assert request(base, game + "/save", binary_response=True) == floor
        result = request(base, game + "/items/get", {})
        assert result["messages"] == pickup["messages"] == ["Staff"]
        assert hashlib.sha256(base64.b64decode(result["state"]["map"])).hexdigest() == pickup["map"]
        carried = request(base, game + "/save", binary_response=True)
        assert bytes.fromhex(pickup["item"]) in carried
        assert carried == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-staff822.sav.gz").read_bytes())
    finally:
        stop_server(process)
    north = replay_turns(carried, check_native_floor(carried, "--check-shade-north822")["turns"])
    process, base = start_server()
    try:
        game, _ = load_floor(base, carried)
        for action in (2, 1, 1):
            request(base, game + "/move", {"action": action})
        assert request(base, game + "/save", binary_response=True) == north
        picked = request(base, game + "/items/get", {})["state"]
        staff, potion = picked["bag"]
        assert picked["identifyStaffHandles"] == [staff["handle"]]
        both = request(base, game + "/save", binary_response=True)
        for invalid in (None, 65535):
            try:
                request(base, game + "/items/use", {"handle": staff["handle"], "targetHandle": invalid})
            except RuntimeError as error:
                assert "HTTP 400" in str(error)
            else:
                raise AssertionError("Invalid staff target accepted")
            assert request(base, game + "/save", binary_response=True) == both
        for case in ("cancel822", "use822"):
            native = check_native_floor(both, "--check-shade-" + case)
            if case == "cancel822":
                branch, loaded = load_floor(base, both)
                handle, target = loaded["bag"][0]["handle"], 0
            else:
                branch, handle, target = game, staff["handle"], potion["handle"]
            used = request(base, branch + "/items/use", {"handle": handle, "targetHandle": target})
            state = used["state"]
            assert used["messages"] == native["messages"] == (["Potion of Lose Strength"] if target else [])
            assert state["bag"][1]["name"] == ("Potion of Lose Strength" if target else "A Potion")
            assert state["clock"] == native["clock"] == 119808 and state["mana"] == native["mana"] == 22
            assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == native["map"]
            stream = request(base, branch + "/save", binary_response=True)
            assert bytes.fromhex(native["staff"]) in stream
            offset = int.from_bytes(stream[12:14], "little") + 60
            assert stream[offset:offset+4].hex() == native["rng"]
        assert stream == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-identify822.sav.gz").read_bytes())
    finally:
        stop_server(process)
    turns = check_native_floor(stream, "--check-shade-lure822")["turns"]
    assert turns[2]["storyPage"] == 23 and turns[2]["messages"] == ["Your swing goes wide!", "Surtur opens a gate!"]
    assert (turns[3]["x"], turns[3]["y"]) == (44, 43)
    assert (turns[-1]["x"], turns[-1]["y"], turns[-1]["health"], turns[-1]["mana"]) == (46, 43, 47, 17)
    escaped = replay_turns(stream, turns)
    assert escaped == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-lure822.sav.gz").read_bytes())
    check_throne_traps(escaped)


def check_throne_traps(saved):
    repeat = check_native_floor(saved, "--check-shade-ne822")["turns"]
    assert [t["health"] for t in repeat] == [43, 41, 41, 41]
    assert [t["messages"] for t in repeat] == [
        ["You are hit by an arrow!"], ["You trigger a hidden glyph!", "You are hit by Lightning!"],
        ["You are barely missed by an arrow!"], []]
    replay_turns(saved, repeat)
    east = check_native_floor(saved, "--check-shade-eastgate822")["turns"]
    assert east[:2] == repeat[:2]
    assert (east[-1]["x"], east[-1]["y"], east[-1]["health"]) == (56, 41, 47)
    healed = replay_turns(saved, east)
    assert healed == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-eastgate822.sav.gz").read_bytes())
    pursuit = check_native_floor(healed, "--check-shade-giant822")["turns"]
    assert all(turn["messages"][0] == "The Cold Bolt hit the Fire Giant!" for turn in pursuit[1:10:2])
    assert (pursuit[10]["x"], pursuit[10]["y"], pursuit[10]["health"]) == (47, 40, 23)
    assert pursuit[13]["health"] == 47 and pursuit[-1]["mana"] == 12
    recovered = replay_turns(healed, pursuit)
    assert recovered == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-giant822.sav.gz").read_bytes())
    check_giant_escape(recovered)


def check_giant_escape(saved):
    stand = check_native_floor(saved, "--check-shade-stand822")["turns"]
    assert stand[-1]["health"] == 16
    replay_turns(saved, stand, final_icons=(47, 41, [27, 351]))
    escape = check_native_floor(saved, "--check-shade-ember822")["turns"]
    assert escape[:3] == stand[:3]
    assert escape[-5]["messages"][-1] == "The Fire Elemental is dead!"
    assert (escape[-1]["health"], escape[-1]["experience"]) == (47, 882)
    healed = replay_turns(saved, escape)
    assert healed == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-ember822.sav.gz").read_bytes())
    west = check_native_floor(healed, "--check-shade-west882")["turns"]
    assert (west[-1]["x"], west[-1]["y"], west[-1]["mana"]) == (18, 31, 17)
    floor = replay_turns(healed, west)
    assert floor == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-west882.sav.gz").read_bytes())

    check_west_sword(floor)


def check_west_sword(floor):
    pickup = check_native_floor(floor, "--check-shade-sword882")
    process, base = start_server()
    try:
        game, _ = load_floor(base, floor)
        picked = request(base, game + "/items/get", {})
        assert picked["messages"] == pickup["messages"] == ["Bastard Sword"]
        assert hashlib.sha256(base64.b64decode(picked["state"]["map"])).hexdigest() == pickup["map"]
        staff, potion, sword = picked["state"]["bag"]
        carried = request(base, game + "/save", binary_response=True)
        assert bytes.fromhex(pickup["item"]) in carried
        native = check_native_floor(carried, "--check-shade-identify882")
        used = request(base, game + "/items/use", {"handle": staff["handle"], "targetHandle": sword["handle"]})
        state = used["state"]
        assert used["messages"] == native["messages"]
        assert state["bag"][2]["name"] == "Enchanted Bastard Sword"
        assert state["bag"][1] == potion
        assert state["clock"] == native["clock"] == 123633
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == native["map"]
        stream = request(base, game + "/save", binary_response=True)
        assert bytes.fromhex(native["staff"]) in stream
        offset = int.from_bytes(stream[12:14], "little") + 60
        assert stream[offset:offset+4].hex() == native["rng"]
        assert stream == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-sword882.sav.gz").read_bytes())
    finally:
        stop_server(process)
    fight = check_native_floor(stream, "--check-shade-crash882")["turns"]
    assert fight[0]["messages"] == ["You find a secret door!"]
    assert fight[-9]["messages"][-1] == "The Fire Giant falls dead with a mighty crash!"
    assert (fight[-9]["health"], fight[-9]["experience"], fight[-1]["health"]) == (2, 957, 47)
    recovered = replay_turns(stream, fight)
    assert recovered == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-crash957.sav.gz").read_bytes())
    check_giant_loot(recovered)


def check_giant_loot(saved):
    floor = replay_turns(saved, check_native_floor(saved, "--check-shade-step957")["turns"])
    native = check_native_floor(floor, "--check-shade-pile957")
    process, base = start_server()
    try:
        game, before = load_floor(base, floor)
        pickup = request(base, game + "/items/get", {})
        state = pickup["state"]
        assert pickup["messages"] == native["messages"] == ["Mace", "A Scroll", "Small Meteoric Steel Shield"]
        assert state["bag"][:3] == before["bag"] and not state["ground"]
        assert [item["name"] for item in state["bag"][3:]] == native["messages"]
        assert state["clock"] == before["clock"] == 125337
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == native["map"]
        carried = request(base, game + "/save", binary_response=True)
        assert all(bytes.fromhex(record) in carried for record in native["loot"])
        assert carried == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-pile957.sav.gz").read_bytes())
    finally:
        stop_server(process)
    turns = check_native_floor(carried, "--check-shade-corridor957")["turns"]
    assert turns[-5]["messages"][-1] == "The Fire Giant falls dead with a mighty crash!"
    assert (turns[-5]["experience"], turns[-1]["health"]) == (1032, 47)
    escaped = replay_turns(carried, turns)
    assert escaped == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-corridor1032.sav.gz").read_bytes())
    ice = check_native_floor(escaped, "--check-shade-ice1032")["turns"]
    assert ice[5]["messages"] == ["You carefully skirt the pit."]
    assert ice[-9]["messages"][-1] == "The Fire Elemental is dead!"
    assert (ice[-1]["experience"], ice[-1]["health"], ice[-1]["mana"]) == (1092, 47, 10)
    healed = replay_turns(escaped, ice)
    assert healed == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-ice1092.sav.gz").read_bytes())
    gates = check_native_floor(healed, "--check-shade-gate1092")["turns"]
    assert [turn["messages"] for turn in gates[:3]] == [["Surtur opens a gate!"]] * 3
    assert (gates[-1]["x"], gates[-1]["y"]) == (3, 23)
    north = replay_turns(healed, gates)
    assert north == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-gates1092.sav.gz").read_bytes())
    east = check_native_floor(north, "--check-shade-east1092")["turns"]
    assert (east[9]["x"], east[9]["y"], east[9]["clock"]) == (11, 13, 128805)
    chamber = replay_turns(north, east)
    assert chamber == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-east1092.sav.gz").read_bytes())
    hammer = check_native_floor(chamber, "--check-shade-hammer1092")["turns"]
    assert hammer[-9]["messages"][-1] == "The Fire Giant falls dead with a mighty crash!"
    assert (hammer[-9]["health"], hammer[-1]["health"], hammer[-1]["experience"]) == (4, 47, 1167)
    recovered = replay_turns(chamber, hammer)
    assert recovered == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-hammer1167.sav.gz").read_bytes())
    check_skipped_level_26(recovered)


def check_skipped_level_26(saved):
    turns = check_native_floor(saved, "--check-shade-up1167")["turns"]
    assert [(t["nativeLevel"], t["x"], t["y"]) for t in turns[-2:]] == [(26, 9, 36), (27, 17, 25)]
    # Replay the clock sampled by the published Firefox build when it generated Level 26.
    landing = replay_turns(saved, turns[:-1], clock="2026-12-19T06:46:04Z")
    assert landing == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-up1167.sav.gz").read_bytes())
    replay_turns(landing, turns[-1:])
    dark = check_native_floor(landing, "--check-shade-dark1167")["turns"]
    assert [turn["mana"] for turn in dark[-7::2]] == [8, 6, 2, 0]
    assert dark[-5]["attributes"] == "3c3c3c323c393c32"
    assert dark[-1]["messages"][-1] == "The Dark Wraith is destroyed!"
    assert dark[-1]["experience"] == 1217
    cleared = replay_turns(landing, dark)
    assert cleared == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-dark1217.sav.gz").read_bytes())
    wolf = check_native_floor(cleared, "--check-shade-wolf1217")["turns"]
    assert wolf[-1]["messages"][-1] == "The White Wolf is dead!"
    assert wolf[-1]["experience"] == 1245
    recovered = replay_turns(cleared, wolf)
    assert recovered == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-wolf1245.sav.gz").read_bytes())
    turns = check_native_floor(recovered, "--check-shade-marble1245")["turns"]
    corner = replay_turns(recovered, turns)
    assert corner == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-marble1245.sav.gz").read_bytes())
    turns = check_native_floor(corner, "--check-shade-rank7-26")["turns"]
    assert turns[-1]["messages"][-3:] == ["Welcome to Level 7", "You learn the spell of Lightning Bolt", "The Animated Marble Statue is dead!"]
    statue = replay_turns(corner, turns)
    assert statue == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-statue1297.sav.gz").read_bytes())
    turns = check_native_floor(statue, "--check-shade-lightning1297")["turns"]
    assert turns[-1]["messages"] == ["The Lightning Bolt expodes in midair!"]
    assert replay_turns(statue, turns) == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-lightning1297.sav.gz").read_bytes())
    turns = check_native_floor(statue, "--check-shade-bull1297")["turns"]
    assert turns[-1]["messages"][0] == "The Lightning Bolt hit the Bull-Man!"
    assert replay_turns(statue, turns) == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-bull1297.sav.gz").read_bytes())
    plate = replay_turns(statue, check_native_floor(statue, "--check-shade-plate1297")["turns"])
    assert plate == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-plate1297.sav.gz").read_bytes())
    turns = check_native_floor(plate, "--check-shade-trap1297")["turns"]
    assert turns[-1]["messages"] == ["You trigger a hidden glyph!"]
    assert turns[-1]["health"] == 22
    glyph = replay_turns(plate, turns)
    assert glyph == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-glyph1297.sav.gz").read_bytes())
    fight = check_native_floor(glyph, "--check-shade-vamp1297")["turns"]
    assert fight[4]["messages"][1:3] == ["The Vampire touches you!", "You resist the attack!"]
    assert fight[-1]["messages"] == ["The Magic Arrow hit the Vampire!", "The Vampire is destroyed!"]
    assert (fight[-1]["maximumHealth"], fight[-1]["experience"]) == (36, 1362)
    vampire = replay_turns(glyph, fight)
    assert vampire == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-vamp1362.sav.gz").read_bytes())
    for case, size in (("gate1362", 1), ("pair1362", 2)):
        gated = check_native_floor(vampire, "--check-shade-" + case)["turns"]
        assert len(gated[-4]["summons"]) == size
        assert replay_turns(vampire, gated) == gzip.decompress(Path(__file__).with_name("fixtures").joinpath(f"shade-{case}.sav.gz").read_bytes())
    spent = check_native_floor(vampire, "--check-shade-spent1362")["turns"]
    rendered = replay_turns(vampire, spent, final_icons=(41, 4, [27, 351]))
    assert rendered == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-spent1362.sav.gz").read_bytes())
    retreat = check_native_floor(vampire, "--check-shade-fiend1362")["turns"]
    assert sum("The Lightning Bolt hit the Abyss Fiend!" in turn["messages"] for turn in retreat) == 2
    retreated = replay_turns(vampire, retreat)
    assert retreat[-1]["fiend"] == [41, 4, 105]
    assert retreated == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-fiend1362.sav.gz").read_bytes())
    pursuit = check_native_floor(retreated, "--check-shade-pursuit1362")["turns"]
    assert pursuit[-1]["fiend"] == [35, 11, 60]
    assert replay_turns(retreated, pursuit) == gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-pursuit1362.sav.gz").read_bytes())
    refusal = check_native_floor(plate, "--check-shade-heavy1297")
    process, base = start_server()
    try:
        game, state = load_floor(base, plate)
        assert state["ground"][0]["name"] == "Suit of Meteoric Steel Plate Armor"
        before = request(base, game + "/save", binary_response=True)
        # CASTLE2 reloads only the live timed effects, discarding spare list capacity.
        effects = struct.unpack_from("<I", plate, 16)[0] + 12
        assert struct.unpack_from("<HH", plate, effects) == (42, 46)
        expected = bytearray(plate)
        struct.pack_into("<H", expected, effects + 2, 42)
        assert before == expected
        assert request(base, game + "/items/get", {})["messages"] == refusal["messages"] == ["It's too heavy for your Small Pack"]
        assert request(base, game + "/save", binary_response=True) == before
        removed = request(base, game + "/items/unequip", {"slot": 0})
        assert removed["messages"] == ["Your Episode Two bag cannot hold that equipment."]
        assert request(base, game + "/save", binary_response=True) == before

        weapon = next(item for item in state["equipment"] if item["slot"] == 2)
        packed = request(base, game + "/items/unequip", {"slot": 2})["state"]
        assert packed["clock"] == state["clock"] + 50
        assert any(item["handle"] == weapon["handle"] for item in packed["bag"])
        armed = request(base, game + "/items/equip", {"slot": 2, "handle": weapon["handle"]})["state"]
        assert armed["clock"] == packed["clock"] + 100
        assert armed["equipment"] == state["equipment"] and armed["bag"] == state["bag"]
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        game, restored = load_floor(base, before)
        assert restored == state
        assert request(base, game + "/save", binary_response=True) == before
    finally:
        stop_server(process)


def check_chain_mail(saved):
    turns = check_native_floor(saved, "--check-shade-south602")["turns"]
    assert turns[-2]["messages"] == ["You are hit by a dart!"]
    floor = replay_turns(saved, turns)
    pickup = check_native_floor(floor, "--check-shade-mail602")
    process, base = start_server()
    try:
        game, _ = load_floor(base, floor)
        result = request(base, game + "/items/get", {})
        assert result["messages"] == pickup["messages"] == ["Suit of Chain Mail"]
        assert hashlib.sha256(base64.b64decode(result["state"]["map"])).hexdigest() == pickup["map"]
        assert bytes.fromhex(pickup["item"]) in request(base, game + "/save", binary_response=True)
        armor, = result["state"]["bag"]
        assert armor["canEquip"] and armor["equipmentSlots"] == [0]
        result = request(base, game + "/items/equip", {"handle": armor["handle"], "slot": 0})
        assert result["messages"] == ["You feel less protected!", "Equipped."]
        state = result["state"]
        assert state["clock"] == 110808 and not state["bag"]
        worn = request(base, game + "/save", binary_response=True)
        native = check_native_floor(worn, "--check-shade-worn602")
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == native["map"]
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        game, restored = load_floor(base, worn)
        gear = restored["equipment"][0]
        assert gear["name"] == "Cursed Suit of Chain Mail" and not gear["canRemove"]
        assert not restored["bag"] and restored["map"] == state["map"]
        assert gear["removalBlockedByCurse"]
        before = request(base, game + "/save", binary_response=True)
        refused = request(base, game + "/items/unequip", {"slot": 0})
        assert refused["messages"] == ["It's cursed! You can't move it!"]
        assert refused["state"] == restored
        assert request(base, game + "/save", binary_response=True) == before
    finally:
        stop_server(process)


def check_statue_seven():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-statue7.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '1e392066095fa50bafd17fe44047f479d42a59d59ec35368d0c142adae394474'
    for suffix in ('-death', '-shield', ''):
        turns = check_native_floor(saved, '--check-shade-statue7' + suffix)['turns']
        if suffix:
            assert turns[-1]['health'] == 0
        else:
            assert turns[-1]['messages'][-1] == 'The Animated Wooden Statue is dead!'
            assert (turns[-1]['experience'], turns[-1]['health']) == (89, 20)
        replay_turns(saved, turns)


def check_return_five():
    fixtures = Path(__file__).with_name('fixtures')
    saved = gzip.decompress((fixtures / 'shade-return5.sav.gz').read_bytes())
    turns = check_native_floor(saved, '--check-shade-return5')['turns']
    assert (turns[-1]['x'], turns[-1]['y'], turns[-1]['clock']) == (27, 55, 35801)
    replay_turns(saved, turns)
    # The live clock varies the next landing. Compare the entire original 1088:03e0 frame.
    landing = gzip.decompress((fixtures / 'shade-terrain30-6.sav.gz').read_bytes())
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
        frame = request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations']
        fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
        draws = [[op[key] for key in fields] for op in frame]
        assert hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest() == (
            '6f7451f5b9b2325ada38b69ded252ba32277d9b7fdafc91a12cd496d09cb3c44')
    finally:
        stop_server(process)


def check_door_four():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-door4.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'e6c929e011813285f4658b19b571cd56488bd2866a5ffbd282843a9b5d280ff2'
    turns = check_native_floor(saved, '--check-shade-door4')['turns']
    assert len(turns) == 24 and turns[-1]['learn'] == 5
    promoted = replay_turns(saved, turns)
    fight = check_native_floor(promoted, '--check-shade-goblin4')['turns']
    assert fight[30]['experience'] == 72 and fight[30]['messages'][-1] == 'The Goblin Fighter is dead!'
    cleared = replay_turns(promoted, fight[:31])
    assert [(turn['clock'], turn['health']) for turn in fight[38:40]] == [(26976, 25), (27001, 24)]
    assert (fight[-1]['x'], fight[-1]['y'], fight[-1]['clock']) == (23, 42, 27101)
    replay_turns(cleared, fight[31:])


def check_fall_four():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-fall4.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '37946abc02047a9a6a5f8e120731605ede06a28171f075e1dfee77fb0ef05029'
    turns = check_native_floor(saved, '--check-shade-fall4')['turns']
    assert turns[-1]['nativeLevel'] == 6 and turns[-1]['messages'] == ['You fall through a trap door!']
    clock = '2026-10-23T10:20:30+00:00'
    landing = replay_turns(saved, turns, clock=clock)
    descent = check_native_floor(landing, '--check-shade-afterfall6')['turns']
    assert descent[-1]['nativeLevel'] == 7
    seventh = replay_turns(landing, descent, clock=clock)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
        state = loaded['state']
        assert (state['level'], state['x'], state['y'], state['clock'], state['health'], state['mana']) == (6, 27, 2, 3126, 11, 7)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == turns[-1]['map']
        game = '/api/2/games/' + loaded['id']
        request(base, game + '/scene')
        restored = request(base, '/api/2/games/load', seventh, 'application/octet-stream')['state']
        assert (restored['level'], restored['x'], restored['y'], restored['clock']) == (7, 18, 1, 3176)
        assert hashlib.sha256(base64.b64decode(restored['map'])).hexdigest() == descent[-1]['map']
        table = int.from_bytes(seventh[28:32], 'little')
        assert [i for i in range(28) if any(seventh[table+4*i:table+4*i+4])] == [4, 6, 7]
        # Flip only the triggered bit in the Level 4 trap record.
        table = int.from_bytes(landing[28:32], 'little')
        start = int.from_bytes(landing[table+16:table+20], 'little')
        end = int.from_bytes(landing[table+24:table+28], 'little')
        record = bytes.fromhex('000008618b000000')
        assert landing.count(record, start, end) == 1
        invalid = bytearray(landing)
        invalid[landing.index(record, start, end) + 4] = 11
        try:
            request(base, '/api/2/games/load', invalid, 'application/octet-stream')
        except RuntimeError as error:
            assert 'HTTP 400' in str(error) and 'Unexpected inactive cache' in str(error)
        else:
            raise AssertionError('Accepted a skipped floor without a triggered trapdoor')
    finally:
        stop_server(process)


def check_day_six():
    fixtures = Path(__file__).with_name("fixtures")
    for level, count, end in ((6, 15, (5, 34, 12301, 11)), (7, 40, (4, 54, 13326, 6))):
        landing = gzip.decompress((fixtures / f"shade-armed{level}.sav.gz").read_bytes())
        approach = json.loads(gzip.decompress((fixtures / f"shade-armed{level}.json.gz").read_bytes()))
        assert len(approach) == count
        assert tuple(approach[-1][k] for k in ("x", "y", "clock", "health")) == end
        replay_turns(landing, approach)

    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-day6.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '024935d2d2216f12f15563aa79b6c4109bfa3b6f8bc83f53fedfbcdbdcdb2c06'
    turns = check_native_floor(saved, '--check-shade-day6')['turns']
    assert turns[0]['messages'] == ['You hear somebody screaming for help!']
    replay_turns(saved, turns, clock="2026-10-23T10:20:30+00:00")


def check_armed_ten():
    fixtures = Path(__file__).with_name("fixtures")
    pursuit = gzip.decompress((fixtures / "shade-pursuit10.sav.gz").read_bytes())
    chase = json.loads(gzip.decompress((fixtures / "shade-pursuit10.json.gz").read_bytes()))
    assert len(chase) == 5 and (chase[-1]["clock"], chase[-1]["health"]) == (25174, -11)
    replay_turns(pursuit, chase, check_death_frame=True)
    landing = gzip.decompress((fixtures / "shade-armed10.sav.gz").read_bytes())
    turns = json.loads(gzip.decompress((fixtures / "shade-armed10.json.gz").read_bytes()))
    assert len(turns) == 5 and (turns[-1]["clock"], turns[-1]["health"]) == (25174, -3)
    stair = json.loads(gzip.decompress((fixtures / "shade-stair10.json.gz").read_bytes()))
    assert len(stair) == 1 and stair[0]["action"] == 9
    replay_turns(landing, stair, check_death_frame=True)
    rest = json.loads(gzip.decompress((fixtures / "shade-rest10.json.gz").read_bytes()))
    assert len(rest) == 1 and rest[0]["action"] == 42
    replay_turns(landing, rest, check_death_frame=True)
    # CASTLE2 1088:03e0 draws icon 8 at (42,49) and repaints the Dust Elemental.
    replay_turns(landing, turns, check_death_frame=True, scene_checks={
        25100: "b5a93d5caf18942ebbb149c1a8867bc2298a5afe61cdab03e8f1136ce39a02a7"})


def check_armed_nine():
    fixtures = Path(__file__).with_name("fixtures")
    landing = gzip.decompress((fixtures / "shade-armed9.sav.gz").read_bytes())
    turns = json.loads(gzip.decompress((fixtures / "shade-armed9.json.gz").read_bytes()))
    assert len(turns) == 36 and (turns[-1]["clock"], turns[-1]["health"]) == (18431, -5)
    passage = json.loads(gzip.decompress((fixtures / "shade-pass9.json.gz").read_bytes()))
    assert len(passage) == 50 and (passage[-1]["clock"], passage[-1]["health"]) == (24952, 1)
    dust = json.loads(gzip.decompress((fixtures / "shade-dust9.json.gz").read_bytes()))
    assert len(dust) == 36 and (dust[-1]["clock"], dust[-1]["health"]) == (19294, -2)
    hobgoblin = json.loads(gzip.decompress((fixtures / "shade-hob9.json.gz").read_bytes()))
    assert len(hobgoblin) == 38 and (hobgoblin[-1]["clock"], hobgoblin[-1]["health"]) == (20193, -2)
    replay_turns(landing, hobgoblin, check_death_frame=True, scene_checks={
        20119: "7a28b8f9fadde0b24327602cc25bf36825691f632fd41ad922dd2723669de34c"})
    replay_turns(landing, dust, check_death_frame=True)
    replay_turns(landing, passage)
    replay_turns(landing, turns, check_death_frame=True)


def check_armed_eight():
    fixtures = Path(__file__).with_name("fixtures")
    landing = gzip.decompress((fixtures / "shade-armed8.sav.gz").read_bytes())
    turns = json.loads(gzip.decompress((fixtures / "shade-armed8.json.gz").read_bytes()))
    assert len(turns) == 20 and (turns[-1]["clock"], turns[-1]["health"]) == (13901, -3)
    delayed = json.loads(gzip.decompress((fixtures / "shade-gas8.json.gz").read_bytes()))
    assert len(delayed) == 24 and delayed[-1]["clock"] == 14624
    passage = json.loads(gzip.decompress((fixtures / "shade-pass8.json.gz").read_bytes()))
    assert len(passage) == 28 and (passage[-1]["clock"], passage[-1]["health"]) == (16986, 11)
    replay_turns(landing, passage)
    # CASTLE2 1088:03e0 mirrors the wolf over blank terrain on the unseen stair.
    replay_turns(landing, delayed, scene_checks={14512: "f396d243827edc04514abd372a8bff53d9bce7a7898f161e255a1cd7ba9ccff6"})
    replay_turns(landing, turns, check_death_frame=True)


def check_bear_seven():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-bear7.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'eff27cf1699338309b2d5ac88c26b8f49fda5cb36d83c6e5fa8a3f0c1027efb8'
    turns = check_native_floor(saved, '--check-shade-bear7')['turns']
    assert turns[-1]['health'] == -3 and turns[-1]['messages'][-1] == 'The Walking Corpse hits you!'
    replay_turns(saved, turns)


def check_shelter_twenty_six():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-pursuit1362.sav.gz').read_bytes())
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        for _ in range(2):
            request(base, game + '/move', {'action': 7})
        # CASTLE2 4:04a4 action 80 runs until interrupted. The HTTP path yields every 600 ticks.
        for count, clock, mana, rng, digest in [
            (182, 248817, 6, '9a8b3ad6', '79699fc39cd6e4a445cbe1a3d1e108db516ff4a05899d4415ae45fbf461b3788'),
            (113, 316317, 9, '5de65283', '24163b3ae71ab8b6676079a54a68770cb3c353f2e18dc92a48a590996e559b68'),
        ]:
            request(base, game + '/spells/cast', {'index': 4})
            for i in range(count):
                result = request(base, game + '/move', {'action': 80})
                assert result['restPending'] == (i < count - 1), (i, result.get('message'))
            state = result['state']
            assert result['message'] == 'You are interrupted!'
            assert (state['clock'], state['health'], state['mana']) == (clock, 36, mana)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
            stream = request(base, game + '/save', binary_response=True)
            offset = int.from_bytes(stream[12:14], 'little') + 60
            assert stream[offset:offset+4].hex() == rng
    finally:
        stop_server(process)
    # The Bull-Man reaches (35,10) on step three and retains only the column.
    corridor = [
        (6, 35, 10, '79fc7a21', '33e7047ad27d4a4c2937e8c41e58bbd6f3f1a4ab033ffa6f52f1e8cbe7d54151'),
        (6, 34, 11, 'a42fbde8', 'cd731acc00da62157fdc0d732bd212411fddafda60155f905645eb4ffd8c2895'),
        (6, 33, 12, 'fe3c234a', 'ab2d8415544b2c5558bf41175786b48ea09f4751038b6e3773a2d438909211b1'),
        (6, 32, 13, '7ce612dd', 'e0a4c7ee0843c718c8255f3b0629136dfc1c63d4893aa43c31cd6af7c6c92f80'),
        (7, 31, 13, '69ba76de', 'e3b7675c68c51fdd49f7979f84ba5c7ea9daac3c5cb52db0cdd684202eb812a3'),
        (7, 30, 13, '60d78770', '07abfaeb4e3564340f08a1deadbed348c3268642b35ff07932def8508a61027c'),
        (7, 29, 13, '3d90411c', '2b1c2e74c8dec3aff88cbaa0bc84ff284ae64fc7b3c9c65d1beb5d43f3b5ff2b'),
        (7, 28, 13, 'b82d84b1', 'e6429a694e9b0c47e3e76f7a6a49fb0a76f0e54183e36f4e9fbff4fe0d2f1ef0'),
        (7, 27, 13, '10dfa1f7', '17cf2820a3d6f32bf0129bc35a69a882b22c766d7dffc4314c026c538a7dfaf1'),
        (7, 26, 13, '684b3e9c', 'fba12e0acbd656cdc3fcf6e5b293d6e90604ea51ac701914ab79fc04b387e33b'),
        (7, 25, 13, 'c183d677', 'e6ccb70429f58400f873fe09fb80ff35633d217ea4cb09a05c1ca48a0be2e9de'),
        (6, 24, 14, '1d2a67bc', '57a17f301cd0309b3d2e5a4d963cadb20324e9dfcafab45b3d4d78ae05a06a86'),
        (6, 23, 15, '649abb44', '8ca2cfa753a754cbe3ad7b0d5bd41b83dc36ab05146371909b2828dfe23ecf20'),
    ]
    replay_turns(stream, [
        dict(action=action, x=x, y=y, clock=316317 + 36*i, health=36, mana=9,
             rng=rng, map=digest, messages=[])
        for i, (action, x, y, rng, digest) in enumerate(corridor, 1)
    ] + [
        dict(action=6, x=23, y=15, clock=316835, health=22, mana=9, rng='051bde39',
             map='e6b811579c0f031b09998f5eb72cc603030ffa001a8f46222937ce8036def1f1',
             messages=['You missed the Very Old White Dragon!', 'The Very Old White Dragon lashes you!',
                       'The Very Old White Dragon tramples you!']),
        dict(action=6, x=23, y=15, clock=316885, health=-4, mana=9,
             map='d3d8ce99e4854277adafa607a98e0286229376f82d3c24fae83dfdfda27318d0',
             messages=['You missed the Very Old White Dragon!', 'The Very Old White Dragon bites you!',
                       'The Very Old White Dragon attacks you 2 times and claws you 1 time!']),
    ], check_death_frame=True)
    # The second staircase returns to the cached floor outside Surtur's reach.
    detour = [
        (None, 31, 20, 316511, 8, '540811fe', '90da7aa4677abaa1af231d0d91cc21beea94582e03e2126ad6ea773834c9ed64'),
        (5, 31, 21, 316547, 8, '60d78770', '96448a11cc8031547b961a4dfbf70aa2e503d078ba213e5a414997b710ca7e2d'),
        (5, 31, 22, 316583, 8, 'da991085', '316fbe1916dda7e1fb32f069254063a2ffa8cc70d99788cebea922455684ddf6'),
        (5, 31, 23, 316619, 8, '4b24ea04', 'ca1a7bf2c3e42b30f220f4dbb3fedaa7f12940e67c92531c8fe83c651da4712f'),
        (7, 30, 23, 316655, 8, '474cf0e5', '5a1144e37fafcbb1206fa7409f7a563df6107854e10771a02a4df59b98e73f25'),
        (7, 29, 23, 316691, 8, '03aa55a4', 'd22de92ea26ad2e18655030af56cf5642abc343d011de9c745cd09e9b5050129'),
        (7, 28, 23, 316727, 8, 'b43da5ea', 'd41046be00d8abe7697c0f7a37675eba520bd6bcbf9e2841b55725149e568235'),
        (7, 27, 23, 316763, 8, '8e4e395f', '862c06911f8ddbd10d71c16897965fd8b524e625c0b457a4389aa2ce133d4de1'),
        (None, 18, 22, 316813, 7, 'a63ec018', '9345742fd12727f5fb907720ac1e0c324de3cbd802e0921ff8b1b9204c3b2cee'),
        (None, 14, 28, 316863, 6, 'b1938f37', '9884ffdf8cbc6c7673a2f10e4b9702ba82ede0622f668f8dc71f8b69bad16ddb'),
        (None, 5, 34, 316913, 5, '14237e72', 'ddc2f8c1f833f1ae66acd411dc7229f17d33e6e6703a1cca7565c6d7f4155973'),
        (4, 6, 35, 316949, 5, '9bafbf7a', '7240046b3c6fca499851abd631850473597bc745cbbc1c4ff861be506d7e6697'),
        (4, 7, 36, 316985, 5, 'ee0005b3', '5243844377bbb028ea1e080145d7ab9ca14c2f94b6e36d85c18f9ba90e8f5703'),
        (3, 8, 36, 317021, 5, '537f7f69', '38b0a04a3e452caa1dab9a797aecd7a7cd18058d0cd607fd0db0a04169ba1927'),
        (3, 9, 36, 317057, 5, '19b4a482', '978f95b4820cb65e7191a65a43fd8048fab2b36a3c156a3436bec8aec2c1b5ae'),
        (10, 17, 25, 317093, 5, '4193f295', 'e44e98b2d85aa4d9b2ad5bb118538d9c69b25002dfbfbaa597c5a1d124c2761c'),
    ]
    approach = [dict(action=action, x=x, y=y, clock=316317 + 36*i, health=36, mana=9,
                     rng=rng, map=digest, messages=[])
                for i, (action, x, y, rng, digest) in enumerate(corridor[:4], 1)]
    for action, x, y, clock, mana, rng, digest in detour:
        command = dict(spell=4) if action is None else dict(action=action)
        approach.append(dict(**command, x=x, y=y, clock=clock, health=36, mana=mana, rng=rng, map=digest, messages=[]))
    landing = replay_turns(stream, approach)
    process, base = start_server()
    try:
        game, _ = load_floor(base, landing)
        for i in range(280):
            result = request(base, game + '/move', {'action': 80})
            assert result['restPending'] == (i < 279)
        state = result['state']
        assert (state['clock'], state['health'], state['mana']) == (484993, 36, 15)
        assert result['message'] == 'You are interrupted!'
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'cb8591c07cdbbdc21b589d3886514738c4592350c487e4e3c159795b6e1fbc8c'
        recovered = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(recovered[12:14], 'little') + 60
        assert recovered[offset:offset+4].hex() == '0896c4df'
    finally:
        stop_server(process)
    escape = json.loads(gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-escape27.json.gz').read_bytes()))
    assert len(escape) == 31 and escape[20]['messages'] == ['Surtur hits you!']
    assert [(t['clock'], t['restSteps']) for t in escape if t.get('action') == 80] == [(490305, 8), (559955, 116), (828305, 447)]
    # CASTLE2 confirmed the last 47 rest steps from the tick 800105 checkpoint.
    rested = replay_turns(recovered, escape, scene_checks={
        485655: '3937e14261e6f656a3300ed36562aca31a878fc8e30cb78e72aeef76d0159872'})
    dust = Path(__file__).with_name('fixtures') / 'shade-dust27.json.gz'
    replay_turns(rested, json.loads(gzip.decompress(dust.read_bytes())), check_death_frame=True)
    phase = dust.with_name("shade-phase27.json.gz")
    passage = replay_turns(rested, json.loads(gzip.decompress(phase.read_bytes())))
    strike = phase.with_name("shade-strike27.json.gz")
    escaped = replay_turns(passage, json.loads(gzip.decompress(strike.read_bytes())))
    whirl = phase.with_name("shade-whirl27.json.gz")
    replay_turns(escaped, json.loads(gzip.decompress(whirl.read_bytes())), check_death_frame=True)
    check_controlled_helm_drop(escaped)
    replay_turns(recovered, [
        dict(action=3, x=17, y=25, clock=485043, health=28, mana=15, rng='35128ade',
             map='4259d18ce1a6d717a32cdfa47dc74a680f68fedbe17a526efe71135b54e41a65',
             messages=['The Spiked Devil dodges your attack!', 'The Spiked Devil burns you!']),
        dict(action=3, x=17, y=25, clock=485093, health=2, mana=15, rng='d229bb88',
             map='06ae4f8a4cb6c22e767709d80c3da702c9cdade4ed5d3432e180fdd2c1add393',
             messages=['You hit the Spiked Devil!', 'The Spiked Devil lashes you!', 'The Spiked Devil attacks you 2 times and claws you 2 times!']),
        dict(action=3, x=17, y=25, clock=485143, health=2, mana=15, rng='5381a572',
             map='54af007e62386a5ed9b954628deb59c0bedcedcbc46c73343821717105b688b5',
             messages=['You strike a ringing blow against the Spiked Devil, which stumbles under your assault.', 'The Spiked Devil opens a gate!']),
        dict(action=3, x=17, y=25, clock=485193, health=-22, mana=15, rng='e58a8d60',
             map='0ff71ee61e29cfa8d699521ae4171dfff94a0f062c1318c25b9c755ca815f345',
             messages=['You missed the Spiked Devil!', 'The Spiked Devil lashes you!', 'The Spiked Devil attacks you 2 times and claws you 1 time!']),
    ], check_death_frame=True)


def check_controlled_helm_drop(escaped):
    # Isolate a lethal Lightning Bolt on a copy. Never feed this branch into campaign evidence.
    controlled = bytearray(escaped)
    boss = bytes.fromhex('1083f400fa004b32')
    assert controlled.count(boss) == 1
    controlled[controlled.index(boss) + 2] = 10
    process, base = start_server()
    try:
        game, _ = load_floor(base, bytes(controlled))
        request(base, game + '/spells/cast', {'index': 16})
        hit = request(base, game + '/spells/target', {'x': 33, 'y': 8})
        assert hit['messages'] == ['The Lightning Bolt hit Surtur!']
        assert hit['state']['story']['page'] == 24 and hit['state']['experience'] == 1706
        closed = request(base, game + '/story/advance', {})
        assert closed['story'] is None and closed['clock'] == 829917
        assert hashlib.sha256(base64.b64decode(closed['map'])).hexdigest() == (
            '41d1fe4e96a46470141f44b87be583d419e61d426ec7b0b1458ca6459af57a30')
        for action in (8, 8, 8, 7, 7):
            state = request(base, game + '/move', {'action': action})['state']
        assert [item['name'] for item in state['ground']] == ['Helm of Storms']
        pickup = request(base, game + '/items/get', {})
        assert pickup['messages'] == ['Helm of Storms']
        saved = request(base, game + '/save', binary_response=True)
        assert saved[221:224] == bytes((1, 1, 0))
        rng = int.from_bytes(saved[12:14], 'little') + 60
        assert saved[rng:rng+4].hex() == 'ba3ea15e'
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        game, restored = load_floor(base, saved)
        for state in (pickup['state'], restored):
            assert (state['x'], state['y'], state['clock']) == (33, 8, 830097)
            assert not state['ground'] and [item['name'] for item in state['bag']].count('Helm of Storms') == 1
            # CASTLE2 4:0af6 removes the empty floor object without spending a turn.
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
                'e0bc8dcd926e98620b0a8f44062be2f5fddffc9b1855975c5a65307288351ac8')
        assert request(base, game + '/save', binary_response=True)[221:224] == saved[221:224]
    finally:
        stop_server(process)


def check_phase_twenty_six():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-phase26.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '69f41c503b6b3b283f5f917325a1cf6bfbe571aa8fcffaa374546c01aa4b62a6'
    # CASTLE2 4:04a4 after Phase Door. Species 57 pursues (26,21) after losing sight.
    turns = [dict(spell=4, continueOverdraw=True, x=26, y=18, clock=293325, health=8, mana=-5,
                  rng='404c678c', map='37036126657897c437f9aadb54025351ed6e16adc086b8c425d98c3ff33b0069',
                  messages=['You feel frailer!'])]
    passage = [
        (5, 26, 19, 8, '0ec4b14f', 'e64a286f0f6f555ccad590deeedbf83c604d2b05250c679c2c02de63c9804c5c'),
        (5, 26, 20, 8, 'babffa33', '3beff7044cf9dff912f352a01383564a06065a016781e76d088242d1eb315a94'),
        (5, 26, 21, 8, 'babffa33', 'b8fa241e267d1b940162d8ab095b6c2084bc87047bc5faa719019e3d1161adb1'),
        (7, 25, 21, 9, 'babffa33', 'c100e7f34957e5e186f3b67fe7ffb2a2584d043af281be81879ad44ce7174c71'),
        (7, 24, 21, 9, 'b9175046', '1272c07e01df13004f900ef364ae189fc3ff738a026b76a6940b79aebc6b4b35'),
        (7, 23, 21, 9, 'b9175046', 'cdbcec6fadce5cbfa126a523bce6100d4b4edb55f3071a1799e386a9cfa50c12'),
        (7, 22, 21, 9, 'e49bda34', 'a21088dee009c5e2e2ca8cf5d024a8775c36b693f1740f4d40249a3ff1e1e590'),
        (7, 21, 21, 9, 'e49bda34', 'a578348d541437919129c470f9234bad9c2463f2da20cb3e8d5dd099f72d2b80'),
        (7, 20, 21, 9, 'e49bda34', 'a799772ad1d65879aad68c7efbea377c1232e66f4fea1ba13e7ab902263ad4fe'),
        (7, 19, 21, 9, 'aba45911', 'dcc913c69231fac9dca7727e18156a7833cb1733e71300d754464de2aec58568'),
        (7, 18, 21, 9, 'aba45911', '1bc7b82701595fac80d8cd86bcec46aec520c9f1df5010514133ae83bbb6dfc8'),
        (7, 17, 21, 9, '3e176822', '3925c1da5d387c6ee00c4f8490eecff18ac637341a79eed7cf7babae49de291e'),
        (7, 16, 21, 9, '3e176822', 'e02baf7379940fd74bfd0ac454389b978bf78108c4cd94041229ab81a405b974'),
        (7, 15, 21, 9, '3e176822', '6992cb1f18ce3e0fd550619c495bcaa3e3f477e229210123d23591f7e1464150'),
        (8, 14, 20, 9, 'ea3d2d1b', 'd191fcde1b403d9f53953bb7a093d079295bc121ad86832620ea6f7d0d3269f8'),
        (8, 13, 19, 9, 'ea3d2d1b', '876b6b7b1d800467d9d7c0123507eadb72d9a1565ec2aefb70aae7330729322b'),
        (7, 12, 19, 9, 'a9a55ec3', 'ad036d22f2fc202bc9b9b3408abc668bf2e2a7e3b855a38c2a96c9ba9be994ec'),
        (7, 11, 19, 9, 'a9a55ec3', 'c65c7cc34b7555749b66a96743cf9d67d21fb86c93d0af93cfe957c65542994c'),
        (7, 10, 19, 9, 'a9a55ec3', '1dcad90912cd246e26c514c3d63dc38678d7ae81b35d8bf2ff43751d260c0c3c'),
        (7, 9, 19, 9, '85aefac0', 'e471f0b9d98a4ce6950842b3b58cf95a257a709ac7a21466f9c3776ad5a11cf3'),
        (7, 8, 19, 9, '85aefac0', '4b0d81751d0588c989136648b1944e9c5f260259f684a1d8520bb72f508848c0'),
        (7, 7, 19, 9, '6e36602a', 'bca8d750238b5e33edef06bf404156efa6e9b1ba9f803cf805453d76775f2367'),
        (7, 6, 19, 9, '6e36602a', 'e224ada46012012897bfdabe1802c79eecf9575e9d050b5b06308d9ba0194bd4'),
        (7, 5, 19, 9, '6e36602a', '90ae27ff1ddc22c7af5a35652bd158d8e9b23558b786888c599a8b30b56a5249'),
        (7, 4, 19, 9, '99af91a7', '04ddfd3bf14ddc7718e68408e450635554a7c5daf50ff89ad9e29bd405553dd6'),
    ]
    for i, (action, x, y, hp, rng, digest) in enumerate(passage, 1):
        turns.append(dict(action=action, x=x, y=y, clock=293325 + 25*i, health=hp, mana=-5,
                          rng=rng, map=digest, messages=[]))
    replay_turns(saved, turns)


def check_entry_twenty_five():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-entry25.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '0f4677d354e13de9b069b128d91364f0aa061eb94b5affbac2075783dff32d0c'
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        frame = request(base, game + '/scene')['operations']
        check_native_frame(frame, 78, '5dc29b7020c1bcee3c11ddc52dfd688106fd8c600dff6d3f460137f73d924998')
    finally:
        stop_server(process)


def check_gas_twenty_four():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-gas24.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'c4f8068672174b9d4ed382cc2bf1909f26ee1a6320143455c7d074fd738102bd'
    # CASTLE2 4:04a4 dispatches both the north step and the queued 600-tick sleep.
    replay_turns(saved, [
        dict(action=1, x=56, y=43, clock=291500, health=5, mana=-4, rng='1dc729d4',
             map='a5e1c3ff914cc9148c7a922beaeba0a8e233c9c73997243fd8b7df406cb399e2',
             messages=['A cloud of gas surrounds you!', 'You fall asleep!']),
    ])


def check_rest_twenty_three():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rest23.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '71a79c3ec1dc29b47354f5ae1f81e03f7d4eb34bda9d8391ca9c966ab09914b5'
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        for turn in range(18):
            result = request(base, game + '/move', {'action': 80})
            assert result['restPending'] == (turn < 17)
            assert (result['message'] or '') == ('' if turn < 17 else 'You are interrupted!')
        state = result['state']
        assert (state['clock'], state['health'], state['mana']) == (299550, 10, -3)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'f389280273d334620f9b3054e9db6bd436728de78b7d6da8c938a2881a2010bf'
        after = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(after[12:14], 'little') + 60
        assert after[offset:offset+4].hex() == '9447b46e'
        check_saved_actors(after, {'actors': [(121, 22, 57, 15, 299550)]})
    finally:
        stop_server(process)
    replay_turns(after, [
        dict(action=1, x=23, y=56, clock=299575, health=1, mana=-3, rng='7dbeff41',
             map='9edefe6ef478b1108258580e1abc9955ba3754d0de836df5f0b57630c89f19c0',
             messages=['The Abyss Fiend hits you!', 'The Abyss Fiend hits you!']),
    ])
    # CASTLE2 5:0000. The Fiend reaches (23,52), then follows the corridor east.
    passage = [
        (1, 23, 56, '7f888300', '7a14be1e96ba3a55202416397fb5fb865b9b72759e632d69a37692c1f10fa5e6'),
        (1, 23, 55, 'a2e2bbd2', '4082a9e40be6700715c4282c9c85747ec9116121e7ad47bd6f40dcc3d153a50a'),
        (1, 23, 54, 'c15a829d', '0847830769b2c36eeb31ff136806ea680c5e457cb28e90dca86b8d049f6508ed'),
        (1, 23, 53, '8cf982db', 'f77a062e47e94971328bd74b3083cdd30467d4e821e4c8580825865952cc06a1'),
        (1, 23, 52, '1df11968', 'f3e77fd80aac6c93096317baf9ff170d984e94a68cb84e7c7755f71c62f95029'),
        (3, 24, 52, '186869d7', '0c9dda69620a888911960466caa5f2f05d77d01d5e401cbedf5cc4b91ab63106'),
        (3, 25, 52, '3993c941', 'c8c484bc56f36d48ccdfb0650db5e6dc8d0280295d26fb03b0d8e4a3e29e6245'),
        (4, 26, 53, 'efe7bd4a', '24832c1f23ce65e503b73ff6c3b5f18d9bc8c9a8b06091de43e3dce6690c893c'),
        (3, 27, 53, 'd29a9816', '471fe165e97ea3f83b1264e9f1cd1d446ca5991219666cae402d5ae84d6166db'),
        (3, 28, 53, 'd29a9816', 'd49e19d25ed2f2c00e47ba44e5a1761c3cdd5d17712fbf4d7d26b354bf4e996e'),
        (3, 29, 53, 'b12ac100', '5497ae307c33aaad3f1916addc0ecffefa930e73a050add1104d1f1c591df5d9'),
        (3, 30, 53, 'be2c8b94', '2da5eb1bb7f48527b361031d9b5250131347bafc5e0d32301bfc14089c43f179'),
        (3, 31, 53, '0d98b0c9', 'c1bef3c6b199b73f69049e2ad313223fad1bb27371762a12e19bf107d2e0d5bb'),
        (3, 32, 53, '6a6b2f12', '677237a6f1ce71a8c3aeb012a489f1672e519b9d206f62bdd26081af50398489'),
        (3, 33, 53, 'd602ec79', '7c1e5ce7b788d277e266a5d98bce9804f7af91567676efaf4443e549313ee41a'),
        (3, 34, 53, '1426acb1', '81333f4762c2618786d1f1518dab8e9771aea56b131b9544473f3b4fb9729b91'),
        (3, 35, 53, '025f0015', 'd3d39fcfe7e60380cd0983505008dd47c57c2dbd2352a0770c55e3741a981f81'),
        (3, 36, 53, '20318b69', '53df659790f69ab3a635e5dc7b3db9a006abad367c5dfa5b085e97a0e0d43799'),
        (3, 37, 53, 'eeabf072', '51bf0fe33d2fa9fcb9cde91645b748f9dbbc8f760aac19624c0ba05144cef927'),
        (3, 38, 53, 'eeabf072', '6b8e3df9e6811c9786154e4cc95fd90bcd646397ac8220ae25979f335234f568'),
        (1, 38, 52, 'ec4a9c79', '164ffeebeea53be022a73adb48ae76204beb9a7a48310e14efe83e836093e8eb'),
        (8, 37, 51, 'fdfae19c', '0827d562b36ca9b831d82c10638a726cd61d0d27024bc7190d3e4c624f925aac'),
        (8, 36, 50, '9ad5b115', '414111605faf82e69e9f4e2ac65ef5f33d8425ce57bf9333b000dfee35c16d4e'),
        (8, 35, 49, '53deda3c', 'be88dde44401e8d884272365807033080083f954efc4a6a20fb02d6fb40b04e4'),
        (8, 34, 48, '53deda3c', 'bc2997b51dc308b1883bcd630397b02c426cac065a24308e035d225ef67729fb'),
        (8, 33, 47, '783fe1b6', '529c79d4ce15c9c6d85391cceddafec5c8ffb0ccc312cbf0167bb5062330088e'),
        (8, 32, 46, '19eb1022', '42b9c5b0457ea984e4bb8be2cade0a4c096eda883d8a3115116f10b46cc206b5'),
        (8, 31, 45, '19eb1022', 'c22073876c4590159ba1104240e575008ab814a6c1d326da500bea8565030f79'),
        (1, 31, 44, '19eb1022', 'c2aacdc2a5bb2b78b39514a910860e86b0b1702d9d730a4ef35e2e65b5038218'),
        (1, 31, 43, '19eb1022', '2d59239255b3472cd6f50aef842a4d1ed838b084c0ed93a95ffa6459a8398cfd'),
        (1, 31, 42, 'c49ab6ac', 'e5bbb44f1b4aa5426fc66f4400a992ea31c5c26d60d470aade51e9e11b2f7e3d'),
        (1, 31, 41, 'c49ab6ac', '7cb5b633f8d8b7638fa83ae6a9f35404a39b42ef0d248484a7d5a84571d83623'),
    ]
    messages = {10: ['You see a door open!'], 31: ['The Necromancer hits you!']}
    turns = [dict(action=action, x=x, y=y, clock=289200 + 25*i, health=7 if i < 25 else 8 if i < 31 else 3,
                  mana=-3, rng=rng, map=digest, messages=messages.get(i, []))
             for i, (action, x, y, rng, digest) in enumerate(passage, 1)]
    replay_turns(saved, turns)
    # CASTLE2 5:0000 after Phase Door. Species 5 reaches (28,33) on step two.
    phase = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-phase23.sav.gz').read_bytes())
    assert hashlib.sha256(phase).hexdigest() == 'de652cbd25348ba9aeadaa18c44814da640042290d68a32d65f7e9f5c9ba157e'
    northwest = [
        (3, '9c755281', '66a3bae7b32312b0d1ddf4ed7e391565a1765f47999a847a37b606608de69746'),
        (3, '9c755281', '06e27681f9931328f0e41cb1adf49e764a67f37883136b34854035178706bffc'),
        (3, '9c755281', '07a56e56fbfdd7bdb52b54273367d3eee4dd9ccbc8f48610b58b3ed0896d73b2'),
        (3, '9c755281', '7fb9b69202d000a349c737536db6098f0c1c7eafc7f2a294795f2d3c050b4b43'),
        (3, '9c755281', '9a6eb220ab4f00bfb6612db7baa690c5ce6a1f1a374c0dda5d43231fc0ae9e1f'),
        (3, '9c755281', 'c8e633fc9fcbdbc8e7bea4e3aeb41a1c9d2370457219a71d464e04a2b4a8f5b0'),
        (4, 'c37295ac', '753553a6baade4f58817247e7b2d9c75582cd68d767a7857aa038d409a71ac9d'),
        (4, 'c37295ac', '5177ad1ca27d51b6c47dd6d1115d726d885178f2a1c1db2fdd43c1c0e9e109b3'),
        (4, '28cd433d', 'f40d5dcd0ff99cd10a5833737112d99029d85760a163c1f8f99eb93013c7cbe7'),
        (4, '28cd433d', 'c3d881da13e38962eb39a5a0afe7e83ede5e49859c37c07400973d0f5fac5a8b'),
        (4, '0951de4d', '75079fa9d5f447af922382656ad86d624e9f1f081351b493fb89d04ecf4d7c84'),
        (4, '0951de4d', '2aebacc7ba7aa6666ddd8fd8bc690c556e8759ed5bf62e108b47d1eb9b01642a'),
        (4, '3f2e0ec9', '3876642db6707495a17b142c1796ff9536ead995d6409c8277a42a9b762c3641'),
    ]
    replay_turns(phase, [
        dict(action=8, x=20-i, y=23-i, clock=290250 + 25*i, health=hp, mana=-4,
             rng=rng, map=digest, messages=[])
        for i, (hp, rng, digest) in enumerate(northwest, 1)
    ], scene_checks={290575: '22fe3bd96e40a7cc2e4b7de356a6f6efdb5b3ad9792ecb79e342b0ed1f5e1a47'})



def check_debt_twenty_two():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-debt22.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'c7b6fec9cd337b93f46a4c2786fbea16360559bae1f508843532016e16e99ffb'
    # CASTLE2 4:04a4 action 80 rests through three mana recovery intervals.
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        for turn in range(178):
            result = request(base, game + '/move', {'action': 80})
            assert result['restPending'] == (turn < 177)
            assert (result['message'] or '') == ('You feel nimbler!' if turn == 57 else '')
        state = result['state']
        assert (state['clock'], state['health'], state['mana']) == (288475, 11, 5)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == 'a1010039e33d43d7743818b4dfa6a97c8be9fd7b80c2062c0a939d79d34b45e2'
        after = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(after[12:14], 'little') + 60
        assert after[offset:offset+4].hex() == '977de068'
    finally:
        stop_server(process)

    phase = [
        (11, 44, 288525, '1955f533', 'c8fb317f88dab4505ff0a826f6c52de4a2e6fca02a57f2419ed0ef79768a28b3'),
        (10, 51, 288575, '9168ca22', '2bc496f9331a58a88a297a37f028c54e0e187af19d029faf6b5b27ab7719d6c3'),
        (9, 56, 288625, '36bb1026', 'b237f8048263d6580d4d12280fcabdb19a3c90e36bf4f9aeb34de91cbd396072'),
        (11, 47, 288675, '80de1578', '1588f34d398bea2a5c4ea9915403b759c41014cdbd824e99eadcf8f32ccd54eb'),
        (17, 39, 288725, 'd8d8d3d4', 'e68faeb5968284cbf03570e0d96bb24c1a5cf6c7e84ba0356de98c8c43794409'),
    ]
    casts = [dict(spell=4, x=x, y=y, clock=t, health=11, mana=4-i, rng=r, map=h, messages=[])
             for i, (x, y, t, r, h) in enumerate(phase)]
    replay_turns(after, casts[:1] + [
        dict(action=1, x=11, y=44, clock=288575, health=-12, mana=4, rng='9ce74ec4',
             map='635b041dd282ca7d2c295b39d44c8162dafcf0eb1d04f570c9c8e69b085fa541',
             messages=['You missed the Ancient Green Dragon!', 'The Ancient Green Dragon lashes you!',
                       'The Ancient Green Dragon tramples you!']),
    ])
    approach = [
        (16, 39, 288750, 'aff76360', 'c8363cb5711d41bd6e961c38ee42da4133133880b3c332fb5dae430f58979fda'),
        (17, 38, 288775, '243a503b', '893516ff892c76aba5ef764c7868d7142dc75b162e7c5a1ccedc6e0ca470f912'),
        (18, 37, 288800, '30ae7f17', 'dcea0c6c2e8fb5038fb5e4e841dfc743ea9fc88b5c4def31802f07c9276b0396'),
        (19, 36, 288825, '7e133ebe', '05ac1d1bd35321efd7a2d3136e7b338c4bff95b7d254190029ab9051ddbf5882'),
        (20, 35, 288850, 'cdd522ec', '28745c25cf533636a4860ff9d3755d62dfd2ce3e1b72fe4af2fa72c89f96f858'),
    ]
    walk = [dict(action=7 if x == 16 else 2, x=x, y=y, clock=t, health=11, mana=0, rng=r, map=h, messages=[])
            for x, y, t, r, h in approach]
    replay_turns(after, casts + walk + [
        dict(action=2, x=20, y=35, clock=288900, health=11, mana=-2, rng='e06942f6',
             map='d08e9a92a10be909f0e439e5eeb03ddc999f2b21e1f087808afb3f8a264a4a07',
             messages=['The Pale Wraith ignores your feeble flailings.', 'The Pale Wraith touches you!',
                       'You lose  Mana', 'You resist the attack!']),
    ])
    # CASTLE2 18:00e4 overdraw, then 5:0000 through the acid spray to the stairs.
    escape = [
        (12, 36, 288825, 'fc403e90', '3fb322a077a755cb5f6162533c1a589b301045868e4f08cbad2186e9a566ab13'),
        (18, 39, 288875, 'd4b2be85', 'a4c3d6bafd781459952b583511cbabeda593b5e7b8681c694454b652800afe7b'),
        (23, 32, 288925, '8f2a5e9a', 'a9b5a3a295e05e360c680e900985488afa106d24da8136e0a6d907d51023cd09'),
        (24, 31, 288950, '9011d9d3', '3aa4d8663911756912ae2bf24f5adbae93188dce76f470cb2b26fe221f0a83a0'),
        (25, 30, 288975, '516047bc', '8b32ff84bf92bf7bcc3490bd6a82f941552b36d5447b74a5f95471592611ad64'),
        (24, 29, 289000, '83b64d03', '4ca70732bdfb4c6947838bb30c452f2b856b08ca7d15dcda584d3f06f4089c46'),
        (23, 28, 289025, 'e8cd024e', 'baee9cdfd834d0644a49e804dd4742cd1374aad8974a5a8f5f35a34d1d45aecb'),
        (22, 27, 289050, 'ff0dc084', '529044dfaaebc1db9e44f4f643a44860f1dd6dd46acc01d8591f83cb849d5173'),
        (21, 26, 289075, '3428801c', 'd35a3f61569b4496755056790e75d6a01f65bfa04fbe2a3408d63eda2b8ef296'),
        (20, 25, 289100, '41940eff', 'a828736ecedb90403a793cbe2ec36bcd8930956754d2e61f077ca4240d3b84de'),
        (19, 24, 289125, '37c204a4', 'eab4ee8b8697f458f6267f3a8c8e17453f028c12ca4c976302df415cf1a0ddf8'),
        (18, 23, 289150, 'f3561bb1', '02d500ee6ef8addea690c26dbe773e535d6294f15fef1fc623823cb2e9e07a32'),
        (17, 22, 289175, 'b9fcfd6e', '1139912690dd0a254a0e86bfa3b9095beed2f16814b925a02d7e422afddeb00d'),
    ]
    route = casts + walk[:2]
    for i, (x, y, tick, rng, digest) in enumerate(escape):
        command = dict(spell=4, continueOverdraw=True) if i < 3 else dict(action=2 if i < 5 else 8)
        messages = {288925: ['You feel frailer!'], 289100: ['You are sprayed with acid!']}
        route.append(dict(**command, x=x, y=y, clock=tick, mana=-min(i+1, 3), rng=rng, map=digest,
                          health=11 if i < 2 else 10 if tick < 289100 else 6, messages=messages.get(tick, [])))
    stairs = replay_turns(after, route)
    check_saved_actors(stairs, {'actors': [(80, 27, 30, 15, 289175)]})
    steps = [
        (5, 12, 55, 181700, '85759bb0', '417753d333bdfc638094f0cd3b0543c7534fc9d39e2348c6f9211b7e093028a4'),
        (5, 12, 56, 181725, '1b2ecae2', '829145ecc2b556ecfaca5ef44d6f1eaf7ecc3f9483554ab6e32138838162626b'),
        (5, 12, 57, 181750, '443cbda0', '086e1f537281544d7dfe77170355458b50cf9e6d7566acbdb3aadccbcb2af19c'),
        (5, 12, 58, 181775, '8b34ac4a', 'de5f13b93c47ec406aeb1d0d432eacbeb1e81407866cda95ea7f860589c7eeb8'),
        (42, 12, 58, 182375, '8c10e231', 'd08a4b15b0eee4c284adbf4b354763669c2b965d67636d836bd5b0b44a4521e4'),
        (3, 13, 58, 182425, '64d4e433', '78a2509d394f340d4ef4458d99c7c1dbae23eb470e0e5a8417dd7b9f15dbb6ec'),
    ]
    for action, x, y, tick, rng, digest in steps:
        saved = replay_turns(saved, [
            dict(action=action, x=x, y=y, clock=tick, health=11, mana=-1, rng=rng, map=digest,
                 messages=['You find a secret door!'] if action == 42 else []),
        ])
        check_saved_actors(saved, {'actors': [(5, 51, 52, 14, tick), (0, 29, 21, 14, tick)]})


def check_air_twenty_one():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-air21.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'e07920f12fdcf2e892b1a8225b96c6cabf7ff0b9b79cf64049054572b17d1dbe'
    replay_turns(saved, [
        dict(action=5, x=56, y=39, clock=181275, health=-14, rng='102e3f42',
             map='97994f757999306c5182bf40df9611e94e5767daadad4bfbf6dda585beb4bd9f',
             messages=['The Air Elemental evades your swing!', 'The Air Elemental buffets you!',
                       'The Air Elemental buffets you!'], deathReason='Killed by an Air Elemental'),
    ], check_death_frame=True)
    # The dragon occupies a hidden glyph. CASTLE2 resolves combat before the trap.
    replay_turns(saved, [
        dict(action=1, x=56, y=38, clock=181250, health=11, rng='dbf81cc7', messages=[],
             map='b62565eefc3dc3f99a382cff552fa4114f6b16e7fc7ff7cc9b406e0b78243463'),
        dict(action=1, x=56, y=37, clock=181275, health=11, rng='4baf85d6', messages=[],
             map='199cae7de183b3e97955f08ebdb5f8b09b0a9cf677f9a3e676c8af3bb2090268'),
        dict(spell=4, x=46, y=32, clock=181325, health=11, rng='b4dcce0a', messages=[],
             map='7791f510ef81c3135143595ed2a17108bb7d7e3ed7da166f8d83ad759c79845e'),
        dict(action=1, x=46, y=31, clock=181350, health=11, rng='bb01154e', messages=[],
             map='6657736eafb4c7f3c04982a099f8b002c639282ed4b9a9edb1ad2b7e37a677c0'),
        dict(action=1, x=46, y=31, clock=181400, health=-11, rng='18c4d119',
             map='aa875d106fd967663197e58841b01cd6a41c0e52bd1938231a1cda4f9e36a2bd',
             messages=['You missed the Very Old Red Dragon!', 'The Very Old Red Dragon lashes you!',
                       'The Very Old Red Dragon tramples you!']),
    ], check_death_frame=True)
    phase = [
        dict(spell=4, x=58, y=32, clock=181275, health=11, rng='102e3f42', messages=[],
             map='2a912a282dab12b314cfe9ef2d2c547ee1eb9ba66e38cd3fb3e3be57fb33c88f'),
    ]
    replay_turns(saved, phase + [
        dict(spell=4, continueOverdraw=True, x=52, y=22, clock=181325, health=11, mana=-1,
             rng='8eb54ebf', map='d3f6d05d0cfe0b69790b01c13e33acb27d251ef2fd623e6d3e5a58caf3c204e5', messages=[]),
    ])
    corridor = replay_turns(saved, phase + [
        dict(action=1, x=58, y=31, clock=181300, health=11, rng='470710aa', messages=[],
             map='c51b16a45dd320626b93ec5a85a0b69b565af750c3076a677187de739b0241ec'),
        dict(action=1, x=58, y=30, clock=181325, health=11, rng='7f14095d', messages=[],
             map='50aa3ba92230cdc1e9b2eaafc4d6a858361fb56fb094724f1d72a6e734129958'),
        dict(action=1, x=58, y=29, clock=181350, health=11, rng='bb01154e', messages=[],
             map='5950af12a41ed662c5231fa0aac235579663b0763b816aa3b893f20cea7b900f'),
        dict(action=1, x=58, y=28, clock=181375, health=11, rng='1ddd3a3e', messages=[],
             map='16825096460c37992a29614fcdead5a34ab0c7787680c0340f8081fe1983feaa'),
    ])
    replay_turns(corridor, [
        dict(action=42, x=58, y=28, clock=181975, health=11, rng='cb52853b', messages=[],
             map='e95fb7c34bce56e4244cf1a4cca08045e7b0cdefc11581247a6cea86ea6e164e'),
    ])
    process, base = start_server()
    try:
        game, _ = load_floor(base, corridor)
        for turn in range(23):
            result = request(base, game + '/move', {'action': 80})
            assert result['restPending'] == (turn < 22)
            assert (result['message'] or '') == ('' if turn < 22 else 'You are interrupted!')
        state = result['state']
        assert (state['clock'], state['health'], state['mana']) == (194625, 11, 0)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '450ae176539629f3e281b9ed6a8e36ec998dfeb45d3bb30e596e0afe582724eb'
        after = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(after[12:14], 'little') + 60
        assert after[offset:offset+4].hex() == '4569663b'
    finally:
        stop_server(process)


def check_glyph_twenty():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-glyph20.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'd5fd7276b3288782a574e53ec2edf7b4edf73b745737e75045fd112b52588f4a'
    hit = replay_turns(saved, [
        dict(action=2, x=32, y=14, clock=120650, health=7, rng='f3576b39', messages=[],
             map='b7b3fad30b949e8b429bc37d1280c8518589b69a6cdff47ca08b16fbf284384c'),
        dict(action=2, x=33, y=13, clock=120675, health=7, rng='52b39ef9',
             map='ccb56d8371bf8e7223c40ca28b26844199962ab1315a96e95d659c47421637f7',
             attributes='3c3c3c323c3c3c24', maximumHealth=11,
             messages=['You trigger a hidden glyph!', 'You feel clumsier!', 'You lose  Dexterity']),
    ])
    replay_turns(hit, [
        dict(action=2, x=34, y=12, clock=120700, health=2, rng='ea932361',
             map='1c3a04f5631a61995c7a08ae847552bf26242c637fc17e5542cce47e1f554e81',
             attributes='3c3c3c323c3c3c24', maximumHealth=11, messages=['The Gelatinous Glob hits you!']),
        dict(action=2, x=34, y=12, clock=120750, health=-4, rng='17aac2d2',
             map='2aef844584bd630fa97c605ad627faf3b3867aaeaf2b33e6082c8f0825fa4b0e',
             messages=['You barely hit the Gelatinous Glob.', 'The Gelatinous Glob hits you!']),
    ])
    west = [
        (32, 120700, '8de2e0db', 'd5d36aec4a63c33fa37772db379b442fb08f1aa64f0a16f93b8ef24112887dca'),
        (31, 120725, '6354ea2b', 'b6b8a7e751136dc4926545e3e50410abecb3f7c7c978c59d2d558f4d6b1bf050'),
        (30, 120750, '1bede097', 'f32c48470f8a31cac1a3e9c80171fe776336eaccd6161aca12191b78f69a52b4'),
        (29, 120775, 'a03d43f8', '19ba6065add316eb6b9dda29aa468f4a68edce762d7003b151329f697a996b08'),
        (28, 120800, '6c5f9c52', 'c9fbef65ad44f6c548d2eeeec44ead24b3f30597b49edb43f5540e03e52f3e53'),
        (27, 120825, '7de57c77', '7d4877cd32941969c99a00cdd5812d3af974cee15a21b829742752bfc9f2f9c0'),
        (26, 120850, 'f8db3d81', '599ccec08fd910b495341575db510b6e561343378ef3b60f6b66297361846cdd'),
        (25, 120875, '99bdac7e', 'eb7b7ced5e8f47c9a89189195f490dd999bd500d5af04e0ee61400b9d470c700'),
        (24, 120900, '4ff1a7d1', 'fe34ee5dc2cd797c7de3428eb55d6441c3b681652eb749dce0efe832a08d2061'),
    ]
    escaped = replay_turns(hit, [dict(action=8 if x == 32 else 7, x=x, y=12, clock=t, health=7,
                                      rng=r, map=h, messages=[]) for x, t, r, h in west])
    check_saved_actors(escaped, {'actors': [(133, 37, 11, 14, 120900)]})
    replay_turns(escaped, [
        dict(action=42, x=24, y=12, clock=121500, health=8, rng='a4ec0c28',
             map='e900ed6cfd69637f421b6650b22eb82593c9527104524a5034ab0d3e73a05fe6',
             messages=['You find a secret door!']),
        dict(action=7, x=23, y=12, clock=121550, health=8, rng='b0c84df7', messages=[],
             map='36f822559d4d4a9c905a2de6d893c969865f3e73025b83ae3f5e9477dcfcaf3e'),
    ])


def check_lightning_nineteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-lightning19.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '90ee4fbe5e876fe343d06f50cac3f9dd8be094d15d8328d3e9293b243448aceb'
    hit = replay_turns(saved, [
        dict(action=1, x=13, y=19, clock=120300, health=6, rng='7cba3761',
             map='6e9f014fc280570d8e13b37b6d3a7c0b1bb83a10566c5689d0f1b81a8265111e',
             messages=['You trigger a hidden glyph!', 'You are hit by Lightning!']),
    ])
    # CASTLE2 5:0000, including the Abyss Fiend pursuing a remembered target.
    steps = [
        (2, 14, 18, 120325, '2361a020', '39357581347a1e7f102c56b4138350bcf48f330213d25dbe6e4205fd24ea5e35'),
        (2, 15, 17, 120350, '08907fa6', '09ff0fe1ec1846110b5049798fa2f3a50bb1ba21ebd2d027cf446b9a80ea366e'),
        (2, 16, 16, 120375, '545c881b', '3160fc404f2d2422b1f1947ab4e9a2bc74d3bd1d68e63d3602fe1a3bacbcba50'),
        (2, 17, 15, 120400, '45333655', '72eaaaac45271f64e38ffbf9b8faba038dbc12a0bc02cb125c3ea7be0c3141e4'),
        (1, 17, 14, 120425, '606b06b8', 'e7c92343b20a81e6e37b22b7cb55926ad4ceb7d12329f33af1378bb101b1a7e8'),
        (1, 17, 13, 120450, 'e1dbf71b', '0f8b20b68e3ab22a79f0b1e8c5fa1f83988a7d1808578a96dbbc4ae09ebf7f31'),
        (8, 16, 12, 120475, '2cc9709b', '0c069bec6ec8ec641a930c91ab7e184d1b6a7fac36cc74abbe1b8559361f6db5'),
        (8, 15, 11, 120500, 'da8debd8', '18a62e6d8d8f813ff01c2bae2196a7174d99bc6bc8d8b35d861a1956fa9e8fed'),
        (8, 14, 10, 120525, '93a9ae38', 'b0766a87f6c15f0d07e0578dd33543aceb0126ae0f87cb48f5a46a1dfb1661ba'),
        (8, 13, 9, 120550, '0fda9c8e', '7ee5b8caef6c6d5e55b69c0bbc5a5d069bb3b889eeec06deaafb03a0d19b28a9'),
        (7, 12, 9, 120575, '0461bc04', 'be94914948ed10dd9f5366adf6b8ec34d9f7aaad5f84ab6d8f8f7b1f8ca976b4'),
        (7, 11, 9, 120600, '35e4cabc', 'cd48f5744cf22e3791e82d40a0ffce24c5a01d2e381fca80f07d78c300a9a284'),
    ]
    replay_turns(hit, [dict(action=a, x=x, y=y, clock=t, health=6, rng=r, map=h, messages=[])
                       for a, x, y, t, r, h in steps])


def check_wake_eighteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wake18.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '5f3aafb5e5b5472a6d02986c1ca49815e5817b0fa075d81f6406b02da09e0391'
    # CASTLE2 5:0000 advances the dormant creature's due tick even while opening the door.
    for action, x, tick, digest in (
        (4, 50, 119750, 'ee63e08f5cf8b4e099f5527d5dffc7007d8a8625fe38b3e1739f3560c2f2961a'),
        (3, 51, 119800, '9230048e95674b1cd468afb883a10bb551cbd42ac5431fdcc3e89531d670c2ca'),
        (3, 52, 119825, 'f036d11efa1eb21973e2e5d8edb544ed73d05c2ce7817914290c1ae88b175043'),
        (3, 53, 119850, '3dad0ce161359cb248a9363c6b02eb932d0c7bda5a9de42aeb2578634934216d'),
        (3, 54, 119875, '2a50860fcf78bc8b26799c14aed8f614f35f9bfb8cf34eb646c8298bca1d07da'),
    ):
        saved = replay_turns(saved, [dict(action=action, x=x, y=13, clock=tick, health=11,
                                          map=digest, rng='1fa72465', messages=[])])
        check_saved_actors(saved, {'actors': [(118, 1, 7, 14, tick)]})
        if x == 53:
            replay_turns(saved, [
                dict(spell=4, x=56, y=18, clock=119900, health=11, mana=0, rng='618c1dbd', messages=[],
                     map='4545ea7cbf2cce653b2f46e9089f153416fc9a762996cc2dbede4961646032c7'),
                dict(action=5, x=56, y=19, clock=119925, health=11, mana=0, rng='618c1dbd', messages=[],
                     map='b6a9714a2debcf24de581a6907a1ec722f5f76081672d5be2fa1db8216cc2478'),
            ])
    replay_turns(saved, [dict(action=3, x=55, y=13, clock=119900, health=-7, rng='618c1dbd',
                              map='b21fc9dda688ae0677e699a97fce4f73229cd9534fa15ce803bd8b8c453516bb',
                              messages=['The Old Blue Dragon lashes you!', 'The Old Blue Dragon tramples you!'])])


def check_wander_sixteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wander16.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '849e81bc5623b4079702ca970e51ebc737c214e540e14354dfffa3f6b2914a48'
    for x, tick, rng, digest, row, due in (
        (51, 115525, 'a53f4496', '24872fa7158bd31e5da2b409d378d9031e64e9e2949b63b3587b1c6c14f983a6', 8, 115550),
        (52, 115550, '2258870b', '9593bfef75f324e223428096c080ba4e2fd419d55b544d5db3e639f7a352ec02', 8, 115550),
        (53, 115575, '419e732c', '0774bc50f17c4bf3049fb734884a393a027959b805ebdd3352e2628e489bae97', 9, 115600),
    ):
        saved = replay_turns(saved, [dict(action=3, x=x, y=14, clock=tick, health=9,
                                          map=digest, rng=rng, messages=[])])
        check_saved_actors(saved, {'actors': [(120, 17, row, 15, due)]})
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        for action in (3,) + (42,) * 3 + (5,) * 10 + (6,) * 3 + (7,) * 10:
            request(base, game + '/scene')
            request(base, game + '/move', {'action': action})
        corridor = request(base, game + '/save', binary_response=True)
    finally:
        stop_server(process)
    turns = []
    for x, y, tick, rng, digest in (
        (33, 33, 118050, 'a2699538', '048b8fab1f6d3cd8260611854cfe9e0839536a13894237f6348eefdf3aaf7401'),
        (38, 29, 118100, '8ef0b2ca', '311d82e0f08c56dfc070952787e3082f3e939f42aa7091d83f7bd33044be8782'),
        (33, 25, 118150, '3af4a5fe', '92c36d3695b5caf2d71a29729bb934a70bb83313b8915e151c50ca2a80fcf4a0'),
        (36, 33, 118200, 'ef92baf6', 'b7b74e8cea50a5083f3e7f81d20ec7f8c0ac5e0c6cbbdbbcf7758fd30142234f'),
    ):
        turns.append(dict(spell=4, x=x, y=y, clock=tick, health=11, map=digest, rng=rng, messages=[]))
    escaped = replay_turns(corridor, turns)
    # CASTLE2 clears only the remembered row when the dragon reaches (33,25).
    replay_turns(escaped, [dict(action=5, x=36, y=34, clock=118225, health=11, rng="ef92baf6", messages=[],
                                map="bedd4e17654f68c6dcd61ef48d768546cd4c3d95ae12aff72b3825ad2743b0ae")])
    # Once the Ice Devil reaches the old target, it resumes wandering.
    west = [
        (35, 118225, 'ef92baf6', '2f10760e11f2e230e1f99f88e0caccf572d0f1606e636981eefa5a027ae9f9ce'),
        (34, 118250, '15c0c429', 'a3c01a21a8e90bb3f6580e40f95c85f72afcf46b0c2fcbbd6fac3db64b31aa59'),
        (33, 118275, '15c0c429', 'ed32a84dc68736a788293d7b0c7f6596941eb1e472b27bf5068909c7b8f68e07'),
        (32, 118300, '70044762', '4c4ec285c63f5f2f96f5a91a8888619952a5c0e9575fd1e19ca045ad79342e76'),
        (31, 118325, 'b13d8852', '6070921d01a33382bed5899b07a729ca1e9e45ad53722188a79a45d6459b570f'),
        (30, 118350, '27851a95', 'f05f8350506949590cb0eeb93d4294fa84d7ee81f0be310fcd3d7a90fad51303'),
    ]
    replay_turns(escaped, [dict(action=7, x=x, y=33, clock=tick, health=11, rng=rng, messages=[], map=digest)
                           for x, tick, rng, digest in west])


def check_bear_fifteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-bear15.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '3ffba0e78e5d87ab8487de867e9e765f3e13f41fda1c92b01ef0ea7d5faab120'
    for action, x, tick, digest in (
        (8, 53, 114875, 'fcb262e1cc087874a7f0e0d2bf1e1810814e80fb9aa7efe45bc94a6bc31e5773'),
        (7, 52, 114900, '3866ee1fb845906aebddc5f55b49d577c02aa04dfc1afa9c58710a0c4b888a86'),
    ):
        saved = replay_turns(saved, [dict(action=action, x=x, y=34, clock=tick, health=8,
                                          map=digest, rng='31b7745c', messages=[])])
        check_saved_actors(saved, {'actors': [(23, 48, 50, 14, tick)]})


def check_cold_fourteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-cold14.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '29f3dfaad9f0060d8016ca5895f41582da56bb1f7b7bbdafd5cfb0fda1d390e8'
    hit = replay_turns(saved, [
        dict(action=5, x=22, y=21, clock=114325, health=7, rng='4e6e700e',
             map='1f0fe3108dd3ca0631e01bc31c239e64dda0ede7437b94a3f49a41aa354bf42c',
             messages=['You trigger a hidden glyph!', 'You are hit by Cold!']),
    ])
    replay_turns(hit, [
        dict(action=4, x=23, y=22, clock=114350, health=7, rng='4cacaa95',
             map='26b90e4be5a1c7b9ab2398bdbb90f3161ca56ef0ccc2c2cfab38f4db372ae8af', messages=[]),
    ])


def check_thief_thirteen():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-thief13.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'aed2ebabf460e2c186d2985b06847ffcacd8e6a5775c78c8c07c8213e758ed45'
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        trace = hashlib.sha256()
        for action in (1,) * 9 + (3,) + (2,) * 12:
            request(base, game + '/scene')
            result = request(base, game + '/move', {'action': action})
            state = result['state']
            assert not result['message'] and state['health'] == 11
            after = request(base, game + '/save', binary_response=True)
            offset = int.from_bytes(after[12:14], 'little') + 60
            # CASTLE2 5:0000 reports position in row, column order.
            row = (hashlib.sha256(base64.b64decode(state['map'])).hexdigest() +
                   bytes([state['y'], state['x']]).hex() + str(state['clock']) + after[offset:offset+4].hex())
            trace.update(row.encode())
        assert trace.hexdigest() == '94f6975226681f00b9b8360168c97189f38b089e698e08efe083ab5c312ef352'
    finally:
        stop_server(process)


def check_rest_eleven():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rest11.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'f2d38d76e912af6038ed9c89c00d5054196a0cd932eb82a314baa1a65494da6b'
    replay_turns(saved, [
        dict(action=42, x=19, y=8, clock=26400, health=11, mana=0, rng='23bdea33',
             map='73883fd170f7411eb38b01ea0243d4ad6fa7bccc214298dc6b0613913164ee8f',
             messages=['You find a secret door!']),
    ])
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        for turn in range(139):
            result = request(base, game + '/move', {'action': 80})
            assert result['restPending'] == (turn < 138)
            assert (result['message'] or '') == ('You feel faster' if turn in (23, 28) else '')
        state = result['state']
        assert (state['clock'], state['health'], state['mana']) == (108600, 11, 5)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '9acf931e59d60706dcaf26a597ed385b5a8c07e5920d6816a9bfcafb80d77eea'
        after = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(after[12:14], 'little') + 60
        assert after[offset:offset+4].hex() == 'e7ef0510'
    finally:
        stop_server(process)


def check_slow_eleven():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-slow11.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'c35923d9128dbe43c624b690ab7fb6dea5a2d47a40e8411d19f4d668982c5922'
    slowed = replay_turns(saved, [
        dict(action=7, x=30, y=8, clock=24250, health=11, rng='8e3b38b1',
             map='66d5ed53483e0aafc8f1476f1cdeabcc0aa4659ccc53117bae51f09fcad8e0c8',
             messages=['You trigger a hidden glyph!', 'You feel slower']),
    ])
    replay_turns(slowed, [
        dict(action=3, x=31, y=8, clock=24300, health=11, rng='189aaade',
             map='feef697d55d1cb36c1466da69cebc1fce162a0167e986bdf2ab60fc6674b3b87', messages=[]),
    ])
    process, base = start_server()
    try:
        game, _ = load_floor(base, slowed)
        tick = 24250
        for step in range(1, 378):
            result = request(base, game + '/move', {'action': 3 if step % 2 else 7})
            tick += 50 if step <= 296 else 37 if step <= 376 else 25
            assert result['state']['clock'] == tick
            assert (result['message'] or '') == ('You feel faster' if step in (296, 376) else '')
            if step in (296, 376):
                saved = request(base, game + '/save', binary_response=True)
                offset = int.from_bytes(saved[12:14], 'little') + 60
                assert saved[offset:offset+4].hex() == ('6eb60eb8' if step == 296 else '7ce80f06')
                game, _ = load_floor(base, saved)
    finally:
        stop_server(process)


def check_slow_nine():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-slow9.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '6452630ddb7f7ef4e69744cdc5ad27ae963bf55203e25c7e1088678ff72ba2e1'
    slowed = replay_turns(saved, [
        dict(action=8, x=22, y=41, clock=21388, health=11, rng='b1611c5a',
             map='257ab290897a2aa13ad0bf96eb4f412eac0c18f5a4f60539e2795116fb59dd17',
             messages=['A cloud of gas surrounds you!', 'You feel slower']),
    ])
    replay_turns(slowed, [
        dict(action=3, x=23, y=41, clock=21425, health=11, rng='27496c74',
             map='44f7898238279630f15effd254112f17e30f6857e84a0b364ab15d9f35fafa7e', messages=[]),
    ])


def check_slow_seven():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-bear7.sav.gz').read_bytes())
    turns = check_native_floor(saved, '--check-shade-slow7')['turns']
    assert turns[31]['messages'] == ['A cloud of gas surrounds you!', 'You feel slower']
    assert turns[31]['clock'] == 4763 and turns[32]['clock'] == 4800
    assert turns[-1]["nativeLevel"] == 8
    replay_turns(saved, turns, clock="2026-10-23T10:20:30+00:00")


def check_bat_eight():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-bat8.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'fa8dfc4004bb488e328335d7b6a87761df840501ef4d9573b68f1d833a2f28aa'
    south = check_native_floor(saved, '--check-shade-ice8')['turns']
    assert south[-1]['health'] == -5 and south[-1]['messages'][-1] == 'The Ice Elemental hits you!'
    replay_turns(saved, south)
    turns = check_native_floor(saved, '--check-shade-bat8')['turns']
    assert turns[-1]['health'] == 0 and turns[-1]['messages'].count('The Giant Bat bites you!') == 3
    replay_turns(saved, turns)


def check_slow_resistance():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-bat8.sav.gz').read_bytes())
    turns = check_native_floor(saved, '--check-shade-slow-resist8')['turns']
    assert turns[9]['messages'] == ['You feel less resistant to Acid!', 'You feel less resistant to Fear!']
    assert turns[19]['messages'] == ['You feel faster']
    stacked = replay_turns(saved, turns[:3])
    replay_turns(stacked, turns[3:])


def check_blue_five():
    fixtures = Path(__file__).with_name("fixtures")
    saved = gzip.decompress((fixtures / "shade-blue5.sav.gz").read_bytes())
    turns = json.loads(gzip.decompress((fixtures / "shade-blue5.json.gz").read_bytes()))
    assert len(turns) == 10 and (turns[-1]["clock"], turns[-1]["health"]) == (5151, -8)
    helmet = json.loads(gzip.decompress((fixtures / "shade-helmet5.json.gz").read_bytes()))
    assert len(helmet) == 8 and helmet[-1]["clock"] == 5076
    floor = replay_turns(saved, helmet)
    process, base = start_server()
    try:
        game, _ = load_floor(base, floor)
        item, = request(base, game + "/items/get", {})["state"]["bag"]
        assert item["name"] == "Leather Helmet"
        request(base, game + "/items/equip", {"handle": item["handle"], "slot": 12})
        protected = request(base, game + "/save", binary_response=True)
    finally:
        stop_server(process)
    escape = json.loads(gzip.decompress((fixtures / "shade-wraith5.json.gz").read_bytes()))
    assert len(escape) == 61 and escape[-1]["clock"] == 8451
    replay_turns(protected, escape)
    thief = json.loads(gzip.decompress((fixtures / "shade-thief5.json.gz").read_bytes()))
    assert (thief[-1]["clock"], thief[-1]["health"]) == (9051, 4)
    replay_turns(protected, escape[:48] + thief)
    replay_turns(saved, turns, check_death_frame=True)


def check_trapdoor_four_melee():
    # A second Firefox landing has an unguarded route to a Morning Star.
    fixtures = Path(__file__).with_name('fixtures')
    landing = gzip.decompress((fixtures / "shade-star4.sav.gz").read_bytes())
    walk = json.loads(gzip.decompress((fixtures / "shade-star4.json.gz").read_bytes()))
    assert len(walk) == 25 and (walk[-1]["x"], walk[-1]["y"], walk[-1]["clock"]) == (49, 44, 3651)
    floor = replay_turns(landing, walk)
    process, base = start_server()
    try:
        game, _ = load_floor(base, floor)
        weapon, = request(base, game + '/items/get', {})['state']['bag']
        assert weapon['name'] == 'Morning Star'
        request(base, game + '/items/equip', {'handle': weapon['handle'], 'slot': 2})
        armed = request(base, game + '/save', binary_response=True)
    finally:
        stop_server(process)
    snakes = json.loads(gzip.decompress((fixtures / 'shade-snakes4.json.gz').read_bytes()))
    assert len(snakes) == 39 and snakes[-1]['clock'] == 4851
    snakes[24]['experience'] = 3
    snakes[32]['experience'] = 6
    replay_turns(armed, snakes)

    saved = gzip.decompress((fixtures / 'shade-trapdoor4.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '2f34cdc6c7c32555bbe940bea65914d9a8b37314b5c7531220d9908dad60570e'
    # CASTLE2 4:04a4 from the same Firefox landing, with two different approaches.
    for name, steps, tick, hp in (('shadow', 11, 3326, -2), ('wolf', 49, 4251, -1)):
        turns = json.loads(gzip.decompress((fixtures / f'shade-{name}-trapdoor4.json.gz').read_bytes()))
        assert len(turns) == steps and (turns[-1]['clock'], turns[-1]['health']) == (tick, hp)
        replay_turns(saved, turns, check_death_frame=True)

    # Search while sheltered, then fight a second round against the alerted Wolf-Man.
    approach = json.loads(gzip.decompress((fixtures / 'shade-wolf-trapdoor4.json.gz').read_bytes()))
    recovery = json.loads(gzip.decompress((fixtures / 'shade-wolf-recovery4.json.gz').read_bytes()))
    assert (recovery[4]['clock'], recovery[4]['health']) == (7076, 11)
    assert (recovery[-1]['clock'], recovery[-1]['health']) == (7901, 0)
    replay_turns(saved, approach[:43] + recovery, check_death_frame=True)

    # Retreat after the hit. The Wolf-Man reaches the last seen tile and keeps its column.
    retreat = json.loads(gzip.decompress((fixtures / "shade-wolf-retreat4.json.gz").read_bytes()))
    assert len(retreat) == 11 and (retreat[-1]["clock"], retreat[-1]["health"]) == (7351, 6)
    north = json.loads(gzip.decompress((fixtures / "shade-north4.json.gz").read_bytes()))
    assert len(north) == 41 and (north[-1]["clock"], north[-1]["health"]) == (8376, 3)
    searches = json.loads(gzip.decompress((fixtures / "shade-dragon-search4.json.gz").read_bytes()))
    assert [turn["clock"] for turn in searches] == [8526, 8576]
    junction = replay_turns(saved, approach[:43] + recovery[:5] + retreat)
    statue = json.loads(gzip.decompress((fixtures / "shade-statue4.json.gz").read_bytes()))
    assert len(statue) == 37 and (statue[-1]["clock"], statue[-1]["health"]) == (8326, -9)
    replay_turns(junction, statue, check_death_frame=True)
    corner = replay_turns(junction, north)
    # CASTLE2 clears the remembered row on reaching (35,9), even across a save.
    dragon = corner.index(bytes.fromhex("0423150015003232"))
    assert corner[dragon+22:dragon+26] == bytes([9, 35, 255, 35])
    replay_turns(corner, searches, check_death_frame=True)


def check_rat_three():
    fixtures = Path(__file__).with_name('fixtures')
    saved = gzip.decompress((fixtures / 'shade-rat3.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '1c401b98c2728a623bb074b57fdb50c649a7a5d0480fa9f00d611633a7208dfb'
    turns = json.loads(gzip.decompress((fixtures / 'shade-rat3.json.gz').read_bytes()))
    assert len(turns) == 7 and (turns[-1]['clock'], turns[-1]['health']) == (3251, -3)
    replay_turns(saved, turns, check_death_frame=True)


def check_fresh_trap_three():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-fresh-trap3.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'cac36d81dbb766bbdbb1a7b2da2ac3a2a79333266ba259430b20d7e5af5a6f49'
    east = json.loads(gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-east-bat3.json.gz").read_bytes()))
    assert len(east) == 6 and (east[-1]["clock"], east[-1]["health"]) == (3251, 0)
    replay_turns(saved, east, check_death_frame=True)
    # CASTLE2 4:04a4 from the Firefox opening. Both trapdoors lead to the same entry.
    fall = dict(x=49, y=7, health=11, mana=5, clock=2976, messages=['You fall through a trap door!'],
                rng='0ffda5ee', map='9481578ec8ba97d14e5acbd625267a5a9e1c616d0834dea9bfda1cdb6d92cd89')
    for action in (7, 8):
        landing = replay_turns(saved, [dict(fall, action=action)])
        table = int.from_bytes(landing[28:32], 'little')
        assert [i for i in range(28) if any(landing[table+4*i:table+4*i+4])] == [3, 4]
        start, end = struct.unpack_from('<II', landing, table + 12)
        record = bytes.fromhex('0000000096000000')
        assert landing.count(record, start, end) == 1
        invalid = bytearray(landing)
        invalid[landing.index(record, start, end) + 4] = 22
        process, base = start_server()
        try:
            try:
                load_floor(base, invalid)
            except RuntimeError as error:
                assert 'HTTP 400' in str(error) and 'Unexpected inactive cache' in str(error)
            else:
                raise AssertionError('Accepted a first descent without a triggered trapdoor')
        finally:
            stop_server(process)
        replay_turns(landing, [
            dict(action=6, x=48, y=8, health=9, mana=5, clock=3001, messages=['The Large Snake bites you!'],
                 rng='2dbe4f3b', map='0f0bdbc24a269db8dc101b3c80d693684bed5708bc44958092f5b1357f940dbc'),
            dict(action=5, x=48, y=9, health=6, mana=5, clock=3026,
                 messages=['The Large Snake bites you!', 'The Viper poisons you!'],
                 rng='252cec52', map='cffe1e6dfabc216fb132dcd60b4ff1033022aef57cd94905c2e95ab2a6b90a89'),
        ])


def check_lit_three():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-lit3.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '4a5b11a655d6bb9c9caa248741a5019a8709f25c4cca7f992f27d56f51c3c86d'
    process, base = start_server()
    try:
        game, state = load_floor(base, saved)
        assert (state['level'], state['x'], state['y']) == (3, 22, 9)
        # CASTLE2 1088:03e0 paints terrain 46, its symbol and the actor twice.
        draws = request(base, game + '/scene')['operations']
        fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height')
        encoded = json.dumps([[op[k] for k in fields] for op in draws], separators=(',', ':')).encode()
        assert len(draws) == 922
        assert hashlib.sha256(encoded).hexdigest() == 'd1191a344ccc7a41265300945874a75b25a0a7d1426d4544899adecf920c97ef'
    finally:
        stop_server(process)


def check_render_five():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-render5.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '5a442dc4934defc9ff320925653880ff8a658f718c9c23327114e33455641805'
    print(check_native_floor(saved, '--check-shade-render5'))
    turns = check_native_floor(saved, '--check-shade-south5')['turns']
    assert [t['action'] for t in turns] == [5, 5]
    replay_turns(saved, turns)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        draws = request(base, game + '/scene')['operations']
        # Terrain 4 under the mirrored creature, both initial draw and roster repaint.
        assert [(d['kind'], d['resourceId'], d['mirrored']) for d in draws
                if (d['x'], d['y']) == (29 * 32, 28 * 32)] == [(1, 0x9103, False), (2, 313, True)] * 2
    finally:
        stop_server(process)


def check_detection_wand(base, saved, tick, rng, digest, messages):
    game, state = load_floor(base, saved)
    wand, = (item for item in state['bag'] if item['name'] == 'Wand')
    assert wand['canUse'], wand
    result = request(base, game + '/items/use', {'handle': wand['handle']})
    assert result['messages'] == ['You sense objects', *messages], result['messages']
    assert (result['state']['clock'], result['state']['health']) == (tick, 6)
    assert hashlib.sha256(base64.b64decode(result['state']['map'])).hexdigest() == digest
    frame = request(base, game + '/scene')['operations']
    if state['level'] == 5:
        check_native_frame(frame, 1290, '89cedc26cc775d55a302656307ad9f9d5c5b051e0f8b240c254d40728728a8e0')
    after = request(base, game + '/save', binary_response=True)
    offset = int.from_bytes(after[12:14], 'little')
    assert after[offset+60:offset+64].hex() == rng
    assert bytes.fromhex('03039a1000000000640222000000280000000000000069100000010000000000') in after


def check_book_six():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-book6.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '42a1e6600e90ccefab0b08b07ff8b804cfc084e112df917890db0d678c77231e'
    process, base = start_server("2026-12-19T12:27:39Z")
    try:
        game, _ = load_floor(base, saved)
        for action in (2, 2, 7, 7):
            request(base, game + '/move', {'action': action})
            request(base, game + '/scene')
        pickup = request(base, game + '/items/get', {})
        assert pickup['messages'] == ['A Book of Spells']
        book, = (item for item in pickup['state']['bag'] if item['name'] == 'A Book of Spells')
        result = request(base, game + '/items/use', {'handle': book['handle']})
        assert result['messages'] == ['You learn the spell of Phase Door'], result['messages']
        after = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(after[12:14], 'little')
        assert after[offset+60:offset+64].hex() == '93a13a49'
        resumed, state = load_floor(base, after)
        assert (state['clock'], state['health']) == (5751, 6)
        assert [item['name'] for item in state['bag']] == ['A Ring', 'An Amulet', 'Wand']
        assert any(spell['index'] == 4 and spell['canCast'] for spell in state['spells']), state['spells']
        cast = request(base, resumed + "/spells/cast", {"index": 4})["state"]
        assert (cast["x"], cast["y"], cast["mana"], cast["clock"]) == (48, 50, 4, 5801)
        saved = request(base, resumed + "/save", binary_response=True)
        offset = int.from_bytes(saved[12:14], "little")
        assert saved[offset+60:offset+64].hex() == "7247d351"
        for action in (7, 7, 8, 8) + (7,) * 11:
            move = request(base, resumed + '/move', {'action': action})
            request(base, resumed + '/scene')
        state = move['state']
        assert (state['x'], state['y'], state['clock']) == (33, 48, 6176)
        corridor = request(base, resumed + '/save', binary_response=True)
        escape, _ = load_floor(base, corridor)
        cast = request(base, escape + '/spells/cast', {'index': 4})['state']
        assert (cast['x'], cast['y'], cast['mana'], cast['clock']) == (27, 49, 3, 6226)
        saved = request(base, escape + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little')
        assert saved[offset+60:offset+64].hex() == 'a6cacfae'
        for action in (1, 1, 10):
            request(base, escape + '/scene')
            state = request(base, escape + '/move', {'action': action})['state']
        assert (state['level'], state['x'], state['y']) == (7, 12, 6)
        assert base64.b64decode(state['map'])[3 * (5 * 64 + 12)] == 32
        check_native_frame(request(base, escape + '/scene')['operations'], 78,
                           '3286be2071f62bf82aa17b5be1a93da8a77654ea3cbfd1112430766cfa0edfd6')
        terrain = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-terrain61-7.sav.gz").read_bytes())
        assert hashlib.sha256(terrain).hexdigest() == "bd64d295a985e832864f9586a6e667c3d0d4c06a0c031ed6aa785874503e59e6"
        landing, state = load_floor(base, terrain)
        assert (state["level"], state["x"], state["y"], state["clock"]) == (7, 17, 5, 6301)
        seventh, _ = load_floor(base, request(base, landing + "/save", binary_response=True))
        for game in (landing, seventh):
            frame = request(base, game + '/scene')['operations']
            check_native_frame(frame, 113, '2d41b3a1b007f66f5b637dba0f16a61d266529f9089623b973170de5e51ea86f')
        fight, _ = load_floor(base, corridor)
        for attack, drain, intelligence, rng in (
            ('The Pale Wraith ignores your puny attack.', 'You lose  Mana', 60, 'd22b3d69'),
            ('You missed the Pale Wraith!', 'You feel stupider!', 58, 'e322beca'),
        ):
            result = request(base, fight + '/move', {'action': 7})
            assert result['message'].splitlines() == [
                attack, 'The Pale Wraith touches you!', drain, 'You resist the attack!']
            state = result['state']
            assert (state['health'], state['mana'], base64.b64decode(state['attributes'])[5]) == (7, 3, intelligence)
            saved = request(base, fight + '/save', binary_response=True)
            offset = int.from_bytes(saved[12:14], 'little')
            assert saved[offset+60:offset+64].hex() == rng
        result = request(base, fight + '/move', {'action': 7})
        assert result['message'].splitlines() == ['The Pale Wraith avoids your blow.', 'The Dust Elemental buffets you!']
        assert result['state']['deathReason'] == 'Killed by a Dust Elemental'
    finally:
        stop_server(process)

    for second, position in ((5, (15, 4)), (24, (13, 9))):
        process, base = start_server(f'2026-12-19T12:27:{second:02d}Z')
        try:
            game, _ = load_floor(base, corridor)
            request(base, game + '/scene')
            request(base, game + '/spells/cast', {'index': 4})
            for action in (1, 1, 10):
                request(base, game + '/scene')
                state = request(base, game + '/move', {'action': action})['state']
            assert (state['level'], state['clock'], state['x'], state['y']) == (7, 6301, *position)
            frame = request(base, game + '/scene')['operations']
            if second == 5:
                check_native_frame(frame, 79, '393fcda947f23a8a67cce80417c012f51d2e91d369334282e1ee5f7db63e2bd1')
            else:
                landing = request(base, game + '/save', binary_response=True)
        finally:
            stop_server(process)
    replay_turns(landing, [dict(action=1, x=13, y=8, health=7, clock=6326, rng='a508399e', messages=[],
                                map='835673e761ed9da84496a936deb1275cffa644f55c6cf7772c274f967119ac85')])


def check_west_six():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-west6.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '1f0d3006cfdb7ea81b8cd6586003a43d9f022f84b7aafcd443fb4d5c363190e8'
    process, base = start_server()
    try:
        game, _ = load_floor(base, saved)
        for action in (9, 5, 5, 5):
            request(base, game + '/move', {'action': action})
        pickup = request(base, game + '/items/get', {})
        assert pickup['messages'] == ['A Potion']
        fifth, state = load_floor(base, request(base, game + '/save', binary_response=True))
        potion, = (item for item in state['bag'] if item['name'] == 'A Potion')
        drink = request(base, fifth + '/items/use', {'handle': potion['handle']})
        assert drink['messages'] == ['You float into the air!', 'The Giant Bat bites you!']
        assert (drink['state']['clock'], drink['state']['health']) == (5751, 5)
        after = request(base, fifth + '/save', binary_response=True)
        offset = int.from_bytes(after[12:14], 'little')
        assert after[offset+60:offset+64].hex() == '27d65a8c'
        for action in (1, 1, 1, 10):
            request(base, game + '/move', {'action': action})
        returned = request(base, game + '/save', binary_response=True)
        check_detection_wand(base, returned, 5851, 'a1f20809',
                             'f0d526f1192d3dee7184f33a46bd9606bc9c210e2ed7f78aa9c00e66df2660dc', [])
        game, state = load_floor(base, returned)
        potion, = (item for item in state['bag'] if item['name'] == 'A Potion')
        assert potion['canUse'], potion
        drink = request(base, game + '/items/use', {'handle': potion['handle']})
        assert drink['messages'] == ['You float into the air!'], drink['messages']
        assert (drink['state']['clock'], drink['state']['health']) == (5851, 6)
        after = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(after[12:14], 'little')
        assert after[offset+60:offset+64].hex() == 'a1f20809'
        assert after[offset+64:offset+74] == bytes.fromhex('1e003e00ffff00000000')
        resumed, restored = load_floor(base, after)
        assert [item['name'] for item in restored['bag']] == ['A Ring', 'An Amulet', 'Wand']
        again = request(base, resumed + '/save', binary_response=True)
        start = int.from_bytes(again[12:14], 'little')
        assert again[start+60:start+74] == after[offset+60:offset+74]

        game, _ = load_floor(base, saved)
        for _ in range(5):
            result = request(base, game + '/move', {'action': 5})
            request(base, game + '/scene')
        assert result['message'].splitlines() == ['You missed the Evil Warrior!', 'The Evil Warrior hits you!']
        assert tuple(result['state'][k] for k in ('x', 'y', 'clock', 'health')) == (6, 32, 5701, -9)
        assert result['state']['deathReason'] == 'Killed by an Evil Warrior', result['state']['deathReason']

        game, _ = load_floor(base, saved)
        request(base, game + '/scene')
        for turn in range(35):
            rest = request(base, game + '/move', {'action': 59})
            assert rest['restPending'] == (turn < 34)
        assert rest['state']['clock'] == 7301
        for _ in range(4):
            request(base, game + '/scene')
            request(base, game + '/move', {'action': 1})
        hit = 'The Smirking Sneak Thief hits you!'
        for tick, due, rng, messages in (
            (7451, 7467, '1967ac09', ['You slash at air as the Smirking Sneak Thief dances back.', hit, hit]),
            (7501, 7501, '323b276b', ['You missed the Smirking Sneak Thief!', 'You feel a tug on your purse']),
        ):
            request(base, game + '/scene')
            result = request(base, game + '/move', {'action': 1})
            assert result['message'].splitlines() == messages, result['message']
            assert tuple(result['state'][k] for k in ('x', 'y', 'clock', 'health')) == (6, 24, tick, 3)
            after = request(base, game + '/save', binary_response=True)
            offset = int.from_bytes(after[12:14], 'little')
            assert after[offset+60:offset+64].hex() == rng
            check_saved_actors(after, {'actors': [(1, 6, 23, 0x87, due)]})
    finally:
        stop_server(process)


def check_six():
    landing = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-render5.sav.gz').read_bytes())
    for second, case in [(1, 'follower'), (9, 'render'), (23, 'passage'), (27, 'visible'), (31, 'hidden')]:
        clock = f'1993-08-07T14:22:{second:02d}+00:00'
        # Keep the pre-cache-fix saves loadable, including both original rendering checks.
        legacy = gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-legacy6-{second}.sav.gz').read_bytes())
        print(check_native_floor(legacy, f'--check-shade-{case}6'))
        saved = landing
        for restart in (False, True):
            process, base = start_server(clock)
            try:
                loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
                game = '/api/2/games/' + loaded['id']
                if restart:
                    for key in ('level', 'x', 'y', 'clock', 'health', 'mana', 'attributes', 'map'):
                        assert loaded['state'][key] == state[key], (case, key)
                    assert request(base, game + '/scene')['operations'] == frame
                    continue
                for action in (5, 5, 10):
                    request(base, game + '/scene')
                    state = request(base, game + '/move', {'action': action})['state']
                assert (state['level'], state['clock'], state['health']) == (6, 3176, 3)
                frame = request(base, game + '/scene')['operations']
                saved = request(base, game + '/save', binary_response=True)
                # CASTLE2 from shade-render5, two south steps then Down at the same DOS clock.
                digest, rng = {
                    1: ('3e7e7036beefd9d4ec94cdcef62bd139b9a28bf6d06dcf70c7e5c92d96449c14', '82086044'),
                    9: ('ab113029bf3080c5af54ce21474f4883b09ba008f4804805343cdcc0cb826db8', '8c91d438'),
                    23: ('1060cbf2d4a37556fc478084cb486647fd669184431523c4c57ff907b597274f', '27d05f58'),
                    27: ('071330c5d4c9214d8be8ce1e13ef375f9167b2badf0f1d82c437d067f88f592c', '4d1eb379'),
                    31: ('43b817785f7225d054154b2af6f1143b5b6266e917095300d449283e14d5ed2d', '2ccfc402'),
                }[second]
                assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
                offset = int.from_bytes(saved[12:14], 'little') + 60
                assert saved[offset:offset+4].hex() == rng
                print(check_native_floor(saved, f'--check-shade-cache6-{second}'))
                game = '/api/2/games/' + request(base, '/api/2/games/load', legacy, 'application/octet-stream')['id']
                legacy_frame = request(base, game + '/scene')['operations']
                # Native 1088:03e0 paints the explored terrain icon twice but omits
                # the terrain symbol behind the actor on an unexplored cell.
                if case in ('visible', 'hidden'):
                    x, y, expected = ((22, 10, [0x9200, 33, 317] * 2) if case == 'visible'
                                      else (21, 11, [0x9200, 317]))
                    assert [d['resourceId'] for d in legacy_frame if (d['x'], d['y']) == (32*x, 32*y)] == expected
            finally:
                stop_server(process)


def check_east_eleven():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wolf11.sav.gz').read_bytes())
    probe = check_native_floor(saved, '--check-shade-wolf11')
    assert not probe['completed'] and probe['allocationRetries'] >= 100
    for restart in (False, True):
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            request(base, game + '/scene')
            if restart:
                assert loaded['state']['map'] == state['map']
                assert loaded['state']['clock'] == 11976
                result = request(base, game + '/move', {'action': 3})
                end = result['state']
                assert (end['clock'], end['health'], end['deathReason']) == (12026, -2, 'Killed by a Giant Red Ant')
                assert request(base, game + '/scene')['operations']
                continue
            for action in (2, 3):
                result = request(base, game + '/move', {'action': action})
                state = result['state']
                request(base, game + '/scene')
                if action == 2:
                    assert state['clock'] == 11926
                    cell = 3 * (40 * 64 + 37)
                    assert base64.b64decode(state['map'])[cell:cell+3] == bytes([34, 23, 106])
                    obj = next(o for o in state['objects'] if o['index'] == 106)
                    assert base64.b64decode(obj['state']) == bytes.fromhex('e461000004000000')
            assert result['message'].splitlines() == ['You missed the Giant Red Ant!', 'The Giant Red Ant missed you!']
            saved = request(base, game + '/save', binary_response=True)
            print(check_native_floor(saved, '--check-shade-ant11'))
        finally:
            stop_server(process)


def check_west_twelve(saved):
    for suffix, route, action, miss, hp, killer, shared in (
        ('wizard', '3564445566566637777377', 7, 'The Wizard avoids your blow.', -3, 'a Wizard', (49, 20, 149)),
        ('giant', '46466444656', 7, 'You missed the Frost Giant!', -11, 'a Frost Giant', (27, 47, 137)),
        ('dragon', '3564', 5, 'You missed the Adult Red Dragon!', -21, 'an Adult Red Dragon', (46, 44, 250)),
    ):
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            for step in map(int, route):
                request(base, game + '/scene')
                before = request(base, game + '/move', {'action': step})['state']
            request(base, game + '/scene')
            checkpoint = request(base, game + '/save', binary_response=True)
            native = check_native_floor(checkpoint, '--check-shade-west12-' + suffix)
            assert native['completed'] is False and native['allocationRetries'] >= 100
            assert native['messages'] == [miss]
            result = request(base, game + '/move', {'action': action})
            assert result['message'].splitlines()[0] == miss
            after = result['state']
            assert (after['health'], after['deathReason']) == (hp, 'Killed by ' + killer)
            assert after['clock'] == before['clock'] + 50
            x, y, index = shared
            records = []
            for state in (before, after):
                assert base64.b64decode(state['map'])[3*(64*y+x)+2] == index
                obj = next(o for o in state['objects'] if o['index'] == index)
                records.append(base64.b64decode(obj['state']))
            assert records[0] == records[1] and records[0][:2] != bytes(2) and records[0][2:4] != bytes(2)
            assert request(base, game + '/scene')['operations']
        finally:
            stop_server(process)

    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        for action in map(int, "4565465435656677773737737776"):
            request(base, game + '/scene')
            state = request(base, game + '/move', {'action': action})['state']
        assert (state['x'], state['y'], state['clock'], state['health']) == (32, 52, 14676, 2)
        request(base, game + "/scene")
        west = request(base, game + '/save', binary_response=True)
        assert hashlib.sha256(west).hexdigest() == "d313ab68a987c63e0ee627ff32ec7c8e87b49efe4b1f19125d620f4c4ccc9e02"
    finally:
        stop_server(process)

    for action, enemy in ((6, 'Giant Red Ant'), (8, 'White Wolf')):
        native = check_native_floor(west, f'--check-shade-west12-{action}')
        assert native['completed'] is False and native['allocationRetries'] >= 100
        assert native['messages'] == [f'The {enemy} avoids your blow.']
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', west, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            request(base, game + '/scene')
            result = request(base, game + '/move', {'action': action})
            state = result['state']
            assert result['message'].splitlines()[0] == native['messages'][0]
            # CASTLE2 stalls here. Check the managed fallback independently.
            assert (state['clock'], state['health'], state['deathReason']) == (14726, -5, 'Killed by a White Wolf')
            for snapshot in (loaded['state'], state):
                assert base64.b64decode(snapshot['map'])[3*(47*64+27)+2] == 137
                shared = next(o for o in snapshot['objects'] if o['index'] == 137)
                assert base64.b64decode(shared['state']) == bytes.fromhex('be62c06200000000')
            assert request(base, game + '/scene')['operations']
        finally:
            stop_server(process)


def check_wraith_landing(saved):
    # CASTLE2 stalls while trying to allocate a map record in four directions.
    # C# keeps both map links and advances the blocked actor's deadline.
    for action in range(1, 10):
        native = check_native_floor(saved, f'--check-shade-wraith12-{action}')
        if action not in (1, 2, 4, 7):
            assert native['turns'][0]['action'] == action
            replay_turns(saved, native['turns'])
            continue
        assert native['completed'] is False and native['allocationRetries'] >= 100
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            request(base, game + '/scene')
            result = request(base, game + '/move', {'action': action})
            state = result['state']
            assert (state['clock'], state['health']) == (13951, -7 if action == 7 else -4)
            assert state['deathReason'] == 'Killed by an Air Elemental'
            index = 76 if action == 7 else 228
            shared = next(obj for obj in state["objects"] if obj["index"] == index)
            expected = "4061466100000000" if action == 7 else "2c652e6500000000"
            assert base64.b64decode(shared["state"]) == bytes.fromhex(expected)
            assert request(base, game + '/scene')['operations']
        finally:
            stop_server(process)


def check_resistance(saved, level):
    stacks = [f"--check-shade-stack{level}-{a}-{b}" for a in (21, 22) for b in (21, 22)]
    for case in (f"--check-shade-acid{level}", f"--check-shade-fear{level}", *stacks):
        native = check_native_floor(saved, case)
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            mana = loaded['state']['mana']
            for turn in native['turns']:
                request(base, game + '/scene')
                if turn['action'] in (1, 5):
                    state = request(base, game + '/move', {'action': turn['action']})['state']
                else:
                    result = request(base, game + '/spells/cast', {'index': turn['action']})
                    state = result['state']
                    assert result['messages'] == turn['messages'], result['messages']
                    mana += 2
                    assert state['mana'] == mana
                assert (state['health'], state['clock']) == (turn['health'], turn['clock'])
                assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == turn['map']
            if state['deathReason']:
                assert case == '--check-shade-acid13' and state['health'] == -7
                continue
            assert state['health'] == (11 if level == 15 else 2)
            cast = request(base, game + '/save', binary_response=True)
            rng = int.from_bytes(cast[12:14], 'little') + 60
            assert cast[rng:rng+4].hex() == native['rng']
        finally:
            stop_server(process)
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', cast, 'application/octet-stream')
            restored = loaded['state']
            if case in stacks:
                check_native_floor(cast, case + '-save')
                resaved = request(base, '/api/2/games/' + loaded['id'] + '/save', binary_response=True)
                check_native_floor(resaved, case + '-save')
            for key in ('map', 'health', 'mana', 'clock', 'spells'):
                assert state[key] == restored[key], key
        finally:
            stop_server(process)


def check_create_scroll(saved, *, south=False):
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        request(base, game + '/scene')
        if south:
            for _ in range(3):
                request(base, game + '/move', {'action': 5})
                request(base, game + '/scene')
            saved = request(base, game + '/save', binary_response=True)
        level = loaded['state']['level']
        native = check_native_floor(saved, '--check-shade-safe13' if south else f'--check-shade-create{level}')
        scroll, = loaded['state']['bag']
        assert scroll['canUse']
        result = request(base, game + '/items/use', {'handle': scroll['handle']})
        state = result['state']
        assert result['messages'] == native['messages'], result['messages']
        assert (state['health'], state['clock']) == (native['health'], native['clock']) == ((2, 14876) if south else {13: (-7, 14801), 15: (-3, 24876), 22: (9, 28026)}[level])
        assert not state['bag'] and bool(state['deathReason']) == (level != 22 and not south)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        objects = {o['index']: base64.b64decode(o['state']) for o in state['objects']}
        if level == 15:
            assert (objects[29][4], objects[30][4]) == (17, 4)
            return
        if level == 22:
            assert (objects[44][4], objects[45][4]) == (9, 18)
        else:
            assert (objects[42][4], objects[43][4]) == ((1, 8) if south else (5, 6))
            if not south:
                return
        scene = request(base, game + '/scene')['operations']
        consumed = request(base, game + '/save', binary_response=True)
        rng = int.from_bytes(consumed[12:14], 'little') + 60
        assert consumed[rng:rng+4].hex() == native['rng']
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', consumed, 'application/octet-stream')
        for key in ('map', 'level', 'x', 'y', 'clock', 'health', 'bag'):
            assert loaded['state'][key] == state[key], key
        restored = {o['index']: base64.b64decode(o['state']) for o in loaded['state']['objects']}
        if level == 22:
            assert (restored[44], restored[45]) == (objects[44], objects[45])
            for case, hp, tick in (("slow22", 9, 28063), ("acid22", 7, 28051)):
                turns = check_native_floor(consumed, "--check-shade-" + case)["turns"]
                assert (turns[-1]["health"], turns[-1]["clock"]) == (hp, tick)
                replay_turns(consumed, turns)
        else:
            # The wolf shares the northern trap. Its heap handle relocates on load.
            assert restored[42][:2] != bytes(2) and restored[42][2:] == objects[42][2:]
            assert restored[43] == objects[43]
            check_native_floor(consumed, '--check-shade-spent13')
            resaved = request(base, '/api/2/games/' + loaded['id'] + '/save', binary_response=True)
            check_native_floor(resaved, '--check-shade-spent13')
        assert request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations'] == scene
    finally:
        stop_server(process)


def check_north_thirteen(saved):
    turns = check_native_floor(saved, "--check-shade-north13")["turns"]
    assert [t["health"] for t in turns] == [2, 2, 0]
    assert turns[-1]["messages"] == ["You are engulfed in flames!"]
    replay_turns(saved, turns)
    search = check_native_floor(saved, "--check-shade-search13")["turns"]
    assert [t["health"] for t in search] == [2, 2, 2, -5]
    assert search[-1]["messages"] == ["The White Wolf freezes you!", "You are interrupted!"]
    replay_turns(saved, search)
    wolf = check_native_floor(saved, "--check-shade-wolf13")["turns"]
    assert [t["health"] for t in wolf] == [2, 2, -6]
    assert wolf[-1]["messages"] == ["The White Wolf evades your attack!", "The White Wolf freezes you!"]
    replay_turns(saved, wolf)


def check_glyph_descent(saved):
    turns = check_native_floor(saved, '--check-shade-glyph13')['turns']
    assert turns[54]['messages'] == ['You trigger a hidden glyph!', 'You lose  Mana']
    stairs = replay_turns(saved, turns)
    check_native_floor(stairs, '--check-shade-stairs13')
    process, base = start_server('1993-08-07T14:22:00+00:00')
    try:
        loaded = request(base, '/api/2/games/load', stairs, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        request(base, game + '/scene')
        state = request(base, game + '/move', {'action': 10})['state']
        assert (state['level'], state['x'], state['y'], state['clock']) == (14, 50, 15, 17251)
        assert (state['health'], state['mana']) == (2, 3)
        frame = request(base, game + '/scene')['operations']
        landing = request(base, game + '/save', binary_response=True)
        check_native_floor(landing, '--check-shade-landing14')
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        for key in ('level', 'x', 'y', 'health', 'mana', 'clock', 'map', 'attributes'):
            assert loaded['state'][key] == state[key], key
        assert request(base, game + '/scene')['operations'] == frame
        check_native_floor(request(base, game + '/save', binary_response=True), '--check-shade-landing14')
    finally:
        stop_server(process)


def check_elemental_thirteen(saved):
    for case, health in [('ice', -14), ('magma', -3), ('dormant', -17)]:
        turns = check_native_floor(saved, f'--check-shade-{case}13')['turns']
        assert turns[-1]['health'] == health
        if case != 'ice':
            assert turns[45]['messages'] == ['You find a secret door!']
        replay_turns(saved, turns)
        if case == 'dormant':
            checkpoint = replay_turns(saved, turns[:-1])
            assert hashlib.sha256(checkpoint).hexdigest() == '0d203e27cc8649b578732cba059ea4ba46e4094e41f3bb09f99f45f9f5af5574'
            check_native_floor(checkpoint, '--check-shade-secret13')
            replay_turns(checkpoint, turns[-1:])


def check_scroll_descent():
    def bag_contents(state):
        # Native loading relocates heap handles. Compare every item property.
        return [{k: v for k, v in item.items() if k != "handle"} for item in state["bag"]]

    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-live12.sav.gz').read_bytes())
    for second in (9, 1, 2, 3, 12):
        process, base = start_server(f'1993-08-07T14:22:{second:02d}+00:00')
        try:
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            if second == 9:
                for action in map(int, "4444564454432246667377447466"):
                    request(base, game + '/scene')
                    state = request(base, game + '/move', {'action': action})['state']
                assert (state['x'], state['y'], state['clock']) == (47, 56, 14676)
                assert [o['name'] for o in state['ground']] == ['A Scroll']
                picked = request(base, game + '/items/get', {})['state']
                assert not picked['ground'] and picked['bag'][0]['name'] == 'A Scroll'
                saved = request(base, game + '/save', binary_response=True)
            request(base, game + '/scene')
            state = request(base, game + '/move', {'action': 10})['state']
            assert (state['level'], state['clock'], state['health']) == (13, 14701, 2)
            # Reading is available on the generated Level 13 floor. All other properties persist.
            assert not picked["bag"][0]["canUse"] and state["bag"][0]["canUse"]
            assert bag_contents(state) == [dict(bag_contents(picked)[0], canUse=True)]
            frame = request(base, game + '/scene')['operations']
            arrival = request(base, game + '/save', binary_response=True)
            if second == 9:
                print(check_native_floor(arrival, '--check-shade-scroll13'))
                check_elemental_thirteen(arrival)
                check_glyph_descent(arrival)
        finally:
            stop_server(process)
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', arrival, 'application/octet-stream')
            assert bag_contents(loaded["state"]) == bag_contents(state)
            for key in ("level", "x", "y", "clock", "health", "mana", "attributes", "map"):
                assert loaded['state'][key] == state[key], (second, key)
            assert request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations'] == frame
            if second == 9:
                resaved = request(base, "/api/2/games/" + loaded["id"] + "/save", binary_response=True)
                print(check_native_floor(resaved, "--check-shade-scroll13"))
        finally:
            stop_server(process)


def check_east_fourteen(saved):
    turns = check_native_floor(saved, "--check-shade-east14")["turns"]
    assert turns[0]["messages"] == ["You trigger a hidden glyph!", "You are hit by Fire!"]
    assert turns[0]["health"] == -4
    replay_turns(saved, turns)
    turns = check_native_floor(saved, "--check-shade-search14")["turns"]
    assert turns[0]["messages"] == ["You find a trap!"] and turns[0]["clock"] == 17851
    assert turns[4]["health"] == 2 and turns[4]["messages"] == ["You trigger a hidden glyph!", "You are hit by Fire!"]
    assert (turns[-1]["x"], turns[-1]["health"], turns[-1]["clock"]) == (51, 3, 20051)
    corridor = replay_turns(saved, turns)
    check_native_floor(corridor, "--check-shade-corridor14")
    assert hashlib.sha256(corridor).hexdigest() == "a56cb794b6bdaa4ae8a245d3f16ad459917099fa752e0cc75e59c24d2e6ad539"
    doors = check_native_floor(corridor, "--check-shade-door14")["turns"]
    assert (doors[-2]["x"], doors[-2]["y"], doors[-2]["health"], doors[-2]["clock"]) == (53, 43, 5, 23226)
    assert doors[-1]["messages"] == ["The Manticore bites you!"]
    assert (doors[-1]["x"], doors[-1]["y"], doors[-1]["health"], doors[-1]["clock"]) == (54, 44, -3, 23251)
    # CASTLE2 1088:03e0 paints symbol 31 under icon 342 on the unexplored tile at (56,45).
    replay_turns(corridor, doors, scene_checks={23226: "013768f0aff3f8949e9552b34da2b4d6954eb492ff32ec0752bbeb1a284e8d18"})
    room = check_native_floor(corridor, "--check-shade-room14")["turns"]
    assert (room[60]["health"], room[61]["health"], room[61]["clock"]) == (11, 9, 26851)
    assert room[61]["messages"] == ["The Manticore bites you!"]
    assert room[62]["messages"] == ["The Wizard hits you!"]
    assert (room[64]["x"], room[64]["y"], room[64]["health"], room[64]["clock"]) == (56, 47, 4, 26926)
    assert (room[-1]["x"], room[-1]["y"], room[-1]["health"], room[-1]["clock"]) == (53, 61, 5, 27376)
    assert room[-1]["messages"] == ["You are interrupted!"]
    # CASTLE2 redraws symbol 33 and item 75 beneath icon 342 on terrain 73.
    south = replay_turns(corridor, room, scene_checks={
        26851: "5ace2af5d483a8a1fee6df86709c9e8f95d3e2c98fbeb9261bb6c9a275a3beeb",
        26926: "efa10b71f36435cd6d417a72955d4ea928adf3a19e7fee58a095cbf89e190d37"})
    check_native_floor(south, "--check-shade-south14")
    assert hashlib.sha256(south).hexdigest() == "9f02bc4a2c21f327f6de5ae59e9a40ab02fdcc7dcb02258fcb98d6ceae78d894"
    west = check_native_floor(corridor, "--check-shade-west14")["turns"]
    assert len(west) == 93 and (west[-1]["x"], west[-1]["y"], west[-1]["health"]) == (16, 50, 11)
    stairs = replay_turns(corridor, west)
    check_native_floor(stairs, "--check-shade-stairs14")
    assert hashlib.sha256(stairs).hexdigest() == "046aedd6cfd3de159c2e6a7f8734e75de2f39a70bbd281ed0ae8268709261edf"


def check_armor_return(saved):
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        for action in (9, 5, 5, 5, 5):
            request(base, game + '/scene')
            state = request(base, game + '/move', {'action': action})['state']
        assert [o['name'] for o in state['ground']] == ['Suit of Rusty Armor']
        native = check_native_floor(request(base, game + '/save', binary_response=True), '--check-shade-armor14')
        result = request(base, game + '/items/get', {})
        assert result['messages'] == ['Suit of Rusty Armor']
        state = result['state']
        assert state['clock'] == 24901 and not state['ground']
        assert [o['name'] for o in state['bag']] == ['A Scroll', 'Suit of Rusty Armor']
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        picked = request(base, game + '/save', binary_response=True)
        assert check_native_floor(picked, '--check-shade-picked14')['map'] == native['map']
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', picked, 'application/octet-stream')
        assert not loaded['state']['ground']
        assert [o['name'] for o in loaded['state']['bag']] == ['A Scroll', 'Suit of Rusty Armor']
        again = request(base, '/api/2/games/' + loaded['id'] + '/save', binary_response=True)
        assert check_native_floor(again, '--check-shade-picked14')['map'] == native['map']
        game = '/api/2/games/' + loaded['id']
        armor = loaded['state']['bag'][1]
        assert armor['canEquip']
        equipped = request(base, game + '/items/equip', {'handle': armor['handle'], 'slot': 0})['state']
        assert equipped['equipment'][0]['name'] == armor['name'] and len(equipped['bag']) == 1
        worn = request(base, game + '/save', binary_response=True)
        check_native_floor(worn, '--check-shade-equipped14')
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', worn, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        assert loaded['state']['equipment'][0]['canRemove']
        removed = request(base, game + '/items/unequip', {'slot': 0})['state']
        assert [o['name'] for o in removed['bag']] == ['A Scroll', 'Suit of Rusty Armor']
        check_native_floor(request(base, game + '/save', binary_response=True), '--check-shade-removed14')
    finally:
        stop_server(process)


    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', worn, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        for action in (*map(int, "3333333322233455555433333333333333333444"), 10):
            request(base, game + '/scene')
            request(base, game + '/move', {'action': action})
        alternate = request(base, game + '/save', binary_response=True)
    finally:
        stop_server(process)
    turns = check_native_floor(alternate, '--check-shade-fall15')['turns']
    assert turns[-1]['nativeLevel'] == 18 and turns[-1]['messages'] == ['You fall through a trap door!']
    # Match the DOS clock in check_episode_two_new_player for generation on landing.
    landing = replay_turns(alternate, turns, clock='2026-10-23T10:20:30+00:00')
    process, base = start_server()
    try:
        state = request(base, '/api/2/games/load', landing, 'application/octet-stream')['state']
        assert (state['level'], state['x'], state['y'], state['clock'], state['health']) == (18, 24, 2, 27001, 11)
        assert state['equipment'][0]['name'] == armor['name']
    finally:
        stop_server(process)


def check_landing_twenty_four(saved):
    for route, hp in (("north24", -6), ("south24", -11), ("up24", -11), ("search24", -12)):
        turns = check_native_floor(saved, "--check-shade-" + route)["turns"]
        assert turns[-1]["health"] == hp
        replay_turns(saved, turns)


def check_cold_scroll(saved):
    process, base = start_server()
    try:
        assert saved[148:150] == bytes([11, 0]) and saved[338:340] == bytes(2)
        for case, target, resistance in (
            ('indirect26', (21, 11), 0), ('indirect26', (21, 11), 1), ('mutual26', (21, 11), 0),
            ('adjacent26', (21, 10), 0), ('kill26', (21, 10), 0),
            ('direct26', (21, 10), 0), ('near26', (21, 11), 1), ('item26', (8, 17), 0),
            ('cold26', (10, 18), 0), ('cancel26', None, 0), ('lethal26', (5, 21), 0),
            *(('splash26', (5, 21), n) for n in (0, 1, 2, 4, -1)),
        ):
            # Diagnostic copies only. The cold counter is the second signed word at DS:4a1e.
            sample = bytearray(saved)
            killed = case in ('adjacent26', 'kill26', 'indirect26', 'mutual26')
            if killed or case in ('direct26', 'near26'):
                sample[180:182] = bytes([12, 21])  # Stand two tiles south of the Gruesome Troll.
            if killed:
                troll = bytes.fromhex('0214210021002d3200000e000000c6710000020001ff0a15')
                assert sample.count(troll) == 1
                sample[sample.index(troll) + 2] = 16 if target == (21, 10) else 8
                if case == 'adjacent26':
                    sample[180] = 11
                elif case != 'kill26':
                    sample[148] = 3 if case == 'indirect26' else 2
            if case == 'lethal26':
                sample[148] = 8
            sample[338:340] = resistance.to_bytes(2, 'little', signed=True)
            sample = bytes(sample)
            pending, done = check_native_floor(sample, '--check-shade-' + case)['turns']
            loaded = request(base, '/api/2/games/load', sample, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            scroll, = loaded['state']['bag']
            assert scroll['canUse']
            use = request(base, game + '/items/use', {'handle': scroll['handle']})
            assert use['messages'] == pending['messages'] and use['state']['targeting'] == 'cold-ball'
            assert use['state']['clock'] == pending['clock'] and not use['state']['bag']
            result = (request(base, game + '/spells/target', dict(x=target[0], y=target[1])) if target
                      else request(base, game + '/spells/cancel', {}))
            if killed:
                assert result['state']['levelUpChoices'] and not result['state']['targeting']
                learned = request(base, game + '/spells/learn', {'index': done['learn']})
                result['messages'] += learned['messages']
                result['state'] = learned['state']
                assert learned['state']['experience'] == done['experience']
            state = result['state']
            assert result['messages'] == done['messages'] and not state['targeting'] and not state['bag']
            assert (state['health'], state['clock']) == (done['health'], done['clock'])
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == done['map']
            if done['health'] <= 0:
                assert state['deathReason'] == done['deathReason'] == 'Killed by a spell'
                if killed:
                    assert done['rng'] == 'd2d920cb'
                else:
                    assert done['rng'] == pending['rng']
                continue
            current = request(base, game + '/save', binary_response=True)
            offset = int.from_bytes(current[12:14], 'little') + 60
            assert current[offset:offset + 4].hex() == done['rng']
            if 'troll' in done:
                assert bytes.fromhex(done['troll']) in current
    finally:
        stop_server(process)


def check_summon_staff(saved):
    # Diagnostic copies only. The unmodified character dies before exhausting this staff.
    staff = bytes.fromhex('040300000000000064022200000020000000000000007d100000000000000000')
    assert saved.count(staff) == 1
    for charges in (0, 1, 8):
        sample = saved.replace(staff, staff[:14] + bytes([4 * charges]) + staff[15:])
        replay_staff(sample, charges)


def replay_staff(saved, charges):
    turns = check_native_floor(saved, '--check-shade-summon26')['turns']
    assert len(turns) == (6 if charges == 8 else 2)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        state = loaded['state']
        for turn in turns:
            request(base, game + '/scene')
            staff, = state['bag']
            assert staff['canUse']
            result = request(base, game + '/items/use', {'handle': staff['handle']})
            state = result['state']
            assert result['messages'] == turn['messages'], result['messages']
            assert (state['clock'], state['health'], state['mana']) == (turn['clock'], turn['health'], turn['mana'])
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == turn['map']
            if turn['health'] > 0:
                current = request(base, game + '/save', binary_response=True)
                assert bytes.fromhex(turn['staff']) in current
                offset = int.from_bytes(current[12:14], 'little') + 60
                assert current[offset:offset + 4].hex() == turn['rng']
        if charges == 8:
            assert state['deathReason'] == 'Killed by a Shadow'
            return
        assert result['messages'][0] == 'Phhhhttt'
        assert state['bag'][0]['name'].endswith('Summon Undead 0 charges')
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        restored = request(base, '/api/2/games/load', current, 'application/octet-stream')['state']
        assert restored['bag'][0]['name'] == state['bag'][0]['name']
        assert restored['bag'][0]['canUse'] and restored['clock'] == state['clock']
    finally:
        stop_server(process)


def check_deep_pickups(saved):
    for route, case, name in (("334", "staff26", "Staff"), ("65555", "scroll26", "A Scroll")):
        process, base = start_server()
        try:
            game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
            for action in map(int, route):
                request(base, game + '/scene')
                before = request(base, game + '/move', {'action': action})['state']
            request(base, game + '/scene')
            native = check_native_floor(request(base, game + '/save', binary_response=True), '--check-shade-' + case)
            result = request(base, game + '/items/get', {})
            assert result['messages'] == native['messages'] == [name]
            state = result['state']
            assert not state['ground'] and state['clock'] == before['clock']
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
            picked = request(base, game + '/save', binary_response=True)
            assert bytes.fromhex(native['item']) in picked
            if case == 'scroll26':
                check_cold_scroll(picked)
            else:
                check_summon_staff(picked)
        finally:
            stop_server(process)
        process, base = start_server()
        try:
            restored = request(base, '/api/2/games/load', picked, 'application/octet-stream')['state']
            assert [item['name'] for item in restored['bag']] == [name]
            assert not restored['ground'] and restored['map'] == state['map']
        finally:
            stop_server(process)


def check_trained_armor():
    trained = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-trained6.sav.gz").read_bytes())
    watch = check_native_floor(trained, "--check-shade-watch6")["turns"]
    assert [step["clock"] for step in watch] == [8351, 8401]
    replay_turns(trained, watch)
    bear = check_native_floor(trained, "--check-shade-bear6")["turns"]
    assert [step["health"] for step in bear] == [18, 11, 6, -2]
    assert bear[-1]["messages"][0] == "You hit the Brown Bear!"
    replay_turns(trained, bear)
    pool = check_native_floor(trained, "--check-shade-pool6")["turns"]
    assert pool[-2]["messages"] == ["You fell into a pool of water!"]
    assert pool[-1]["health"] == 16 and pool[-1]["clock"] == 8176
    replay_turns(trained, pool)
    bat = check_native_floor(trained, "--check-shade-bat6")["turns"]
    assert bat[-2]["messages"][-1] == "The Giant Bat is dead!"
    defeated = replay_turns(trained, bat)
    bracers = replay_turns(defeated, check_native_floor(defeated, "--check-shade-defeated6")["turns"])
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', bracers, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        pair, = request(base, game + '/items/get', {})['state']['bag']
        assert pair['equipmentSlots'] == [1]
        worn = request(base, game + '/items/equip', {'handle': pair['handle'], 'slot': 1})
        assert worn['state']['equipment'][1]['name'] == 'Enchanted Bracers of Defense'
        equipped = request(base, game + '/save', binary_response=True)
    finally:
        stop_server(process)
    for case in ('bracers6', 'protected6'):
        replay_turns(equipped, check_native_floor(equipped, '--check-shade-' + case)['turns'])
    landing = replay_turns(trained, check_native_floor(trained, "--check-shade-trained6")["turns"])
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        armor, = request(base, game + '/items/get', {})['state']['bag']
        assert armor['canEquip'] and armor['name'] == 'Suit of Studded Leather Armor'
        worn = request(base, game + '/items/equip', {'handle': armor['handle'], 'slot': 0})
        assert worn['messages'] == ['You feel less protected!', 'Equipped.']
        assert not worn['state']['equipment'][0]['canRemove']
        check_native_floor(request(base, game + '/save', binary_response=True), '--check-shade-cursed6')
    finally:
        stop_server(process)


def check_saved_actors(landing, turn):
    for species, x, y, flags, due in turn.get("actors", []):
        # LevelStorage writes the actor verbatim, including the due tick at offset 14.
        positions = [i for i in range(1, len(landing) - 24) if landing[i+1] == species
                     and landing[i+22:i+24] == bytes([y, x]) and landing[i+10] == flags]
        assert len(positions) == 1, (turn, species, positions)
        i = positions[0]
        assert int.from_bytes(landing[i+14:i+18], "little") == due


def check_deep_arrivals():
    check_trained_armor()
    # CASTLE2 segment 4:04a4, action 10, with DOS time 1993-08-07 14:22:ss.
    fixtures = Path(__file__).with_name("fixtures")
    live = gzip.decompress((fixtures / "shade-live23.sav.gz").read_bytes())
    safe = check_native_floor(live, "--check-shade-safe23")["turns"]
    assert (safe[-1]["x"], safe[-1]["y"], safe[-1]["health"], safe[-1]["clock"]) == (31, 16, 10, 28626)
    healthy = replay_turns(live, safe)
    replay_turns(live, check_native_floor(live, "--check-shade-south23")["turns"])
    replay_turns(live, check_native_floor(live, "--check-shade-search23")["turns"])
    turns = check_native_floor(live, "--check-shade-stairs23")["turns"]
    assert turns[2]["messages"] == ["The Fire Elemental burns you!"]
    burned = replay_turns(live, turns)
    arrival = gzip.decompress((fixtures / "shade-healthy24.sav.gz").read_bytes())
    east = replay_turns(arrival, check_native_floor(arrival, "--check-shade-east24")["turns"])
    live25 = gzip.decompress((fixtures / "shade-live25.sav.gz").read_bytes())
    stairs25 = replay_turns(live25, check_native_floor(live25, "--check-shade-stairs25")["turns"])
    live26 = gzip.decompress((fixtures / "shade-live26.sav.gz").read_bytes())
    live27 = gzip.decompress((fixtures / "shade-live27.sav.gz").read_bytes())
    replay_turns(live27, check_native_floor(live27, "--check-shade-door27")["turns"])
    east27 = check_native_floor(live27, "--check-shade-east27")["turns"]
    replay_turns(live27, east27[:-1])
    assert east27[-1]["messages"] == ["The Fire Elemental burns you!"] and east27[-1]["health"] == -2
    replay_turns(live27, east27)
    replay_turns(live27, check_native_floor(live27, "--check-shade-west27")["turns"])
    check_deep_pickups(live26)
    stairs26 = replay_turns(live26, check_native_floor(live26, "--check-shade-stairs26")["turns"])
    east26 = replay_turns(live26, check_native_floor(live26, "--check-shade-east26")["turns"])
    devil = check_native_floor(east26, "--check-shade-devil26")["turns"]
    assert [turn["health"] for turn in devil] == [11, 3, -28]
    replay_turns(east26, devil)
    legacy = gzip.decompress((fixtures / "shade-legacy8.sav.gz").read_bytes())
    check_native_floor(legacy, "--check-shade-north8")
    process, base = start_server()
    try:
        state = request(base, "/api/2/games/load", legacy, "application/octet-stream")["state"]
        assert (state["level"], state["x"], state["y"], state["clock"]) == (8, 55, 10, 4701)
    finally:
        stop_server(process)
    trained8 = gzip.decompress((fixtures / "shade-trained8.sav.gz").read_bytes())
    bear = check_native_floor(trained8, "--check-shade-trained8")["turns"]
    assert [turn["health"] for turn in bear[-4:]] == [18, 15, 8, -3]
    replay_turns(trained8, bear)
    safe = check_native_floor(trained8, "--check-shade-avoid8")["turns"]
    assert (safe[-1]["x"], safe[-1]["y"], safe[-1]["health"], safe[-1]["clock"]) == (36, 28, 18, 10451)
    replay_turns(trained8, safe)
    trained9 = gzip.decompress((fixtures / "shade-trained9.sav.gz").read_bytes())
    west = check_native_floor(trained9, "--check-shade-trained9")["turns"]
    assert (west[-1]["x"], west[-1]["y"], west[-1]["clock"]) == (29, 33, 11101)
    replay_turns(trained9, west)
    trained10 = gzip.decompress((fixtures / "shade-trained10.sav.gz").read_bytes())
    goblin = check_native_floor(trained10, "--check-shade-trained10")["turns"]
    assert goblin[5]["messages"] == ["You hit the Goblin!", "The Goblin is dead!", "The Bear-Man hits you!"]
    assert goblin[-1]["messages"] == ["You trigger a hidden glyph!"] and goblin[-1]["health"] == -12
    replay_turns(trained10, goblin)
    wizard10 = gzip.decompress((fixtures / "shade-wizard10.sav.gz").read_bytes())
    wizard = check_native_floor(wizard10, "--check-shade-wizard10")["turns"]
    assert [turn["health"] for turn in wizard] == [8, 8, -4]
    replay_turns(wizard10, wizard)
    retreat = check_native_floor(wizard10, "--check-shade-withdraw10")["turns"]
    assert retreat[19]["messages"][-1] == "The Wizard casts Phase Door!"
    assert retreat[-2]["messages"] == ["The Wizard casts Heal Medium Wounds!"]
    assert retreat[-1]["health"] == 0 and retreat[-1]["messages"] == ["The Wizard casts Lightning Bolt!"]
    replay_turns(wizard10, retreat)
    passage = check_native_floor(wizard10, "--check-shade-pass10")["turns"]
    assert (passage[-1]["x"], passage[-1]["y"], passage[-1]["health"], passage[-1]["clock"]) == (39, 60, 11, 13652)
    replay_turns(wizard10, passage)
    trained11 = gzip.decompress((fixtures / "shade-trained11.sav.gz").read_bytes())
    doors = check_native_floor(trained11, "--check-shade-trained11")["turns"]
    assert [turn["messages"] for turn in doors if turn["action"] == 42] == [["You find a secret door!"]] * 2
    replay_turns(trained11, doors)
    trained12 = gzip.decompress((fixtures / "shade-trained12.sav.gz").read_bytes())
    replay_turns(trained12, check_native_floor(trained12, "--check-shade-trained12")["turns"])
    trained13 = gzip.decompress((fixtures / "shade-trained13.sav.gz").read_bytes())
    approach = check_native_floor(trained13, "--check-shade-trained13")["turns"]
    assert (approach[-1]["x"], approach[-1]["y"], approach[-1]["clock"]) == (33, 26, 18926)
    replay_turns(trained13, approach)
    trained16 = gzip.decompress((fixtures / "shade-trained16.sav.gz").read_bytes())
    dust = check_native_floor(trained16, "--check-shade-trained16")["turns"]
    assert [turn["health"] for turn in dust[-2:]] == [3, -9]
    replay_turns(trained16, dust)
    strike = check_native_floor(trained16, "--check-shade-dust16")["turns"]
    assert strike[-1]["health"] == -5 and strike[-1]["messages"].count("The Dust Elemental buffets you!") == 2
    replay_turns(trained16, strike)
    east16 = check_native_floor(trained16, "--check-shade-east16")["turns"]
    assert east16[-2]["health"] == 8 and "You feel frailer!" in east16[-2]["messages"]
    assert east16[-1]["health"] == -12 and east16[-1]["attributes"] == "3c3c3c323a3c3b2f"
    replay_turns(trained16, east16)
    trained17 = gzip.decompress((fixtures / "shade-trained17.sav.gz").read_bytes())
    east17 = check_native_floor(trained17, "--check-shade-trained17")["turns"]
    assert east17[34]["messages"] == ["You find a secret door!"] and east17[34]["clock"] == 22201
    assert east17[-1]["health"] == -3 and "Horned Devil" in east17[-1]["messages"][0]
    replay_turns(trained17, east17)
    dragon17 = check_native_floor(trained17, "--check-shade-dragon17")["turns"]
    assert dragon17[-1]["health"] == 2 and "Very Old Red Dragon" in dragon17[-1]["messages"][0]
    replay_turns(trained17, dragon17)
    stairs17 = check_native_floor(trained17, "--check-shade-stairs17")["turns"]
    assert stairs17[76]["messages"] == ["A cloud of gas surrounds you!", "You fall asleep!"]
    assert stairs17[76]["clock"] - stairs17[75]["clock"] == 625
    assert (stairs17[-1]["x"], stairs17[-1]["y"], stairs17[-1]["health"]) == (13, 25, 12)
    stair_save = replay_turns(trained17, stairs17)
    for second, x, y in ((44, 55, 31), (46, 32, 7), (50, 52, 1)):
        check_trained_descent(stair_save, second, (18, x, y, 24376), (12, 3))
    trained18 = gzip.decompress((fixtures / "shade-trained18.sav.gz").read_bytes())
    east18 = check_native_floor(trained18, "--check-shade-trained18")["turns"]
    assert (east18[-1]["x"], east18[-1]["y"], east18[-1]["health"]) == (52, 1, 13)
    replay_turns(trained18, east18)
    trained19 = gzip.decompress((fixtures / "shade-trained19.sav.gz").read_bytes())
    dragon19 = check_native_floor(trained19, "--check-shade-trained19")["turns"]
    assert dragon19[0]["health"] == -2 and "Adult Green Dragon" in dragon19[0]["messages"][0]
    replay_turns(trained19, dragon19)
    stairs19 = check_native_floor(trained19, "--check-shade-stairs19")["turns"]
    assert (stairs19[-1]["x"], stairs19[-1]["y"], stairs19[-1]["health"]) == (17, 6, 13)
    replay_turns(trained19, stairs19)
    trained20 = gzip.decompress((fixtures / "shade-trained20.sav.gz").read_bytes())
    stairs20 = check_native_floor(trained20, "--check-shade-trained20")["turns"]
    assert stairs20[38]["mana"] == 2 and stairs20[39]["messages"] == ["You fell into a pit!"]
    assert (stairs20[-1]["x"], stairs20[-1]["y"], stairs20[-1]["health"]) == (18, 2, 15)
    replay_turns(trained20, stairs20)
    trained21 = gzip.decompress((fixtures / "shade-trained21.sav.gz").read_bytes())
    devil21 = check_native_floor(trained21, "--check-shade-trained21")["turns"]
    assert devil21[-1]["health"] == -11 and "Horned Devil" in devil21[-1]["messages"][0]
    replay_turns(trained21, devil21)
    stairs21 = check_native_floor(trained21, "--check-shade-stairs21")["turns"]
    assert (stairs21[-1]["x"], stairs21[-1]["y"], stairs21[-1]["health"]) == (13, 12, 9)
    stair_save = replay_turns(trained21, stairs21)
    for second, x, y in ((0, 24, 45), (5, 14, 12), (10, 1, 62)):
        check_trained_descent(stair_save, second, (22, x, y, 28651), (9, 2))
    trained22 = gzip.decompress((fixtures / "shade-trained22.sav.gz").read_bytes())
    replay_turns(trained22, check_native_floor(trained22, "--check-shade-trained22")["turns"])
    stairs22 = check_native_floor(trained22, "--check-shade-stairs22")["turns"]
    assert stairs22[20]["messages"] == ["A cloud of gas surrounds you!"]
    assert (stairs22[-1]["x"], stairs22[-1]["y"], stairs22[-1]["health"]) == (5, 56, 10)
    check_trained_descent(replay_turns(trained22, stairs22), 0, (23, 23, 12, 29826), (10, 2))
    trained23 = gzip.decompress((fixtures / "shade-trained23.sav.gz").read_bytes())
    stairs23 = check_native_floor(trained23, "--check-shade-trained23")["turns"]
    assert stairs23[3]["messages"] == [] and stairs23[4]["messages"] == ["You find a secret door!"]
    assert (stairs23[-1]["x"], stairs23[-1]["y"], stairs23[-1]["health"]) == (6, 51, 10)
    check_trained_descent(replay_turns(trained23, stairs23), 0, (24, 40, 5, 31351), (10, 2))
    trained24 = gzip.decompress((fixtures / "shade-trained24.sav.gz").read_bytes())
    stairs24 = check_native_floor(trained24, "--check-shade-trained24")["turns"]
    assert (stairs24[-1]["x"], stairs24[-1]["y"], stairs24[-1]["health"]) == (18, 34, 10)
    check_trained_descent(replay_turns(trained24, stairs24), 0, (25, 47, 5, 31576), (10, 2))
    for case in ("heal24", "late24"):
        turns = check_native_floor(trained24, "--check-shade-" + case)["turns"]
        assert (turns[-1]["health"], turns[-1]["clock"]) == (18, 31601)
        healed = replay_turns(trained24, turns)
        if case == "heal24":
            for second, x, y in ((0, 47, 5), (2, 48, 11), (7, 51, 2), (9, 45, 24),
                                 (17, 39, 14), (21, 19, 33), (38, 18, 42)):
                check_trained_descent(healed, second, (25, x, y, 31626), (18, 1))
    healed25 = gzip.decompress((fixtures / "shade-healed25.sav.gz").read_bytes())
    direct = check_native_floor(healed25, "--check-shade-healed25")["turns"]
    assert direct[-1]["health"] == 0 and direct[-1]["messages"] == ["The Air Elemental buffets you!"]
    replay_turns(healed25, direct)
    passage = check_native_floor(healed25, "--check-shade-stairs25-heal")["turns"]
    assert (passage[-1]["x"], passage[-1]["y"], passage[-1]["clock"]) == (33, 58, 33726)
    stairs = replay_turns(healed25, passage)
    for second, x, y in ((0, 12, 38), (17, 39, 49), (28, 1, 5)):
        check_trained_descent(stairs, second, (26, x, y, 33751), (18, 0))
    trained25 = gzip.decompress((fixtures / "shade-trained25.sav.gz").read_bytes())
    devils25 = check_native_floor(trained25, "--check-shade-trained25")["turns"]
    assert [turn["health"] for turn in devils25] == [10, 2, -11]
    replay_turns(trained25, devils25)
    escape25 = check_native_floor(trained25, "--check-shade-escape25")["turns"]
    assert (escape25[-1]["x"], escape25[-1]["y"], escape25[-1]["health"]) == (26, 52, 2)
    stair_save = replay_turns(trained25, escape25)
    for second, x, y in ((0, 53, 17), (1, 55, 45), (11, 40, 42)):
        check_trained_descent(stair_save, second, (26, x, y, 31751), (2, 2))
    east25 = check_native_floor(trained25, "--check-shade-east25")["turns"]
    assert (east25[-1]["x"], east25[-1]["y"]) == (30, 55)
    replay_turns(trained25, east25)
    healed26 = gzip.decompress((fixtures / "shade-healed26.sav.gz").read_bytes())
    corridor = check_native_floor(healed26, "--check-shade-healed26")["turns"]
    assert (corridor[-1]["x"], corridor[-1]["y"], corridor[-1]["health"]) == (23, 35, 12)
    check_trained_descent(replay_turns(healed26, corridor), 0, (27, 53, 31, 35451), (12, 0))
    healed27 = gzip.decompress((fixtures / "shade-healed27.sav.gz").read_bytes())
    doors27 = check_native_floor(healed27, "--check-shade-healed27")["turns"]
    assert [t["messages"] for t in doors27 if t["action"] == 42] == [[], ["You find a secret door!"], ["You find a secret door!"]]
    replay_turns(healed27, doors27)
    west27 = gzip.decompress((fixtures / "shade-west27-trained.sav.gz").read_bytes())
    dart = check_native_floor(west27, "--check-shade-trap27-healed")["turns"]
    assert dart[41]["messages"] == ["You are hit by a dart!"] and dart[41]["health"] == 10
    assert dart[-1]["health"] == -23 and dart[-1]["messages"] == ["Surtur hits you!"] * 2
    replay_turns(west27, dart)
    throne = check_native_floor(west27, "--check-shade-throne27")["turns"]
    assert (throne[-2]["x"], throne[-2]["y"], throne[-2]["health"]) == (45, 33, 8)
    assert throne[-1]["health"] == -21 and throne[-1]["storyPage"] == 23
    replay_turns(west27, throne)
    fiend = check_native_floor(west27, "--check-shade-fiend27")["turns"]
    assert fiend[:-1] == throne[:-1]
    assert (fiend[-1]["health"], fiend[-1]["clock"]) == (-27, 40801)
    assert fiend[-1]["messages"] == ["You missed the Abyss Fiend!", "Surtur summons a whirlwind around you!"]
    replay_turns(west27, fiend)
    trained26 = gzip.decompress((fixtures / "shade-trained26.sav.gz").read_bytes())
    for case, hp in (("glyph", -3), ("slow", -20), ("heal", -13), ("up", -15)):
        turns = check_native_floor(trained26, "--check-shade-trained26-" + case)["turns"]
        assert turns[0]["health"] == hp, turns
        replay_turns(trained26, turns)
    trained7 = gzip.decompress((fixtures / "shade-trained7.sav.gz").read_bytes())
    stairs7 = replay_turns(trained7, check_native_floor(trained7, "--check-shade-trained7")["turns"])
    arrivals = json.loads((fixtures / "shade-trained-arrivals.json").read_text())
    arrivals.extend(json.loads((fixtures / "shade-arrivals.json").read_text()))
    for turn in arrivals:
        level = turn["nativeLevel"]
        if level == 8:
            saved = stairs7
        elif level == 27:
            saved = stairs26
        elif level == 26:
            saved = stairs25
        elif level == 25:
            saved = east
        elif level == 24:
            saved = healthy if turn["health"] == 10 else burned
        else:
            saved = gzip.decompress((fixtures / f"shade-down{level-1}.sav.gz").read_bytes())
        assert hashlib.sha256(saved).hexdigest() == turn["sha256"]
        landing = replay_turns(saved, [turn], clock=f'1993-08-07T14:22:{turn["second"]:02}+00:00')
        check_saved_actors(landing, turn)
        for species, x, y, flags, due in turn["actors"]:
            if level == 8:
                continue
            delay = 30 if level == 24 and species in (22, 23) and flags == 15 else 0
            if level == 27 and species == 78 and flags == 15:
                delay = 25
            assert due == turn["clock"] + delay
        process, base = start_server()
        try:
            loaded = request(base, "/api/2/games/load", landing, "application/octet-stream")
            state = loaded["state"]
            assert (state["level"], state["x"], state["y"], state["clock"]) == (level, turn["x"], turn["y"], turn["clock"])
            assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == turn["map"]
            if level == 8:
                game = "/api/2/games/" + loaded["id"]
                for action, expected in ((9, (7, 14, 57, 9051)), (10, (8, turn["x"], turn["y"], 9076))):
                    state = request(base, game + "/move", {"action": action})["state"]
                    assert (state["level"], state["x"], state["y"], state["clock"]) == expected
        finally:
            stop_server(process)


def check_scroll_descent_twenty_two(saved):
    west = replay_turns(saved, check_native_floor(saved, "--check-shade-west22")["turns"])
    native = check_native_floor(west, "--check-shade-scroll22")
    process, base = start_server()
    try:
        loaded = request(base, "/api/2/games/load", west, "application/octet-stream")
        game = "/api/2/games/" + loaded["id"]
        scroll, = loaded["state"]["bag"]
        assert scroll["canUse"]
        result = request(base, game + "/items/use", {"handle": scroll["handle"]})
        assert result["messages"] == native["messages"] and not result["state"]["bag"]
        assert hashlib.sha256(base64.b64decode(result["state"]["map"])).hexdigest() == native["map"]
        spent = request(base, game + "/save", binary_response=True)
        rng = int.from_bytes(spent[12:14], "little") + 60
        assert spent[rng:rng+4].hex() == native["rng"]
    finally:
        stop_server(process)
    turns = check_native_floor(spent, "--check-shade-fall22")["turns"]
    assert turns[-1]["nativeLevel"] == 23 and turns[-1]["messages"] == ["You fall through a trap door!"]
    landing = replay_turns(spent, turns, clock="2026-10-23T10:20:30+00:00")
    process, base = start_server()
    try:
        state = request(base, "/api/2/games/load", landing, "application/octet-stream")["state"]
        assert (state["level"], state["x"], state["y"], state["health"], state["clock"]) == (23, 36, 9, 10, 28326)
        assert not state["bag"]
    finally:
        stop_server(process)


def check_ice_twenty_two(saved):
    turns = check_native_floor(saved, "--check-shade-search22")["turns"]
    assert turns[-1]["messages"] == ["The Ice Devil freezes you!", "You are interrupted!"]
    assert (turns[-1]["health"], turns[-1]["clock"]) == (-12, 28501)
    replay_turns(saved, turns)
    turns = check_native_floor(saved, "--check-shade-door22")["turns"]
    assert (turns[-1]["x"], turns[-1]["y"], turns[-1]["health"]) == (44, 5, 5)
    replay_turns(saved, turns)
    turns = check_native_floor(saved, "--check-shade-bump22")["turns"]
    assert turns[-1]["messages"][0] == "You missed the Ice Devil!"
    assert turns[-1]["health"] == -16
    replay_turns(saved, turns)
    turns = check_native_floor(saved, "--check-shade-rocks22")["turns"]
    assert turns[-1]["messages"] == ["You are hit by falling rocks!", "The Ice Devil freezes you!"]
    assert turns[-1]["health"] == -7
    replay_turns(saved, turns)
    turns = check_native_floor(saved, "--check-shade-ice22")["turns"]
    assert turns[-1]["messages"] == ["The Ice Devil freezes you!"]
    assert (turns[-1]["clock"], turns[-1]["health"]) == (28026, -6)
    replay_turns(saved, turns)


def check_fall_twenty(saved):
    turns = check_native_floor(saved, "--check-shade-fall20")["turns"]
    assert turns[-2]["messages"] == ["You fell into a pool of water!"]
    assert turns[-1]["nativeLevel"] == 22 and turns[-1]["health"] == 9
    assert turns[-1]["messages"] == ["You fall through a trap door!"]
    landing = replay_turns(saved, turns, clock="2026-10-23T10:20:30+00:00")
    process, base = start_server()
    try:
        state = request(base, "/api/2/games/load", landing, "application/octet-stream")["state"]
        assert (state["level"], state["health"], state["clock"]) == (22, 9, 27926)
        assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == turns[-1]["map"]
    finally:
        stop_server(process)


def check_blue_dragon(saved):
    turns = check_native_floor(saved, "--check-shade-stairs18")["turns"]
    assert (turns[-1]["x"], turns[-1]["y"], turns[-1]["health"], turns[-1]["clock"]) == (55, 16, 11, 27501)
    replay_turns(saved, turns)
    for route, hp, tick in (("blue18", -3, 27251), ("detour18", 0, 27326)):
        turns = check_native_floor(saved, "--check-shade-" + route)["turns"]
        assert (turns[-1]["health"], turns[-1]["clock"]) == (hp, tick)
        assert turns[-1]["messages"] == [
            "You missed the Very Old Blue Dragon!",
            "The Very Old Blue Dragon lashes you!",
            "The Very Old Blue Dragon tramples you!",
        ]
        replay_turns(saved, turns)


def check_white_dragons(saved):
    for route, age, hp, tick in (("north15", "Old", -6, 24851), ("east15", "Young", 0, 25301)):
        turns = check_native_floor(saved, "--check-shade-" + route)["turns"]
        assert (turns[-1]["health"], turns[-1]["clock"]) == (hp, tick)
        assert turns[-1]["messages"] == [
            f"You missed the {age} White Dragon!",
            f"The {age} White Dragon lashes you!",
            f"The {age} White Dragon tramples you!",
        ]
        replay_turns(saved, turns)


def check_south_stairs():
    check_scroll_descent()
    check_east_eleven()
    def fixture(name):
        return gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'shade-{name}.sav.gz').read_bytes())

    ogre = fixture("ogre10")
    for case, end in (("ogre10", (38, 12, -1, 10551)), ("statue10", (29, 9, -6, 10676))):
        turns = check_native_floor(ogre, "--check-shade-" + case)["turns"]
        assert tuple(turns[-1][k] for k in ("x", "y", "health", "clock")) == end
        replay_turns(ogre, turns)

    saved = fixture("stairs9")
    check_native_floor(saved, "--check-shade-stairs9")
    for restart in (False, True):
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            if not restart:
                for action in (3, 10):
                    request(base, game + '/scene')
                    result = request(base, game + '/move', {'action': action})
                assert result['message'].splitlines() == ['The Slime hit you!', 'You are covered with acid!']
                saved = request(base, game + '/save', binary_response=True)
            state = request(base, game)['state']
            assert tuple(state[k] for k in ('level', 'x', 'y', 'health', 'clock')) == (10, 27, 28, 8, 10401)
            frame = request(base, game + '/scene')['operations']
            fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
            draws = [[op[key] for key in fields] for op in frame]
            assert len(draws) == 1551
            assert hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest() == '88beab69bcfde1da79c18b3731791e44dfd6b028023d09438e2208b46933963f'
        finally:
            stop_server(process)
    turns = check_native_floor(saved, "--check-shade-acid10")["turns"]
    assert [(t["clock"], t["health"]) for t in turns] == [(10426, 8), (10476, -6)]
    replay_turns(saved, turns)
    turns = check_native_floor(saved, "--check-shade-shadow10")["turns"]
    assert (turns[-1]["clock"], turns[-1]["health"]) == (10676, -3)
    replay_turns(saved, turns)

    turns = check_native_floor(saved, "--check-shade-marker10")["turns"]
    assert [(t["x"], t["y"]) for t in turns[14:17]] == [(30, 43), (30, 44), (30, 45)]
    replay_turns(saved, turns, check_marker=True)

    turns = check_native_floor(saved, "--check-shade-bandit10")["turns"]
    assert [(t["clock"], t["health"]) for t in turns[-3:]] == [(10901, 4), (11001, 4), (11051, 0)]
    replay_turns(saved, turns, scene_checks={10601: "555560948ae1b6b77f09405f3119ad441e35e784638dfc0f56143ccfb35e7282"})

    for case in ("ant10", "giant10"):
        turns = check_native_floor(saved, "--check-shade-" + case)["turns"]
        assert [(t["clock"], t["health"]) for t in turns[-2:]] == [(11326, 4), (11376, -4)]
        replay_turns(saved, turns)

    turns = check_native_floor(saved, "--check-shade-stair11")["turns"]
    assert len(turns) == 51 and turns[-1]["health"] == 5 and turns[-1]["clock"] == 11726
    stairs = replay_turns(saved, turns)
    for second, case in ((9, 'arrival11'), (5, 'pile11'), (16, 'room11'),
                         (28, 'passage11'), (33, 'slime11')):
        checkpoint = stairs
        for restart in (False, True):
            process, base = start_server(f'1993-08-07T14:22:{second:02d}+00:00')
            try:
                loaded = request(base, '/api/2/games/load', checkpoint, 'application/octet-stream')
                game = '/api/2/games/' + loaded['id']
                if restart:
                    for key in ('level', 'x', 'y', 'clock', 'health', 'mana', 'attributes', 'map'):
                        assert loaded['state'][key] == arrival[key], key
                    assert request(base, game + '/scene')['operations'] == frame
                else:
                    result = request(base, game + '/move', {'action': 10})
                    arrival = result['state']
                    slime = case == 'slime11'
                    assert (arrival['level'], arrival['clock'], arrival['health']) == (11, 11751, 2 if slime else 5)
                    assert (result['message'] or '').splitlines() == (
                        ['The Slime hit you!', 'You are covered with acid!'] if slime else [])
                    if case in ('room11', 'passage11'):
                        cell = 3 * (arrival['y'] * 64 + arrival['x'])
                        assert base64.b64decode(arrival['map'])[cell + 2] == 255
                        follower = next(o for o in arrival['objects'] if o['index'] == 255)
                        record = base64.b64decode(follower['state'])
                        assert int.from_bytes(record[:2], 'little') != 0 and record[2:] == bytes(6)
                    frame = request(base, game + '/scene')['operations']
                    checkpoint = request(base, game + '/save', binary_response=True)
                    print(check_native_floor(checkpoint, '--check-shade-' + case))
            finally:
                stop_server(process)

    passage = fixture("passage11")
    turns = check_native_floor(passage, "--check-shade-acid11")["turns"]
    assert turns[0]["messages"] == ["You are sprayed with acid!"]
    replay_turns(passage, turns)
    print(check_native_floor(fixture("live12"), "--check-shade-live12"))
    print(check_native_floor(fixture("live13"), "--check-shade-live13"))
    print(check_native_floor(fixture("live14"), "--check-shade-live14"))
    print(check_native_floor(fixture("live15"), "--check-shade-live15"))
    check_white_dragons(fixture("live15"))
    check_armor_return(fixture("live15"))
    check_blue_dragon(fixture("live18"))
    check_deep_arrivals()
    for level, health in ((23, -4), (24, -12)):
        saved = fixture(f"live{level}")
        turns = check_native_floor(saved, f"--check-shade-resist{level}")["turns"]
        assert turns[-1]["health"] == health and "Horned Devil" in turns[-1]["messages"][-1]
        replay_turns(saved, turns)
    check_landing_twenty_four(fixture("live24"))
    check_fall_twenty(fixture("live20"))
    check_ice_twenty_two(fixture("live22"))
    check_scroll_descent_twenty_two(fixture("live22"))
    check_east_fourteen(fixture("live14"))
    check_west_twelve(fixture("live12"))
    check_north_thirteen(fixture("live13"))
    check_resistance(fixture("live13"), 13)
    check_resistance(fixture("live15"), 15)
    check_create_scroll(fixture("live13"))
    check_create_scroll(fixture("live15"))
    check_create_scroll(fixture("live22"))
    check_create_scroll(fixture("live13"), south=True)
    print(check_native_floor(fixture("wraith12"), "--check-shade-wraith12"))
    check_wraith_landing(fixture("wraith12"))
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', passage, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        for action in map(int, "811122222334424"):
            request(base, game + '/scene')
            state = request(base, game + '/move', {'action': action})['state']
        assert (state['x'], state['y'], state['clock'], state['mana']) == (59, 46, 13901, 3)
        print(check_native_floor(request(base, game + '/save', binary_response=True), '--check-shade-link11'))
        request(base, game + '/scene')
        arrival = request(base, game + '/move', {'action': 10})['state']
        assert (arrival['level'], arrival['health'], arrival['clock']) == (12, 2, 13926)
        frame = request(base, game + '/scene')['operations']
        saved12 = request(base, game + '/save', binary_response=True)
        print(check_native_floor(saved12, '--check-shade-east12'))
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved12, 'application/octet-stream')
        for key in ('level', 'x', 'y', 'clock', 'health', 'mana', 'attributes', 'map'):
            assert loaded['state'][key] == arrival[key], key
        assert request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations'] == frame
    finally:
        stop_server(process)

    live = fixture("live11")
    turns = check_native_floor(live, "--check-shade-live11")["turns"]
    assert [(t["clock"], t["health"]) for t in turns] == [(11776, 5), (11801, 5), (11851, 5), (11901, -6)]
    replay_turns(live, turns)

    turns = check_native_floor(live, "--check-shade-east11")["turns"]
    assert tuple(turns[-1][k] for k in ("x", "y", "health", "clock")) == (10, 57, 5, 11901)
    replay_turns(live, turns)

    mirror = fixture("mirror11")
    print(check_native_floor(mirror, "--check-shade-mirror11"))
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', mirror, 'application/octet-stream')
        draws = request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations']
        assert [(d['kind'], d['resourceId'], d['mirrored']) for d in draws
                if (d['x'], d['y']) == (45 * 32, 32 * 32)] == [
                    (1, 0x9102, False), (3, 31, False), (2, 346, True)] * 2
    finally:
        stop_server(process)

    lizard = fixture("lizard10")
    turns = check_native_floor(lizard, "--check-shade-lizard10")["turns"]
    assert [(t["clock"], t["health"]) for t in turns] == [(10776, 2), (10826, 0)]
    replay_turns(lizard, turns)
    turns = check_native_floor(lizard, "--check-shade-thief10")["turns"]
    assert [(t["clock"], t["health"]) for t in turns[-2:]] == [(10926, 3), (10951, -4)]
    replay_turns(lizard, turns)
    turns = check_native_floor(lizard, "--check-shade-rat10")["turns"]
    assert [(t["clock"], t["health"]) for t in turns[-2:]] == [(10951, 8), (11001, -1)]
    replay_turns(lizard, turns)

    corridor = fixture("tile9")
    turns = check_native_floor(corridor, "--check-shade-corridor9")["turns"]
    assert turns[26]["health"] == 11 and turns[26]["clock"] == 11026
    assert len(turns) == 66 and turns[-1]["health"] == 10 and turns[-1]["clock"] == 12001
    replay_turns(corridor, turns)

    for case, tick, digest in (
        ("manticore9", 11676, "b773cfc32cd388e3bd9a357369170842fe1a1467a52c03fe9507ec9c4b472f24"),
        ("bear9", 13601, "8f0729abf7db921e0109dc23c0b2edab2a657182578272bc36e59fbbe4a3e7ea"),
    ):
        turns = check_native_floor(corridor, "--check-shade-" + case)["turns"]
        assert turns[-1]["health"] <= 0 and turns[-1]["clock"] == tick
        replay_turns(corridor, turns, death_scene=digest)

    dragon = fixture("dragon9")
    turns = check_native_floor(dragon, "--check-shade-dragon9")["turns"]
    assert [turn["action"] for turn in turns] == [6, 7, 7, 7, 7]
    assert turns[-1]["health"] == -1 and turns[-1]["clock"] == 10501
    replay_turns(dragon, turns)

    for second, x, y, rng, digest in (
        (37, 36, 34, 'e53ea35d', 'b5e961d7d10ded352c0f9a372fb22c4db55d78af6c28e1a38bfb5867aaf64f06'),
        (38, 33, 15, 'a9a99082', '8eedb8f7a2553fd5944ea095e6373e2354caea27934259e8e240211ed8d3304e'),
    ):
        turn = dict(action=10, x=x, y=y, clock=10301, health=11, messages=[], map=digest, rng=rng)
        saved = replay_turns(fixture('stairs7'), [turn], clock=f'2026-12-15T02:36:{second}Z')
        check_native_floor(saved, f'--check-shade-south{second}')

    # Legacy saves retain the original combined-floor population.
    check_native_floor(fixture('slime8'), '--check-shade-slime8')
    saved = fixture('south8')
    approach = check_native_floor(saved, '--check-shade-south8')['turns']
    check_native_floor(fixture('legacy-south9'), '--check-shade-south9')
    # CASTLE2 from the Level 8 download. Restart on Level 9 before climbing back.
    stairs = json.loads(Path(__file__).with_name('fixtures').joinpath('shade-south-stairs9.json').read_text())
    process, base = start_server()
    try:
        for second, turns in stairs.items():
            assert hashlib.sha256(saved).hexdigest() == turns[0]['sha256']
            clock = f'1993-08-07T14:22:{int(second):02d}+00:00'
            landing = replay_turns(saved, approach + turns[:1], clock=clock)
            check_saved_actors(landing, turns[0])
            loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
            assert loaded['state']['level'] == 9
            assert request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations']
            if second == '9':
                check_native_floor(landing, '--check-shade-cache9')
            if second == '0':
                returned = replay_turns(landing, turns[1:], clock=clock)
                check_saved_actors(returned, turns[1])
        for name, case, count, digest in (
            ('south9', 'render9', 1465, '01d15aa37f6d7eef27c53cf30eebe055f16394cd5550c26d4797c79ab5db09e0'),
            ('tile9', 'tile9', 1414, 'e539d21462d21fd5177141346dbd2a66be27d8b763e516bd3811e5ca56851a05'),
        ):
            recorded = fixture(name)
            turns = check_native_floor(recorded, '--check-shade-' + case)['turns']
            assert [turn["action"] for turn in turns] == ([5] if case == "render9" else list(map(int, "4333334343333333")))
            replay_turns(recorded, turns)
            loaded = request(base, '/api/2/games/load', recorded, 'application/octet-stream')
            frame = request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations']
            fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
            draws = [[op[key] for key in fields] for op in frame]
            assert len(draws) == count
            assert hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest() == digest
    finally:
        stop_server(process)


def check_decorated_five():
    process, base = start_server()
    try:
        for name, save_hash, count, frame_hash in (
            ('shade-decorated5', '103e91ef04fff48b4c9c524e2a97d15afb7888900353e7dc9f9549ecea5bad76',
             1244, 'ca9c77e38e1e583887d87286f1911e39a428c453307e2c175eff9751a897cfa8'),
            ('shade-road5', 'bc23afa00b028b387a2b3508a6f3b3362a9842d5ca248c7b42825ca8ceaa9642',
             1239, '4a465cd75e2f94208a85c4de2966fcb9007fdfdd56c941a9179855acf1e247e8'),
            # Collapse the two scratch bitmap flips at (44,34) into mirrored snake draws.
            ('shade-south5', '7fa70f462fdcab825fe273a3888ccbb766f70421671c77e2f2cc7c1f0b2335dc',
             1232, '184dcdd24775b3611792276ee747b270f6c3f06414589164a43e7bfc021eba0b'),
        ):
            saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'{name}.sav.gz').read_bytes())
            assert hashlib.sha256(saved).hexdigest() == save_hash, name
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            frame = request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations']
            check_native_frame(frame, count, frame_hash)
        goblin = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-goblin5.sav.gz').read_bytes())
        assert hashlib.sha256(goblin).hexdigest() == '3efbefe71cef2f8a2e28d61bc1b245362f748eb86bfcf5c6e5bb6e1b6fe99c0c'
        northwest, _ = load_floor(base, goblin)
        ogre = request(base, northwest + '/move', {'action': 8})
        assert ogre['message'].splitlines() == ['You missed the Huge Ogre!', 'The Huge Ogre hits you!']
        assert tuple(ogre['state'][k] for k in ('x', 'y', 'clock', 'health')) == (27, 27, 4276, -1)
        request(base, northwest + '/scene')
        west, _ = load_floor(base, goblin)
        for action in (6, 5, 5):
            step = request(base, west + '/move', {'action': action})
            request(base, west + '/scene')
        cell = (31 * 64 + 26) * 3
        glyph = base64.b64decode(step['state']['map'])[cell:cell+3]
        assert glyph == bytes([34, 23, 83])
        attack = request(base, west + '/move', {'action': 5})
        assert attack['message'].splitlines() == ['You missed the Bandit!', 'The Large Snake bites you!'], attack['message']
        assert tuple(attack['state'][k] for k in ('x', 'y', 'clock', 'health')) == (26, 30, 4351, -3)
        assert base64.b64decode(attack['state']['map'])[cell:cell+3] == glyph
        request(base, west + '/scene')
        wand = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-wand5.sav.gz').read_bytes())
        assert hashlib.sha256(wand).hexdigest() == 'b569f2a0ba0d268f7cb015a63993068940d37738e4b6c62bbed447aaa5566555'
        check_detection_wand(base, wand, 4476, '242f8aab',
                             'ca0e9d28b2b07d5f9ce99bb9644894c7ef2b1e73e4808375be4c97e858e6a7af',
                             ['The Large Snake missed you!', 'The Large Snake bites you!'])
        passage, _ = load_floor(base, wand)
        for action in (3,) * 8 + (1,) * 9 + (3,):
            request(base, passage + '/move', {'action': action})
            request(base, passage + '/scene')
        before = request(base, passage + '/save', binary_response=True)
        for action, tick, x, bat_x, due, rng in (
            (3, 4851, 41, 39, 4882, 'c568f4ad'),
            (42, 4926, 40, 37, 4948, '5764213f'),
        ):
            branch, _ = load_floor(base, before)
            turn = request(base, branch + '/move', {'action': action})
            assert tuple(turn['state'][k] for k in ('x', 'y', 'clock', 'health')) == (x, 17, tick, 10)
            if action == 42:
                assert turn['message'] == 'You are interrupted!'
            request(base, branch + '/scene')
            after = request(base, branch + '/save', binary_response=True)
            offset = int.from_bytes(after[12:14], 'little')
            assert after[offset+60:offset+64].hex() == rng
            check_saved_actors(after, {'actors': [(96, bat_x, 19, 0x0f, due)]})
        east, _ = load_floor(base, wand)
        for action in (3, 3, 3, 3, 3, 5, 5):
            request(base, east + '/move', {'action': action})
            request(base, east + '/scene')
        creeper = request(base, east + '/move', {'action': 5})
        assert creeper['message'].splitlines() == [
            'The Carrion Creeper avoids your blow.', 'The Carrion Creeper attacks you 6 times and hits you 6 times!']
        assert (creeper['state']['clock'], creeper['state']['health']) == (4601, 0)
        road = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-road5.sav.gz').read_bytes())
        north, _ = load_floor(base, road)
        for _ in range(2):
            step = request(base, north + '/move', {'action': 1})
            frame = request(base, north + '/scene')['operations']
        assert (step['state']['clock'], step['state']['health']) == (5201, 3)
        check_native_frame(frame, 1242, '24e41f68130aa50a32aad5931e3093dfac2784cf96666c8ca572349747432e0b')
        game, _ = load_floor(base, road)
        for row in range(40, 51):
            state = request(base, game + '/move', {'action': 5})['state']
            assert (state['x'], state['y']) == (44, row)
            request(base, game + '/scene')
        assert state['clock'] == 5401
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
            '8c6b5177b69b4a34876b0220454916ba7476ce1e92cacea87516d172ff0867f8')
        saved = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little')
        assert saved[offset+60:offset+64].hex() == '8f7327de'
        for action in (6, 6, 5, 5):
            request(base, game + '/move', {'action': action})
            request(base, game + '/scene')
        result = request(base, game + '/move', {'action': 42})
        assert result['message'].splitlines() == ['The Giant Bat bites you!', 'You are interrupted!']
        assert (result['state']['clock'], result['state']['health']) == (5651, 5)
        saved = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little')
        assert saved[offset+60:offset+64].hex() == 'de4a9693'
        check_saved_actors(saved, {'actors': [(29, 44, 44, 0x87, 5671)]})
        request(base, game + "/scene")
        hit = request(base, game + "/move", {"action": 1})
        assert hit["message"].splitlines() == ["You crush the Giant Bat's skull into jelly.", "The Giant Bat is dead!"], hit["message"]
        assert (hit["state"]["clock"], hit["state"]["health"]) == (5701, 5)
        assert hit["state"]["experience"] == 3
        saved = request(base, game + "/save", binary_response=True)
        offset = int.from_bytes(saved[12:14], "little")
        assert saved[offset+60:offset+64].hex() == "832f8312"
        request(base, game + '/scene')
        search = request(base, game + '/move', {'action': 42})
        assert search['message'] == 'You are interrupted!'
        assert (search['state']['clock'], search['state']['health']) == (6001, 6)
        request(base, game + '/scene')
        bandit = request(base, game + '/move', {'action': 1})
        assert bandit['message'].splitlines() == [
            'The Bandit evades your swing!', 'The Bandit fires an arrow at you and hits!']
        assert (bandit['state']['clock'], bandit['state']['health']) == (6051, 4)
        saved = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little')
        assert saved[offset+60:offset+64].hex() == '6f96a1d4'
        check_saved_actors(saved, {'actors': [(19, 44, 40, 0x0f, 6114)]})
        request(base, game + '/scene')
        death = request(base, game + '/move', {'action': 1})['state']
        assert (death['clock'], death['health'], death['deathReason']) == (6101, 0, 'Killed by a Bandit')
    finally:
        stop_server(process)


def check_native_frame(frame, count, digest):
    fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
    # Native 1088:03e0. Keep paint order within each cell across roster reordering.
    draws = sorted(([op[key] for key in fields] for op in frame), key=lambda draw: draw[2:4])
    assert len(draws) == count, len(draws)
    assert hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest() == digest


def check_eighth_scene():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-corridor8.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '770aa2b852520ae297b63d774ea19c23c1fd187fd6b0088670c0c0258ecd19ff'
    process, base = start_server()
    try:
        terrain = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-terrain61-8.sav.gz').read_bytes())
        check_native_floor(terrain, '--check-shade-terrain61-8')
        arrival = request(base, '/api/2/games/load', terrain, 'application/octet-stream')
        assert base64.b64decode(arrival['state']['map'])[3 * (9 * 64 + 10)] == 61
        scene = request(base, '/api/2/games/' + arrival['id'] + '/scene')['operations']
        assert [op['resourceId'] for op in scene if (op['x'], op['y']) == (320, 288)] == [0x9201]
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        frame = request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations']
        check_native_frame(frame, 1420, '96586df14eb82a36e98401715fef13266556acc106ba4cc9a208f38989f44761')
        game = '/api/2/games/' + loaded['id']
        request(base, game + '/move', {'action': 3})
        frame = request(base, game + '/scene')['operations']
        assert [(op['resourceId'], op['mirrored']) for op in frame if (op['x'], op['y']) == (1632, 1216)] == [
            (0x9102, False), (31, False), (320, True)] * 2
    finally:
        stop_server(process)
    turns = check_native_floor(saved, '--check-shade-door8')['turns']
    assert len(turns) == 10
    assert turns[0]['messages'] == ['The Huge Lizard bites you!']
    assert [t['health'] for t in turns[-3:]] == [6, 4, -2]
    assert turns[-1]['messages'] == ['The Manticore bites you!']
    replay_turns(saved, turns)


def check_bandit():
    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-search7.sav.gz").read_bytes())
    process, base = start_server()
    try:
        game = "/api/2/games/" + request(base, "/api/2/games/load", saved, "application/octet-stream")["id"]
        for action in (42, *([3] * 16), 2, *([3] * 9)):
            request(base, game + "/scene")
            request(base, game + "/move", {"action": action})
        request(base, game + "/scene")
        corridor = request(base, game + "/save", binary_response=True)
    finally:
        stop_server(process)
    turns = check_native_floor(corridor, "--check-shade-bandit7")["turns"]
    assert turns[0]["health"] == 0 and turns[0]["clock"] == 5976
    replay_turns(corridor, turns)


def check_seven():
    south = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rat7-south.sav.gz').read_bytes())
    assert hashlib.sha256(south).hexdigest() == '7b401162d8eea265988a4e46d651a34890bbbea32aceb04f9fb1ed08f479065c'
    replay_turns(south, [dict(spell=4, x=17, y=49, health=11, mana=0, clock=19926, messages=[], rng='2a1e0d48',
                              map='aabc05f01089de65be2f549419dedc2ea0f98f499bf65cf67a3f2393c6888fca')])
    replay_turns(south, [
        dict(action=5, x=16, y=42, clock=19926, health=6, rng='d432a287',
             map='651acce857a32db04cc07ffa4d9355539c83075bf2a59a224c7553658b72698d',
             messages=['You slash at air as the Rat-Man dances back.', 'The Rat-Man hits you!']),
        dict(action=5, x=16, y=42, clock=19976, health=6, rng='c6f60ce3',
             map='400695d23cba9441d0f5019929f7b3efcbe73f2c3899a638f83480ed9d17c14c',
             messages=['You hit the Rat-Man!', 'The Rat-Man missed you!']),
        dict(action=5, x=16, y=42, clock=20026, health=0, deathReason='Killed by a Rat-Man',
             map='23581b6c7fe9a797948ff1237ca5a897df569285d6cec3e31bb32ec23fb86192',
             messages=['The Rat-Man dodges your swing!', 'The Rat-Man hits you!']),
    ], check_death_frame=True)
    rat = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-rat7.sav.gz').read_bytes())
    assert hashlib.sha256(rat).hexdigest() == '6c2e612c3aa2ee6123da792b19fce6e140c78b401e384cc554e3258e42efcaf4'
    turns = []
    for tick, hp, rng, digest in (
        (11001, 9, '3a406821', 'e8b12568e840a62c3da49ec85b6e67192155eb4cfb4d8cb7360ff8a6ad071f4b'),
        (11051, 9, 'c888dbed', '615f89ef47408625587033b33e80b9e5c863dd94e5c2831afe7d51b36f6b81a7'),
        (11101, 6, '9a082254', 'b4a5ebfd083b78614c6d1e7f94e026919d6ee66741d85072e884239464d129bb'),
        (11151, -3, '28b898b6', '4ba50670b1ccb0e0a0e2b3ef35e488a31c938fcf8a9e0b8f55906d9f76c9f0df'),
    ):
        reply = 'The Rat-Man missed you!' if tick == 11051 else 'The Rat-Man hits you!'
        turns.append(dict(action=5, x=16, y=41, health=hp, clock=tick, rng=rng, map=digest,
                          messages=['You hit the Rat-Man!', reply]))
    turns[-1]['deathReason'] = 'Killed by a Rat-Man'
    replay_turns(rat, turns, check_death_frame=True)
    replay_turns(rat, [dict(spell=4, x=21, y=36, health=11, mana=0, clock=11001, messages=[], rng='c1695265',
                            map='7c61bce7a7fd155c0f97caa65c59d0a8bfb48594f7e25e507f1771b5bbe9b98f')])

    saved = gzip.decompress(Path(__file__).with_name("fixtures").joinpath("shade-search7.sav.gz").read_bytes())
    turns = check_native_floor(saved, "--check-shade-search7")["turns"]
    assert turns[0]["clock"] == 5251 and turns[0]["messages"] == ["You find a secret door!"]
    assert (turns[1]["x"], turns[1]["y"]) == (20, 59)
    replay_turns(saved, turns)


def check_southeast_turns():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-turn6.sav.gz').read_bytes())
    for case, actions in [('hiddenstep', '455555443555668'), ('hiddenwest', '455555443554667'),
                          ('poison', '455555443555411'),
                          ('scorpion', '4555554432'), ('corpse', '4555554433'),
                          ('west', '45555544356666777777778'),
                          ('east', '45555553'), ('creeper', '45555554'), ('exit', '455555555'),
                          ('search', '44422355SS'), ('turn', '44422355'), ('manticore', '2'), ('stair', '9'),
                          ('thief', '4448'), ('purse', '44437')]:
        turns = check_native_floor(saved, f'--check-shade-{case}6')['turns']
        assert [t['action'] for t in turns] == [42 if k == 'S' else int(k) for k in actions]
        replay_turns(saved, turns, hidden_row={'hiddenstep': 12, 'hiddenwest': 13}.get(case))


def check_trained_descent(stair_save, second, landing, resources):
    process, base = start_server(f"1993-08-07T14:22:{second:02d}+00:00")
    try:
        loaded = request(base, "/api/2/games/load", stair_save, "application/octet-stream")
        game = "/api/2/games/" + loaded["id"]
        request(base, game + "/scene")
        state = request(base, game + "/move", {"action": 10})["state"]
        assert (state["level"], state["x"], state["y"], state["clock"]) == landing
        assert (state["health"], state["mana"]) == resources
        assert request(base, game + "/scene")["operations"]
    finally:
        stop_server(process)


def replay_turns(saved, turns, hidden_row=None, *, death_scene=None, check_death_frame=False, scene_checks=None, check_marker=False, final_icons=None, clock=TEST_NOW):
    process, base = start_server(clock)
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        for turn in turns:
            request(base, game + '/scene')
            if 'target' in turn:
                result = request(base, game + '/spells/target', turn['target'])
                result['message'] = '\n'.join(result['messages'])
            elif 'spell' in turn:
                choice = {'index': turn['spell']}
                if 'continueOverdraw' in turn:
                    choice['continueOverdraw'] = turn['continueOverdraw']
                result = request(base, game + '/spells/cast', choice)
                result['message'] = '\n'.join(result['messages'])
            else:
                for step in range(turn.get('restSteps', 1)):
                    result = request(base, game + '/move', {'action': turn['action']})
                    if 'restSteps' in turn:
                        assert result['restPending'] == (step + 1 < turn['restSteps'])
            state = result['state']
            if state['levelUpChoices']:
                if (turn.get("learn"), state["characterLevel"]) in ((5, 3), (7, 4), (4, 5), (3, 6), (16, 7)):
                    assert state['levelUpChoices'][0] == {'index': 1, 'name': 'Detect Objects'}
                    assert {"index": turn["learn"], "name": {3: "Magic Arrow", 4: "Phase Door", 5: "Shield", 7: "Cold Bolt", 16: "Lightning Bolt"}[turn["learn"]]} in state["levelUpChoices"]
                else:
                    assert state['levelUpChoices'][0] == {'index': 0, 'name': 'Heal Minor Wounds'}
                learned = request(base, game + '/spells/learn', {'index': turn.get('learn', 0)})
                state = learned['state']
                result['message'] += '\n' + '\n'.join(learned['messages'])
            assert (state['x'], state['y']) == (turn['x'], turn['y'])
            assert (state['health'], state['clock']) == (turn['health'], turn['clock']), (turn,state["health"],result.get("message"))
            if "experience" in turn:
                assert state["experience"] == turn["experience"]
            if "storyPage" in turn:
                assert state["story"]["page"] == turn["storyPage"]
                if turn is not turns[-1] and turn["storyPage"] == 23:
                    assert request(base, game + "/story/advance", {})["story"] is None
            if "mana" in turn:
                assert state["mana"] == turn["mana"]
            if "attributes" in turn:
                assert base64.b64decode(state["attributes"]).hex() == turn["attributes"]
                assert state["maximumHealth"] == turn["maximumHealth"]
            assert (result['message'] or '').splitlines() == turn['messages']
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == turn["map"], turn
            if state['targeting']:
                assert (turn.get('spell'), state['targeting']) in ((7, 'cold-bolt'), (3, 'magic-arrow'), (16, 'lightning-bolt'))
                continue
            if check_marker and 10776 <= state["clock"] <= 10826:
                index = base64.b64decode(state["map"])[3 * (44 * 64 + 30) + 2]
                marker = next(o for o in state["objects"] if o["index"] == index)
                assert base64.b64decode(marker["state"]) == bytes.fromhex("0000000014000000")
            if state['health'] <= 0:
                assert state['deathReason'] and turn is turns[-1]
                if 'deathReason' in turn:
                    assert state['deathReason'] == turn['deathReason']
                if death_scene or check_death_frame:
                    frame = request(base, game + '/scene')['operations']
                    assert frame
                if death_scene:
                    fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
                    draws = [[op[key] for key in fields] for op in frame]
                    assert hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest() == death_scene
                break
            if turn is turns[-1] or scene_checks and turn['clock'] in scene_checks:
                frame = request(base, game + '/scene')['operations']
                if scene_checks and turn['clock'] in scene_checks:
                    fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
                    draws = [[op[key] for key in fields] for op in frame]
                    assert hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest() == scene_checks[turn['clock']]
                if final_icons and turn is turns[-1]:
                    x, y, expected = final_icons
                    icons = [op["resourceId"] for op in frame if op["kind"] == 2 and
                             (op["x"], op["y"]) == (x * 32, y * 32)]
                    assert icons[-len(expected):] == expected, icons
                if hidden_row is not None:
                    # Native 1088:03e0 mirrors icon 317 on a blank white backing.
                    assert [(d['kind'], d['resourceId'], d['mirrored']) for d in frame
                            if (d['x'], d['y']) == (640, hidden_row * 32)] == [(1, 0x9000, False), (2, 317, True)]
            current = request(base, game + '/save', binary_response=True)
            for summon in turn.get("summons", []):
                # Offset 28 holds a process-local inventory handle.
                actor = bytes.fromhex(summon)
                pos = current.find(actor[:28])
                assert pos >= 0 and current[pos+30:pos+32] == actor[30:32], summon
            if "surtur" in turn:
                # Skip the process-local handle at offset 8.
                actor = bytes.fromhex(turn["surtur"])
                pos = current.index(actor[:8])
                assert current[pos+10:pos+26] == actor[10:26], turn
            if "fiend" in turn:
                x, y, hp = turn["fiend"]
                assert any(current[i+22:i+24] == bytes([y, x]) for i in range(len(current)-24)
                           if current[i+1] == 121 and current[i+2:i+6] == bytes([hp, 0, 108, 0])), turn
            offset = int.from_bytes(current[12:14], 'little') + 60
            assert current[offset:offset + 4].hex() == turn['rng']
        if turns and state['health'] > 0:
            return current
    finally:
        stop_server(process)


def check_elemental():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-elemental3.sav.gz').read_bytes())
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        draws = request(base, game + '/scene')['operations']
        # Native full paint and roster repaint both mirror the creature on (38,4).
        assert [(d['kind'], d['resourceId'], d['mirrored']) for d in draws
                if (d['x'], d['y']) == (1216, 128)] == [(1, 37376, False), (2, 367, True)] * 2
        result = request(base, game + '/move', {'action': 3})
        assert result['state']['deathReason'] == 'Killed by a Dust Elemental'
        assert result['state']['health'] == -1
        assert request(base, game + '/scene')['operations']
    finally:
        stop_server(process)


def check_seventh_arrivals(corridor, seconds):
    for second in seconds:
        process, base = start_server(f'1993-08-07T14:22:{second:02d}+00:00')
        try:
            loaded = request(base, '/api/2/games/load', corridor, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            for action in (5, 5, 7, 7, 10):
                request(base, game + '/scene')
                state = request(base, game + '/move', {'action': action})['state']
            assert (state['level'], state['clock']) == (7, 4651), second
            if state['health'] <= 0:
                assert state['deathReason'], second
                print(second, state['deathReason'])
                continue
            assert request(base, game + '/scene')['operations']
            saved = request(base, game + '/save', binary_response=True)
            other, address = start_server()
            try:
                reopened = request(address, '/api/2/games/load', saved, 'application/octet-stream')
                for key in ('health', 'clock', 'level', 'x', 'y', 'attributes', 'bag', 'map'):
                    assert reopened['state'][key] == state[key], (second, key)
                assert request(address, '/api/2/games/' + reopened['id'] + '/scene')['operations']
            finally:
                stop_server(other)
        finally:
            stop_server(process)


def check_north_passage(landing):
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        request(base, game + '/scene')
        request(base, game + '/items/use', {'handle': loaded['state']['bag'][0]['handle']})
        for action in map(int, '445555555113333221886666' + '5' * 14):
            request(base, game + '/scene')
            state = request(base, game + '/move', {'action': action})['state']
        assert (state['x'], state['y'], state['health'], state['clock']) == (53, 23, 8, 4501)
        corridor = request(base, game + '/save', binary_response=True)
        turns = check_native_floor(corridor, '--check-shade-glyph6')['turns']
        assert [t['action'] for t in turns] == [5, 5, 7, 7]
        replay_turns(corridor, turns)
        check_seventh_arrivals(corridor, (2, 25, 33, 34, 35, 49))
        expected_levels = iter((7, 8))
        for action in (5, 5, 7, 7, 10, 3, 10):
            request(base, game + '/scene')
            state = request(base, game + '/move', {'action': action})['state']
            if action != 10:
                continue
            frame = request(base, game + '/scene')['operations']
            saved = request(base, game + '/save', binary_response=True)
            level = state['level']
            assert level == next(expected_levels)
            print(check_native_floor(saved, '--check-shade-separated8' if level == 8 else '--check-shade-north7'))
            other, address = start_server()
            try:
                reopened = request(address, '/api/2/games/load', saved, 'application/octet-stream')
                for key in ('health', 'clock', 'level', 'x', 'y', 'attributes', 'bag', 'map'):
                    assert reopened['state'][key] == state[key], key
                assert reopened['state']['freeHand']['name'] == 'War Hammer'
                assert request(address, '/api/2/games/' + reopened['id'] + '/scene')['operations'] == frame
            finally:
                stop_server(other)
        assert level == 8
    finally:
        stop_server(process)


def check_spider_passage(saved, turns):
    process, base = start_server()
    try:
        game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
        for action in [t['action'] for t in turns] + [10]:
            request(base, game + '/scene')
            state = request(base, game + '/move', {'action': action})['state']
        # CASTLE2 caches Level 5 before generating this floor.
        assert (state['level'], state['x'], state['y'], state['clock'], state['health']) == (6, 49, 55, 3451, 2)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == '3b0c83598b0ddbf20c92a1ee05dfa425567a01e10e06b072eeb856e52ee2d197'
        current = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(current[12:14], 'little') + 60
        assert current[offset:offset+4].hex() == 'b784ceda'
        restored = request(base, '/api/2/games/load', current, 'application/octet-stream')['state']
        assert restored['map'] == state['map']
    finally:
        stop_server(process)
    # The spider encounter belongs to the earlier combined-floor save.
    landing = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-north6.sav.gz').read_bytes())
    assert hashlib.sha256(landing).hexdigest() == '14462d9c8fc65dc849b676e3adc5a0bafcc8906c2ecf21c182daf1d57f1e400a'
    check_north_passage(landing)
    spider = check_native_floor(landing, '--check-shade-spider6')['turns']
    assert [t['action'] for t in spider] == [4, 4] + [5] * 9
    assert spider[-1]['health'] == -1
    replay_turns(landing, spider)

    native = check_native_floor(landing, '--check-shade-heal6')
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        request(base, game + '/scene')
        handle = loaded['state']['bag'][0]['handle']
        result = request(base, game + '/items/use', {'handle': handle})
        state = result['state']
        assert result['messages'] == native['messages']
        assert (state['health'], state['clock']) == (native['health'], native['clock']) == (6, 3551)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        assert not state['bag'] and state['freeHand']['name'] == 'War Hammer'
        healed = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(healed[12:14], 'little') + 60
        assert healed[offset:offset+4].hex() == native['rng']
    finally:
        stop_server(process)
    process, base = start_server()
    try:
        restored = request(base, '/api/2/games/load', healed, 'application/octet-stream')['state']
        assert restored['freeHand']['name'] == 'War Hammer'
        for key in ('health', 'clock', 'level', 'x', 'y', 'attributes', 'bag', 'map'):
            assert restored[key] == state[key], key
    finally:
        stop_server(process)


def check_healing():
    landing = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('fresh-shade3.sav.gz').read_bytes())
    for route, case in [('45', 'heal4'), ('6555', 'healstair4'), ('6555', 'heal5')]:
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', landing, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            for action in (1, 10, 'get', *map(int, route)):
                request(base, game + '/scene')
                if action == 'get':
                    request(base, game + '/items/get', {})
                else:
                    state = request(base, game + '/move', {'action': action})['state']
            request(base, game + '/scene')
            if case == 'heal5':
                request(base, game + '/items/take-to-free-hand', {})
                state = request(base, game + '/move', {'action': 10})['state']
                request(base, game + '/scene')
                assert state['freeHand']['name'] == 'War Hammer'
            assert state['health'] == 7 and len(state['bag']) == 1
            before = request(base, game + '/save', binary_response=True)
            if case == 'heal5':
                turns = check_native_floor(before, '--check-shade-north5')['turns']
                assert [t['action'] for t in turns] == [1, 2, 2, 8] + [1] * 8
                replay_turns(before, turns)
                check_spider_passage(before, turns)
            native = check_native_floor(before, '--check-shade-' + case)
            result = request(base, game + '/items/use', {'handle': state['bag'][0]['handle']})
            state = result['state']
            assert result['messages'] == native['messages'], result['messages']
            assert (state['health'], state['clock']) == (native['health'], native['clock'])
            assert not state['bag']
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
            if case == 'heal4':
                assert state['deathReason'] == 'Killed by a Manticore'
                continue
            saved = request(base, game + '/save', binary_response=True)
            offset = int.from_bytes(saved[12:14], 'little') + 60
            assert saved[offset:offset+4].hex() == native['rng']
        finally:
            stop_server(process)
        process, base = start_server()
        try:
            restored = request(base, '/api/2/games/load', saved, 'application/octet-stream')['state']
            for key in ('health', 'clock', 'level', 'x', 'y', 'attributes', 'bag', 'map'):
                assert restored[key] == state[key], key
            if case == 'heal5':
                assert restored['freeHand']['name'] == 'War Hammer'
        finally:
            stop_server(process)


def check_melee():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-terrain4.sav.gz').read_bytes())
    process, base = start_server()
    try:
        for action in range(3, 7):
            native = check_native_floor(saved, f'--check-shade-melee{action}')
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            request(base, game + '/scene')
            result = request(base, game + '/move', {'action': action})
            state = result['state']
            assert result['message'].splitlines() == native['messages'], result['message']
            assert state["deathReason"] == "Killed by a Smirking Sneak Thief"
            assert (state['clock'], state['health']) == (native['clock'], native['health']) == (3051, -3)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
            assert request(base, game + '/scene')['operations']
    finally:
        stop_server(process)


def check_terrain():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('shade-terrain4.sav.gz').read_bytes())
    process, base = start_server()
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        draws = request(base, '/api/2/games/' + loaded['id'] + '/scene')['operations']
        # CASTLE2 1088:03e0 after native reload. Cell (49,3) is patterned floor.
        assert [(d['kind'], d['resourceId'], d['width'], d['height']) for d in draws
                if (d['x'], d['y']) == (1568, 96)] == [(1, 37377, 32, 32)]
    finally:
        stop_server(process)


def check():
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('fresh-shade3.sav.gz').read_bytes())
    for level, actions, case in [(4, [1, 10], '--check-shade-four'),
                                 (5, [4, 5, 6, 6, 'get', 10], '--check-shade-five'),
                                 (5, [], None)]:
        process, base = start_server()
        try:
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            game = '/api/2/games/' + loaded['id']
            if level == 5:
                for key in ('level', 'x', 'y', 'clock', 'health', 'mana', 'attributes', 'map'):
                    assert loaded['state'][key] == state[key], key
                assert request(base, game + '/scene')['operations'] == draws
            if case is None:
                return
            for action in actions:
                if action == 'get':
                    assert [item['name'] for item in state['ground']] == ['War Hammer']
                    stair = request(base, game + '/save', binary_response=True)
                    branch = request(base, '/api/2/games/load', stair, 'application/octet-stream')
                    other = '/api/2/games/' + branch['id']
                    request(base, other + '/items/take-to-free-hand', {})
                    hand = request(base, other + '/move', {'action': 10})['state']['freeHand']
                    assert hand['canEquip'] and hand['equipmentSlots'] == [2]
                    armed = request(base, other + '/items/equip', {'handle': hand['handle'], 'slot': 2})['state']
                    assert not armed['freeHand'] and not armed['bag']
                    assert armed['equipment'][2]['name'] == 'Enchanted War Hammer'
                    wielded = request(base, other + '/save', binary_response=True)
                    turns = check_native_floor(wielded, '--check-shade-wield5')['turns']
                    assert turns[-1]['messages'][-1] == 'The Wild Dog is dead!'
                    dog = replay_turns(wielded, turns)
                    fight = check_native_floor(dog, '--check-shade-dog5')['turns']
                    assert fight[-1]['messages'][-1] == 'The Huge Lizard is dead!'
                    promoted = replay_turns(dog, fight)
                    for spell_case, spell, position in [('phase', 4, (57, 41)), ('shield', 5, (56, 47))]:
                        branch_turns = check_native_floor(dog, f'--check-shade-{spell_case}5')['turns']
                        assert branch_turns[:len(fight)-1] == fight[:-1]
                        cast = branch_turns[len(fight)]
                        assert (cast['spell'], cast['mana'], cast['clock']) == (spell, 8, 7626)
                        assert (cast['x'], cast['y']) == position
                        cast_save = replay_turns(dog, branch_turns[:len(fight)+1])
                        if spell == 4:
                            # CASTLE2 north twice, Down, Up, Down. Restart at each landing.
                            stairs = json.loads(Path(__file__).with_name('fixtures').joinpath('shade-phase-stairs.json').read_text())
                            landing = cast_save
                            for leg in (stairs[:3], stairs[3:4], stairs[4:]):
                                landing = replay_turns(landing, leg, clock='2026-10-23T10:20:30+00:00')
                            assert [(t['x'], t['y']) for t in branch_turns[-3:]] == [(56,47), (57,41), (55,35)]
                        else:
                            assert branch_turns[-1]['messages'] == ['You feel less protected!']
                            assert branch_turns[-1]['clock'] == 14826
                        replay_turns(cast_save, branch_turns[len(fight)+1:])
                    check_native_floor(promoted, '--check-shade-lizard5')
                    fresh = request(base, '/api/2/games/load', promoted, 'application/octet-stream')
                    route = '/api/2/games/' + fresh['id']
                    request(base, route + '/spells/cast', {'index': 0})
                    healed = request(base, route + '/save', binary_response=True)
                    berserker = check_native_floor(healed, '--check-shade-healed5')['turns']
                    assert berserker[-1]['health'] == -5
                    replay_turns(healed, berserker)
                    state = request(base, game + '/items/get', {})['state']
                else:
                    state = request(base, game + '/move', {'action': action})['state']
            assert state['level'] == level
            draws = request(base, game + '/scene')['operations']
            saved = request(base, game + '/save', binary_response=True)
            print(check_native_floor(saved, case))
        finally:
            stop_server(process)


if __name__ == '__main__':
    check_door_four()
    check_return_five()
    check_statue_seven()
    check_corridor_twenty_five()
    check_passage_twenty_six()
    check_water_twenty_seven()
    check_giant_twenty_seven()
    check_blue_twenty_seven()
    check_passage_twenty_four()
    check_pursuit_twenty_four()
    check_passage_twenty_three()
    check_bear_twenty_three()
    check_vampire_twenty_three()
    check_firefox_landings()
    check_passage_twenty_two()
    check_passage_twenty_one()
    check_exit_twenty_one()
    check_wight_twenty()
    check_creeper_nineteen()
    check_elemental_seventeen()
    check_exit_seventeen()
    check_passage_eighteen()
    check_berserker_sixteen()
    check_fall_fourteen()
    check_teleport_thirteen()
    check_giant_twelve()
    check_wolf_nine()
    check_rank_four_ogre()
    check_rank_four_landings()
    check_rank_four_dragon()
    check_fall_four()
    check_day_six()
    check_bear_seven()
    check_armed_eight()
    check_armed_nine()
    check_armed_ten()
    check_slow_seven()
    check_slow_nine()
    check_slow_eleven()
    check_rest_eleven()
    check_thief_thirteen()
    check_cold_fourteen()
    check_bear_fifteen()
    check_shelter_twenty_six()
    check_phase_twenty_six()
    check_entry_twenty_five()
    check_gas_twenty_four()
    check_rest_twenty_three()
    check_debt_twenty_two()
    check_air_twenty_one()
    check_glyph_twenty()
    check_lightning_nineteen()
    check_wake_eighteen()
    check_wander_sixteen()
    check_bat_eight()
    check_slow_resistance()
    check_rat_three()
    check_fresh_trap_three()
    check_trapdoor_four_melee()
    check_blue_five()
    check_lit_three()
    check_render_five()
    check_book_six()
    check_west_six()
    check_six()
    check_seven()
    check_bandit()
    check_decorated_five()
    check_eighth_scene()
    check_south_stairs()
    check_southeast_turns()
    check_melee()
    check_healing()
    check_elemental()
    check_terrain()
    check()

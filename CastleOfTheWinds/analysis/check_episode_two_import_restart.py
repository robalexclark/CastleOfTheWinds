"""Prepared native page-15 import through the Shade to Level 24, plus Firefox checkpoints to Level 27."""
import base64
import gzip
import hashlib
import json
from pathlib import Path

from check_episode_two_staff_restart import check_native_floor, fixture
from check_public_save_restart import NATIVE_PAGE15_SAVE, request, start_server, stop_server


def compare(base, game, other, loaded):
    live = request(base, game)['state']
    restored = request(other, loaded)['state']
    # Loading rebinds object handles. Compare slot identity and rendered contents.
    for state in (live, restored):
        handles = [item.pop("handle") for item in state["ground"]]
        assert all(handles) and len(handles) == len(set(handles))
        # The details table is keyed by the same transient handles.
        for item, handle in zip(state["ground"], handles):
            item["details"] = state["itemDetails"].pop(str(handle))
    assert live | {'objects': None} == restored | {'objects': None}
    assert [o['index'] for o in live['objects']] == [o['index'] for o in restored['objects']]
    assert request(base, game + '/scene')['operations'] == request(other, loaded + '/scene')['operations']
    return live


def check_bandit_descent(base, game):
    for _ in range(38):
        state = request(base, game + '/move', {'action': 9})['state']
        assert state['level'] == 4 and not state['deathReason']
    assert state['clock'] == 5025 and state['levelUpChoices'][0]['name'] == 'Heal Minor Wounds'
    learned = request(base, game + '/spells/learn', {'index': 0})
    assert 'The Bandit is dead!' in learned['messages']
    for action in [8, *([7] * 29), 8, 8, 8, 8, 10]:
        state = request(base, game + '/move', {'action': action})['state']
    assert (state['level'], state['clock']) == (5, 5950)
    saved = request(base, game + '/save', binary_response=True)
    native = check_native_floor(saved, '--check-import-five')
    process, other = start_server()
    try:
        loaded = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        path = '/api/2/games/' + loaded['id']
        compare(base, game, other, path)
        branch = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        branch_path = '/api/2/games/' + branch['id']
        for action, level, size, clock in ((9, 4, 56, 5975), (10, 5, 64, 6000)):
            returned = request(other, branch_path + '/move', {'action': action})['state']
            assert (returned["level"], returned["width"], returned["height"], returned["clock"]) == (level, size, size, clock)
            stream = request(other, branch_path + '/save', binary_response=True)
            resumed = request(base, '/api/2/games/load', stream, 'application/octet-stream')
            compare(other, branch_path, base, '/api/2/games/' + resumed['id'])
        for host, session in ((base, game), (other, path)):
            assert request(host, session + '/move', {'action': 1})['moved']
        assert compare(base, game, other, path)['clock'] == 5975
        # Continue the restarted character across the month boundary and teleport trap.
        for command in "111877677777777777777776687777777788888SS77777781111111":
            step = request(other, path + '/move', {'action': 42 if command == 'S' else int(command)})
            state = step['state']
            assert not state['deathReason']
        assert [state['y'], state['x']] == native['position'] == [31, 4]
        assert state['clock'] == native['clock'] == 8575
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        before = request(other, path + '/save', binary_response=True)
        offset = int.from_bytes(before[12:14], 'little')
        assert before[offset+4:offset+11].hex() == native['calendar']
        assert before[offset+60:offset+64].hex() == native['rng']
        arrived = request(other, path + '/move', {'action': 10})['state']
        assert (arrived['level'], arrived['clock']) == (6, 8600)
        six = request(other, path + '/save', binary_response=True)
        check_native_floor(six, '--check-import-six')
        check_six(other, path, six)
    finally:
        stop_server(process)


def check_six(base, game, saved):
    process, other = start_server()
    try:
        loaded = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        path = '/api/2/games/' + loaded['id']
        compare(base, game, other, path)
        for host, session in ((base, game), (other, path)):
            assert request(host, session + '/move', {'action': 5})['moved']
        after = compare(base, game, other, path)
        assert after['clock'] == 8625 and [item['name'] for item in after['ground']] == ['A Potion']
        # Take the east stair from the same unaltered arrival save.
        branch = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        stairs = '/api/2/games/' + branch['id']
        hit = request(other, stairs + '/move', {'action': 3})
        assert hit['message'] == 'The Goblin hits you!' and hit['state']['health'] == 14
        request(other, stairs + '/scene')
        arrival = request(other, stairs + '/move', {'action': 10})['state']
        assert (arrival['level'], arrival['clock'], arrival['health']) == (7, 8650, 14)
        seven = request(other, stairs + '/save', binary_response=True)
        native = check_native_floor(seven, '--check-import-seven')
        check_seven(other, stairs, seven)
        stairs = '/api/2/games/' + request(other, '/api/2/games/load', seven, 'application/octet-stream')['id']
        combat = request(other, stairs + '/move', {'action': 9})['state']
        assert combat['clock'] == native['clock'] == 8700
        assert combat['health'] == native['health'] == 14
        assert hashlib.sha256(base64.b64decode(combat['map'])).hexdigest() == native['map']
        result = request(other, stairs + '/save', binary_response=True)
        offset = int.from_bytes(result[12:14], 'little')
        assert result[offset+60:offset+64].hex() == native['rng']
    finally:
        stop_server(process)


def check_seven(base, game, saved):
    process, other = start_server()
    try:
        loaded = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        path = '/api/2/games/' + loaded['id']
        compare(base, game, other, path)
        native = check_native_floor(saved, '--check-import-north')
        for step in range(1, 10):
            for host, session in ((base, game), (other, path)):
                assert request(host, session + '/move', {'action': 1})['moved']
            after = compare(base, game, other, path)
            assert (after['x'], after['y']) == (45, 24 - step)
            assert after['clock'] == 8650 + step * 25 + (25 if step >= 8 else 0)
        assert after['clock'] == native['clock'] == 8900
        assert after['health'] == native['health'] == 14
        assert hashlib.sha256(base64.b64decode(after['map'])).hexdigest() == native['map']
        for host, session in ((base, game), (other, path)):
            result = request(host, session + '/save', binary_response=True)
            offset = int.from_bytes(result[12:14], 'little')
            assert result[offset+60:offset+64].hex() == native['rng']
        native = check_native_floor(saved, '--check-import-door')
        for command in "887S444SS":
            step = request(other, path + '/move', {'action': 42 if command == 'S' else int(command)})
            after = step['state']
            request(other, path + '/scene')
            if after['clock'] == 9175:
                assert 'interrupted' in step['message']
            if after['clock'] == 9325:
                assert 'Goblin is dead' in step['message']
        assert after['clock'] == native['clock'] == 10525
        assert after['health'] == native['health'] == 14
        assert 'secret door' in step['message']
        assert hashlib.sha256(base64.b64decode(after['map'])).hexdigest() == native['map']
        result = request(other, path + '/save', binary_response=True)
        offset = int.from_bytes(result[12:14], 'little')
        assert result[offset+60:offset+64].hex() == native['rng']
        for command in "7777777777777777787777766777777":
            state = request(other, path + '/move', {'action': int(command)})['state']
            request(other, path + '/scene')
            assert not state['deathReason']
        assert (state['x'], state['y'], state['clock']) == (11, 14, 11350)
        arrival = request(other, path + '/move', {'action': 10})['state']
        assert (arrival['level'], arrival['clock'], arrival['health']) == (8, 11375, 7)
        eight = request(other, path + '/save', binary_response=True)
        native = check_native_floor(eight, '--check-import-eight')
        check_eight(other, path, eight, native)
    finally:
        stop_server(process)


def check_eight(base, game, saved, native):
    process, other = start_server()
    try:
        loaded = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        path = '/api/2/games/' + loaded['id']
        compare(base, game, other, path)
        for host, session in ((base, game), (other, path)):
            assert request(host, session + '/move', {'action': 1})['moved']
        after = compare(base, game, other, path)
        assert (after['clock'], after['x'], after['y']) == (11400, 4, 46)
        for command in "2333333333333332S332233321233333333333211222S218887777781111822222222":
            for host, session in ((base, game), (other, path)):
                result = request(host, session + '/move', {'action': 42 if command == 'S' else int(command)})
                if command == 'S':
                    assert 'secret door' in result['message']
                else:
                    assert result['moved']
            after = compare(base, game, other, path)
        assert after['clock'] == native['clock'] == 14350
        assert after['health'] == native['health'] == 12
        assert hashlib.sha256(base64.b64decode(after['map'])).hexdigest() == native['map']
        for host, session in ((base, game), (other, path)):
            result = request(host, session + '/save', binary_response=True)
            offset = int.from_bytes(result[12:14], 'little')
            assert result[offset+60:offset+64].hex() == native['rng']
        arrival = request(other, path + '/move', {'action': 10})['state']
        assert (arrival['level'], arrival['clock'], arrival['health']) == (9, 14375, 12)
        nine = request(other, path + '/save', binary_response=True)
        check_shadow(base, nine)
        # Rendering marks visible creatures as seen. Exercise both saved flag states.
        request(other, path + "/scene")
        seen = request(other, path + "/save", binary_response=True)
        assert seen != nine
        check_shadow(base, seen)
        restored = request(base, '/api/2/games/load', nine, 'application/octet-stream')
        landing = '/api/2/games/' + restored['id']
        compare(other, path, base, landing)
        for host, session in ((other, path), (base, landing)):
            assert request(host, session + '/move', {'action': 5})['moved']
        after = compare(other, path, base, landing)
        assert (after['clock'], after['health'], after['x'], after['y']) == (14400, 13, 44, 53)
        # Continue the live Level 8 branch to the other stairs before descending.
        for command in "22228777777777666S77787777777888S766668":
            state = request(base, game + '/move', {'action': 42 if command == 'S' else int(command)})['state']
            request(base, game + '/scene')
        assert (state['x'], state['y'], state['clock']) == (14, 11, 16525)
        arrival = request(base, game + '/move', {'action': 10})['state']
        assert (arrival['level'], arrival['health'], arrival['clock']) == (9, 15, 16550)
        alternate = request(base, game + '/save', binary_response=True)
        native = check_native_floor(alternate, '--check-import-alternate')
        restored = request(other, '/api/2/games/load', alternate, 'application/octet-stream')
        landing = '/api/2/games/' + restored['id']
        compare(base, game, other, landing)
        for host, session in ((base, game), (other, landing)):
            assert request(host, session + '/move', {'action': 1})['moved']
        after = compare(base, game, other, landing)
        assert (after['clock'], after['x'], after['y']) == (16575, 45, 23)
        # Start the southern route at the saved landing, before the northward restart check.
        southern = request(other, "/api/2/games/load", alternate, "application/octet-stream")
        check_ten(other, "/api/2/games/" + southern["id"], native)
        # Revisit both cached floors on a separate branch of the arrival save.
        branch = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        stairs = '/api/2/games/' + branch['id']
        for action, expected in ((9, (7, 11, 14, 11400)), (10, (8, 4, 47, 11425))):
            state = request(other, stairs + '/move', {'action': action})['state']
            assert (state['level'], state['x'], state['y'], state['clock']) == expected
            snapshot = request(other, stairs + '/save', binary_response=True)
            restored = request(base, '/api/2/games/load', snapshot, 'application/octet-stream')
            compare(other, stairs, base, '/api/2/games/' + restored['id'])
    finally:
        stop_server(process)


def check_ten(base, game, native):
    for command in "566677777777777765555555555666687777777788888S777777811111":
        result = request(base, game + '/move', {'action': 42 if command == 'S' else int(command)})
        if command == 'S':
            assert 'secret door' in result['message']
        else:
            assert result['moved']
        request(base, game + '/scene')
    state = result['state']
    assert (state['x'], state['y']) == (4, 31)
    assert state['clock'] == native['clock'] == 18600
    assert state['health'] == native['health'] == 17
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
    before = request(base, game + '/save', binary_response=True)
    offset = int.from_bytes(before[12:14], 'little')
    assert before[offset+60:offset+64].hex() == native['rng']
    check_eleven(base, before)
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['clock'], arrival['health']) == (10, 18625, 17)
    ten = request(base, game + '/save', binary_response=True)
    native = check_native_floor(ten, '--check-import-ten')
    process, other = start_server()
    try:
        loaded = request(other, '/api/2/games/load', ten, 'application/octet-stream')
        path = '/api/2/games/' + loaded['id']
        compare(base, game, other, path)
        north = request(other, '/api/2/games/load', ten, 'application/octet-stream')
        step = request(other, '/api/2/games/' + north['id'] + '/move', {'action': 1})
        after = step['state']
        assert step['moved'] and (after['clock'], after['x'], after['y']) == (18650, 6, 2)
        # The eastern route passes a pursuing creature before its next movement deadline.
        for command in "22333333434433333333333333333333333333333333334667766":
            for host, session in ((base, game), (other, path)):
                assert request(host, session + '/move', {'action': int(command)})['moved']
            after = compare(base, game, other, path)
        assert after['clock'] == native['clock'] == 20000
        assert after['health'] == native['health'] == 17
        assert hashlib.sha256(base64.b64decode(after['map'])).hexdigest() == native['map']
        for host, session in ((base, game), (other, path)):
            result = request(host, session + '/save', binary_response=True)
            offset = int.from_bytes(result[12:14], 'little')
            assert result[offset+60:offset+64].hex() == native['rng']
        for turn in native['combat']:
            for host, session in ((base, game), (other, path)):
                attack = request(host, session + '/move', {'action': 6})
                if turn['health'] == 1:
                    assert 'Bull-Man attacks you 2 times and hits you 2 times' in attack['message']
                if turn['health'] > 0:
                    result = request(host, session + '/save', binary_response=True)
                    offset = int.from_bytes(result[12:14], 'little')
                    assert result[offset+60:offset+64].hex() == turn['rng']
            after = compare(base, game, other, path)
            assert (after['clock'], after['health']) == (turn['clock'], turn['health'])
            assert hashlib.sha256(base64.b64decode(after['map'])).hexdigest() == turn['map']
        assert 'Brown Bear' in after['deathReason']
    finally:
        stop_server(process)


def check_eleven(base, saved):
    # Walk past the western stairs and descend through the other entrance.
    loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
    game = '/api/2/games/' + loaded['id']
    for command in "555554332111111111111111111111112345":
        assert request(base, game + '/move', {'action': int(command)})['moved']
        request(base, game + '/scene')
    state = request(base, game + '/move', {'action': 10})['state']
    assert (state['level'], state['x'], state['y'], state['clock']) == (10, 60, 41, 19525)
    ten = request(base, game + '/save', binary_response=True)
    native = check_native_floor(ten, '--check-import-east')
    for command in "5466678776678877776445":
        step = request(base, game + '/move', {'action': int(command)})
        assert step['moved']
        request(base, game + '/scene')
    assert_matches_native(base, game, step['state'], native, 20100)
    state = request(base, game + '/move', {'action': 10})['state']
    assert (state['level'], state['x'], state['y'], state['clock']) == (11, 45, 24, 20125)
    eleven = request(base, game + '/save', binary_response=True)
    native = check_native_floor(eleven, '--check-import-eleven')
    process, other = start_server()
    try:
        restored = request(other, '/api/2/games/load', eleven, 'application/octet-stream')
        path = '/api/2/games/' + restored['id']
        compare(base, game, other, path)
        north = request(other, '/api/2/games/load', eleven, 'application/octet-stream')
        for _ in range(2):
            result = request(other, '/api/2/games/' + north['id'] + '/move', {'action': 1})
            assert result['moved']
        assert result['state']['clock'] == 20175
        for command in "566677777777777765555555555666687777777788888SS777777811111":
            for host, session in ((base, game), (other, path)):
                step = request(host, session + '/move', {'action': 42 if command == 'S' else int(command)})
                if command != 'S':
                    assert step['moved']
            after = compare(base, game, other, path)
        assert after['mana'] == native['mana'] == 7
        for host, session in ((base, game), (other, path)):
            assert_matches_native(host, session, after, native, 22775)
        arrival = request(other, path + '/move', {'action': 10})['state']
        assert (arrival['level'], arrival['clock'], arrival['mana']) == (12, 22800, 7)
        twelve = request(other, path + '/save', binary_response=True)
        native = check_native_floor(twelve, '--check-import-twelve')
        restored = request(base, '/api/2/games/load', twelve, 'application/octet-stream')
        landing = '/api/2/games/' + restored['id']
        compare(base, landing, other, path)
        for host, session in ((base, landing), (other, path)):
            assert request(host, session + '/move', {'action': 1})['moved']
        after = compare(base, landing, other, path)
        assert after['mana'] == native['mana'] == 7
        for host, session in ((base, landing), (other, path)):
            assert_matches_native(host, session, after, native, 22825)

        check_southwest(base, other, twelve)
        check_import_creeper(other, twelve)
        native = check_native_floor(twelve, '--check-import-west')
        loaded = request(other, '/api/2/games/load', twelve, 'application/octet-stream')
        west = '/api/2/games/' + loaded['id']
        for command in "5555555567767777778887877811111111":
            after = request(other, west + '/move', {'action': int(command)})['state']
            request(other, west + '/scene')
        assert after['mana'] == native['mana'] == 7
        assert_matches_native(other, west, after, native, 23675, health=7)
        arrival = request(other, west + '/move', {'action': 10})['state']
        assert (arrival['level'], arrival['clock']) == (13, 23700)
        thirteen = request(other, west + '/save', binary_response=True)
        native = check_native_floor(thirteen, '--check-import-thirteen')
        loaded = request(base, '/api/2/games/load', thirteen, 'application/octet-stream')
        landing = '/api/2/games/' + loaded['id']
        compare(base, landing, other, west)
        for host, session in ((base, landing), (other, west)):
            assert request(host, session + '/move', {'action': 5})['moved']
        after = compare(base, landing, other, west)
        assert after['mana'] == native['mana'] == 7
        assert_matches_native(base, landing, after, native, 23725, health=7)

        for fatal in (False, True):
            native = check_native_floor(thirteen, '--check-import-fatal-heal' if fatal else '--check-import-heal')
            loaded = request(base, '/api/2/games/load', thirteen, 'application/octet-stream')
            caster = '/api/2/games/' + loaded['id']
            if fatal:
                assert request(base, caster + '/move', {'action': 1})['state']['health'] == 1
                request(base, caster + '/scene')
            cast = request(base, caster + '/spells/cast', {'index': 0})
            assert cast['messages'] == ['You feel healthier!'] + ['The Air Elemental buffets you!'] * (2 if fatal else 1)
            state = cast['state']
            assert state['mana'] == native['mana'] == 6
            request(base, caster + '/scene')
            if fatal:
                assert state['deathReason'] == 'Killed by an Air Elemental'
                assert state['health'] == native['health'] == -19
                assert state['clock'] == native['clock'] == 23775
                assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
            else:
                assert_matches_native(base, caster, state, native, 23750, health=9)
                saved = request(base, caster + '/save', binary_response=True)
                restored = request(other, '/api/2/games/load', saved, 'application/octet-stream')
                compare(base, caster, other, '/api/2/games/' + restored['id'])

        for option, route in (('--check-import-month', '55556655437777'),
                              ('--check-import-counter', '555566554311')):
            native = check_native_floor(thirteen, option)
            loaded = request(base, '/api/2/games/load', thirteen, 'application/octet-stream')
            south = '/api/2/games/' + loaded['id']
            for command, turn in zip(route, native['combat'], strict=True):
                result = request(base, south + '/move', {'action': int(command)})
                state = result['state']
                request(base, south + '/scene')
                if state['deathReason']:
                    assert state['deathReason'] == 'Killed by an Air Elemental'
                    assert result['message'] == 'You missed the Air Elemental!\nThe Air Elemental buffets you!'
                    assert state['clock'] == turn['clock'] == 24025
                    assert state['health'] == turn['health'] == -3
                    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == turn['map']
                else:
                    assert result['moved']
                    assert_matches_native(base, south, state, turn, turn['clock'], health=turn['health'])

        native = check_native_floor(thirteen, "--check-import-buffet")
        for render in (False, True):
            loaded = request(base, '/api/2/games/load', thirteen, 'application/octet-stream')
            north = '/api/2/games/' + loaded['id']
            result = request(base, north + '/move', {'action': 1})
            buffet = 'The Air Elemental buffets you!'
            assert result['message'] == buffet
            assert_matches_native(base, north, result['state'], native['combat'][0], 23725, health=1)
            if render:
                request(base, north + '/scene')
            result = request(base, north + '/move', {'action': 1})
            miss = 'You stumble and miss the Air Elemental, cleaving the air.'
            assert result['message'] == '\n'.join((miss, buffet, buffet))
            state = result['state']
            assert state['deathReason'] == 'Killed by an Air Elemental'
            assert state['clock'] == native['clock'] == 23775
            assert state['health'] == native['health'] == -27
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
            request(base, north + '/scene')
    finally:
        stop_server(process)


def check_southwest(base, other, twelve):
    native = check_native_floor(twelve, '--check-import-southwest')
    loaded = request(base, '/api/2/games/load', twelve, 'application/octet-stream')
    game = '/api/2/games/' + loaded['id']
    for command in "555555555555555777777777777777777767765555555443344":
        state = request(base, game + '/move', {'action': int(command)})['state']
        request(base, game + '/scene')
    assert (state['x'], state['y']) == (12, 57)
    assert_matches_native(base, game, state, native, 24075)
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (13, 45, 24, 24100)
    saved = request(base, game + '/save', binary_response=True)
    for option, commands, endpoint in (
            ('--check-import-far', "566677777777777765555555555666687777777788888SS777777711", (4, 35, 26675, 7)),
            ('--check-import-glyph', "566677777777777765555555555666687777777788888SS7771111111111111111111111112345", (11, 14, 27225, 5))):
        native = check_native_floor(saved, option)
        restored = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        landing = '/api/2/games/' + restored['id']
        if option == '--check-import-far':
            branch = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
        else:
            branch = game
        compare(base, branch, other, landing)
        for command, turn in zip(commands, native['combat'], strict=True):
            for host, session in ((base, branch), (other, landing)):
                result = request(host, session + '/move', {'action': 42 if command == 'S' else int(command)})
                if turn['clock'] == 26425:
                    assert result['message'] == 'You find a secret door!'
                if option == '--check-import-glyph' and turn['clock'] == 26675:
                    assert result['message'] == 'You trigger a hidden glyph!\nYou lose  Mana'
            state = compare(base, branch, other, landing)
            assert_matches_native(base, branch, state, turn, turn['clock'])
        assert (state['x'], state['y'], state['clock'], state['mana']) == endpoint
        assert state['mana'] == native['mana']
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (14, 6, 1, 27250)
    current = request(base, game + '/save', binary_response=True)
    resumed = '/api/2/games/' + request(other, '/api/2/games/load', current, 'application/octet-stream')['id']
    compare(base, game, other, resumed)
    for host, session in ((base, game), (other, resumed)):
        assert request(host, session + '/move', {'action': 5})['moved']
    state = compare(base, game, other, resumed)
    assert (state['x'], state['y'], state['mana']) == (6, 2, 5)
    # CASTLE2 4:04a4 from the landing generated with the corrected kind-five reroll.
    assert_matches_native(base, game, state, dict(clock=27275, health=17, rng='f894ec44',
        map='061cefee6c07b7185ec33f127b3f1a48ad6fc367b37bf81a1bdd42f02b6183ca'), 27275)
    check_legacy_fourteen(base, other)


def check_legacy_fourteen(base, other):
    # Keep the statue and deeper routes on their original pre-market map.
    fourteen = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('import14-6723de2e.sav.gz').read_bytes())
    assert hashlib.sha256(fourteen).hexdigest() == '137e3de9eb089f8bad9500f604cb8109f83b8f5a94e2518c2f14586226c7a918'
    loaded = request(base, '/api/2/games/load', fourteen, 'application/octet-stream')
    game = '/api/2/games/' + loaded['id']
    arrival = loaded['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (14, 60, 41, 27250)
    native = check_native_floor(fourteen, '--check-import-fourteen')
    landing = '/api/2/games/' + request(other, '/api/2/games/load', fourteen, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    for host, session in ((base, game), (other, landing)):
        assert request(host, session + '/move', {'action': 5})['moved']
    state = compare(base, game, other, landing)
    assert state['mana'] == native['mana'] == 5
    assert_matches_native(base, game, state, native, 27275)
    check_statue(other, fourteen, native)
    check_north_door(base, other, fourteen)
    check_escape(base, other, fourteen, game)
    game = "/api/2/games/" + request(base, "/api/2/games/load", fourteen, "application/octet-stream")["id"]
    assert request(base, game + "/move", {"action": 5})["moved"]
    pursuit = check_native_floor(fourteen, '--check-import-pursuit')
    for command, turn in zip("555622356772235", pursuit['combat'][1:], strict=True):
        for host, session in ((base, game), (other, landing)):
            result = request(host, session + '/move', {'action': int(command)})
            if turn['clock'] == 27550:
                assert result['message'] == 'The Animated Iron Statue hits you!'
        state = compare(base, game, other, landing)
        assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
    assert (state['x'], state['y'], state['health'], state['clock']) == (62, 45, 12, 27650)


def check_escape(base, other, fourteen, game):
    native = check_native_floor(fourteen, '--check-import-escape14')
    commands = "555562235677113H56778776678877776445"
    for command, turn in zip(commands[1:], native['combat'][1:], strict=True):
        if command == 'H':
            cast = request(base, game + '/spells/cast', {'index': 0})
            assert cast['messages'] == ['You feel healthier!', 'The Animated Iron Statue hits you!']
            state = cast['state']
        else:
            state = request(base, game + '/move', {'action': int(command)})['state']
        request(base, game + '/scene')
        assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
    assert (state['x'], state['y'], state['health'], state['clock']) == (46, 49, 2, 28200)
    assert state['mana'] == native['mana'] == 4
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (15, 45, 24, 28225)
    fifteen = request(base, game + '/save', binary_response=True)
    native = check_native_floor(fifteen, '--check-import-fifteen')
    landing = '/api/2/games/' + request(other, '/api/2/games/load', fifteen, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    for host, session in ((base, game), (other, landing)):
        assert request(host, session + '/move', {'action': 5})['moved']
    state = compare(base, game, other, landing)
    assert state['mana'] == native['mana'] == 4
    assert_matches_native(base, game, state, native, 28250, health=2)
    check_bear_man(other, fifteen)
    check_north_fifteen(base, other, fifteen)


def check_north_fifteen(base, other, fifteen):
    native = check_native_floor(fifteen, '--check-import-north15')
    game = '/api/2/games/' + request(base, '/api/2/games/load', fifteen, 'application/octet-stream')['id']
    commands = "HH11111111878S87777777777777777877777887776665"
    for command, turn in zip(commands, native['combat'], strict=True):
        if command == 'H':
            result = request(base, game + '/spells/cast', {'index': 0})
            assert result['messages'] == ['You feel healthier!']
        else:
            result = request(base, game + '/move', {'action': 42 if command == 'S' else int(command)})
            if command == 'S':
                assert result['message'] == 'You find a secret door!'
        state = result['state']
        request(base, game + '/scene')
        assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
    assert (state['x'], state['y'], state['health'], state['clock']) == (11, 14, 17, 30075)
    assert state['mana'] == native['mana'] == 2
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (16, 20, 4, 30100)
    sixteen = request(base, game + '/save', binary_response=True)
    native = check_native_floor(sixteen, '--check-import-sixteen')
    landing = '/api/2/games/' + request(other, '/api/2/games/load', sixteen, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    for host, session in ((base, game), (other, landing)):
        assert request(host, session + '/move', {'action': 5})['moved']
    state = compare(base, game, other, landing)
    assert state['mana'] == native['mana'] == 2
    assert_matches_native(base, game, state, native, 30125)
    check_blade(base, other, sixteen)


def check_blade(base, other, sixteen):
    native = check_native_floor(sixteen, '--check-import-blade')
    game = '/api/2/games/' + request(base, '/api/2/games/load', sixteen, 'application/octet-stream')['id']
    messages = []
    for command, turn in zip("333333434443333333333333333346666666666666666668", native['combat'], strict=True):
        result = request(base, game + '/move', {'action': int(command)})
        messages.extend((result['message'] or '').splitlines())
        state = result['state']
        request(base, game + '/scene')
        assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
    assert messages == ['You see a door open!', 'You are hit by a scything blade!',
                        'You trigger a hidden glyph!', 'You trigger a hidden glyph!',
                        'You feel frailer!', 'You lose  Constitution']
    assert (state['x'], state['y'], state['health'], state['clock']) == (30, 26, 5, 31325)
    assert base64.b64decode(state['attributes'])[6] == 32
    saved = request(base, game + '/save', binary_response=True)
    landing = '/api/2/games/' + request(other, '/api/2/games/load', saved, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (17, 44, 52, 31350)
    seventeen = request(base, game + '/save', binary_response=True)
    native = check_native_floor(seventeen, '--check-import-seventeen')
    landing = '/api/2/games/' + request(other, '/api/2/games/load', seventeen, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    for host, session in ((base, game), (other, landing)):
        assert request(host, session + '/move', {'action': 5})['moved']
    state = compare(base, game, other, landing)
    assert state['mana'] == native['mana'] == 2
    assert_matches_native(base, game, state, native, 31375, health=5)
    check_red_dragon(other, seventeen)
    check_level_seventeen(base, other, seventeen, '--check-import-slow17', 'HH1187887767777777777777778222287777777788888S777111111111111111111111111')
    check_level_seventeen(base, other, seventeen, '--check-import-west17', 'HH1187887767777777777777778222287777777788888S7777777111111')


def check_import_trapdoor_layouts(saved, other):
    # CASTLE2 DOS clock samples covering the Firefox refusal and adjacent seconds.
    for minute_second, x, y, rng, digest in (
        ('46:41', 53, 14, 'e949c791', 'e903a5d42ddeea6bbb5e3b7a230c40f34b3c8bae3fb6a63fec637647a2411a20'),
        ('46:42', 12, 1, 'd7ba94d2', '65902ad614e7cf189641631a257e4820d99420a24a36846a6f6084c6f94e234a'),
        ('46:54', 44, 58, '6867aeb1', 'c20347c1361d1210c04ba07247a021c01b18476e3554863c023ab3df1352af2a'),
        ('46:55', 31, 17, 'a2cbe306', '06deb103062d55fbe65b191cc9545cc1ca65184bb1d4411b44cc4df973abbce2'),
        ('47:28', 37, 38, '952fe825', '6489683d31a6870b1b7cfc4fa89f954fac94d922a8c51694bef4f2541d58ba3a'),
        ('47:29', 3, 16, '93dd1a7a', 'b1307e3ceaeb68af8285927240c238371d10e1530907aae94a8d483db01ce648'),
        ('52:21', 40, 32, '8122d24a', 'eb27e07c1ae6eb6f85b93cfddadec2acb83ef428aacc77d0008bc7fe26a9a0c7'),
        ('52:22', 25, 18, 'bb325266', 'abf42d406604244d1f41570ee6171da5c68f8964b0a3ccf309eb8278cee6e85b'),
        ('54:00', 13, 7, '36880912', '45a6a8291b34a310b7d5424aa0f991059fade72519328a35d888293d8f1d03e7'),
    ):
        process, host = start_server(f'2026-12-16T05:{minute_second}Z')
        try:
            game = '/api/2/games/' + request(host, '/api/2/games/load', saved, 'application/octet-stream')['id']
            fall = request(host, game + '/move', {'action': 2})
            state = fall['state']
            assert fall['message'] == 'You fall through a trap door!'
            assert (state['level'], state['x'], state['y']) == (20, x, y)
            assert_matches_native(host, game, state, dict(clock=34090, health=17, rng=rng, map=digest), 34090)
            stream = request(host, game + '/save', binary_response=True)
            loaded = '/api/2/games/' + request(other, '/api/2/games/load', stream, 'application/octet-stream')['id']
            compare(host, game, other, loaded)
            if minute_second == '54:00':
                check_rest20(host, other, stream)
                check_year20(host, other, stream)
                check_rungnir(other, stream)
                check_fatal_encounter(other, stream, '--check-import-room20', '554343333333333334',
                    (34756, -6), ['The Hill Giant throws a boulder at you and hits!',
                    'The Adult White Dragon lashes you!', 'The Adult White Dragon tramples you!'], 'an Adult White Dragon')
                for action, x, y, clock, digest in (
                    (5, 13, 8, 34127, 'd82e076fdb380b6752cacc970f2484ecc6709c315fa9c9cd60f9b85a086bfca3'),
                    (6, 12, 8, 34127, '3c16dc6f6f8e048346fa0f8ce57f1ae3d9b938a675cb94d972c7ab49549625f9'),
                    (7, 12, 7, 34140, 'c8a45aedfa0077ffd775115d36bed0ce6132a4d540daa41756b9dd297034af54'),
                ):
                    branch = '/api/2/games/' + request(other, '/api/2/games/load', stream, 'application/octet-stream')['id']
                    move = request(other, branch + '/move', {'action': action})
                    state = move['state']
                    assert (state['x'], state['y']) == (x, y)
                    expected = ['A cloud of gas surrounds you!', 'You feel slower'] if action == 7 else []
                    assert (move['message'] or '').splitlines() == expected
                    assert_matches_native(other, branch, state, dict(clock=clock, health=17, rng='776d8f47', map=digest), clock)
                    request(other, branch + '/scene')
                    if action == 7:
                        gas = request(other, branch + '/save', binary_response=True)
                        restored = '/api/2/games/' + request(host, '/api/2/games/load', gas, 'application/octet-stream')['id']
                        compare(host, restored, other, branch)
                        back = request(host, restored + '/move', {'action': 3})['state']
                        assert (back['x'], back['y']) == (13, 7)
                        native = dict(clock=34190, health=17, rng='66657e75',
                                      map='c4f2bdfe58121fac7cbb9e48535a214315b5bec2f07b16a3378f39e17d550f56')
                        assert_matches_native(host, restored, back, native, 34190)
        finally:
            stop_server(process)


def check_level_seventeen(base, other, seventeen, option, commands):
    native = check_native_floor(seventeen, option)
    game = '/api/2/games/' + request(base, '/api/2/games/load', seventeen, 'application/octet-stream')['id']
    landing = None
    messages = []
    for command, turn in zip(commands, native['combat'], strict=True):
        if command == 'H':
            result = request(base, game + '/spells/cast', {'index': 0})
            messages.extend(result['messages'])
        else:
            action = {'action': 42 if command == 'S' else int(command)}
            result = request(base, game + '/move', action)
            messages.extend((result['message'] or '').splitlines())
            if landing:
                request(other, landing + '/move', action)
        state = result['state']
        assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
        if state['clock'] == 33387:
            saved = request(base, game + '/save', binary_response=True)
            landing = '/api/2/games/' + request(other, '/api/2/games/load', saved, 'application/octet-stream')['id']
        if landing:
            compare(base, game, other, landing)
        else:
            request(base, game + '/scene')
    expected = ['You feel healthier!', 'You feel healthier!', 'You trigger a hidden glyph!', 'You find a secret door!']
    if option == '--check-import-slow17':
        assert landing and (state['x'], state['y'], state['clock'], state['health']) == (8, 13, 34053, 17)
        assert messages == expected + ['You trigger a hidden glyph!', 'You feel slower']
        # Match the DOS clock in check_episode_two_new_player when generating the skipped-floor landing.
        process, host = start_server('2026-10-23T10:20:30Z')
        try:
            saved = request(base, game + '/save', binary_response=True)
            check_import_trapdoor_layouts(saved, other)
            path = '/api/2/games/' + request(host, '/api/2/games/load', saved, 'application/octet-stream')['id']
            fall = request(host, path + '/move', {'action': 2})
            assert fall['message'] == 'You fall through a trap door!'
            state = fall['state']
            assert (state['level'], state['x'], state['y']) == (20, 32, 50)
            assert_matches_native(host, path, state, native['fall'], 34090)
            saved = request(host, path + '/save', binary_response=True)
            loaded = '/api/2/games/' + request(other, '/api/2/games/load', saved, 'application/octet-stream')['id']
            compare(host, path, other, loaded)
            north = check_native_floor(saved, '--check-import-fall20')
            for server, session in ((host, path), (other, loaded)):
                state = request(server, session + '/move', {'action': 1})['state']
                assert (state['x'], state['y']) == (32, 49)
                assert_matches_native(server, session, state, north, 34127)
            compare(host, path, other, loaded)
        finally:
            stop_server(process)
        return
    assert messages == expected
    assert (state['x'], state['y'], state['clock'], state['health'], state['mana']) == (4, 31, 33475, 17, 0)
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (18, 51, 45, 33500)
    eighteen = request(base, game + '/save', binary_response=True)
    check_south_restart(base, game, other, eighteen, '--check-import-eighteen', 33525)
    check_eighteen(base, other, eighteen)


def check_eighteen(base, other, eighteen):
    native = check_native_floor(eighteen, '--check-import-stairs18')
    game = '/api/2/games/' + request(base, '/api/2/games/load', eighteen, 'application/octet-stream')['id']
    for command, turn in zip("4566", native['combat'], strict=True):
        result = request(base, game + '/move', {'action': int(command)})
        assert result['moved'] and not result['message']
        assert_matches_native(base, game, result['state'], turn, turn['clock'], health=17)
        request(base, game + '/scene')
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (19, 23, 54, 33625)
    nineteen = request(base, game + '/save', binary_response=True)
    check_south_restart(base, game, other, nineteen, '--check-import-nineteen', 33650)
    check_northeast(base, other, nineteen)
    check_water_elemental(base, other, nineteen)
    check_ice_devil_escape(base, other, nineteen)


def follow_import_route(base, saved, option, commands):
    native = check_native_floor(saved, option)
    game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
    messages = []
    for command, turn in zip(commands, native['combat'], strict=True):
        result = request(base, game + '/move', {'action': 42 if command == 'S' else int(command)})
        messages.extend((result['message'] or '').splitlines())
        state = result['state']
        assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
        request(base, game + '/scene')
    return game, state, messages


def check_rest20(host, other, stream):
    native = check_native_floor(stream, '--check-import-mana20')
    game = '/api/2/games/' + request(other, '/api/2/games/load', stream, 'application/octet-stream')['id']
    full = request(other, game + '/move', {'action': 59})
    assert full['state']['clock'] == 34090 and not full['moved']
    messages = []
    for clock in (34690, 35290, 35890, 36290):
        result = request(other, game + '/move', {'action': 80})
        messages.extend((result['message'] or '').splitlines())
        state = result['state']
        assert state['clock'] == clock and result['restPending'] == (clock < 36290)
    assert messages == ['You feel hardier!', 'You are interrupted!']
    assert state['mana'] == 2
    assert_matches_native(other, game, state, native['combat'][0], 36290)
    saved = request(other, game + '/save', binary_response=True)
    loaded = '/api/2/games/' + request(host, '/api/2/games/load', saved, 'application/octet-stream')['id']
    compare(host, loaded, other, game)
    check_fatal_encounter(other, stream, '--check-import-rest20', '55434333333333333R',
        (34769, -7), ['The Hill Giant throws a boulder at you and hits!', 'The Hill Giant hits you!',
                      'You are interrupted!'], 'a Hill Giant')


def check_year20(host, other, stream):
    for option, commands, clock, calendar, expected in (
        ('--check-import-year20', '51' * 26, 36014, '00010000000104', ['You feel hardier!']),
        ('--check-import-yearsearch20', 'SSS', 36290, '00010000050400',
         ['You find a trap!', 'You feel hardier!', 'You are interrupted!']),
    ):
        game, state, messages = follow_import_route(other, stream, option, commands)
        assert messages == expected
        assert (state['clock'], state['health'], state['mana']) == (clock, 17, 1)
        saved = request(other, game + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little')
        assert saved[offset+4:offset+11].hex() == calendar
        loaded = '/api/2/games/' + request(host, '/api/2/games/load', saved, 'application/octet-stream')['id']
        compare(host, loaded, other, game)


def check_year_boundary(base, saved):
    for case, actions, clock in (('--check-import-year23', 'S', 72225),
                                 ('--check-import-yearwalk23', '37' * 7 + '3', 72025)):
        _, state, messages = follow_import_route(base, saved, case, actions)
        assert messages == ['You feel hardier!']
        assert (state['clock'], state['health'], state['mana']) == (clock, 17, 1)

    # The final melee crosses a day boundary. Death precedes daily healing.
    native = check_native_floor(saved, '--check-import-yearfight23')
    game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
    for command, turn in zip('S7777777777H8', native['combat'][:-1], strict=True):
        if command == 'H':
            result = request(base, game + '/spells/cast', {'index': 0})
            assert result['message'] == 'You feel healthier!'
        else:
            result = request(base, game + '/move', {'action': 42 if command == 'S' else int(command)})
        assert_matches_native(base, game, result['state'], turn, turn['clock'], health=turn['health'])
    result = request(base, game + '/move', {'action': 1})
    state = result['state']
    assert (state['clock'], state['health']) == (native['clock'], native['health']) == (72600, -1)
    assert state['deathReason'] == 'Killed by an Ice Devil'
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
    assert result['message'].splitlines() == ['The Ice Devil blocks your clumsy blow!',
        'The Ice Devil bites you!', 'The Ice Devil lashes you!',
        'The Ice Devil attacks you 2 times and claws you 1 time!']


SECOND_STAIR = '9' + 'q'*7 + '22223333334343333334666666644466665555555554444444444443333333322222244321111111111qq1888877811'


def check_import_second_stair(base, other, saved):
    game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
    for action in SECOND_STAIR:
        state = request(base, game + '/move', {'action': 42 if action == 'q' else int(action)})['state']
    assert (state['level'], state['x'], state['y'], state['clock']) == (22, 53, 27, 45225)
    stairs = request(base, game + '/save', binary_response=True)
    game = '/api/2/games/' + request(base, '/api/2/games/load', stairs, 'application/octet-stream')['id']
    # CASTLE2 4:04a4, DOS clock 1993-08-07 14:22:09.
    for action, level, x, y, clock, health, rng, digest in (
        (10, 23, 22, 3, 45250, 17, 'd5f753a3', '5bd75195c83b93aa94227e4ff38748c8a969714ae480cdf3fdb42f48f817d964'),
        (3, 23, 23, 3, 45275, 9, '71512272', '4120c0aec3a45270d049058a21a66433f48105f1d9715325db2ba58c13a2820f'),
        (10, 24, 56, 44, 45300, 9, 'ace0ea84', '12f9a16e3e95df90140169b1a48a0ecf4d482af382d95e0a3553474f96f5bcc9'),
    ):
        result = request(base, game + '/move', {'action': action})
        state = result['state']
        assert result['message'] == ('The Horned Devil burns you!' if action == 3 else None)
        assert (state['level'], state['x'], state['y']) == (level, x, y)
        assert_matches_native(base, game, state, dict(clock=clock, health=health, map=digest, rng=rng), clock, health)
    # A second CASTLE2 layout has an awake Abyss Fiend due exactly at arrival.
    process, alternate = start_server('2026-12-20T12:40:09+00:00')
    try:
        route = '/api/2/games/' + request(alternate, '/api/2/games/load', stairs, 'application/octet-stream')['id']
        for action in (10, 3, 10):
            request(alternate, route + '/scene')
            state = request(alternate, route + '/move', {'action': action})['state']
        assert (state['level'], state['x'], state['y']) == (24, 16, 16)
        assert_matches_native(alternate, route, state, dict(clock=45300, health=9, rng='88de7111',
            map='2f72e41cb4bc4a627897dbc678a3519b1cb4facecfcc863b7aedf030962b6973'), 45300, 9)
    finally:
        stop_server(process)
    landing = request(base, game + '/save', binary_response=True)
    restored = request(other, '/api/2/games/load', landing, 'application/octet-stream')
    compare(base, game, other, '/api/2/games/' + restored['id'])
    # CASTLE2 writes HP directly from 9 to -5 during the queued 600 ticks, before regeneration.
    for host, path in ((base, game), (other, '/api/2/games/' + restored['id'])):
        result = request(host, path + '/move', {'action': 1})
        state = result['state']
        assert result['message'].splitlines() == [
            'A cloud of gas surrounds you!', 'You fall asleep!', 'The Ice Devil freezes you!']
        assert (state['clock'], state['health'], state['deathReason']) == (45925, -5, 'Killed by an Ice Devil')
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
            '2693d0f45a7b506a6c690c0c665ffecedb79bc90a664743bdba4b0f7bb9fb27f')


def check_import_ridge_return(base, saved):
    game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
    for action in '92222333333434333333332222222':
        state = request(base, game + '/move', {'action': int(action)})['state']
    assert (state['level'], state['x'], state['y'], state['clock']) == (22, 46, 7, 38175)
    ridge = request(base, game + '/save', binary_response=True)
    for paint in (False, True):
        game = '/api/2/games/' + request(base, '/api/2/games/load', ridge, 'application/octet-stream')['id']
        if paint:
            request(base, game + '/scene')
        # CASTLE2 4:04a4, northeast into the Horned Devil at (47,6).
        attack = request(base, game + '/move', {'action': 2})
        state = attack['state']
        assert attack['message'].splitlines() == [
            'The Horned Devil easily parries your strike.', 'The Horned Devil bites you!',
            'The Horned Devil lashes you!', 'The Horned Devil attacks you 2 times and claws you 2 times!']
        assert (state['clock'], state['health'], state['deathReason']) == (38225, -7, 'Killed by a Horned Devil')
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
            '62f2031674efa9c4622375d13a68eb8f3583e9546417522171196913e8fe51ef')


def check_import_stair_wander(base, saved):
    # CASTLE2 4:04a4 after loading the upstairs saves at ticks 59650 and 72850.
    for searches, turns in (
        (37, (
            ('23bced13', '62723955ebb63ec782ed683dc5ef9b00be9233ab9505e0bc82bd9760fd3c8492'),
            ('23bced13', 'cea1e4d92aacd7a8c6c5f23e7605ec7625aa5e9b0fffb79ab36a8542b7491145'),
            ('602abdd2', '49f8a130445e1467ad99ed111accd4ad0663f612108eb3f6bec7b2d79362ab30'),
        )),
        (59, (
            ('7d4790ec', 'a2cbb83ae40915954ab7f4d65f830a84cca54127280b8e431f303895104205a2'),
            ('7d4790ec', 'b002608b22e4d78daf037b4e47492b0ab40168f2b3b8dca332d2505d20892005'),
            ('9e71df59', '5fecb2afbf09ae806c121d8e661aff1714c2adfb8e53564b05da0931906f2f8a'),
        )),
    ):
        game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
        for action in [9] + [42] * searches:
            state = request(base, game + '/move', {'action': action})['state']
        assert (state['level'], state['clock']) == (22, 37450 + 600 * searches)
        upstairs = request(base, game + '/save', binary_response=True)
        game = '/api/2/games/' + request(base, '/api/2/games/load', upstairs, 'application/octet-stream')['id']
        for step, (action, (rng, digest)) in enumerate(zip((10, 7, 7), turns, strict=True)):
            state = request(base, game + '/move', {'action': action})['state']
            assert (state['level'], state['x'], state['y']) == (23, 27 - step, 55)
            clock = 37475 + 600 * searches + 25 * step
            assert_matches_native(base, game, state, dict(clock=clock, health=17, map=digest, rng=rng), clock)


def check_hidden_door(base, saved):
    _, state, messages = follow_import_route(base, saved, '--check-import-door23', '773737373737777777778113')
    assert messages == ['The Ice Devil freezes you!']
    assert (state['x'], state['y'], state['clock'], state['health']) == (16, 52, 38000, 8)
    assert base64.b64decode(state['map'])[(52 * 64 + 17) * 3] == 25


def check_import_resistance(base, other, saved):
    for case, actions in (('walk23-21', (21,) + (7,)*10 + (0, 8)),
                          ('walk23-22', (22,) + (7,)*10 + (0, 8)),
                          ('pursuit23', (21,)*4 + (7,)*10 + (0,) + (3,)*10)):
        first = actions[0]
        native = check_native_floor(saved, f'--check-import-{case}')
        game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
        messages = []
        for action, turn in zip(actions, native['combat'], strict=True):
            if action in (0, first):
                result = request(base, game + '/spells/cast', {'index': action})
                messages.extend(result['messages'])
            else:
                result = request(base, game + '/move', {'action': action})
                messages.extend((result['message'] or '').splitlines())
            state = result['state']
            assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
        if case == 'pursuit23':
            assert messages == ['You feel more resistant to Acid!']*4 + ['You feel healthier!']
            assert (state['x'], state['y'], state['clock'], state['health'], state['mana']) == (27, 55, 38175, 17, 7)
        else:
            effect = 'Acid' if first == 21 else 'Fear'
            assert messages == [f'You feel more resistant to {effect}!', 'You feel healthier!', 'The Ice Devil freezes you!']
            assert (state['x'], state['y'], state['clock'], state['health'], state['mana']) == (16, 54, 37800, 7, 1)
        stream = request(base, game + '/save', binary_response=True)
        restored = '/api/2/games/' + request(other, '/api/2/games/load', stream, 'application/octet-stream')['id']
        compare(base, game, other, restored)
        check_native_floor(request(other, restored + '/save', binary_response=True), f'--check-import-{case}-save')

    pairs = {f'{a}-{b}': (a, b) for a in (21, 22) for b in (21, 22)}
    for case, spells in {'many': (21, 21, 21, 22, 22), **pairs}.items():
        native = check_native_floor(saved, f'--check-import-resist23-{case}')
        game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
        for count, (spell, turn) in enumerate(zip(spells, native['combat'], strict=True), 1):
            if count == 4:
                checkpoint = request(base, game + '/save', binary_response=True)
                resumed = '/api/2/games/' + request(other, '/api/2/games/load', checkpoint, 'application/octet-stream')['id']
                compare(base, game, other, resumed)
            if count >= 4:
                assert any(entry['index'] == spell and entry['canCast']
                           for entry in request(other, resumed)['state']['spells'])
                continued = request(other, resumed + '/spells/cast', {'index': spell})
                assert_matches_native(other, resumed, continued['state'], turn, 37425 + 50 * count, health=15)
            result = request(base, game + '/spells/cast', {'index': spell})
            effect = 'Acid' if spell == 21 else 'Fear'
            assert result['messages'] == [f'You feel more resistant to {effect}!']
            assert result['state']['mana'] == 2 * count
            assert_matches_native(base, game, result['state'], turn, 37425 + 50 * count, health=15)
        stream = request(base, game + '/save', binary_response=True)
        restored = '/api/2/games/' + request(other, '/api/2/games/load', stream, 'application/octet-stream')['id']
        compare(base, game, other, restored)
        resaved = request(other, restored + '/save', binary_response=True)
        for stream_to_check in (stream, resaved):
            check_native_floor(stream_to_check, f'--check-import-resist23-{case}-save')
        if spells == (21, 22):
            ascent = check_native_floor(saved, '--check-import-up23')
            for action, turn in zip((7, 3) * 5 + (9,), ascent['combat'][2:], strict=True):
                result = request(other, restored + '/move', {'action': action})
                assert not result['message']
                assert_matches_native(other, restored, result['state'], turn, turn['clock'], health=turn['health'])
            assert result['state']['level'] == ascent['nativeLevel'] == 22
            check_native_floor(request(other, restored + '/save', binary_response=True), '--check-import-up23-save')
            request(base, game + '/move', {'action': 9})
            upstairs = request(base, game + '/save', binary_response=True)
            check_resistance_expiry(base, other, upstairs)
        if case == 'many':
            turn = check_native_floor(saved, '--check-import-resist23-search')['combat'][-1]
            for host, session in ((base, game), (other, restored)):
                result = request(host, session + '/move', {'action': 42})
                assert not result['message']
                assert_matches_native(host, session, result['state'], turn, 38275, health=16)
            compare(base, game, other, restored)
            check_native_floor(request(other, restored + '/save', binary_response=True),
                               '--check-import-resist23-search-save')


def check_resistance_expiry(base, other, upstairs):
    native = check_native_floor(upstairs, '--check-import-expiry22')
    game = '/api/2/games/' + request(base, '/api/2/games/load', upstairs, 'application/octet-stream')['id']
    assert len(native['combat']) == 12
    for day, turn in enumerate(native['combat'], 1):
        result = request(base, game + '/move', {'action': 42})
        expected = ['You feel less resistant to Acid!', 'You feel less resistant to Fear!'] if day == 12 else []
        assert (result['message'] or '').splitlines() == expected
        assert_matches_native(base, game, result['state'], turn, 37550 + 600 * day, health=min(15 + day, 17))
    expired = request(base, game + '/save', binary_response=True)
    restored = '/api/2/games/' + request(other, '/api/2/games/load', expired, 'application/octet-stream')['id']
    compare(base, game, other, restored)
    native = check_native_floor(request(other, restored + '/save', binary_response=True), '--check-import-expired22')
    for spell, turn in zip((22, 21), native['combat'], strict=True):
        for host, session in ((base, game), (other, restored)):
            result = request(host, session + '/spells/cast', {'index': spell})
            effect = 'Fear' if spell == 22 else 'Acid'
            assert result['messages'] == [f'You feel more resistant to {effect}!']
            assert_matches_native(host, session, result['state'], turn, turn['clock'], health=17)
        compare(base, game, other, restored)
    assert result['state']['mana'] == 8



def check_east_search(base, saved):
    _, state, messages = follow_import_route(base, saved, '--check-import-east23', '3SSSS')
    assert messages == ['The Ice Devil freezes you!', 'You are interrupted!']
    assert (state['clock'], state['health']) == (39425, 6)


def check_ice_devil_escape(base, other, nineteen):
    game, state, messages = follow_import_route(base, nineteen, '--check-import-direct19',
                                                '2234433333211112333321877777777777777777777777777787777777')
    assert messages == ['You are hit by a dart!']
    assert (state['x'], state['y'], state['health']) == (4, 44, 17)
    for host, target, level, commands in ((base, other, 20, '4566'), (other, base, 21, '288811')):
        arrival = request(host, game + '/move', {'action': 10})['state']
        assert arrival['level'] == level and arrival['health'] == 17
        saved = request(host, game + '/save', binary_response=True)
        game, state, messages = follow_import_route(target, saved, f'--check-import-direct{level}', commands)
        assert messages == ([] if level == 20 else ['The Ice Devil freezes you!'])
    assert (state['x'], state['y'], state['clock'], state['health']) == (43, 51, 35400, 13)
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (22, 56, 44, 35425)
    saved = request(base, game + '/save', binary_response=True)
    landing = '/api/2/games/' + request(other, '/api/2/games/load', saved, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    check_fatal_encounter(other, saved, '--check-import-direct22', '443', (35500, -3),
                          ['The Very Old Blue Dragon lashes you!', 'The Very Old Blue Dragon tramples you!'],
                          'a Very Old Blue Dragon')
    miss = 'You missed the Berserker!'
    check_fatal_encounter(other, saved, '--check-import-berserker22', '66666', (35600, -6),
                          [miss, 'The Berserker attacks you 2 times and hits you 2 times!',
                           miss, 'The Berserker attacks you 2 times and hits you 1 time!'], 'a Berserker')
    check_fatal_encounter(other, saved, "--check-import-pursuit22", "555566777", (35650, -3),
                          ["The Berserker attacks you 2 times and hits you 2 times!"], "a Berserker")
    check_strength_glyph(base, other, saved)
    for route in ('escape22', 'cloak22', 'hall22', 'east22', 'ridge22'):
        check_level_22_route(base, other, saved, route)


def check_level_22_route(base, other, saved, route):
    option = '--check-import-' + route
    commands, restart_tick = {
        'escape22': ('465485666787777777688888888H888881111111111111', 36125),
        'cloak22': ('4654856667877777776888888888888H81111111111111112222222287777777766777777777', 36800),
        'ridge22': ('4654856667877777776888888888888H811111111111111122222222222222222', 37050),
        'east22': ('447442111111111111SH5', 35875),
        'hall22': ('4654856667877777776888888888888H3333333222333237S1111112333333', 36650),
    }[route]
    native = check_native_floor(saved, option)
    game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
    messages = []
    sessions = [(base, game)]
    for command, turn in zip(commands, native['combat'], strict=True):
        for host, session in sessions:
            if command == 'H':
                result = request(host, session + '/spells/cast', {'index': 0})
                assert result['messages'] == ['You feel healthier!']
            else:
                result = request(host, session + '/move', {'action': 42 if command == 'S' else int(command)})
                if host == base:
                    messages.extend((result['message'] or '').splitlines())
        state = result['state']
        if turn['health'] > 0:
            assert_matches_native(host, session, state, turn, turn['clock'], health=turn['health'])
        if route == 'east22' and command == 'S':
            assert (state['x'], state['y'], state['clock'], state['health'], state['mana']) == (60, 35, 36125, 2, 1)
        elif turn['clock'] == 36125:
            assert (state['x'], state['y'], state['health'], state['mana']) == (35, 43, 5, 1)
            assert base64.b64decode(state['attributes'])[6] == 37
        if turn['clock'] == restart_tick:
            if route == 'cloak22':
                assert [item['name'] for item in state['ground']] == ['A Cloak']
            checkpoint = request(base, game + '/save', binary_response=True)
            landing = '/api/2/games/' + request(other, '/api/2/games/load', checkpoint, 'application/octet-stream')['id']
            sessions.append((other, landing))
        if len(sessions) == 2:
            compare(base, game, other, landing)
        else:
            request(base, game + '/scene')
    assert len(sessions) == 2
    if route == 'ridge22':
        assert (state['x'], state['y']) == (47, 6)
        assert state['deathReason'] == 'Killed by a Frost Giant'
        assert (state['clock'], state['health']) == (native['clock'], native['health']) == (37100, -6)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        assert messages[-2:] == ['The Ice Devil freezes you!', 'The Frost Giant throws an iceball at you and hits!']
        return
    if route == 'east22':
        assert state['deathReason'] == 'Killed by a Water Elemental'
        assert (state['clock'], state['health']) == (native['clock'], native['health']) == (36225, -9)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        assert messages == ['The Very Old Blue Dragon lashes you!', 'The Very Old Blue Dragon tramples you!',
                            'You feel hardier!', 'You are interrupted!', 'You missed the Water Elemental!',
                            'The Water Elemental buffets you!']
        return
    if route == 'hall22':
        assert (state['x'], state['y'], state['clock'], state['health']) == (51, 28, 37625, 15)
        assert messages == ['You feel hardier!', 'You trigger a hidden glyph!', 'You are hit by Lightning!',
                            'You are hit by a dart!', 'You find a secret door!']
        return
    if route == 'cloak22':
        assert (state['x'], state['y'], state['clock'], state['health']) == (18, 16, 37400, 15)
        assert messages == ['You feel hardier!', 'You trigger a hidden glyph!', 'You are hit by Lightning!',
                            'You are hit by a dart!', 'You trigger a hidden glyph!', 'You are hit by Cold!']
        # Stay upstairs until the first Search downstairs will cross the year.
        stairs = request(base, game + '/save', binary_response=True)
        waiting = '/api/2/games/' + request(other, '/api/2/games/load', stairs, 'application/octet-stream')['id']
        for _ in range(57):
            waited = request(other, waiting + '/move', {'action': 42})['state']
        assert waited['clock'] == 71600
        request(other, waiting + '/move', {'action': 10})
        check_year_boundary(base, request(other, waiting + '/save', binary_response=True))
        for host, session in sessions:
            arrival = request(host, session + '/move', {'action': 10})['state']
            assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (23, 27, 55, 37425)
        compare(base, game, other, landing)
        twenty_three = request(base, game + '/save', binary_response=True)
        reloaded = '/api/2/games/' + request(other, '/api/2/games/load', twenty_three, 'application/octet-stream')['id']
        compare(base, game, other, reloaded)
        hits = ['The Ice Devil bites you!', 'The Ice Devil lashes you!',
                'The Ice Devil attacks you 2 times and claws you 1 time!']
        check_fatal_encounter(other, twenty_three, '--check-import-direct23', '777777777781',
                              (37725, -8), hits, 'an Ice Devil')
        check_fatal_encounter(other, twenty_three, '--check-import-search23', '773737373737377777777781S',
                              (38075, -10), hits + ['You are interrupted!'], 'an Ice Devil')
        check_import_stair_wander(base, twenty_three)
        check_import_ridge_return(base, twenty_three)
        check_import_second_stair(base, other, twenty_three)
        check_hidden_door(base, twenty_three)
        check_east_search(base, twenty_three)
        check_import_resistance(base, other, twenty_three)
        survivor, state, messages = follow_import_route(base, twenty_three, '--check-import-freeze23',
                                                        '77373737373777777777811S')
        assert messages == ['The Ice Devil freezes you!', 'You are interrupted!']
        assert (state['clock'], state['health']) == (38050, 8)
        interrupted = request(base, survivor + '/save', binary_response=True)
        resumed = '/api/2/games/' + request(other, '/api/2/games/load', interrupted, 'application/octet-stream')['id']
        compare(base, survivor, other, resumed)
        native = check_native_floor(twenty_three, '--check-import-dragon23')
        for host, session in ((base, survivor), (other, resumed)):
            result = request(host, session + '/move', {'action': 7})
            assert result['message'].splitlines() == ['The Very Old Green Dragon avoids your blow.'] + hits
            state = result['state']
            assert state['deathReason'] == 'Killed by an Ice Devil'
            assert (state['clock'], state['health']) == (native['clock'], native['health']) == (38100, -9)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        return
    assert state['deathReason'] == 'Killed by an Ice Devil'
    assert (state['clock'], state['health']) == (native['clock'], native['health']) == (36625, -18)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
    assert messages == ['You feel hardier!', 'You trigger a hidden glyph!', 'You are hit by Lightning!',
                        'You are hit by a dart!', 'The Ice Devil freezes you!', 'The Ice Devil bites you!',
                        'The Ice Devil lashes you!', 'The Ice Devil attacks you 2 times and claws you 1 time!']


def check_strength_glyph(base, other, saved):
    native = check_native_floor(saved, '--check-import-glyph22')
    game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
    for index, turn in enumerate(native['combat'][:-1]):
        result = request(base, game + '/move', {'action': 1})
        if index == 0:
            assert result['message'].splitlines() == ['You trigger a hidden glyph!', 'You feel weaker!', 'You lose  Strength']
        else:
            assert not result['message']
        assert_matches_native(base, game, result['state'], turn, turn['clock'], health=13)
        request(base, game + '/scene')
    glyph = request(base, game + '/save', binary_response=True)
    landing = '/api/2/games/' + request(other, '/api/2/games/load', glyph, 'application/octet-stream')['id']
    state = compare(base, game, other, landing)
    assert (state['x'], state['y'], state['clock']) == (56, 39, 35550)
    assert base64.b64decode(state['attributes'])[4] == 33
    for host, session in ((base, game), (other, landing)):
        result = request(host, session + '/move', {'action': 42})
        assert result['message'] == 'You are interrupted!'
    assert_matches_native(base, game, compare(base, game, other, landing), native, 35650, health=13)


def check_water_elemental(base, other, nineteen):
    game, state, messages = follow_import_route(base, nineteen, '--check-import-west19',
                                                '2234433333211112333321877777777777777777777777777787666888')
    assert messages == ['You are hit by a dart!', 'The Water Elemental buffets you!']
    assert (state['x'], state['y'], state['clock'], state['health']) == (4, 44, 35100, 4)
    arrival = request(base, game + '/move', {'action': 10})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (20, 51, 45, 35125)
    saved = request(base, game + '/save', binary_response=True)
    landing, state, messages = follow_import_route(other, saved, '--check-import-west20', '4566')
    assert not messages
    assert (state['x'], state['y'], state['clock'], state['health']) == (50, 49, 35225, 4)
    for action in (4, 5, 6, 6):
        assert request(base, game + '/move', {'action': action})['moved']
    compare(base, game, other, landing)
    arrival = request(base, game + "/move", {"action": 10})["state"]
    assert (arrival["level"], arrival["x"], arrival["y"], arrival["clock"]) == (21, 45, 57, 35250)
    saved = request(base, game + "/save", binary_response=True)
    landing = "/api/2/games/" + request(other, "/api/2/games/load", saved, "application/octet-stream")["id"]
    compare(base, game, other, landing)
    check_fatal_encounter(other, saved, "--check-import-west21", "11", (35300, -1),
                          ["The Ice Devil freezes you!"], "an Ice Devil")


def check_northeast(base, other, nineteen):
    game, state, messages = follow_import_route(base, nineteen, '--check-import-stairs19', '22344333332111123333211118888888888111')
    assert messages == ['You are hit by a dart!']
    assert (state['x'], state['y'], state['clock'], state['health']) == (30, 30, 34625, 17)
    saved = request(base, game + '/save', binary_response=True)
    landing = '/api/2/games/' + request(other, '/api/2/games/load', saved, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    arrival = request(base, game + "/move", {"action": 10})["state"]
    assert (arrival["level"], arrival["x"], arrival["y"], arrival["clock"]) == (20, 60, 24, 34650)
    twenty = request(base, game + "/save", binary_response=True)
    check_south_restart(base, game, other, twenty, "--check-import-twenty", 34675)
    check_fatal_encounter(base, twenty, '--check-import-giant20', '1187777787878111111111', (35250, -12),
                          ['The Stone Giant throws a boulder at you and hits!', 'You missed the Stone Giant!',
                           'The Stone Giant hits you!'], 'a Stone Giant')


def check_south_restart(base, game, other, saved, option, tick):
    native = check_native_floor(saved, option)
    landing = '/api/2/games/' + request(other, '/api/2/games/load', saved, 'application/octet-stream')['id']
    compare(base, game, other, landing)
    for host, session in ((base, game), (other, landing)):
        assert request(host, session + '/move', {'action': 5})['moved']
    state = compare(base, game, other, landing)
    assert state['mana'] == native['mana'] == 0
    assert_matches_native(base, game, state, native, tick, health=17)


def check_red_dragon(base, seventeen):
    hits = ['The Very Old Red Dragon lashes you!', 'The Very Old Red Dragon tramples you!']
    for option, commands, death, messages in (
            ('--check-import-dragon17', '55', (31425, -18), ['You missed the Very Old Red Dragon!', *hits]),
            ('--check-import-search17', 'HH118777SS', (31850, 0),
             ['You feel healthier!', 'You feel healthier!', 'You trigger a hidden glyph!',
              'You are interrupted!', *hits, 'You are interrupted!'])):
        check_fatal_encounter(base, seventeen, option, commands, death, messages, 'a Very Old Red Dragon')


def check_rungnir(base, stream):
    check_fatal_encounter(base, stream, '--check-import-south20', '554655433333433333333',
        (34905, -21), ['Rungnir blocks your attack!', 'Rungnir throws a boulder at you and hits!',
        'Rungnir hits you!'], 'Rungnir, The Stone Giant King')


def check_fatal_encounter(base, saved, option, commands, death, messages, killer):
    native = check_native_floor(saved, option)
    for render in (False, True):
        game = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
        seen = []
        for command, turn in zip(commands, native['combat'], strict=True):
            if command == 'H':
                result = request(base, game + '/spells/cast', {'index': 0})
                seen.extend(result['messages'])
            else:
                result = request(base, game + '/move', {'action': int(command) if command.isdigit() else {'S': 42, 'R': 59}[command]})
                seen.extend((result['message'] or '').splitlines())
            state = result['state']
            if render:
                request(base, game + '/scene')
            if turn['health'] > 0:
                assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
        assert seen == messages
        if option == '--check-import-south20':
            assert state['story']['page'] == 16 and 'Rungnir snorts' in state['story']['text']
            closed = request(base, game + '/story/advance', {})
            assert closed['story'] is None and closed['deathReason'] == state['deathReason']
        assert state['deathReason'] == f'Killed by {killer}'
        assert (state['clock'], state['health']) == (native['clock'], native['health']) == death
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']


def check_bear_man(base, fifteen):
    native = check_native_floor(fifteen, '--check-import-bear-man')
    for render in (False, True):
        game = '/api/2/games/' + request(base, '/api/2/games/load', fifteen, 'application/octet-stream')['id']
        for command, turn in zip("HH566", native['combat'], strict=True):
            if command == 'H':
                result = request(base, game + '/spells/cast', {'index': 0})
                assert result['messages'] == ['You feel healthier!']
            else:
                result = request(base, game + '/move', {'action': int(command)})
            state = result['state']
            if render:
                request(base, game + '/scene')
            if turn['clock'] == 28375:
                assert result['message'] == 'The Bear-Man hits you!'
            if turn['health'] > 0:
                assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
        assert result['message'] == ('You hit the Bear-Man!\n'
                                     'The Bear-Man attacks you 2 times and claws you 2 times!')
        assert state['deathReason'] == 'Killed by a Bear-Man'
        assert state['clock'] == native['clock'] == 28425
        assert state['health'] == native['health'] == -4
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']


def check_north_door(base, other, fourteen):
    native = check_native_floor(fourteen, '--check-import-door14')
    game = '/api/2/games/' + request(base, '/api/2/games/load', fourteen, 'application/octet-stream')['id']
    for turn in native['combat']:
        state = request(base, game + '/move', {'action': 1})['state']
        request(base, game + '/scene')
        assert_matches_native(base, game, state, turn, turn['clock'])
        if state['clock'] == 27500:
            assert base64.b64decode(state['map'])[(30*64+60)*3] == 16
            saved = request(base, game + '/save', binary_response=True)
            landing = '/api/2/games/' + request(other, '/api/2/games/load', saved, 'application/octet-stream')['id']
            compare(base, game, other, landing)
    assert request(other, landing + '/move', {'action': 1})['moved']
    opened = compare(base, game, other, landing)
    assert (opened['x'], opened['y'], opened['clock']) == (60, 30, 27550)
    assert base64.b64decode(opened['map'])[(30*64+60)*3] == 17


def check_statue(base, fourteen, native):
    for render in (False, True):
        game = '/api/2/games/' + request(base, '/api/2/games/load', fourteen, 'application/octet-stream')['id']
        for command, turn in zip("546666", native['combat'], strict=True):
            result = request(base, game + '/move', {'action': int(command)})
            state = result['state']
            if render:
                request(base, game + '/scene')
            if turn['clock'] == 27400:
                assert result['message'] == 'You hit the Animated Iron Statue!\nThe Animated Iron Statue hits you!'
            if turn['health'] > 0:
                assert_matches_native(base, game, state, turn, turn['clock'], health=turn['health'])
        assert result['message'] == ('The Animated Iron Statue barely deflects your strike.\n'
                                     'The Animated Iron Statue hits you!')
        assert state['deathReason'] == 'Killed by an Animated Iron Statue'
        assert state['clock'] == turn['clock'] == 27450
        assert state['health'] == turn['health'] == -4
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == turn['map']


def check_import_creeper(base, twelve):
    native = check_native_floor(twelve, '--check-import-creeper')
    for render in (False, True):
        loaded = request(base, '/api/2/games/load', twelve, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        for command in "5555555554655554655":
            result = request(base, game + '/move', {'action': int(command)})
            if render:
                request(base, game + '/scene')
        assert result['message'] == 'The Carrion Creeper attacks you 6 times and hits you 6 times!'
        assert_matches_native(base, game, result['state'], native['combat'][0], 23275, health=5)
        result = request(base, game + '/move', {'action': 5})
        assert result['message'] == ('You missed the Carrion Creeper!\n'
                                     'The Carrion Creeper attacks you 6 times and hits you 3 times!')
        state = result['state']
        assert state['deathReason'] == 'Killed by a Carrion Creeper'
        assert state['clock'] == native['clock'] == 23325
        assert state['health'] == native['health'] == 0
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
        request(base, game + '/scene')


def assert_matches_native(base, game, state, native, clock, health=17):
    assert state['clock'] == native['clock'] == clock
    assert state['health'] == native['health'] == health
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
    result = request(base, game + '/save', binary_response=True)
    offset = int.from_bytes(result[12:14], 'little')
    assert result[offset+60:offset+64].hex() == native['rng']


def check_shadow(base, saved):
    def branch():
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        return '/api/2/games/' + loaded['id']

    native = check_native_floor(saved, '--check-import-nine')
    fight = branch()
    for health in (10, 6, 1, -4):
        state = request(base, fight + '/move', {'action': 1})['state']
        assert state['health'] == health
        request(base, fight + '/scene')
    assert state['deathReason'] == 'Killed by a Shadow'
    assert state['clock'] == native['clock'] == 14575
    assert state['health'] == native['health']
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']

    retreat = branch()
    for command in "5555555557777":
        state = request(base, retreat + '/move', {'action': int(command)})['state']
        request(base, retreat + '/scene')
    assert (state['x'], state['y'], state['clock']) == (40, 61, 14700)

    stairs = branch()
    for command in "9222287777777776":
        state = request(base, stairs + '/move', {'action': int(command)})['state']
        request(base, stairs + '/scene')
    assert (state['level'], state['clock']) == (8, 14775)
    before = request(base, stairs + '/save', binary_response=True)
    native = check_native_floor(before, '--check-import-lightning')
    for command in "66S77":
        step = request(base, stairs + '/move', {'action': 42 if command == 'S' else int(command)})
        state = step['state']
        request(base, stairs + '/scene')
        if state['clock'] == 14800:
            assert 'Lightning' in step['message'] and state['health'] == 8
    assert state['clock'] == native['clock'] == 15500
    assert state['health'] == native['health'] == 9
    assert [state['y'], state['x']] == native['position'] == [12, 32]
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
    result = request(base, stairs + '/save', binary_response=True)
    offset = int.from_bytes(result[12:14], 'little')
    assert result[offset+60:offset+64].hex() == native['rng']


def check_import_landing():
    from check_shade_landing import replay_turns

    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('diagnostic-import3.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '9b41c59d626747abc6b17d12589fdc5e73cf0335349d546d1a15a362b71d793c'
    # CASTLE2 4:04a4, seven south steps from the Firefox download.
    frames = [
        ('08f45f03', '8574d6d0c2f745b62d561c9350aec28cc4e685cde9e983d0164de10410f5ceee'),
        ('9f26c946', '23b267c7c00f3dd0ace8b1a69ab09f0cb7ea03f8fcaffb8c10f1e07207ea3a16'),
        ('9f26c946', 'af6a71964284946080b8617f7a31115917c54fdbf4e0d269193d341432f0e4bf'),
        ('5400a90c', 'ee4ed90ca58713e008ee4901e09c4b36b5d6ecdf5aba4a5fed06e981ef74a17c'),
        ('5400a90c', 'a11da04b0c9569b68cff9565193a0fa54939e77da0753784efbb8ec0a573b4e8'),
        ('5400a90c', 'f472694b849278f4f27d1899dc506daf7c48f430b007497c95797270b46d48c4'),
        ('4587adb8', '5d2833c2660ce855575731d81d3bad42b4db345e5fd54f6db1a53a121ea9c8bc'),
    ]
    replay_turns(saved, [dict(action=5, x=6, y=17+i, clock=399068+26*i, health=36, mana=21,
                              messages=[], rng=rng, map=digest)
                         for i, (rng, digest) in enumerate(frames, 1)])
    east = Path(__file__).with_name('fixtures') / 'import3-hobgoblin.json.gz'
    turns = json.loads(gzip.decompress(east.read_bytes()))
    assert len(turns) == 43 and turns[30]['messages'][-1] == 'The Hobgoblin is dead!'
    replay_turns(saved, turns, scene_checks={
        400100: 'bab639e52562b672c9d1b0f5712198a70d037ff4c283eda3ffce9cf6ea64b657'})


def check_import_fiend():
    from check_shade_landing import replay_turns

    fixtures = Path(__file__).with_name('fixtures')
    saved = gzip.decompress((fixtures / 'import26-e8be8eb9.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'e8be8eb9ce85cf2af17d2947ed32dc59de1921ca94c81df1adb8b883b102f534'
    # CASTLE2 4:04a4 from the live-clock Firefox landing. The northern route is fatal.
    turns = json.loads(gzip.decompress((fixtures / 'import26-fiend.json.gz').read_bytes()))
    assert [t['action'] for t in turns] == list(map(int, '5678777777777778111111111'))
    assert turns[-1]['health'] == -4
    replay_turns(saved, turns, check_death_frame=True)


def check_import_twenty_six():
    from check_shade_landing import replay_turns

    fixtures = Path(__file__).with_name('fixtures')
    saved = gzip.decompress((fixtures / 'import25-8a5b8d38.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == '8a5b8d38cd0342568b4ca336a18968c36f31b0633ad440eedeab5f133e4274fb'
    # CASTLE2 4:04a4, including Search beside the hidden door.
    turns = json.loads(gzip.decompress((fixtures / 'import25-stairs.json.gz').read_bytes()))
    assert [t['action'] for t in turns] == [1, 1, 8, 7, 7, 42, 8] + [7] * 10 + [6] + [7] * 17 + [10]
    assert turns[5]['messages'] == ['You find a secret door!']
    stairs = replay_turns(saved, turns[:-1])
    # CASTLE2 alternate arrivals include a nearby creature waking at (15,20).
    for second, x, y, rng, digest in (
        (1, 19, 60, '5a28c97c', 'b4d3447b435031363cc839fecddb344085115c1e3c9e660ff2aa8a3c91fcd74a'),
        (2, 14, 23, '980b54cc', 'f8b61e8423f4031fd8b210e4b42bc766e34aa05257e8daf18457a85a8e58c29c'),
        (4, 6, 57, 'b30818ae', '6417f3ea5251a8cce2c92095bbdc503ca00e9450e90eef691452c9eb60346f52'),
        (6, 14, 19, '5397fec0', '0ece17eaf4d6d3ba3dd7471b77453429d20ca49f945c6bfdf194140795d2f5d9'),
    ):
        replay_turns(stairs, [dict(turns[-1], x=x, y=y, rng=rng, map=digest)],
                     clock=f'2026-12-20T12:48:{second:02d}+00:00')
    landing = replay_turns(stairs, turns[-1:])
    for level, x, y, tick, hp in ((26, 60, 41, 47100, 4), (27, 17, 32, 47700, 5)):
        if level == 27:
            turns = json.loads(gzip.decompress((fixtures / 'import26-stairs.json.gz').read_bytes()))
            assert [t['action'] for t in turns] == list(map(int, '5466678776678877776445')) + [10]
            landing = replay_turns(landing, turns)
        process, base = start_server()
        try:
            restored = request(base, '/api/2/games/load', landing, 'application/octet-stream')
            state = restored['state']
            assert (state['level'], state['x'], state['y']) == (level, x, y)
            assert_matches_native(base, '/api/2/games/' + restored['id'], state, turns[-1], tick, hp)
        finally:
            stop_server(process)


def check_import_twenty_five():
    from check_shade_landing import replay_turns

    fixtures = Path(__file__).with_name('fixtures')
    saved = gzip.decompress((fixtures / 'import24-fcbada29.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'fcbada295d5a0771da1e80bb578be93b80d192ce4f40567691362742bef4faba'
    # CASTLE2 4:04a4 from the published Firefox download with the fixed DOS clock.
    turns = json.loads(gzip.decompress((fixtures / 'import24-stairs.json.gz').read_bytes()))
    assert [t['action'] for t in turns] == [4, 4, 4, 4, 5, 4, 4, 4, 5, 10]
    landing = replay_turns(saved, turns)
    # Alternate CASTLE2 arrivals with species 0 and both Abyss Fiend flag states.
    stairs = replay_turns(saved, turns[:-1])
    for second, x, y, rng, digest in (
        (2, 49, 1, '420cb472', '2a420c94026f75935d61d2941b478d97b5ebe6ea62db7bf98351c326dc030f3c'),
        (4, 58, 31, 'c5f80bc6', 'd8cb21ebd672eca9b1f6e1840649617be987bb098075acb2d68b7c8821410019'),
        (5, 26, 40, '6ec73ea9', '5213c29c2a964913611cbef494628a98a6caf31817f9100c6d754bdccaf27208'),
    ):
        replay_turns(stairs, [dict(turns[-1], x=x, y=y, rng=rng, map=digest)],
                     clock=f'2026-12-20T12:39:{second:02d}+00:00')
    process, base = start_server()
    try:
        restored = request(base, '/api/2/games/load', landing, 'application/octet-stream')
        state = restored['state']
        assert (state['level'], state['x'], state['y'], state['health']) == (25, 45, 24, 1)
        assert_matches_native(base, '/api/2/games/' + restored['id'], state, turns[-1], 45575, 1)
    finally:
        stop_server(process)


def check_import_bat():
    # Firefox's live Level 3 descent had an awake bat seven ticks short of its deadline.
    clock = '2026-12-20T11:02:37Z'
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('import2-bat.sav.gz').read_bytes())
    assert hashlib.sha256(saved).hexdigest() == 'b10a841b20d5384ef56adea5c81fb5b387464cd4daf47a0a19d2e225b48b3592'
    process, base = start_server(clock)
    try:
        loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        game = '/api/2/games/' + loaded['id']
        state = request(base, game + '/move', {'action': 10})['state']
        assert (state['level'], state['x'], state['y'], state['clock']) == (3, 32, 1, 399068)
        # CASTLE2 action 5 from the resulting landing.
        frames = [
            ('dd2433ab', '74a0abd0a830ae88d802a46a3cc3c36b6c069265fae032a131026b4b71e56dff'),
            ('d8b6d056', '95f93f78cba1f802d16b1161315f72068432374ecc3c12d06ad354cb3bf334a7'),
            ('afad0279', 'c1cafc79699922e7b86785523b9d74b247466dad77cd6a07ba713fb1aacd871c'),
            ('afad0279', 'b3f024ce1bc005c0738830e15912cb9d16ac71d1a3341a79e5fda0bcea06ad1d'),
        ]
        for step, ((rng, digest), message) in enumerate(zip(frames, (
                'The White Wolf bites you!', 'A cloud of gas surrounds you!', None, None), strict=True), 1):
            request(base, game + '/scene')
            result = request(base, game + '/move', {'action': 5})
            assert result['message'] == message
            state = result['state']
            assert (state['x'], state['y'], state['mana']) == (32, 1+step, 21)
            tick = 399068 + 26*step
            assert_matches_native(base, game, state, dict(clock=tick, health=32, rng=rng, map=digest), tick, health=32)
    finally:
        stop_server(process)


def check_town_mana():
    # Diagnostic ending from the earned Level 20 checkpoint, outside acceptance.
    ending = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('diagnostic-ending-61ff2e9e.sav.gz').read_bytes())
    assert hashlib.sha256(ending).hexdigest() == '9165fd42b43af1413b55c461b8161214e67b4a3414f6c0825ca2af95e190f451'
    process, base = start_server()
    try:
        imported = request(base, '/api/2/games/import', ending, 'application/octet-stream')
        game = '/api/2/games/' + imported['id']
        state = imported['state']
        assert (state['story']['page'], state['health'], state['mana'], state['experience']) == (1, 4, 0, 538)
        assert base64.b64decode(state['attributes']) == bytes([60, 60, 60, 50] * 2)
        request(base, game + '/story/advance', {})
        check_mana_rest(base, game, state, 0, 660, '000b0000000000')
        connector = request(base, '/api/2/games/import', ending, 'application/octet-stream')
        game = '/api/2/games/' + connector['id']
        request(base, game + '/story/advance', {})
        for action in [1]*7 + [8, 7, 7] + [8]*5 + [1]*10:
            state = request(base, game + '/move', {'action': action})['state']
        assert (state['level'], state['clock'], state['health']) == (1, 650, 5)
        check_mana_rest(base, game, state, 650, 659, '000b0000010000')
    finally:
        stop_server(process)


def check_mana_rest(base, game, state, start, days, calendar):
    # CASTLE2 4:04a4 action 80 restores two mana per year on both empty maps.
    for i in range(1, days + 1):
        rest = request(base, game + '/move', {'action': 80})
        after = rest['state']
        clock = start + 600*i
        assert rest['restPending'] == (i < days)
        assert (after['clock'], after['health'], after['mana']) == (
            clock, min(36, state['health'] + i), min(21, 2*(clock//36000)))
    assert after['attributes'] == state['attributes']
    saved = request(base, game + '/save', binary_response=True)
    offset = int.from_bytes(saved[12:14], 'little')
    assert saved[offset+4:offset+11].hex() == calendar
    process, other = start_server()
    try:
        loaded = request(other, '/api/2/games/load', saved, 'application/octet-stream')
        assert loaded['state'] == after
    finally:
        stop_server(process)


def check():
    check_town_mana()
    check_import_landing()
    check_import_bat()
    check_import_twenty_five()
    check_import_twenty_six()
    check_import_fiend()
    imported = fixture('part-one-native-page15-import')
    shade = fixture('level-two-story-event')
    process, base = start_server()
    try:
        session = request(base, '/api/2/games/import', NATIVE_PAGE15_SAVE.read_bytes(), 'application/octet-stream')
        game = '/api/2/games/' + session['id']

        def walk(actions):
            for action in actions:
                state = request(base, game + '/move', {'action': action})['state']
                assert not state['deathReason']
            return state

        assert session['state']['story']['page'] == 1
        request(base, game + '/story/advance', {})
        visit = walk([1, *imported['mode1Connector']['approachActions'], 1,
                      *imported['mode1LevelTwoConnector']['routeActions'], 1, *shade['routeActions'], 7])
        assert visit['story']['page'] == 3
        request(base, game + '/story/advance', {})
        entry = walk([*([3] * 9), *([5] * 10), 7, 7, 7, 1, 10])
        assert (entry['level'], entry['clock']) == (3, 2950)
        floor = walk([5, 5, 5, 5, 6, 7, 10])
        assert (floor['level'], floor['x'], floor['y'], floor['clock']) == (4, 36, 42, 3125)
        saved = request(base, game + '/save', binary_response=True)
        native = check_native_floor(saved, "--check-import-four")
        second, other = start_server()
        try:
            restored = request(other, '/api/2/games/load', saved, 'application/octet-stream')
            loaded = '/api/2/games/' + restored['id']
            compare(base, game, other, loaded)
            # Separate branch so the northwest movement below still starts on arrival.
            branch = request(other, '/api/2/games/load', saved, 'application/octet-stream')
            path = '/api/2/games/' + branch['id']
            attack = request(other, path + '/move', {'action': 9})
            assert attack['message'] == 'You missed the Bandit!'
            state = attack['state']
            assert (state['level'], state['x'], state['y']) == (4, 36, 42)
            assert state['clock'] == native['clock'] == 3175
            assert state['health'] == native['health'] == 7
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == native['map']
            after = request(other, path + '/save', binary_response=True)
            offset = int.from_bytes(after[12:14], 'little')
            assert after[offset+60:offset+64].hex() == native['rng']
            check_bandit_descent(other, path)
            for host, path in ((base, game), (other, loaded)):
                assert request(host, path + '/move', {'action': 8})['moved']
            moved = compare(base, game, other, loaded)
            assert (moved['level'], moved['x'], moved['y'], moved['clock']) == (4, 35, 41, 3150)
            again = request(other, loaded + '/save', binary_response=True)
            reload_id = request(base, '/api/2/games/load', again, 'application/octet-stream')['id']
            compare(base, game, base, '/api/2/games/' + reload_id)
        finally:
            stop_server(second)
    finally:
        stop_server(process)
    print('PASS prepared Episode II import through Level 14, cached stair round trip and separate legacy restart segments through Level 27')


if __name__ == '__main__':
    check()

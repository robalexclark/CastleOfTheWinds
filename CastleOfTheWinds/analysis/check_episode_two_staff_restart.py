"""Replay the fresh Shade route over public HTTP with independent cold loads."""
import base64
import gzip
import hashlib
import json
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

from check_public_save_restart import ROOT, request, start_server, stop_server


def fixture(name):
    with gzip.open(ROOT / f'evidence/ghidra/episode-2-{name}-oracle.json.gz') as stream:
        return json.load(stream)


def check_wraith_search(base, path):
    # Four original CASTLE2 searches from the lit stair, including the fatal bite.
    bite = 'The Wild Dog bites you!'
    claws = 'The Wild Dog attacks you 2 times and claws you 1 time!'
    turns = [(10, 45, None, 'bb2de55c'), (5, 43, bite, '39cb0fbc'),
             (3, 43, claws, 'be048903'), (-1, 41, bite, None)]
    for turn, (hp, intelligence, dog, rng) in enumerate(turns):
        result = request(base, path + '/move', {'action': 42})
        state = result['state']
        effect = 'You feel stupider!' if turn % 2 else 'You lose  Mana'
        messages = ['The Pale Wraith touches you!', effect, 'You resist the attack!']
        if dog:
            messages.append(dog)
        assert result['message'].splitlines() == messages + ['You are interrupted!']
        assert (state['clock'], state['health'], state['mana']) == (4801 + 50 * turn, hp, 4)
        assert base64.b64decode(state['attributes']) == bytes([45] * 5 + [intelligence, 45, 45])
        assert state['deathReason'] == ('Killed by a Wild Dog' if hp < 1 else None)
        draws = request(base, path + '/scene')['operations']
        x = 864 if turn < 2 else 832
        assert [(op['resourceId'], op['x'], op['y'], op['patternOriginY']) for op in draws[-3:]] == [
            (0x9200, x, 32, 6), (318, x, 32, 0), (323, 768, 32, 0)]
        if rng:
            saved = request(base, path + '/save', binary_response=True)
            offset = int.from_bytes(saved[12:14], 'little')
            assert saved[offset + 52:offset + 64] == b'C2O1C2R1' + bytes.fromhex(rng)
            if turn == 2:
                with tempfile.TemporaryDirectory() as directory:
                    sample = Path(directory) / 'wraith.sav'
                    sample.write_bytes(saved)
                    native = subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                             '--check-wraith', str(sample)], check=True, stdout=subprocess.PIPE)
                    assert json.loads(native.stdout)['sha256'] == hashlib.sha256(saved).hexdigest()


def check_wraith_melee(base, saved, clock):
    # CASTLE2 movement dispatch from the lit stair and from the tile south of it.
    miss = 'You missed the Pale Wraith!'
    dodge = 'The Pale Wraith dodges your clumsy blow!'
    bite = 'The Wild Dog bites you!'
    east = [(miss, 10, 45, None, 'bb2de55c'), (dodge, 8, 43, bite, '64755d04'),
            (miss, 1, 43, 'The Wild Dog attacks you 2 times and claws you 2 times!', '2939d378'),
            ('The Pale Wraith ignores your feeble flailings.', -3, 40, bite, None)]
    northeast = [('The Pale Wraith ignores your puny attack.', 10, 45, None, 'b784ceda'),
                 (dodge, 9, 44, bite, '3c647222'),
                 (miss, 5, 44, 'The Wild Dog attacks you 2 times and claws you 1 time!', 'a12ec0cd'),
                 (miss, -1, 41, bite, None)]
    for action, turns in ((3, east), (2, northeast)):
        server = base
        path = '/api/2/games/' + request(base, '/api/2/games/load', saved, 'application/octet-stream')['id']
        if action == 2:
            assert request(server, path + '/move', {'action': 5})['state']['clock'] == 4776
        process = None
        try:
            for turn, (attack, hp, intelligence, dog, rng) in enumerate(turns):
                result = request(server, path + '/move', {'action': action})
                state = result['state']
                messages = [attack, 'The Pale Wraith touches you!',
                            'You feel stupider!' if turn % 2 else 'You lose  Mana', 'You resist the attack!']
                if dog:
                    messages.append(dog)
                if action == 2 and hp < 1:
                    messages.append('The Bandit fires an arrow at you and hits!')
                assert result['message'].splitlines() == messages
                assert (state['x'], state['y']) == (24, 1 if action == 3 else 2)
                assert state['clock'] == (4801 if action == 3 else 4826) + 50 * turn
                assert (state['health'], state['mana']) == (hp, 4 if turn < 2 else 2)
                assert base64.b64decode(state['attributes'])[5] == intelligence
                killer = 'Wild Dog' if action == 3 else 'Bandit'
                assert state['deathReason'] == ('Killed by a ' + killer if hp < 1 else None)
                scene = request(server, path + '/scene')['operations']
                if rng:
                    snapshot = request(server, path + '/save', binary_response=True)
                    offset = int.from_bytes(snapshot[12:14], 'little')
                    assert snapshot[offset + 60:offset + 64] == bytes.fromhex(rng)
                if turn == 1:
                    process, server = start_server(clock)
                    game = request(server, '/api/2/games/load', snapshot, 'application/octet-stream')
                    path = '/api/2/games/' + game['id']
                    assert request(server, path + '/scene')['operations'] == scene
        finally:
            if process is not None:
                stop_server(process)

    # Separate synthetic hit case. CASTLE2 and C# both receive +100 to hit at DS:4e16.
    sample = bytearray(saved)
    struct.pack_into('<H', sample, 128 + 0x4e16 - 0x4dee, 100)
    game = request(base, '/api/2/games/load', sample, 'application/octet-stream')
    path = '/api/2/games/' + game['id']
    hit = request(base, path + '/move', {'action': 3})
    assert hit['message'].splitlines() == [
        'You smite the Pale Wraith, driving it back a step.', 'The Pale Wraith touches you!',
        'You lose  Mana', 'You resist the attack!']
    after = request(base, path + '/save', binary_response=True)
    offset = int.from_bytes(after[12:14], 'little')
    assert after[offset + 60:offset + 64] == bytes.fromhex('b784ceda')
    assert saved.count(bytes.fromhex('09502d002d003232')) == 1
    assert after.count(bytes.fromhex('09502c002d003232')) == 1  # 44 of 45 HP


def check_ascent(base, path, layout, clock):
    def level_three_cache(save):
        table = struct.unpack_from('<I', save, 28)[0]
        offsets = struct.unpack_from('<29I', save, table)
        assert offsets[2] < offsets[3] < offsets[28]
        return save[offsets[3]:offsets[28]]

    climb = request(base, path + '/move', {'action': 9})
    state = climb['state']
    assert climb['message'] is None
    assert (state['level'], state['x'], state['y'], state['clock']) == (2, 9, 14, 4776)
    draws = request(base, path + '/scene')['operations']
    save = request(base, path + '/save', binary_response=True)
    cache = level_three_cache(save)
    if layout == 'lit':
        assert [(op['resourceId'], op['mirrored']) for op in draws[-3:]] == [(35, False), (372, True), (323, False)]
        assert b'C2R1' + bytes.fromhex('b784ceda') in save
        with tempfile.TemporaryDirectory() as directory:
            sample = Path(directory) / 'ascent.sav'
            sample.write_bytes(save)
            native = subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                     '--check-ascent', str(sample)], check=True, stdout=subprocess.PIPE)
            assert json.loads(native.stdout)['sha256'] == hashlib.sha256(save).hexdigest()

    process, cold = start_server(clock)
    try:
        loaded = request(cold, '/api/2/games/load', save, 'application/octet-stream')
        resumed = '/api/2/games/' + loaded['id']
        assert request(cold, resumed + '/scene')['operations'] == draws
        for server, game in ((base, path), (cold, resumed)):
            assert request(server, game + '/move', {'action': 10})['message'] == 'No stairs down here'
            step = request(server, game + '/move', {'action': 5})
            s = step['state']
            assert (s['x'], s['y'], s['clock'], step['message']) == (9, 15, 4801, None)
            assert level_three_cache(request(server, game + '/save', binary_response=True)) == cache
        assert request(base, path + '/scene')['operations'] == request(cold, resumed + '/scene')['operations']
    finally:
        stop_server(process)


def check_fresh_four(base, saved, clock):
    def comparable(state):
        # Actor and item heap handles are allocated anew by the loader.
        def object_key(obj):
            raw = base64.b64decode(obj['state'])
            return obj['index'], any(raw[:2]), any(raw[2:4]), raw[4:]
        return dict(state, objects=list(map(object_key, state['objects'])))

    def load(server, stream):
        game = request(server, '/api/2/games/load', stream, 'application/octet-stream')
        return '/api/2/games/' + game['id'], game['state']

    path, _ = load(base, saved)
    for action in [6] * 3 + [7] * 6 + [10]:
        arrival = request(base, path + '/move', {'action': action})['state']
    assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (4, 26, 24, 5001)
    # CASTLE2 with only the impossible extra room exits skipped on floors three and four.
    assert hashlib.sha256(base64.b64decode(arrival['map'])).hexdigest() == (
        '8d29207380e0944535eff884aee07c04092c514f153d488ad1a21daeeaffa5d7')
    draws = request(base, path + '/scene')['operations']
    fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'patternOriginX', 'patternOriginY', 'mirrored')
    encoded = json.dumps([[op[k] for k in fields] for op in draws], separators=(',', ':')).encode()
    assert len(draws) == 994
    assert hashlib.sha256(encoded).hexdigest() == 'da9913221c0d2d6079e7be0d35a038a7f0f4b06729ffe35563557bd690f5ed90'
    floor = request(base, path + '/save', binary_response=True)

    def check_native(stream, case):
        with tempfile.TemporaryDirectory() as directory:
            file = Path(directory) / 'four.sav'
            file.write_bytes(stream)
            native = subprocess.check_output([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                              case, str(file)])
            assert json.loads(native)['sha256'] == hashlib.sha256(stream).hexdigest()

    check_native(floor, '--check-fresh-four')

    process, server = start_server(clock)
    try:
        # A fresh ascent regenerates the smaller third floor over the wider fourth floor.
        climbed, _ = load(server, floor)
        result = request(server, climbed + '/move', {'action': 9})
        assert result['message'] == 'The Giant Rat bites you!'
        returned = result['state']
        assert (returned['level'], returned['x'], returned['y'], returned['clock'],
                returned['health'], returned['mana']) == (3, 38, 2, 5026, 9, 5)
        assert hashlib.sha256(base64.b64decode(returned['map'])).hexdigest() == (
            '0c89781e92f1569ecac907002ce04529d95b1c0e8d5df609c78b908e589f3f81')
        assert [item['name'] for item in returned['ground']] == ['Mace']
        frame = request(server, climbed + '/scene')['operations']
        encoded = json.dumps([[op[k] for k in fields] for op in frame], separators=(',', ':')).encode()
        assert len(frame) == 937
        assert hashlib.sha256(encoded).hexdigest() == '9f102d8d3e590d6e49988e0329a95470e4515031c3bde262f19f7d5572a80007'
        upstairs = request(server, climbed + '/save', binary_response=True)
        check_native(upstairs, '--check-four-return')
        restored, other = load(base, upstairs)
        assert request(base, restored + '/scene')['operations'] == frame
        # The Mace also receives a new heap handle.
        def without_ground_handles(state):
            return dict(comparable(state), ground=[dict(item, handle=None) for item in state['ground']])
        assert without_ground_handles(other) == without_ground_handles(returned)

        for action, message, x, tick, digest in (
            (3, 'You are barely missed by falling rocks!', 27, 5026,
             '7b92c8a93e7c39ad72b2688c75e64375f1b195dd99a589b5ed1499c1fe9b5128'),
            (42, 'You find a trap!', 26, 5601,
             'd1e15b217f54205dab3cb6ff439c8526fda540c52056808a382915627bd0b76f'),
        ):
            restarted, state = load(server, floor)
            assert comparable(state) == comparable(arrival)
            assert request(server, restarted + '/scene')['operations'] == draws
            result = request(server, restarted + '/move', {'action': action})
            assert result['message'] == message
            state = result['state']
            assert (state['x'], state['y'], state['clock'], state['health']) == (x, 24, tick, 10)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
            if action == 3:
                assert comparable(request(base, path + '/move', {'action': action})['state']) == comparable(state)
            after = request(server, restarted + '/save', binary_response=True)
            restored, other = load(base, after)
            assert comparable(other) == comparable(state)
            assert request(base, restored + '/scene')['operations'] == request(server, restarted + '/scene')['operations']
    finally:
        stop_server(process)


def check_fixed_area_search(layout="staff"):
    town = fixture('level-transition')
    clock = {"staff": "2026-10-25T10:20:30.400Z", "lit": "1993-08-07T14:22:09+00:00",
             "background": "1993-08-07T14:22:33+00:00", "blocked": "1993-08-07T14:22:00+00:00"}[layout]
    process, base = start_server(clock)
    try:
        game = request(base, '/api/2/games', {'attributes': [45] * 4})
        path = '/api/2/games/' + game['id']
        for level, start in ((0, 1), (1, 1226)):
            for action, text in ((9, 'No stairs up here'), (10, 'No stairs down here'), (42, None)):
                result = request(base, path + '/move', {'action': action})
                state = result['state']
                assert result['message'] == text and state['level'] == level
                assert state['clock'] == start + (600 if action == 42 else 0)
            draws = request(base, path + '/scene')['operations']
            saved = request(base, path + '/save', binary_response=True)
            stop_server(process)
            process = None
            process, base = start_server(clock)
            game = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            path = '/api/2/games/' + game['id']
            for key in ('level', 'clock', 'x', 'y', 'health', 'mana', 'map'):
                assert game['state'][key] == state[key], key
            assert request(base, path + '/scene')['operations'] == draws
            directions = [step['action'] for step in town['approachActions']] + [town['connectorAction']]
            corridor = [8] * 15 + [7] + [8] * 23 + [fixture("level1-stair-route")["stairEntry"]["action"]]
            for action in directions if level == 0 else corridor:
                assert request(base, path + '/move', {'action': action})['moved']
        shade = fixture('level-two-story-event')

        def move(action):
            return request(base, path + '/move', {'action': action})['state']

        assert move(42)['clock'] == 3426
        for action in shade['routeActions']:
            move(action)
        assert move(7)['story']['page'] == 3
        assert request(base, path + '/story/advance', {})['story'] is None
        for action in shade['descent']['routeActions']:
            move(action)
        arrival = move(shade['descent']['action'])
        if layout != "staff":
            if layout == "background":
                # Original with the selected background cell cleared and the impossible extra exit skipped.
                position, count = (37, 18), 909
                digest = "6a13289099e3a763e0521bbb132a40e2b6539f9e751e701242f5fe7d061aa4c3"
                assert hashlib.sha256(base64.b64decode(arrival['map'])).hexdigest() == (
                    "b83ac67f3407dc23e84f89e71dcb322804c6381edb5d52e8716eea84acda3aab")
            elif layout == "blocked":
                # Original dispatcher with only the impossible second connection bypassed.
                position, count = (34, 21), 892
                digest = "240a65ad9dd4d5bf072473b9a49408c724fb8a38d1a6094daa06f81ed6634449"
            else:
                position, count = (24, 1), 902
                digest = "0e3edcd3be8a13326b16ca0e87ddd7d2f763f74a242a79185119e42d03392317"
            assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (3, *position, 4751)
            # CASTLE2 1088:03e0 with the final mirrored bitmap composite expressed as fill + icon.
            draws = request(base, path + '/scene')['operations']
            fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'patternOriginX', 'patternOriginY', 'mirrored')
            encoded = json.dumps([[op[k] for k in fields] for op in draws], separators=(',', ':')).encode()
            assert len(draws) == count
            assert hashlib.sha256(encoded).hexdigest() == digest
            saved = request(base, path + '/save', binary_response=True)
            stop_server(process)
            process = None
            process, base = start_server(clock)
            loaded = request(base, '/api/2/games/load', saved, 'application/octet-stream')
            path = '/api/2/games/' + loaded['id']
            assert request(base, path + '/scene')['operations'] == draws
            before = request(base, path + '/save', binary_response=True)
            wrong = request(base, path + '/move', {'action': 10})
            assert wrong['message'] == 'No stairs down here'
            assert wrong['state'] == loaded['state']
            assert request(base, path + '/save', binary_response=True) == before
            if layout == 'lit':
                check_wraith_search(base, path)
                check_wraith_melee(base, saved, clock)
                game = request(base, '/api/2/games/load', saved, 'application/octet-stream')
                path = '/api/2/games/' + game['id']
            elif layout == 'blocked':
                check_fresh_four(base, saved, clock)
            check_ascent(base, path, layout, clock)
            return
        assert (arrival['level'], arrival['x'], arrival['y'], arrival['clock']) == (3, 28, 23, 4751)
        for turn in [shade['levelThreeMove'], shade['levelThreeFollowup'], *shade['levelThreeContinuedMoves']]:
            move(turn['action'])
        pickup = request(base, path + '/items/get', {})
        assert pickup['messages'] == ['Staff'] and pickup['state']['clock'] == 4826
        with tempfile.TemporaryDirectory() as directory:
            staff = Path(directory) / 'staff.sav'
            staff.write_bytes(request(base, path + '/save', binary_response=True))
            native = subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                     '--check-fresh-staff', str(staff)], check=True, stdout=subprocess.PIPE)
            assert json.loads(native.stdout)['staffClock'] == 4826
    finally:
        if process is not None:
            stop_server(process)


def check_route(steps, restart_level_two=False, restart_stair=False):
    shade = fixture('level-two-story-event')
    stairs = fixture('level1-stair-route')
    corridor = stairs["actions"] if steps == 77 else [8] * 15 + [1, 5] * ((steps - 39) // 2) + [7] + [8] * 23
    delta = (len(stairs['actions']) - len(corridor)) * 25
    town = fixture('level-transition')
    clock = '2026-10-25T10:20:30.400Z'
    process, base = start_server(clock)
    try:
        game = request(base, '/api/2/games', {'attributes': [45] * 4})
        path = '/api/2/games/' + game['id']

        def move(action):
            return request(base, path + '/move', {'action': action})

        def restart():
            nonlocal process, base, path
            state = request(base, path)['state']
            draws = request(base, path + '/scene')['operations']
            save = request(base, path + '/save', binary_response=True)
            stop_server(process)
            process = None
            process, base = start_server(clock)
            loaded = request(base, '/api/2/games/load', save, 'application/octet-stream')
            path = '/api/2/games/' + loaded['id']
            for key in ('level', 'clock', 'x', 'y', 'health', 'mana', 'attributes', 'map'):
                assert loaded['state'][key] == state[key], key
            for key in ('bag', 'ground', 'equipment'):
                for snapshot in (state, loaded['state']):
                    for item in snapshot[key]:
                        item['handle'] = bool(item['handle'])
                assert state[key] == loaded['state'][key], key
            assert request(base, path + '/scene')['operations'] == draws
            return save

        for turn in town['approachActions']:
            assert move(turn['action'])['moved']
        assert move(town['connectorAction'])['moved']
        for action in corridor:
            assert move(action)['moved']
        assert move(stairs['stairEntry']['action'])['moved']
        if restart_level_two:
            restart()
        for action in shade['routeActions']:
            move(action)
        assert move(7)['state']['story']['page'] == 3
        assert request(base, path + '/story/advance', {})['story'] is None
        for action in shade['descent']['routeActions']:
            move(action)
        if restart_stair:
            draws = request(base, path + '/scene')['operations']
            # Native 1088:03e0 at the same 64 x 40 viewport as the fixed-area renderer.
            assert len(draws) == 344 and not any(d['mirrored'] for d in draws)
            fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'patternOriginX', 'patternOriginY')
            encoded = json.dumps([[d[k] for k in fields] for d in draws], separators=(',', ':')).encode()
            assert hashlib.sha256(encoded).hexdigest() == '4a0690f7258a8ab72e95aa19ef57d2c570a2e16c83422e1284cda1897c2bf5fa'
            restart()
        state = move(shade['descent']['action'])['state']
        assert (state['level'], state['x'], state['y'], state['clock']) == (3, 28, 23, 3901 - delta)
        arrival = restart()
        for turn in [shade['levelThreeMove'], shade['levelThreeFollowup'], *shade['levelThreeContinuedMoves']]:
            move(turn['action'])
        pickup = request(base, path + '/items/get', {})
        assert pickup['messages'] == ['Staff'] and pickup['state']['clock'] == 3976 - delta
        assert [item['name'] for item in pickup['state']['bag']] == ['Staff']
        staff = restart()
        with tempfile.TemporaryDirectory() as directory:
            saved = Path(directory) / 'staff.sav'
            saved.write_bytes(staff)
            native = subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                            '--check-fresh-staff', str(saved)], check=True, stdout=subprocess.PIPE)
            assert json.loads(native.stdout)["staffClock"] == pickup["state"]["clock"]
        for turn in shade['levelThreePostPickupMoves']:
            result = move(turn['action'])
            assert (result['message'] or '') == '\n'.join(text for _, text in turn['statusCalls'] if text)
            assert request(base, path + '/scene')['operations']
        assert result['state']['deathReason'] and result['state']['clock'] == 4076 - delta
        report = {'corridorSteps': len(corridor), 'arrivalBytes': len(arrival), 'staffBytes': len(staff),
                          'staffSha256': hashlib.sha256(staff).hexdigest(), 'freshProcessLoads': 2 + restart_level_two + restart_stair,
                          'deathReason': result['state']['deathReason']}
        print(json.dumps(report))
        return staff
    finally:
        if process is not None:
            stop_server(process)


if __name__ == '__main__':
    check_fixed_area_search()
    check_fixed_area_search("lit")
    check_fixed_area_search("blocked")
    check_fixed_area_search("background")
    for steps in (39, 59, 77):
        uninterrupted = check_route(steps)
        resumed = check_route(steps, restart_level_two=True)
        assert resumed == uninterrupted, f"Level 2 restart changed the {steps}-step Staff save"
        at_stair = check_route(steps, restart_stair=True)
        assert at_stair == uninterrupted, f"Stair restart changed the {steps}-step Staff save"

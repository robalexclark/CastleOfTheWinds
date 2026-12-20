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


def check_return_moves(base, server, upstairs, fields):
    # Independent CASTLE2 turns after the climb, including both fatal outcomes.
    arrow = 'The Bandit fires an arrow at you and hits!'
    bite = 'The Giant Rat bites you!'
    cases = [
        (3, 38, 2, 5076, -3, 'Large Snake',
         ['You hit the Large Snake!', arrow, bite, bite, 'The Large Snake bites you!', 'The Large Snake bites you!'],
         'b155c1beb0345f26edae897cb19c0ffea1d958872afe8ab3b0c6ca2a7cb6f354',
         '6a0d782a9e9f7280c4df6bc6a4b440040e13d547ed58c92344fd2bf8d1578c72'),
        (4, 39, 3, 5051, 5, None,
         ['You fell into a pit!', arrow, bite, 'The Eerie Ghost touches you!', 'You feel clumsier!',
          'You resist the attack!', bite],
         'f065d49963ac64eedef72f7d8380a9c82db9a9a8388289b7f893617e01598a54',
         'bff6d5ec3837783796daf75955ce82fee476fdb286b6aad5c1d1c94791963936'),
        (5, 38, 2, 5076, 4, None, ['You hit the Bandit!', arrow, bite, bite],
         '9e49cb2d086e094dc3fd5c9e748876aeffe3466dfa8e13d097aef94021fac0ae',
         'fe441ee9d7d63b3febd20cc9338c0be67ad5f291c820865077cc11526ed670d5'),
        (6, 38, 2, 5076, 0, 'White Wolf',
         ['You hit the White Wolf!', arrow, bite, bite, 'The White Wolf bites you!'],
         'a4a53213c2d55d857866af06a4f67d3129144959bf8a401d4380bda728152f7a',
         'a4e3c9451bbd95532dfc1e95fe3e7bc2794204380cc87702eed5bf3bf7d4ef70'),
        (7, 37, 2, 5051, 7, None, ['You are sprayed with acid!', arrow, bite],
         'f81b232702694cb53867b79856a4044851ccd40e8900e38cd0fbde260afcf135',
         '0dcfa5f744680ce08ae65d4ee61ed92b62616de8279ff3eaf5838831f0549cfc'),
    ]
    for action, x, y, clock, hp, killer, messages, map_hash, paint_hash in cases:
        game = request(base, '/api/2/games/load', upstairs, 'application/octet-stream')
        path = '/api/2/games/' + game['id']
        result = request(base, path + '/move', {'action': action})
        state = result['state']
        assert result['message'].splitlines() == messages
        assert (state['x'], state['y'], state['clock'], state['health'], state['mana']) == (x, y, clock, hp, 5)
        assert state['deathReason'] == ('Killed by a ' + killer if killer else None)
        assert base64.b64decode(state['attributes']) == bytes([45] * 7 + [43 if action == 4 else 45])
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == map_hash
        frame = request(base, path + '/scene')['operations']
        encoded = json.dumps([[op[k] for k in fields] for op in frame], separators=(',', ':')).encode()
        assert hashlib.sha256(encoded).hexdigest() == paint_hash
        if hp > 0:
            saved = request(base, path + '/save', binary_response=True)
            loaded = request(server, '/api/2/games/load', saved, 'application/octet-stream')
            for key in ('level', 'x', 'y', 'clock', 'health', 'mana', 'attributes', 'map'):
                assert loaded['state'][key] == state[key], (action, key)
            assert request(server, '/api/2/games/' + loaded['id'] + '/scene')['operations'] == frame
            # Compare turns taken after reloading the three surviving branches.
            hit = 'The Bandit hits you!'
            rat_hit = ['You hit the Giant Rat!', hit]
            followups = {
                4: [
                    (2, -2, 43, 5101, 'Bandit', ['You missed the Eerie Ghost!', hit], map_hash),
                    (3, 4, 43, 5076, None, [bite], 'b9af9a322f8365298d081fab5247534549de3fd6ea83f5a22baeb23e67b34bdb'),
                    (4, 4, 43, 5076, None, [bite], '3026bbe20476a06d858045ec40f8fe62627b12ff1bbf9a9e6956e455f4ceb7e0'),
                    (5, 0, 43, 5101, 'Bandit', rat_hit, map_hash),
                    (8, 0, 43, 5101, 'Bandit', rat_hit, map_hash),
                ],
                5: [(5, 1, 44, 5126, None,
                     ['You missed the Bandit!', 'The Bandit missed you!', bite, bite, 'The Eerie Ghost touches you!',
                      'You feel clumsier!', 'You resist the attack!'],
                     '33fdf55b04f5a92ded62dbb52f76f978f53be3c5c611fb2cb664413c7625dddf')],
                7: [(3, 0, 45, 5101, 'Giant Rat', ['You missed the Giant Rat!', hit, bite, bite],
                     '3ae7a7b46d8e0fae5694113508677ec1c4f9fe89372fc24184d30889889f8932')],
            }
            for move, health, dexterity, tick, cause, text, digest in followups[action]:
                branch = request(server, '/api/2/games/load', saved, 'application/octet-stream')
                turn = request(server, '/api/2/games/' + branch['id'] + '/move', {'action': move})
                after = turn['state']
                assert turn['message'].splitlines() == text
                assert (after['health'], after['clock']) == (health, tick)
                assert after['deathReason'] == ('Killed by a ' + cause if cause else None)
                assert base64.b64decode(after['attributes'])[-1] == dexterity
                assert hashlib.sha256(base64.b64decode(after['map'])).hexdigest() == digest
                if action == 4 and move in (3, 4):
                    branch_path = '/api/2/games/' + branch['id']
                    weakened = request(server, branch_path + '/save', binary_response=True)
                    check_ghost_strength(base, weakened, move)


def check_ghost_strength(base, saved, previous):
    # The Ghost's other touch reduces strength without resetting the earlier dexterity loss.
    bite = 'The Giant Rat bites you!'
    touch = ['The Giant Rat missed you!', 'The Eerie Ghost touches you!', 'You feel weaker!',
             'You resist the attack!', bite]
    for action in ((1, 6) if previous == 3 else (1,)):
        branch = request(base, '/api/2/games/load', saved, 'application/octet-stream')
        path = '/api/2/games/' + branch['id']
        result = request(base, path + '/move', {'action': action})
        state = result['state']
        if previous == 3:
            target = 'Eerie Ghost' if action == 1 else 'Giant Rat'
            assert result['message'].splitlines() == [f'You missed the {target}!', bite, *touch, bite]
            assert (state['health'], state['clock'], state['deathReason']) == (0, 5126, 'Killed by a Giant Rat')
            digest = '4aee0726e43f1b3f56af4a82db6473d00a307a0e3073bdcc8bff76fd4042c61e'
        else:
            assert result['message'].splitlines() == touch
            assert (state['health'], state['clock'], state['deathReason']) == (2, 5101, None)
            digest = '9b78c6813e854e0eed11bba8b91decd2c9f9c194ecde8a6f0d45d5a7f34bc8f1'
        assert base64.b64decode(state['attributes'])[4:] == bytes([44 if previous == 3 else 43, 45, 45, 43])
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        assert request(base, path + '/scene')['operations']


def check_fresh_five(base, server, floor, fields):
    def verify(path, state, expected, map_hash, frame_hash):
        assert tuple(state[k] for k in ('level', 'x', 'y', 'clock', 'health', 'mana')) == (*expected, 10, 5)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == map_hash
        frame = request(server, path + '/scene')['operations']
        encoded = json.dumps([[op[k] for k in fields] for op in frame], separators=(',', ':')).encode()
        assert hashlib.sha256(encoded).hexdigest() == frame_hash
        saved = request(server, path + '/save', binary_response=True)
        restored, other = load_floor(base, saved)
        assert comparable_floor(other) == comparable_floor(state)
        assert request(base, restored + '/scene')['operations'] == frame
        return saved

    path, _ = load_floor(server, floor)
    for action in [2] + [3] * 10:
        stair = request(server, path + '/move', {'action': action})['state']
    assert hashlib.sha256(base64.b64decode(stair['map'])).hexdigest() == (
        '176dc15b2dec1cd15e1eb816e02f1c6e6f84801a3c980a1257719cf134b5ba36')
    arrival = request(server, path + '/move', {'action': 10})['state']
    # CASTLE2 with only the nonterminating room connections bypassed.
    five = verify(path, arrival, (5, 25, 23, 5301),
                  'b3f74a6c1deca350564310318cda45abd37421fa6034d109b8d8d765b9ec6a23',
                  '25ff09b86f967b4874c62444469b29958f45fe2bc793905caa2b4b3833d508ae')
    check_native_floor(five, '--check-five')
    for action, expected, map_hash, frame_hash in (
        (3, (5, 26, 23, 5326), '9ae42cd0e24c15a40aeb9348be4e81d50bcef01dca5145ae12d427ee57a661c9',
         '3b7a9fa7b6a96c1f7652273c961cb5d8ac477d7d1b107d2bce2efe2dad240310'),
        (42, (5, 25, 23, 5901), '7fab495fe922c9cb91578035a2bb037ca3a89b32a96cf18044a53913592d8074',
         'd8ddc781c62db4b08525ec2d6646b54bbf0db9f564a5382a652f321f3fc25b8a'),
        # CASTLE2 active-play reload at 14:22:00 caches Level 5 before generating Level 4.
        (9, (4, 27, 16, 5326), 'b7f3da1bd7d7a08d15a523b7345cff222cd42dd11642094d5168dc173a77436d',
         '948eae63e915ab96bf52622ccb1c9fe054f290dc8d91573064c3a004d2d9cf50'),
    ):
        restarted, _ = load_floor(server, five)
        result = request(server, restarted + '/move', {'action': action})
        assert result['message'] is None
        saved = verify(restarted, result['state'], expected, map_hash, frame_hash)
        if action == 42:
            check_native_floor(saved, '--check-five-search')
        elif action == 9:
            offset = struct.unpack_from('<H', saved, 12)[0]
            assert saved[offset + 60:offset + 64].hex() == '683fb20b'
    check_five_combat(base, server, five)
    check_fresh_six(base, server, five, fields)


def check_fresh_six(base, server, five, fields):
    def check(state, expected, digest, cause=None):
        assert tuple(state[k] for k in ('level', 'x', 'y', 'clock', 'health')) == expected
        assert state['deathReason'] == cause
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest

    def check_descent(path, result, clock, hp):
        # CASTLE2 Down from each Level 5 stair save at 1993-08-07 14:22:00 UTC.
        assert result['message'] is None
        state = result['state']
        check(state, (6, 22, 38, clock, hp), 'f16af26b9305820fbbf414d3ad35c0afb8179881afb84d13ac1ee2a09499ed0d')
        stream = request(server, path + '/save', binary_response=True)
        offset = int.from_bytes(stream[12:14], 'little') + 60
        assert stream[offset:offset+4].hex() == '155a3d1d'
        again, other = load_floor(base, stream)
        assert comparable_floor(other) == comparable_floor(state)
        assert request(base, again + '/scene')['operations'] == request(server, path + '/scene')['operations']

    def legacy(clock):
        # The pre-cache builds combined two floors. Retain their save and combat coverage.
        return gzip.decompress(Path(__file__).with_name('fixtures').joinpath(f'staff-legacy6-{clock}.sav.gz').read_bytes())

    # Two extra steps change the spider's attack schedule before the stairs.
    route = [int(c) for c in '22222344444444434444444444444556666466777777777777777666666666667811111111111']
    # Delaying the descent by three round trips leaves the staircase unoccupied.
    clear, _ = load_floor(server, five)
    for action in route[:30] + [5, 1] + route[30:] + [5, 1] * 3 + [10]:
        result = request(server, clear + '/move', {'action': action})
    check_descent(clear, result, 7451, 10)
    saved = legacy(7451)
    _, landing = load_floor(server, saved)
    check(landing, (6, 31, 52, 7451, 10), 'a9bf5c7ca2e95e49f6f0cdbe5d03d5e42d0afb42b03508f6c4b2757455d50922')
    # These clocks reached a nonterminating occupied edge in the original algorithm.
    # The hashes pin the port's intentional fallback, not native output.
    for second, x, y, hp, digest in (
        (3, 14, 54, 10, 'b6835924a426a9a60ec7c8faebe5d2b13975d3acc75425b43d1af08c56f29cfe'),
        (4, 59, 1, 10, 'e63ed838058b82ad4315ef561b38dc5f4df89dec83635299f341b33959a7d50e'),
        (5, 46, 34, 10, 'd4ee7417a15743f05fae458cae109ce842a2b694c4623d0bb3efd1897f5a135c'),
        (7, 40, 58, 4, 'f31724fe8d163b6552488130002b83d0eb00dbff9470a064c483726612094d97'),
        (10, 25, 20, 3, '7303a8548f0c4e25ca001d82a814ed0723bbdf9494533485640956db5da45370'),
        (15, 35, 11, 10, 'f7f1687052ad52529fa6df34d2518c537cef4a958d2be778e3d4637e9e9a77ac'),
        (23, 27, 56, 10, '1ec26e9fb67c57e4547a92021fbb6d124413a977c075111a7b40b7e001a6f4ef'),
        (35, 29, 12, 10, '5c4cb518f2d99b8bb5160bacd12e32323cc0ad06fcc1fba28a01227a46613d3a'),
        (42, 1, 57, 10, 'e335bee3b20a4491b9641f447198cd5126e06e3d76223270e8394d4ba2fe2298'),
        (43, 45, 33, 10, '7f55c4fe14023517fd14e679ad15fc9da88ef4abeacff3c6d8af57d749320d2f'),
        (52, 49, 62, 10, '3e4567007457f6027c92021650222926debd284fddea5fc4286e80f9c178445b'),
        (59, 50, 53, 10, '1b588de697da5873de84ace766af7975c5496b29fe2554ee2291fe04ffa111af'),
    ):
        process, host = start_server(f'1993-08-07T14:22:{second:02}+00:00')
        try:
            path, _ = load_floor(host, saved)
            arrival = request(host, path + '/move', {'action': 9})['state']
            check(arrival, (5, x, y, 7476, hp), digest)
            frame = request(host, path + '/scene')['operations']
            stream = request(host, path + '/save', binary_response=True)
            again, other = load_floor(base, stream)
            assert comparable_floor(other) == comparable_floor(arrival)
            assert request(base, again + '/scene')['operations'] == frame
        finally:
            stop_server(process)

    # The original can leave two creatures on one stair with only one map link.
    # Keep both creatures mapped, along with any items already on the stairs.
    for second, x, y, hp, item, digest in (
        (1, 38, 2, 6, 'Mace', '74683158f8f5c8a26204942316a7d8c1ae600b08c20d53f8293fc716e00e22d9'),
        (6, 12, 8, 8, 'Large Wooden Shield', '4acf241287a5d01cdb8869f111e7df3e9beb42cf4f46c0c632ef75dcc8e658c9'),
        (11, 38, 2, 10, 'Mace', '5bb270ec841cce8278e2ef3e7795cfbfeb44e17f7f53979e0c4b408b048985e4'),
        (29, 38, 2, 0, None, '6735973643234dfcbf8ecac5358d8fa2dab8719d326ef03ff36dcea4af426a9f'),
        (55, 12, 7, 10, 'Suit of Studded Leather Armor', 'fb74379658da45a0c66b545c5e9801d83459711c48fc17a7622235cd7fa1697b'),
        (57, 12, 7, 10, 'Suit of Studded Leather Armor', '34765d89b3aa743af36172d408bb0b281d07569411905e425f012a8752ed17d5'),
    ):
        process, host = start_server(f'1993-08-07T14:22:{second:02}+00:00')
        try:
            path, _ = load_floor(host, saved)
            result = request(host, path + '/move', {'action': 9})
            arrival = result['state']
            check(arrival, (5, x, y, 7476, hp), digest, 'Killed by a Large Snake' if not hp else None)
            frame = request(host, path + '/scene')['operations']
            if not hp:
                assert len(frame) == 1265
                assert result['message'] == 'The Gelatinous Glob hits you!\nThe Large Snake bites you!'
                continue
            assert [entry['name'] for entry in arrival['ground']] == [item]
            stream = request(host, path + '/save', binary_response=True)
            if second == 6:
                assert result['message'] == 'The Huge Lizard bites you!'
                check_native_floor(stream, '--check-six-shield')
            if second == 1:
                check_native_floor(stream, '--check-six-occupied')
            again, other = load_floor(base, stream)
            # The loader allocates a new item handle. Compare all other fields.
            def without_handles(state):
                return dict(comparable_floor(state), ground=[dict(entry, handle=None) for entry in state['ground']])
            assert without_handles(other) == without_handles(arrival)
            assert request(base, again + '/scene')['operations'] == frame
        finally:
            stop_server(process)

    upstairs, _ = load_floor(base, saved)
    result = request(base, upstairs + '/move', {'action': 9})
    assert result['message'] is None
    check(result['state'], (5, 50, 62, 7476, 10), 'c869aee92ddd21b22f885882f776fcf4bfea70bfb4f533047bbe031e0b33e32d')
    frame = request(base, upstairs + '/scene')['operations']
    returned = request(base, upstairs + '/save', binary_response=True)
    check_native_floor(returned, '--check-six-return')
    again, other = load_floor(server, returned)
    assert comparable_floor(other) == comparable_floor(result['state'])
    assert request(server, again + '/scene')['operations'] == frame

    # Heading northeast instead leads to a Wild Dog and Gruesome Troll.
    corridor, _ = load_floor(base, saved)
    for action in [2] * 3 + [3] * 15 + [2] + [1] * 3:
        approach = request(base, corridor + '/move', {'action': action})
    check(approach['state'], (6, 50, 45, 8001, 10), '7ace7a7c352bbb9b5808f16b637c5ed9d22bfedda0b5a906d29412acdbc5e2f5')
    attack = request(base, corridor + '/move', {'action': 1})
    assert attack['message'] == ('You hit the Gruesome Troll!\n'
                                 'The Wild Dog attacks you 2 times and claws you 2 times!\n'
                                 'The Gruesome Troll hits you!')
    check(attack['state'], (6, 50, 45, 8051, -3), 'b727d20e7dd0b47700ae12c190ddb2c2cfbc50240321417f6d2d4bcf39f6823e',
          'Killed by a Gruesome Troll')

    for detour in ([], [5, 1]):
        path, _ = load_floor(server, five)
        for turn, action in enumerate(route[:30] + detour + route[30:], 1):
            state = request(server, path + '/move', {'action': action})['state']
            if turn == 27:
                check(state, (5, 52, 38, 5976, 10), '062a07c6099e4e1cefa745eaf3594620320a7ba627d0f422caaef37afd871b8e')
            if turn == 28:
                assert state['clock'] == 6001
                assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
                    '821272ad74e6a2f0e191331da3e6aaaf37d61503543069a32748868934542637')
        if detour:
            check(state, (5, 21, 48, 7276, 10), 'bb564b1b41a529a257001071e3a9fdb7061c22ddba28956c8d525ef476006986')
        result = request(server, path + '/move', {'action': 10})
        check_descent(path, result, 7301 if detour else 7251, 10 if detour else 4)

    path, state = load_floor(server, legacy(7301))
    check(state, (6, 31, 52, 7301, 3), '89ef4d72b18f7f22271e82a5c66cf5a8eb41d5cb6d71df6dbf3ed4c3038db22d')
    assert state['mana'] == 5
    frame = request(server, path + '/scene')['operations']
    encoded = json.dumps([[op[k] for k in fields] for op in frame], separators=(',', ':')).encode()
    assert len(frame) == 1222
    assert hashlib.sha256(encoded).hexdigest() == 'a79807f9144e7d2adb18850a924dce4a8c44f3e27ee2932fa3aecbe3c764e7ee'
    six = request(server, path + '/save', binary_response=True)
    check_native_floor(six, '--check-six-entry')
    restored, other = load_floor(base, six)
    assert comparable_floor(other) == comparable_floor(state)
    assert request(base, restored + '/scene')['operations'] == frame
    step = request(base, restored + '/move', {'action': 6})
    assert step['message'] is None
    check(step['state'], (6, 30, 53, 7326, 3), 'b95aec0eafeeba010ddb25279524ed4bbfe83cd16190edb4ff0a038a0ac35604')
    # The spider catches up just before the Level 6 day-list callback.
    for action in [6] * 4 + [4] + [3] * 12:
        bite = request(base, restored + '/move', {'action': action})
    assert bite['message'] == 'The Giant Trapdoor Spider bites you!'
    check(bite['state'], (6, 39, 58, 7776, 1), '19d781da7705da9ba2efe42e4f8dbafdb91f3394ac9ecc08a1411fb7bf003669')
    before_day = request(base, restored + '/save', binary_response=True)
    check_native_floor(before_day, "--check-six-day")
    resumed, prior = load_floor(server, before_day)
    assert comparable_floor(prior) == comparable_floor(bite['state'])
    for host, game in ((base, restored), (server, resumed)):
        rollover = request(host, game + '/move', {'action': 3})
        assert rollover['message'] is None
        check(rollover['state'], (6, 40, 58, 7801, 2), 'e0e31697a0c9143ed18924113442b55b00303ce6fa75b784776d693cc1cfb46f')
        for _ in range(2):
            later = request(host, game + '/move', {'action': 3})
        check(later['state'], (6, 42, 58, 7851, 2), '2349dad60b1a09c70bc11b8c9ef99419e67cf36cf45c3a8755b1369e48df52b9')

    # Climbing into a spider occupying the stairs attacks it before changing floors.
    for action, target in ((2, 'Wild Dog'), (9, 'Giant Trapdoor Spider')):
        restored, _ = load_floor(base, six)
        attack = request(base, restored + '/move', {'action': action})
        assert attack['message'] == f'You hit the {target}!\nThe Giant Trapdoor Spider bites you!'
        check(attack['state'], (6, 31, 52, 7351, 0), 'e1b0db7258709af73978bbddcdc5d6427eba02d78436963cd1ef02d6c7b6989b',
              'Killed by a Giant Trapdoor Spider')
    restored, _ = load_floor(base, six)
    search = request(base, restored + '/move', {'action': 42})
    assert search['message'] == 'The Giant Trapdoor Spider bites you!\nYou are interrupted!'
    check(search['state'], (6, 31, 52, 7351, -5), '3992b4762c145435bd910a7295cab344a962dbd9a24b64de8e948eb3d78ed45c',
          'Killed by a Giant Trapdoor Spider')

    check_fresh_seven(base, server, five, route[:30] + [5, 1] + route[30:], check, check_descent, legacy(8551))


def check_fresh_seven(base, server, five, route, check, check_descent, legacy):
    # Delaying the descent changes the encounter order on the northeast route.
    path, _ = load_floor(server, five)
    for action in route + [5, 1] * 25 + [10]:
        result = request(server, path + '/move', {'action': action})
    check_descent(path, result, 8551, 10)
    path, state = load_floor(server, legacy)
    check(state, (6, 31, 52, 8551, 10), 'd6f601abe79ee79673db38ece8edaa807f7f0a1eabc023a2daf2147a96b7e7ab')
    messages = []
    for action in [2] * 3 + [3] * 15 + [2] + [1] * 5:
        step = request(server, path + '/move', {'action': action})
        if step['message']:
            messages.append(step['message'])
    assert messages == ['The Viper poisons you!', 'The Viper bites you!', 'The Gruesome Troll hits you!'], messages
    check(step['state'], (6, 50, 43, 9151, 4), 'f4cdb63f2e38795d35ed609e8d8527d596aeb99e8441303a606f6cc9c8b91f28')
    stairs = request(server, path + '/save', binary_response=True)
    resumed, _ = load_floor(base, stairs)
    for host, game in ((server, path), (base, resumed)):
        result = request(host, game + '/move', {'action': 10})
        assert result['message'] is None
        check(result['state'], (7, 49, 62, 9176, 4), '3cc393b1a33ea82c20bac26ffc5f621245415a12a3a8a31487855af8bcac63f9')
    frame = request(base, resumed + '/scene')['operations']
    seven = request(base, resumed + '/save', binary_response=True)
    check_native_floor(seven, '--check-seven-entry')
    for action, y, hp, message, digest in (
        (1, 61, 4, None, 'b66c5f90ad86583b2ca23ea20059af00ee8a136614fa417814f45d40ada446f0'),
        (9, 62, -5, 'The Gruesome Troll dodges your attack!\nThe Gruesome Troll attacks you 2 times and hits you 2 times!',
         '1a95f4e6d0f7ef3c8adc185aab853dc1e050696175df74fea27aec6293729b3f'),
        (42, 62, -1, 'The Gruesome Troll attacks you 2 times and hits you 1 time!\nYou are interrupted!',
         'cd513b9d76cb3523b39ed9bd4bd751e9fb91374abcb019a3536a8099a1408b73'),
    ):
        again, other = load_floor(server, seven)
        assert comparable_floor(other) == comparable_floor(result['state'])
        assert request(server, again + '/scene')['operations'] == frame
        outcome = request(server, again + '/move', {'action': action})
        assert outcome['message'] == message
        check(outcome['state'], (7, 49, y, 9201 if action == 1 else 9226, hp), digest,
              'Killed by a Gruesome Troll' if hp <= 0 else None)

    check_fresh_eight(base, server, seven, check)


def check_fresh_eight(base, server, seven, check):
    path, _ = load_floor(server, seven)
    stair = request(server, path + '/move', {'action': 3})
    check(stair['state'], (7, 50, 62, 9201, 4), '537406181072ece286c47c2671e79ddc670192b2e103b448a9785dbf33ac52d5')
    arrival = request(server, path + '/move', {'action': 10})
    assert arrival['message'] is None
    check(arrival['state'], (8, 35, 21, 9226, 4), '0b34c3451b09d40f209be826e04d6aac81d0aea3e78117cb1596b73d1054f82b')
    saved = request(server, path + '/save', binary_response=True)
    _, reopened = load_floor(base, saved)
    assert comparable_floor(reopened) == comparable_floor(arrival['state'])

    # Keep the old combat and poison sequence on the map where it was recorded.
    eight = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('staff-legacy8.sav.gz').read_bytes())
    path, legacy = load_floor(server, eight)
    check(legacy, (8, 50, 46, 9226, 4), 'b5b93ad20388b3b81f317a24051aaba3bc5d8bf720505a0e6e4914e04d8d6eb6')
    frame = request(server, path + '/scene')['operations']
    check_native_floor(eight, '--check-eight-entry')
    for action in (1, 2, 3, 4, 5, 9, 42):
        again, other = load_floor(base, eight)
        assert comparable_floor(other) == comparable_floor(legacy)
        assert request(base, again + '/scene')['operations'] == frame
        result = request(base, again + '/move', {'action': action})
        state = result['state']
        if action == 4:
            assert result['message'] is None
            check(state, (8, 51, 47, 9251, 4), '935c705e46930042f1f2d49b217a97e5769b9627dbdbdaf3329f123d980291d5')
            step = request(base, again + '/save', binary_response=True)
            resumed, restored = load_floor(server, step)
            assert comparable_floor(restored) == comparable_floor(state)
            for turn, move in enumerate([4, 5] + [7] * 16, 1):
                walk = request(server, resumed + '/move', {'action': move})
                assert walk['message'] == ('The Wild Dog bites you!' if turn == 3 else None)
                if turn == 14:
                    check(walk['state'], (8, 40, 49, 9601, 3),
                          '0779d7d77e20ce7af7f4fba94593269f167ee6d456ae1fe5d787e0f4cf12eb2d')
            check(walk['state'], (8, 36, 49, 9701, 3), 'c144660b04bd6072a916a029949229506486b7c3a785220e3f22b2ec55b47f57')
            after_day = request(server, resumed + '/save', binary_response=True)
            check_native_floor(after_day, '--check-eight-day')
            _, later = load_floor(base, after_day)
            assert comparable_floor(later) == comparable_floor(walk['state'])
        elif action == 3:
            assert result['message'] == 'The Gruesome Troll hits you!\nThe Wild Dog bites you!'
            check(state, (8, 51, 46, 9251, -5), '98dd82a72369ad3cbfab441e6f4c1b855657a22f89460c4821ec5cb387514653',
                  'Killed by a Wild Dog')
        elif action == 42:
            assert result['message'] == 'The Gruesome Troll hits you!\nYou are interrupted!'
            check(state, (8, 50, 46, 9276, -2), 'c6d76fc3d1bee39fe73f8a72be8a369399fe747c6520f6ce00e9ece4750deecc',
                  'Killed by a Gruesome Troll')
        else:
            target = 'Gruesome Troll' if action in (1, 9) else 'Wild Dog'
            assert result['message'] == f'You missed the {target}!\nThe Gruesome Troll hits you!'
            check(state, (8, 50, 46, 9276, -2), 'ac2bc4b877743df4a9575a5aa34f2cbc9d225d5a8f9c97297da145e3e987bc5b',
                  'Killed by a Gruesome Troll')

    check_fresh_nine(base, server, after_day, check)


def check_fresh_nine(base, server, eight, check):
    path, _ = load_floor(base, eight)
    for action in [7] * 2 + [6] * 11 + [4] + [3] * 14:
        step = request(base, path + '/move', {'action': action})
    check(step['state'], (8, 38, 61, 10401, 3), 'e3758969ea45413eb14ccd77ae35b8ba71a0e2c57387b891c9fc2a9f76bc1191')
    landing = request(base, path + '/move', {'action': 10})
    assert landing['message'] is None
    # CASTLE2 from the same Level 8 stairs, with the departing floor cached.
    check(landing['state'], (9, 14, 44, 10426, 3), 'db0d62fdd5771cb3a30bb3738265b9b2fd05a4555caa78f977ea7bd933d8d589')
    stream = request(base, path + '/save', binary_response=True)
    offset = int.from_bytes(stream[12:14], 'little') + 60
    assert stream[offset:offset+4].hex() == '087075a5'
    again, other = load_floor(server, stream)
    assert comparable_floor(other) == comparable_floor(landing['state'])
    assert request(server, again + '/scene')['operations'] == request(base, path + '/scene')['operations']

    # Preserve the earlier combined-floor route as a save compatibility check.
    legacy = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('staff-legacy9-10426.sav.gz').read_bytes())
    path, prior = load_floor(base, legacy)
    check(prior, (9, 51, 62, 10426, 3), '22781432b0ebde69d0df2f25376fa601bbb28171c22463919098ef7a0a1750f5')
    frame = request(base, path + '/scene')['operations']
    nine = request(base, path + '/save', binary_response=True)
    check_native_floor(nine, '--check-nine-entry')
    for action, expected, digest in (
        (1, (9, 51, 61, 10451, 3), 'fc889094b0542364c6260c86f71898eebd826de4d0f0c8ee8dcbf305f4536a1d'),
        (42, (9, 51, 62, 11026, 3), '6eff2553848ed03ad8dad67f6a2fc41572cb60a77761f48bc9dcf844e7a2ff47'),
        (9, (8, 39, 61, 10451, 3), '0717edf0dc9937e66b847cdc56e33d248090cbecd590049ca6a30132adfa8ce8'),
    ):
        again, other = load_floor(server, nine)
        assert comparable_floor(other) == comparable_floor(prior)
        assert request(server, again + '/scene')['operations'] == frame
        result = request(server, again + '/move', {'action': action})
        assert result['message'] is None
        check(result['state'], expected, digest)
    # A wandering actor probes beyond the map during the second Search.
    # After six poison ticks, normal regeneration can restore all ten HP.
    recovering, _ = load_floor(server, nine)
    for turn in range(1, 14):
        result = request(server, recovering + '/move', {'action': 42})
        assert result['message'] is None
        state = result['state']
        assert (state['clock'], state['health'], state['deathReason']) == (10426 + turn * 600, max(3, turn - 3), None)
        if turn == 2:
            check(state, (9, 51, 62, 11626, 3), '1ab7d1c872a6e8d42602da0ee1643662a5c7f663d8eaa0660aa6492865190872')
    check(state, (9, 51, 62, 18226, 10), '18b5b8f75fcd153a2a836472370b47754d3d28d9983a313432759a54bf1906c2')
    for action in (3, 10):
        result = request(server, recovering + '/move', {'action': action})
        assert result['message'] is None
    check(result['state'], (10, 51, 46, 18276, 10), '959ac5162c284d146f729f755417db022cfe8abbc2838deb8d80d06dd63dd51e')
    healed = request(server, recovering + '/save', binary_response=True)
    check_native_floor(healed, '--check-ten-healed')
    _, restored = load_floor(base, healed)
    assert comparable_floor(restored) == comparable_floor(result['state'])
    check_eleven_layouts(healed, base, check)
    path, _ = load_floor(base, healed)
    for direction in '2282118878888887818877778888888886':
        step = request(base, path + '/move', {'action': int(direction)})
    assert step['message'] == 'The Brown Bear bites you!'
    check(step['state'], (10, 26, 20, 19126, 2), 'f3e9a20f5cc20a3ad3dda8d8ae985eac1783062a2012fab5e0d30d82c7143950')
    landing = request(base, path + '/move', {'action': 10})
    assert landing['message'] is None
    check(landing['state'], (11, 12, 56, 19151, 2), '3301bfb3bb2da089e60bcef64a3a7ae34818e0c89a81b88f84210dc570406699')
    frame = request(base, path + '/scene')['operations']
    eleven = request(base, path + '/save', binary_response=True)
    check_native_floor(eleven, '--check-eleven-entry')
    resumed, restored = load_floor(server, eleven)
    assert comparable_floor(restored) == comparable_floor(landing['state'])
    assert request(server, resumed + '/scene')['operations'] == frame
    east = request(server, resumed + "/move", {"action": 3})
    assert east["message"] is None
    check(east["state"], (11, 13, 56, 19176, 2), "1f12bc86195a20d265237cb39b8d33573905095cfc8945291447d789774706e2")
    for _ in range(7):
        east = request(server, resumed + '/move', {'action': 3})
        assert east['message'] is None
    check(east['state'], (11, 20, 56, 19351, 2), '565b15e11cdb926aa52489a5a3bd8b7e92ca5850a9fdbac1e3f8918a23a977d0')
    dart = request(server, resumed + '/move', {'action': 4})
    assert dart['message'] == 'You are barely missed by a dart!'
    check(dart['state'], (11, 21, 57, 19376, 2), '445f3157cdbef0b7bab8a1bd36c8eb6345df929574f465403d9ac2d058da3973')
    request(server, resumed + '/move', {'action': 5})
    bite = request(server, resumed + '/move', {'action': 5})
    assert bite['message'] == 'The Huge Lizard bites you!'
    check(bite['state'], (11, 21, 59, 19426, -4), 'da9cd78a807e881d1d9e4ad91bd423c3fe5f439131163e6817b0ccb12c70f9d2',
          'Killed by a Huge Lizard')
    # The Hill Giant's remembered target survives the descent and reload.
    # Its first divergent move with stale coordinates was at tick 19426.
    pursuit, _ = load_floor(base, eleven)
    for turn, direction in enumerate('33333333463543222222', 1):
        step = request(base, pursuit + '/move', {'action': int(direction)})
        if turn == 11:
            assert hashlib.sha256(base64.b64decode(step['state']['map'])).hexdigest() == '138751480b5e6fd9728221d6148e0e7d10574f11823a766ed662f01713fa1efc'
    check(step['state'], (11, 29, 54, 19651, 2), '55f39d02c55bac23a306cb789d75c8f5221c3a7228f42764e036d547a58c7cc5')
    before_troll = request(base, pursuit + '/save', binary_response=True)
    miss = request(base, pursuit + '/move', {'action': 2})
    assert miss['message'] == 'You missed the Gruesome Troll!'
    check(miss['state'], (11, 29, 54, 19701, 2), 'b902a73e043fee6ba5415e867b6dc25b239bf4ff4f8a57134d02ecca012a94d7')
    hit = request(base, pursuit + '/move', {'action': 2})
    assert hit['message'] == ('You hit the Gruesome Troll in the arm!\n'
                              'The Gruesome Troll attacks you 2 times and hits you 1 time!')
    check(hit['state'], (11, 29, 54, 19751, -3), 'b957d582604d86caf9de418d6916bda6d5cf16474752f606c9be2ea941365155',
          'Killed by a Gruesome Troll')
    for retreat, expected, digest in (
        (2, (11, 28, 55, 19776, -1), '477e2e9cfff68d2b38515cb33db5425baa8821fed7532e06d8273ca52f26317e'),
        (3, (11, 27, 56, 19851, -3), '80cee5171f77e255f34753bb4a74bcc99a1ee8cc31788fb4e2e4adc53601bb95'),
    ):
        retry, _ = load_floor(server, before_troll)
        for direction in [6] * retreat + [2]:
            request(server, retry + '/move', {'action': direction})
        if retreat == 3:
            rollover = request(server, retry + '/move', {'action': 2})
            assert rollover['message'] == 'You missed the Gruesome Troll!'
            check(rollover['state'], (11, 27, 56, 19801, 2), '07c8d49699706be6bf99ffed6da7f08f28d797ec4d833c86101762291db10bbb')
        reply = request(server, retry + '/move', {'action': 2})
        assert reply['message'] == ('You missed the Gruesome Troll!\n'
                                    'The Gruesome Troll attacks you 2 times and hits you 1 time!')
        check(reply['state'], expected, digest, 'Killed by a Gruesome Troll')
    # Searching on the occupied landing gives the Goblin time to attack.
    waiting, _ = load_floor(server, eleven)
    search = request(server, waiting + '/move', {'action': 42})
    assert search['message'] == 'The Goblin hits you!\nYou are interrupted!'
    check(search['state'], (11, 12, 56, 19201, -1), '6bb4de04354f60cd5d56ba3f7fe0b76d874d6b154408c8db96b31e6aa4e21648',
          'Killed by a Goblin')
    check_fresh_ten(base, server, nine, check)


def check_eleven_layouts(healed, restart_server, check):
    # Only second 6 has a native map comparison. Other layouts pin preservation behaviour.
    cases = (
        (2, 25, 19, '5686aa16fcaa996655b4fb77d9dd3d59444f9d209791bd2596c050165e06075d'),
        (6, 31, 40, '80f17a5a7e364baeafa15bcee09542c203d67e0d4ba37c26e9f6480ec4dcf5e1'),
        (65, 51, 39, '9d3088e28628a52354bd9e5807b5de427626b615e5ba29d0ff55873d9132342b'),
        (71, 37, 27, '284f50d0ea4cfa227701643728bbcc6fc5c8cda883e03027f957b8ff1d5ab838'),
        (99, 24, 22, 'e3eab8f8661174aa8d1d5cd73eaccf33aeac4c4c46258b29e5cc197c8af57fe4'),
        (137, 36, 21, '4f66b21ee2fc737a2fa169ac1973cd7387bece1023cb2a77891e962a8e674f49'),
        (143, 37, 3, '7646d4a4248d2cf70c17470a09459c8c3fe87d7f217e7e3989658573c80717d7'),
    )

    def comparable(value):
        # Loading allocates new handles for the same ground items.
        return dict(comparable_floor(value), ground=[dict(item, handle=None) for item in value['ground']])

    layouts = [(f'1993-08-07T14:{22 + offset // 60:02}:{offset % 60:02}+00:00', x, y, 2, digest)
               for offset, x, y, digest in cases]
    layouts.extend([
        ('2026-12-15T21:18:06Z', 41, 40, 2, '418125987dea1ad74e1fcb47b145bc54c9a6011319112b373725175671a06703'),
        ('2026-12-15T03:21:56Z', 38, 2, -2, 'b7b2129c311cfe41cd51c13381ed4fa63716989067bd096559018ee706e061b9'),
        ('2026-12-15T02:53:08Z', 54, 17, 2, 'f0339a37499d99a8f7419c9cbee92fb2327895561ee1c21bc5c000077f119803'),
        ('2026-12-13T14:16:33+00:00', 22, 60, 2, '3bae962b7eb6a7f7ff5cac5f230fcc275792118ec1363f8255a918408ca17294'),
        ('2026-12-13T10:29:12+00:00', 38, 25, -8, 'a75cbdc44374e8594b1b07bdd7e15178793781ea7c7ac5ca01f36e97fe672b66'),
        ('2026-12-13T10:29:13+00:00', 21, 49, 2, 'c9b7c0511c6df096093ff210bccb13bfc14f150c915220dbc453bf43feb0d3bb'),
        ('2026-12-13T10:29:14+00:00', 38, 26, -9, '3292e7e2d24a57976bfff8b87c0a4e976e380bf3cbe88b4c5a224a3c1d549ec1'),
        ('2026-12-13T10:34:13+00:00', 37, 4, 0, '5b2142b50dda8115975312551b9c5f9fcccdcff3be94e75a72da7fef12c501a5'),
    ])
    deaths = {
        (38, 2): ('Large Snake', 'bites you!'),
        (38, 25): ('Hill Giant', 'throws a boulder at you and hits!'),
        (38, 26): ('Hill Giant', 'throws a boulder at you and hits!'),
        (37, 4): ('Giant Rat', 'bites you!'),
    }
    for clock, x, y, health, digest in layouts:
        process, server = start_server(clock)
        try:
            path, _ = load_floor(server, healed)
            for action in [int(c) for c in '2282118878888887818877778888888886'] + [10]:
                result = request(server, path + '/move', {'action': action})
            state = result['state']
            death = deaths.get((x, y))
            check(state, (11, x, y, 19151, health), digest, f'Killed by a {death[0]}' if death else None)
            frame = request(server, path + '/scene')['operations']
            assert frame
            # CASTLE2 1088:03e0 on the managed landing, including the roster repaint.
            native = {
                (38, 2): (1391, '0ed1943f141855f688825e40ff10e1091701a0fa5fd734db8e4459eef935a261'),
                (54, 17): (1374, 'b23c1e8624ad16facef41707693c56022bad437b3b5fae6192e8b0bf3ea9cfe1'),
            }.get((x, y))
            if native:
                fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
                draws = [[op[key] for key in fields] for op in frame]
                assert (len(draws), hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest()) == native
            if death:
                assert result['message'] == f'The {death[0]} {death[1]}'
                continue
            if (x, y) == (22, 60):
                # Original 1088:03e0 paints the actor over terrain 41 on both passes.
                cell = 3 * (60 * 64 + 24)
                assert base64.b64decode(state['map'])[cell] == 41
                assert [(op['kind'], op['resourceId'], op['mirrored']) for op in frame
                        if (op['x'], op['y']) == (768, 1920)] == [
                    (1, 0x9001, False), (3, 21, False), (2, 381, False)] * 2
            if (x, y) == (21, 49):
                # Follower, clear stair, resident on landing, untouched trap.
                tiles = base64.b64decode(state['map'])
                assert [tiles[i:i+3].hex() for i in (3 * (64 * row + x) for row in range(47, 51))] == [
                    '0106eb', '130200', '12029c', '2213e6']
            saved = request(server, path + '/save', binary_response=True)
            again, restored = load_floor(restart_server, saved)
            assert comparable(state) == comparable(restored)
            assert request(restart_server, again + '/scene')['operations'] == frame
            if (x, y) == (24, 22):
                # Reopen the saved floor under its original clock before generating Level 12.
                path, _ = load_floor(server, saved)
                for action in (5, 5, 5, 10):
                    landing = request(server, path + '/move', {'action': action})['state']
                check(landing, (12, 41, 23, 19251, 2), '49b3492a67dfe8f79895e7dd212d0157f4c658150d5d7c80f2b9f46252004e5d')
                frame = request(server, path + '/scene')['operations']
                twelve = request(server, path + '/save', binary_response=True)
                again, restored = load_floor(restart_server, twelve)
                assert comparable(landing) == comparable(restored)
                assert frame and request(restart_server, again + '/scene')['operations'] == frame
                for host, game in ((server, path), (restart_server, again)):
                    east = request(host, game + '/move', {'action': 3})['state']
                    check(east, (12, 42, 23, 19276, 2), '8fe4b858936f5d482f8a0aa7215b0122eb749f0affffd0de4c6bb955a54f83b7')
                    assert request(host, game + '/scene')['operations']
                    second = request(host, game + '/move', {'action': 3})['state']
                    check(second, (12, 43, 23, 19301, 2), '5885e181860b44a727225bef58b01d97da35c837fe15fbd63d70ef2cd901506f')
                frame = request(server, path + '/scene')['operations']
                after = request(server, path + '/save', binary_response=True)
                reloaded, restored = load_floor(restart_server, after)
                assert comparable(restored) == comparable(second)
                assert frame and request(restart_server, reloaded + '/scene')['operations'] == frame
                check_twelve_encounters(server, restart_server, twelve, check)
                check_full_table_follower(saved, restart_server, check)
                check_thirteen_descent(saved, restart_server, check)
        finally:
            stop_server(process)


def check_full_table_follower(eleven, restart_server, check):
    # Full tables, occupied landings, trapped corridors and lethal arrival turns.
    for second, x, y, hp, cause, digest in (
        (1, 43, 31, -2, 'Killed by a Slime', 'f12b9e20d774280a87ee3f48d98e9768379c137a382e9050d35cdf23b46b1c0d'),
        (3, 5, 56, 2, None, 'f54e957663ff508e6220b9439f6b8f76e775f9a1f31400a766eecf3732cfda60'),
        (20, 31, 29, 2, None, 'dbc2bc051b435a4cc7d35d4042d241821b520bda716c6de9e8e2f6f9179c5db0'),
        (29, 56, 56, 2, None, '4001175dbaa44b9741c12fdcabe7cf59ef2c714142d49797643f7f2938b1f2de'),
        (31, 43, 13, -1, 'Killed by a Manticore', 'cfeade5cc8302599c1b4f6d23ccb677c2b28d0663bc21c7b6243f151af1e69d3'),
        (7, 13, 59, 2, None, 'a5317789b15a3e9a80ea341b88cd2064833a9e540653b61452de62bbcdf52d08'),
        (16, 12, 58, -3, 'Killed by a Walking Corpse', '6427ccee515ed19e9ef348153db2c617fea1fd3a43ad9cc0aba9a4e5f48d4c4b'),
        (17, 35, 49, 2, None, '56d7afde391bd0bef22259c25525d940847d64b57893c061ea6d98ef7826ccb5'),
        (28, 21, 46, 2, None, '7ade3d3b0c738b477a6507b5d64ec8bd45d9400af5be3ff23edf486578a65bb0'),
        (35, 34, 26, 2, None, '260da2e71cd93354832edb8bdec2ed05243d28d9983730b8f0ce51e8eec695f3'),
        (40, 55, 16, 2, None, 'c35438c3ce08407c922d50cd1b8f70e8338d819ea51be2091af9466da0fa9827'),
        (43, 47, 60, 2, None, '315cdee29587cf14510280a1c6e61ecbb2670e3d38920e6696c4f0f3aa809049'),
        (48, 53, 62, 2, None, 'dca9ad2a4fe40e2e203475f2bc2eb42a5406660d01507f6dc02c323beec7d746'),
    ):
        process, server = start_server(f'1993-08-07T14:23:{second:02}Z')
        try:
            path, _ = load_floor(server, eleven)
            for action in (5, 5, 5, 10):
                landing = request(server, path + '/move', {'action': action})['state']
            check(landing, (12, x, y, 19251, hp), digest, cause)
            frame = request(server, path + '/scene')['operations']
            assert frame
            if cause is None:
                saved = request(server, path + '/save', binary_response=True)
                again, restored = load_floor(restart_server, saved)
                before, after = comparable_floor(landing), comparable_floor(restored)
                if second in (43, 48):
                    # The ground item's heap handle changes when the loader allocates it.
                    for state in (before, after):
                        state['ground'] = [dict(item, handle=None) for item in state['ground']]
                assert before == after
                assert request(restart_server, again + '/scene')['operations'] == frame
                if second == 3:
                    for host, game in ((server, path), (restart_server, again)):
                        north = request(host, game + '/move', {'action': 1})['state']
                        check(north, (12, 5, 55, 19276, 2), '1545771f364cf6bae1841184bbe2cf7be5e43a240e4c0bd0dec5e661a2a435c4')
        finally:
            stop_server(process)


def check_seventeen_descent(server, restart_server, sixteen, check):
    path, _ = load_floor(server, sixteen)
    for direction in '66666655555555555555444466666666666666666667667888788':
        stair = request(server, path + '/move', {'action': int(direction)})['state']
    check(stair, (16, 13, 53, 21776, 2), '242faf911d90a68c0c782e1ceaa4cba93875a96b15899681a8e5712d839665dc')
    frame = request(server, path + '/scene')['operations']
    assert len(frame) == 334
    assert [op['resourceId'] for op in frame if (op['x'], op['y']) == (512, 1792)] == [0x9200, 30]
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (17, 26, 18, 21801, 2), '552760a95ea0393af1eeb7ff590c05fc0f93cac71a91ae28b3714fbd78bc7877')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-seventeen-entry')
    for enemy, route, expected, text, digest, draws in (
        ('Berserker', '2233333334443333333322222287777778111888', (17, 41, 5, 22851, -10),
         'The Berserker attacks you 2 times and hits you 1 time!',
         '0511cbbd39e88440914bff0c257642e0cc889a85d6e544eef09bc57256e0d9f7', 197),
        ('Bear-Man', '2233333334443333333322222287777778187887', (17, 39, 7, 22851, -5),
         'The Bear-Man hits you!', '65afd33225f87a4ef3f7d7ad250b51ad9b4dbfa3f511474dfd6e604d51cc33b3', 199),
    ):
        check_native_floor(saved, '--check-seventeen-' + enemy.lower().split('-')[0])
        game, _ = load_floor(restart_server, saved)
        for direction in route:
            result = request(restart_server, game + '/move', {'action': int(direction)})
        check(result['state'], expected, digest, 'Killed by a ' + enemy)
        assert result['message'] == text
        assert len(request(restart_server, game + '/scene')['operations']) == draws
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    assert request(server, path + '/scene')['operations'] == request(restart_server, again + '/scene')['operations']
    for host, game in ((server, path), (restart_server, again)):
        north = request(host, game + '/move', {'action': 1})['state']
        check(north, (17, 26, 17, 21826, 2), 'ca344f369fc7453cc9c77184c94d25cb6054c42ecf9f6ad232034b451d3dc6df')
        glyph = request(host, game + '/move', {'action': 1})
        check(glyph['state'], (17, 26, 16, 21851, 2), '0c8755fe7c3cbf0c220f4b59d3ab286f7264ac24d66323cc9a7b7bd43069a138')
        assert glyph['message'].splitlines() == ['You trigger a hidden glyph!', 'You feel stupider!', 'You lose  Intelligence']
        raw = request(host, game + '/save', binary_response=True)
        offset = struct.unpack_from('<H', raw, 12)[0]
        assert raw[offset+60:offset+64].hex() == 'b3f3ccfd'
    back, _ = load_floor(restart_server, saved)
    up = request(restart_server, back + '/move', {'action': 9})['state']
    check(up, (16, 13, 53, 21826, 2), 'da7fb876db1aea276663c884a58ceb7719f936b02e5a9fe168203d6013cd1c5d')
    down = request(restart_server, back + '/move', {'action': 10})['state']
    check(down, (17, 26, 18, 21851, 2), 'f2fb0c09c644fea5e2b689fbf2a91e13b1e77344ce606957a16ef6f014d1762b')
    check_eighteen_descent(server, restart_server, saved, check)


def check_eighteen_descent(server, restart_server, seventeen, check):
    path, _ = load_floor(server, seventeen)
    # Six trips along the corridor change the timing of the Bear-Man encounter.
    for action in '223333333' + '73' * 6 + '4443333333322222287777778187887':
        stair = request(server, path + '/move', {'action': int(action)})['state']
    check(stair, (17, 39, 7, 23151, 2), '0786f85103805e915bf024d7f74672b231a4f6cab9b1001470b5621cf8e7a115')
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (18, 35, 5, 23176, 2), 'a415a8d6e6396fa9c90a3d63591426d5cecb9adda4359569d40ef9b7ddd64105')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-eighteen-entry')
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == 'ca9e25edf61106a14e087ca2e5598740e61283af3ebbf64a06b41a9603cde7c3'
    for host, game in ((server, path), (restart_server, again)):
        attack = request(host, game + '/move', {'action': 9})
        check(attack['state'], (18, 35, 5, 23226, -6),
              '2cee64b53d287293a4ec0924b884d96aefe51c980fb288488cd058ef1bea0039', 'Killed by a Hill Giant')
        assert attack['message'].splitlines() == ['You hit the Hill Giant!',
                                                  'The Hill Giant throws a boulder at you and hits!']
        assert len(request(host, game + '/scene')['operations']) == 170

    giant = 'Killed by a Hill Giant'
    hit = 'The Hill Giant throws a boulder at you and hits!'
    for case, route, outcome, cause, messages, digest in (
        ('north', '1', (35, 5, 23226, -8), giant, ['You hit the Bear-Man!', hit],
         '9529cd3dec5f0620a0a736600b85b6fd17757262044e3e5d345469d14aef71a7'),
        ('east', '33', (37, 5, 23226, -9), giant, [hit],
         'c214b26c131cf5da990f2e5fcbbe835826d22948d5f8670f8d8f3c3eb3b1cd13'),
        ('speech', '55', (35, 6, 23251, -8), 'Killed by Utgardhalok, The Hill Giant King',
         ['Utgardhalok blocks your swing!', 'Utgardhalok throws a boulder at you and hits!'],
         '0bda6c0572cb6155c11996c0f7c61fe141ce8ba321749d7a0b9df47fa4903c3c'),
        ('king', '45', (36, 7, 23226, -13), 'Killed by Utgardhalok, The Hill Giant King',
         ['Utgardhalok throws a boulder at you and hits!'],
         '0bda6c0572cb6155c11996c0f7c61fe141ce8ba321749d7a0b9df47fa4903c3c'),
        ('southeast', '4444', (39, 9, 23276, 2), None, [],
         '54abb340120c678d10694437d52e9c025ef7b967e1f0e7bae7dfa26df190873c'),
    ):
        check_native_floor(saved, '--check-eighteen-' + case)
        host = restart_server
        game, _ = load_floor(host, saved)
        for index, direction in enumerate(route):
            turn = request(host, game + '/move', {'action': int(direction)})
            if not cause:
                raw = request(host, game + '/save', binary_response=True)
                offset = struct.unpack_from('<H', raw, 12)[0]
                assert raw[offset+60:offset+64].hex() == ('e6a38f77', '69d42454', '54aa1a8a', '2edeabad')[index]
                if index == 1:
                    game, resumed = load_floor(server, raw)
                    assert comparable_floor(turn['state']) == comparable_floor(resumed)
                    host = server
        check(turn['state'], (18, *outcome), digest, cause)
        assert (turn['message'] or '').splitlines() == messages
        story = turn['state']['story']
        if case == 'speech':
            assert story['page'] == 14 and 'Shaggy Utgardhalok' in story['text']
            closed = request(host, game + '/story/advance', {})
            assert closed['story'] is None and closed['deathReason'] == cause
        else:
            assert story is None

    check_nineteen_descent(server, restart_server, saved, check)


def check_nineteen_descent(server, restart_server, eighteen, check):
    check_native_floor(eighteen, '--check-eighteen-stair')
    path, _ = load_floor(server, eighteen)
    for action in (3, 4, 5, 2, 6, 6, 7):
        stair = request(server, path + '/move', {'action': action})['state']
    check(stair, (18, 35, 8, 23351, 2), 'f89ab5d60f592f52ca5fef43c4c787cea0c1227ccbef68b472a8bf22062795e6')
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (19, 19, 20, 23376, 2), '08f27c491f2cffdd017ed3e07de17a61fd2497cabf1cd439e374e424c4be3a14')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-nineteen-entry')
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == '107984d792b7c6ac374e6467a226ef0a87a2e25f04eafd52a36c59837596095e'
    for case, action, hp, enemy, attacks in (
        ('bear', 9, -5, 'Bear-Man', ['hits']),
        ('dragon', 5, -15, 'Very Old Red Dragon', ['lashes', 'tramples']),
    ):
        check_native_floor(saved, '--check-nineteen-' + case)
        game, _ = load_floor(restart_server, saved)
        turn = request(restart_server, game + '/move', {'action': action})
        check(turn['state'], (19, 19, 20, 23426, hp),
              'a8d43c86bde9c2f7f87dfa499d718f4efb1198c42af7c902afccd958c7de38b6', 'Killed by a ' + enemy)
        assert turn['message'].splitlines() == [f'You missed the {enemy}!', *[f'The {enemy} {verb} you!' for verb in attacks]]
    for host, game in ((server, path), (restart_server, again)):
        for _ in range(10):
            stair = request(host, game + '/move', {'action': 1})['state']
        check(stair, (19, 19, 10, 23651, 3), 'f1bd584a2293590221044c4e01d4f03639535439456727cd7868524daca06930')
        raw = request(host, game + '/save', binary_response=True)
        offset = struct.unpack_from('<H', raw, 12)[0]
        assert raw[offset+60:offset+64].hex() == 'd50d0839'
    check_twenty_descent(server, restart_server, raw, check)


def check_twenty_descent(server, restart_server, nineteen, check):
    path, _ = load_floor(server, nineteen)
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (20, 38, 31, 23676, 3), '789574fd63712cb0b35fd52d1228523496fdfc086d037c6e07bdf2601dbbab2d')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-twenty-entry')
    check_native_floor(saved, '--check-twenty-south')
    for case, sequence, dragon, cause, expected, digest in (
        ('white', '554', 'Very Old White Dragon', 'Killed by a Very Old White Dragon',
         (20, 38, 33, 23776, -13), 'd9050a43b85758dd90932f1be14bce19c922a2a71ba17d5c9ba5ae1da98f7760'),
        ('blue', '556777777768888', 'Adult Blue Dragon', 'Killed by an Adult Blue Dragon',
         (20, 26, 32, 24101, -5), 'e769b6bdea5d24d3067cbfbee3eb47687d75f6037e30c8d218c7e47dfe8b4c61'),
    ):
        check_native_floor(saved, '--check-twenty-' + case)
        game, _ = load_floor(restart_server, saved)
        for step, action in enumerate(sequence, 1):
            turn = request(restart_server, game + '/move', {'action': int(action)})
            if step < len(sequence):
                assert not turn['message'] and turn['state']['health'] == (4 if step >= 12 else 3)
        check(turn['state'], expected, digest, cause)
        assert turn['message'].splitlines() == [f'You missed the {dragon}!',
            f'The {dragon} lashes you!', f'The {dragon} tramples you!']
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == '9bf8b840d43f45f8ff4ad49f88cd5f9e0ddac5fe580a61f8b10aef3dc9f9a607'
    for direction, y, clock, mana, rng, digest in (
        (1, 29, 23776, 1, '8c2d8926', '45389d2d319044df150bd9ab42d698decc26adfc315303af7f59e143f4792ae4'),
        (5, 34, 23751, 5, '68922cee', '359e8e24b7def20d09b0215c9324284768002ff8c498ab0aeb210dee551a6385'),
    ):
        game, _ = load_floor(restart_server, saved)
        messages = []
        for _ in range(3):
            turn = request(restart_server, game + '/move', {'action': direction})
            messages.extend((turn['message'] or '').splitlines())
        check(turn['state'], (20, 38, y, clock, 3), digest)
        assert turn['state']['mana'] == mana
        touch, resist = 'The Abyss Wraith touches you!', 'You resist the attack!'
        assert messages == ([touch, 'You lose  Mana', resist, 'You missed the Abyss Wraith!',
                             touch, 'You feel stupider!', resist] if direction == 1 else [])
        raw = request(restart_server, game + '/save', binary_response=True)
        offset = struct.unpack_from('<H', raw, 12)[0]
        assert raw[offset+60:offset+64].hex() == rng
        reloaded, resumed = load_floor(server, raw)
        before, after = comparable_floor(turn['state']), comparable_floor(resumed)
        if direction == 5:
            # The ground staff receives a new heap handle on load.
            for state in (before, after):
                assert [item['name'] for item in state['ground']] == ['Staff']
                state['ground'] = [dict(item, handle=None) for item in state['ground']]
        assert before == after
        if direction == 5:
            for host, current in ((restart_server, game), (server, reloaded)):
                pickup = request(host, current + '/items/get', {})
                assert pickup['messages'] == ['Staff'] and pickup['state']['clock'] == clock
                assert not pickup['state']['ground']
                carried = request(host, current + '/save', binary_response=True)
                check_native_floor(carried, '--check-twenty-staff')
                other = server if host == restart_server else restart_server
                walk, state = load_floor(other, carried)
                assert [item['name'] for item in state['bag']] == ['Staff']
                assert request(other, walk + '/items/get', {})['messages'] == ['Floor is Empty!']
    up = request(restart_server, again + '/move', {'action': 9})['state']
    check(up, (19, 19, 10, 23701, 3), '93b105b54d95abe5739a6d01c83d742d3450a1abc6c8552c8607109d9e5debe3')
    down = request(restart_server, again + '/move', {'action': 10})['state']
    check(down, (20, 38, 31, 23726, 3), '001e4393bf08140d919ca6f48d15762d6c0cd211e67d3028296bf1c2f9c417b0')
    # A second round trip lets the character slip past the dragon to the southern stairs.
    for action in (9, 10, *map(int, '5554456656555555677777777777778878')):
        stair = request(restart_server, again + '/move', {'action': action})['state']
    check(stair, (20, 20, 44, 24626, 5), '308c1a4af99aa08bcb8e5f4535f8cd3db804fe6d95dca4d205e4e3ef7da7d4f3')
    southern = request(restart_server, again + '/save', binary_response=True)
    # CASTLE2 1078:2bb3 rolls for a ranged freeze outside wake range before the last two moves.
    offset = int.from_bytes(southern[12:14], 'little')
    assert southern[offset+60:offset+64].hex() == 'ac31f349'
    check_native_floor(southern, '--check-twenty-stair')
    walk, resumed = load_floor(server, southern)
    assert comparable_floor(stair) == comparable_floor(resumed)
    assert request(server, walk + '/scene')['operations'] == request(restart_server, again + '/scene')['operations']
    check_twenty_one_descent(server, restart_server, walk, check)


def check_twenty_one_descent(server, restart_server, path, check):
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (21, 13, 19, 24651, 5), 'bf6c3d39f0f027530980e2a94eb912ba60567a8c6f17fbcf22736f1b874a5bcd')
    saved = request(server, path + '/save', binary_response=True)
    effects = struct.unpack_from('<I', saved, 32)[0]
    assert effects > 65535 and saved[effects:] == bytes(4)
    check_native_floor(saved, '--check-twenty-one-entry')
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == '538fd32bd8aeee2a4c0c4c8b1d51b6cc20659e4e8fbd6aee8b1ab7e57eacb092'
    north = request(restart_server, again + '/move', {'action': 1})
    assert not north['message']
    check(north['state'], (21, 13, 18, 24676, 5), '6fb2d3fb1829b5c74c66cc9905b61f6d490b2be1015033abc3b207c2f42ab533')
    moved = request(restart_server, again + '/save', binary_response=True)
    offset = struct.unpack_from('<H', moved, 12)[0]
    assert moved[offset+60:offset+64].hex() == '3c008e8b'
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (20, 20, 44, 24676, 5), '4db70fcb2527b13a01b1f3b97885868ad5b50a4fe4ae638c49c931891cd8f00c')
    down = request(server, path + '/move', {'action': 10})['state']
    check(down, (21, 13, 19, 24701, 5), '1fecd28842ac5c8e34ce5764b82409dc398b45e30084f925e44c37f3479db99f')
    check_native_floor(saved, '--check-twenty-one-south')
    walk, _ = load_floor(restart_server, saved)
    for _ in range(2):
        south = request(restart_server, walk + '/move', {'action': 5})
        assert not south['message']
    check(south['state'], (21, 13, 21, 24701, 5), '23cd57226297ae1d406ed29f6d034a47966925792f68332df9035ee9feb9d15c')
    moved = request(restart_server, walk + '/save', binary_response=True)
    offset = struct.unpack_from('<H', moved, 12)[0]
    assert moved[offset+60:offset+64].hex() == '29e5e796'
    check_twenty_two_descent(server, restart_server, saved, check)


def check_twenty_two_descent(server, restart_server, previous, check):
    check_native_floor(previous, '--check-twenty-one-east')
    path, _ = load_floor(server, previous)
    for action in '33333343433333333333333345':
        stair = request(server, path + '/move', {'action': int(action)})['state']
    check(stair, (21, 38, 23, 25301, 6), '77af531b0cb7dbedfce4f4bfb0048b02900ee95b1a94e35510741bc8a0a5a0f1')
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (22, 51, 49, 25326, 6), 'd9dc180e1d9edc168a0138f2af1874a28e1de01420ead8e01f944d60b1670cea')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-twenty-two-entry')
    check_native_floor(saved, '--check-twenty-two-stair')
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == 'b5e956c2007562c4627f9e3153bda1c2d938b53391c175a586d1423be6a1cd7b'
    for _ in range(3):
        north = request(restart_server, again + '/move', {'action': 1})
        assert not north['message']
    check(north['state'], (22, 51, 46, 25401, 6), 'f6f000f4c41e8496ab3c770b174ec84d988a138c01508ee217303d2710a13eff')
    moved = request(restart_server, again + '/save', binary_response=True)
    offset = struct.unpack_from('<H', moved, 12)[0]
    assert moved[offset+60:offset+64].hex() == 'd6967e83'
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (21, 38, 23, 25351, 6), '96801ce17565d8de0782e8e7c57a161b164a25c39087754e1f9056a70adab91b')
    down = request(server, path + '/move', {'action': 10})['state']
    check(down, (22, 51, 49, 25376, 6), 'e5b1e1424082c6391aff4d18a69d3e32bdbb6a528b5540eefaf36de9d8dc35a0')

    walk, _ = load_floor(restart_server, saved)
    generators = hashlib.sha256()
    route = (*map(int, '55444566666678888888887777777777777777777777777777811'), 42, 42, *map(int, '23222222333333332'))
    for step, action in enumerate(route, 1):
        turn = request(restart_server, walk + '/move', {'action': action})
        assert turn['message'] == ('You find a secret door!' if step == 55 else None)
        moved = request(restart_server, walk + '/save', binary_response=True)
        offset = struct.unpack_from('<H', moved, 12)[0]
        generators.update(moved[offset+60:offset+64])
    assert generators.hexdigest() == '442a8d24a07ed9ac3607fb880623757825669d5222ed5cf106c0172c79ad3ccd'
    check(turn['state'], (22, 26, 41, 28326, 10), '7a02ae38a5b5f00ad5c916ce9158eeafb0bd8db571047b23c4acdcb3013d5f62')
    # Generate new floors on the same fixed clock as the preceding descents.
    stair_path, _ = load_floor(server, moved)
    check_lower_descent(server, restart_server, stair_path, check)


def check_lower_descent(server, restart_server, path, check):
    def descend(expected, digest, frame_digest, cases):
        landing = request(server, path + '/move', {'action': 10})['state']
        check(landing, expected, digest)
        saved = request(server, path + '/save', binary_response=True)
        for case in cases:
            check_native_floor(saved, '--check-twenty-' + case)
        again, restored = load_floor(restart_server, saved)
        assert comparable_floor(landing) == comparable_floor(restored)
        frame = request(restart_server, again + '/scene')['operations']
        assert frame == request(server, path + '/scene')['operations']
        draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
        assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == frame_digest
        return saved

    def encounter(saved, route, expected, digest, reason, messages):
        game, _ = load_floor(restart_server, saved)
        log = []
        for action in route:
            turn = request(restart_server, game + '/move', {'action': int(action)})
            log.extend((turn['message'] or '').splitlines())
        check(turn['state'], expected, digest, reason)
        assert log == messages

    floor = descend((23, 45, 49, 28351, 10), '55abeca7f3b9dfd28186ba9f9946c6e538e6124b60c4523213d37e926c451c5b',
                    'c414e7c71769f53002852da21a5c8eb7046a4e3d990f709376b75181ac970923',
                    ('three-entry', 'three-devil', 'three-dragon', 'three-arrow'))
    previous = floor
    encounter(floor, '3222188', (23, 47, 43, 28526, -8), '92434b1f201461a1c1c203c1bea50f19572a9113b4442ea72a161bcb7eea64b6',
              'Killed by a Horned Devil', ['The Horned Devil bites you!', 'The Horned Devil lashes you!',
                                          'The Horned Devil attacks you 2 times and claws you 1 time!'])
    encounter(floor, '324444555', (23, 51, 55, 28576, -5), 'f202d1dfc0b9c1567169f7fe84f86d27fd485e8d74c74537788b9b8fcd822ab8',
              'Killed by a Very Old Green Dragon', ['The Very Old Green Dragon lashes you!', 'The Very Old Green Dragon tramples you!'])
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (22, 26, 41, 28376, 10), 'd0f50a8958be6c083e91c8bf79bd1d4125c6bf7eadd03f8bf9dae8d79dbe3805')
    down = request(server, path + '/move', {'action': 10})['state']
    check(down, (23, 45, 49, 28401, 10), '4536b4d9d3825559ef762a0a84fb66e78293857cfaf2a7fe9a523bc719f1c145')
    path, _ = load_floor(server, floor)
    generators = hashlib.sha256()
    for direction in '445677777777777777777777666766564333333333333333333333333334':
        turn = request(server, path + '/move', {'action': int(direction)})
        assert not turn['message']
        moved = request(server, path + '/save', binary_response=True)
        offset = struct.unpack_from('<H', moved, 12)[0]
        generators.update(moved[offset+60:offset+64])
    assert generators.hexdigest() == '5b0d56d54cf12e44ec66e6e7beef9bd4ff1fea223c9f0b84076617016ec68dbe'
    check(turn['state'], (23, 47, 62, 29851, 10), 'bd3121dd258a21bd58d2a32c6d7743f34fc0d6baef9285a5ad4cabc3621fbab4')
    descend((24, 52, 44, 29876, 10), '923e4905dff7caa00621af44c885ef1d6b5edaef1a6e2adfbd835685d62ee32c',
            'd02ac57820b796c1577207c15ff098847e1436eddb363be100368ceb2ba6ceeb', ('four-throne',))
    generators = hashlib.sha256()
    for direction in '444566667888877777777777777777777777778111111':
        turn = request(server, path + '/move', {'action': int(direction)})
        assert not turn['message']
        raw = request(server, path + '/save', binary_response=True)
        offset = struct.unpack_from('<H', raw, 12)[0]
        generators.update(raw[offset+60:offset+64])
    assert generators.hexdigest() == '01b129ff9ad4b3299039d166b0ebe66d7e5f9bb0a6f47c374532bb307eb984c0'
    check(turn['state'], (24, 20, 41, 31001, 10), 'f0ee2da6aac99eb97bd314c1f8262611a5c33fd516119339207806ba9fd945c1')
    messages = []
    for direction in 'd2222222222222228777777811188887777777777777777777777777777777737373737s76765555555555d4466677677788d':
        action = 10 if direction == 'd' else 42 if direction == 's' else int(direction)
        turn = request(server, path + '/move', {'action': action})
        messages.extend((turn['message'] or '').splitlines())
        if action == 10:
            raw = request(server, path + '/save', binary_response=True)
            again, restored = load_floor(restart_server, raw)
            assert comparable_floor(turn['state']) == comparable_floor(restored)
            assert request(server, path + '/scene')['operations'] == request(restart_server, again + '/scene')['operations']
    assert messages == ['A cloud of gas surrounds you!', 'You feel slower', 'You find a secret door!',
                        'The Horned Devil burns you!', 'The Necromancer hits you!', 'You see a door smashed open!']
    check(turn['state'], (27, 42, 38, 35547, 2), '646509b7318f0271e1ad3549f5796f5f0a554c5c0f0efeb164f67efb9563997d')

    # Keep testing saves from before the correction to kind-six item rolls.
    fixtures = Path(__file__).parent / 'fixtures'
    floor = gzip.decompress((fixtures / 'level24-dragon.sav.gz').read_bytes())
    assert hashlib.sha256(floor).hexdigest() == 'bf8cdba863714b83c11d29df20d4c96cc00520722be9369a604390ac21b43614'
    path, landing = load_floor(server, floor)
    check(landing, (24, 24, 34, 29876, 10), 'f1b9808dc50f805bc675401d9b066b96819e400a637f2762699038708a1a523f')
    # Export the verified legacy fixture through the current writer before native play.
    floor = request(server, path + '/save', binary_response=True)
    check_native_floor(floor, '--check-twenty-four-entry')
    check_native_floor(floor, '--check-twenty-four-east')
    frame = request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == 'ded2095621b0b88a9ca6340cd689787f9f29c6ae75963084e427a32e5ed42679'
    hits = ['The Old Blue Dragon lashes you!', 'The Old Blue Dragon tramples you!']
    encounter(floor, '1', (24, 24, 33, 29901, -4), '4ec7e8bb1282d71b7df9ae4c504c10d5d7dbfcb0b357e0a5a85e3355ec25ce2b',
              'Killed by an Old Blue Dragon', hits)
    encounter(floor, '3', (24, 24, 34, 29926, -14), '808369f2b5de5b2abd9e729a419d4a05ec8c49aad42a990b926b257f2e113d02',
              'Killed by an Old Blue Dragon', ['You miss the Old Blue Dragon by a league!', *hits])
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (23, 47, 62, 29901, 10), '9c9642f6dab0d1e7d1861872b7d9ce639889a422872a406e02b69dc23961b791')

    # The other stair avoids the dragon. Compare every generator state across the trap and month boundary.
    path, _ = load_floor(server, previous)
    for level, route, expected, digest, generator_digest in (
        (23, '3737373737373222188811111118811111', (23, 44, 28, 29226, 1),
         '50b22e2aa4de27b47639a892608bcf2411caf29125068739325e402b31e1b43e',
         '8097d9956e2e8c311e01e94954b99ddabbab6aeee42035dad6b4567ec6e51d44'),
        (24, '55444456666655567777777777778878', (24, 20, 44, 30051, 3),
         '615fc28d091de271fe3e845f3f59da4b66271d876408209fe8adfa2fc089c283',
         '4a25b45940682f78cc19a5fa2818354678f57205be2532743111793a2408a2c6'),
    ):
        if level == 24:
            giant = descend((24, 35, 10, 29251, 1), 'f97f0cd8ae483e1b56d430826cd612b25646c3ff3556910ef36c15148c547339',
                            '843c556ac4c967873c05eda6cc65565ab5ac53286f5dfa180bb7d70ca93925bd', ('four-giant',))
            encounter(giant, '5', (24, 35, 11, 29301, -16), '35b20e3ede505a0258955bbe5148db25b86dd469a30a530267b98ce102811fd6',
                      'Killed by a Fire Giant', ['The Fire Giant throws a boulder at you and hits!'])
            legacy = gzip.decompress((fixtures / 'level24-alternate.sav.gz').read_bytes())
            assert hashlib.sha256(legacy).hexdigest() == 'ec129f579d18fba1632e67c75069bbf043a80dd4f97e29390175bd1d7975eeea'
            path, landing = load_floor(server, legacy)
            check(landing, (24, 38, 31, 29251, 1), '6478d66898f4a79eb27b395c78de8ee385279042c411dc4505dcd129dff8bb4a')
            saved = request(server, path + '/save', binary_response=True)
            check_native_floor(saved, '--check-twenty-four-alternate')
            again, restored = load_floor(restart_server, saved)
            assert comparable_floor(landing) == comparable_floor(restored)
            assert request(server, path + '/scene')['operations'] == request(restart_server, again + '/scene')['operations']
        messages = []
        generators = hashlib.sha256()
        for direction in route:
            turn = request(server, path + '/move', {'action': int(direction)})
            messages.extend((turn['message'] or '').splitlines())
            moved = request(server, path + '/save', binary_response=True)
            offset = struct.unpack_from('<H', moved, 12)[0]
            generators.update(moved[offset+60:offset+64])
        assert messages == (['The Horned Devil burns you!', 'You are barely missed by an arrow!'] if level == 23 else [])
        assert generators.hexdigest() == generator_digest
        check(turn['state'], expected, digest)
    check_twenty_five_descent(server, restart_server, path, check)


def check_twenty_five_descent(server, restart_server, path, check):
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (25, 26, 18, 30076, 3), '144836747ef806536f9cf16d66db230010eb18bb29d119842e4f5475b3dc3372')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-twenty-five-entry')
    check_native_floor(saved, '--check-twenty-five-east')
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == 'b8029698a5105564e41031309d62862f9f5f30907bb230002db7d3f635398195'
    for _ in range(3):
        south = request(restart_server, again + '/move', {'action': 5})
        assert not south['message']
    check(south['state'], (25, 26, 21, 30151, 3), '15fe84f1680f104c84c3e28a51cda0aa8308ca96569f7e6973509bd4cbea88d4')
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (24, 20, 44, 30101, 3), 'bcd97e1c7f8393c443e2e1527e9547d1fc3e58a6311f365357bdb0c28fbc2464')
    down = request(server, path + '/move', {'action': 10})['state']
    check(down, (25, 26, 18, 30126, 3), 'e686bf4b41ba43799134a9c9723771778a6d91c1779f90bc7a453dc158741819')
    walk, _ = load_floor(server, saved)
    generators = hashlib.sha256()
    for step, direction in enumerate('2233333334443333333322222287777778187887', 1):
        turn = request(server, walk + '/move', {'action': int(direction)})
        if step == 25:
            assert turn['message'].splitlines() == ['A cloud of gas surrounds you!', 'You feel slower']
            check(turn['state'], (25, 51, 14, 30738, 4), 'f3c24fd8f4375f898b730ab8e08b7a6bd56fda4f6f9075fd7a82c6a397dcf65e')
        else:
            assert not turn['message']
        moved = request(server, walk + '/save', binary_response=True)
        offset = struct.unpack_from('<H', moved, 12)[0]
        generators.update(moved[offset+60:offset+64])
        if step == 25:
            resumed, restored = load_floor(restart_server, moved)
            assert comparable_floor(turn['state']) == comparable_floor(restored)
        elif step > 25:
            other = request(restart_server, resumed + '/move', {'action': int(direction)})
            assert comparable_floor(turn['state']) == comparable_floor(other['state'])
            # Opening the door at (44, 10) costs 75 ticks instead of the usual slowed 37.
            assert other['state']['clock'] == 30738 + (step - 25) * 37 + (38 if step >= 35 else 0)
    assert generators.hexdigest() == 'a90be9a97030b3a8314e27a6136d2d09a7ff9678bc9c7d9ed61bb1be24d781c7'
    check(turn['state'], (25, 39, 7, 31331, 5), 'b9c83a289597aa8b0037fb5f8da731cea1150d750ac61e0fd9fbbacbf9048123')
    check_twenty_six_descent(server, restart_server, walk, check)
    check_native_floor(saved, '--check-twenty-five-west')
    west, _ = load_floor(server, saved)
    generators = hashlib.sha256()
    messages = []
    for direction in '2233333334443333333322222287777778111888877777777777777777777777777777777ss76765555555555':
        turn = request(server, west + '/move', {'action': 42 if direction == 's' else int(direction)})
        messages.extend((turn['message'] or '').splitlines())
        moved = request(server, west + '/save', binary_response=True)
        offset = struct.unpack_from('<H', moved, 12)[0]
        generators.update(moved[offset+60:offset+64])
    assert messages == ['A cloud of gas surrounds you!', 'You feel slower', 'You find a secret door!',
                        'The Horned Devil burns you!']
    assert generators.hexdigest() == '4a180d5c30abfc67e7a0eb24fdaff9583bd26e657c8917813a620dd580eb5d51'
    check(turn['state'], (25, 4, 16, 34908, 3), 'd0db8a4b9ba9a891a971fe5ad6189472fb99c4e002cbbfe141c268cd6dc381b9')
    _, restored = load_floor(restart_server, moved)
    assert comparable_floor(turn['state']) == comparable_floor(restored)

    arrival = request(server, west + '/move', {'action': 10})
    assert arrival['message'] == 'The Necromancer hits you!'
    landing = arrival['state']
    check(landing, (26, 15, 6, 34945, 2), 'd1e5789ab2ce58939549d8ebc7c7db690351a853e601da540a20863a9e3f998f')
    saved = request(server, west + '/save', binary_response=True)
    check_native_floor(saved, '--check-twenty-six-alternate')
    offset = int.from_bytes(saved[12:14], 'little')
    assert saved[offset:offset + 2] == bytes((1, 0))
    assert saved[offset + 48:offset + 52] == b'C2F1'
    # Before the play-mode fix, fresh saves used mode zero and no origin marker.
    legacy = bytearray(saved)
    legacy[offset] = 0
    legacy[offset + 48:offset + 52] = bytes(4)
    legacy_path, previous = load_floor(restart_server, bytes(legacy))
    assert comparable_floor(landing) == comparable_floor(previous)
    upgraded = request(restart_server, legacy_path + '/save', binary_response=True)
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    # Compare re-exports after the loader has reassigned heap handles.
    assert upgraded == request(restart_server, again + '/save', binary_response=True)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, west + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == '0f05761114b56df41adf31149664b7e6a68ebb5618c4bd261c4573990d0e6dd4'
    for direction, expected in zip('4466677677788', (
            'b2d1a308', '8751a9b2', '4323b0aa', 'a8a319c4', '654c4887', 'ceb815db', 'cc9a7a28', '583d3299', '4d0801c8',
            '9fe1d549', '426a71ef', 'd7c9f86c', '590f3606'), strict=True):
        turn = request(restart_server, again + '/move', {'action': int(direction)})
        if turn['state']['clock'] == 35353:
            assert turn['message'] == 'You see a door smashed open!'
        else:
            assert not turn['message']
        moved = request(restart_server, again + '/save', binary_response=True)
        offset = struct.unpack_from('<H', moved, 12)[0]
        assert moved[offset+60:offset+64].hex() == expected
    check(turn['state'], (26, 6, 10, 35464, 3), '77da404037af0b8a287d21e85a6a54e8012b1fe2ca175024552722595da2afdd')
    stairs, restored = load_floor(server, moved)
    assert comparable_floor(turn['state']) == comparable_floor(restored)
    frame = request(server, stairs + '/scene')['operations']
    assert frame == request(restart_server, again + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == 'dfeca4aafd7a41c09c1ccf9fcce66d7ece1309a319eb67cf215f276914e1b0f3'
    check_twenty_seven_descent(server, restart_server, stairs, check)


def check_twenty_seven_descent(server, restart_server, path, check):
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (27, 42, 38, 35501, 3), '646509b7318f0271e1ad3549f5796f5f0a554c5c0f0efeb164f67efb9563997d')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-twenty-seven-entry')
    check_native_floor(saved, '--check-twenty-seven-west')
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == '7f6238b62135c1771dcd6c16a54b44c6e4f9de7b433d80aea21356b98008fd1c'
    for direction in (2, 6):
        walk, _ = load_floor(restart_server, saved)
        for _ in range(4):
            turn = request(restart_server, walk + '/move', {'action': direction})
            assert not turn['message']
            moved = request(restart_server, walk + '/save', binary_response=True)
            offset = struct.unpack_from('<H', moved, 12)[0]
            assert moved[offset+60:offset+64].hex() == '2a6d8a72'
        if direction == 2:
            check(turn['state'], (27, 46, 34, 35649, 3), '708daf351f7be079285df1ebf3107db5ccace6ede4bbfaa80f266525f8000ddf')
        else:
            check(turn['state'], (27, 38, 42, 35649, 3), '2fcaccfabe2d9645995437f9051548fcbb78bcf54d66501f45805c3337c075bc')
    check_native_floor(saved, '--check-twenty-seven-year')
    north, _ = load_floor(restart_server, saved)
    for action in (8,) * 4 + (1,) * 9:
        turn = request(restart_server, north + '/move', {'action': action})
        assert not turn['message']
    check(turn['state'], (27, 38, 25, 35982, 3), 'efe0ae00bead5c33516a80f67bb5ebd9a69cc42c26b2242280277249078ee10e')
    check_native_floor(saved, '--check-twenty-seven-search')
    before_year = request(restart_server, north + '/save', binary_response=True)
    search, _ = load_floor(server, before_year)
    waited = request(server, search + '/move', {'action': 42})
    assert waited['message'] == 'You feel nimbler!'
    check(waited['state'], (27, 38, 25, 36882, 5), '355597b2209d36c4fb6ba58e37d617ff890084a287fcedf211833a56180e2550')
    searched = request(server, search + '/save', binary_response=True)
    offset = int.from_bytes(searched[12:14], 'little')
    assert searched[offset+4:offset+11].hex() == '00010001050301'
    assert searched[offset+60:offset+64].hex() == '319fe685'
    _, restored = load_floor(restart_server, searched)
    assert comparable_floor(waited['state']) == comparable_floor(restored)
    turn = request(restart_server, north + '/move', {'action': 1})
    assert turn['message'] == 'You feel nimbler!'
    check(turn['state'], (27, 38, 24, 36019, 4), 'e6c870711e094924a7f364bdee8e2fcfc6b36ced901b0a35867a627dbdb15c65')
    rollover = request(restart_server, north + '/save', binary_response=True)
    offset = int.from_bytes(rollover[12:14], 'little')
    assert rollover[offset+60:offset+64].hex() == '8d94f81d'
    check_native_floor(rollover, '--check-twenty-seven-rollover')
    resumed, restored = load_floor(server, rollover)
    assert comparable_floor(turn['state']) == comparable_floor(restored)
    assert request(server, resumed + '/scene')['operations'] == request(restart_server, north + '/scene')['operations']
    for base, game in ((server, resumed), (restart_server, north)):
        step = request(base, game + '/move', {'action': 1})
        assert not step['message']
        check(step['state'], (27, 38, 23, 36056, 4), 'ac088332ba15d1fd3d7e9ca81e5b3c2330978b903777642a1cdadb0ea9522e44')
    for branch in ('guard', 'retreat', 'wait'):
        check_native_floor(saved, '--check-twenty-seven-' + branch)
    for action in (1,) * 8 + (8,) * 3:
        step = request(server, resumed + '/move', {'action': action})
        assert not step['message']
    # Vary only movement before opening the door.
    approach = request(server, resumed + '/save', binary_response=True)
    check_native_floor(saved, '--check-twenty-seven-pursuit')
    walk, _ = load_floor(server, approach)
    for action in (4, 8) * 77:
        step = request(server, walk + '/move', {'action': action})
        assert not step['message']
    hit = request(server, walk + '/move', {'action': 4})
    assert hit['message'].splitlines() == ['The Necromancer hits you!'] * 2
    step = request(server, walk + '/move', {'action': 8})
    assert not step['message']
    check(step['state'], (27, 35, 12, 42235, 2), '0ad250a6aa1a57b2907269f523b8a8b9b2948eb80cf9a53c6cd5db3bbeb7c54d')
    chased = request(server, walk + '/save', binary_response=True)
    offset = int.from_bytes(chased[12:14], 'little')
    assert chased[offset+60:offset+64].hex() == '397779e2'
    again, restored = load_floor(restart_server, chased)
    assert comparable_floor(restored) == comparable_floor(step['state'])
    for base, game in ((server, walk), (restart_server, again)):
        attack = request(base, game + '/move', {'action': 1})
        assert attack['message'] == 'The Necromancer hits you!'
        check(attack['state'], (27, 35, 11, 42310, -4), 'a9e329d4e77026cda41445c7e53c071ae4ad755877c66ae5eddf9fcff1daa0bc',
              'Killed by a Necromancer')
    check_native_floor(saved, '--check-twenty-seven-inside')
    walk, _ = load_floor(server, approach)
    for action in (4, 8) * 20 + (1, 1):
        step = request(server, walk + '/move', {'action': action})
        assert not step['message']
    check(step['state'], (27, 35, 10, 38055, 7), '4f44b77623dadc2c1529b3f66adf3818b7ae7d356a66c4c1ba57099c3855d17e')
    inside = request(server, walk + '/save', binary_response=True)
    offset = int.from_bytes(inside[12:14], 'little')
    assert inside[offset+60:offset+64].hex() == '8261955f'
    again, restored = load_floor(restart_server, inside)
    assert comparable_floor(restored) == comparable_floor(step['state'])
    frame = request(server, walk + '/scene')['operations']
    assert frame == request(restart_server, again + '/scene')['operations']
    # The original mirrors the layered cell at (37, 9) through a scratch bitmap twice per frame.
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert len(draws) == 282 and hashlib.sha256(json.dumps(draws).encode()).hexdigest() == 'ad75edac089244946817b181d163abf62cc916746699533aa3b4f742941f49e9'
    for base, game in ((server, walk), (restart_server, again)):
        attack = request(base, game + '/move', {'action': 1})
        assert attack['message'].splitlines() == ['The Abyss Fiend blocks your swing!', 'Surtur hits you!']
        check(attack['state'], (27, 35, 10, 38130, -10), 'af729b0d877c38d3c1c3aa5e862b8d43cf0505344674aafa16d46f599dca06d4',
              'Killed by The Demon Lord Surtur')
    for spell, turns, before, rng, health, message, digest in (
            ('lightning', 25, 7, 'a905e662', -20, 'Surtur calls lightning down on you!',
             '002c5800284ceb63a753c3a166a37f8bd614165847694921c4a8bdf2467e2d1f'),
            ('whirlwind', 28, 8, '218b4f83', -20, 'Surtur summons a whirlwind around you!',
             '72c8b3708061ada5b8cee78cbe7699959cf0e5a82fd185a782a2b14fb484834e'),
            ('fire', 55, 10, 'd7c9f86c', -15, 'Surtur burns you!',
             '36d5519ec6feae8d2f0bb16d61f1d0286fecc3cbc9f3f1084ecdcbf8f7e8283c')):
        check_native_floor(saved, '--check-twenty-seven-' + spell)
        walk, _ = load_floor(server, approach)
        for action in (4, 8) * turns:
            step = request(server, walk + '/move', {'action': action})
            assert not step['message']
        assert step['state']['health'] == before
        ready = request(server, walk + '/save', binary_response=True)
        offset = int.from_bytes(ready[12:14], 'little')
        assert ready[offset+60:offset+64].hex() == rng
        if spell == 'lightning':
            # Controlled alert and health fixture. Leave the ordinary lightning branch intact.
            check_native_floor(saved, '--check-twenty-seven-gates')
            alert = bytearray(ready)
            alert[148:152] = bytes((60, 0, 60, 0))
            boss_index = alert.index(bytes.fromhex('1083fa00fa004b32'))
            assert alert[boss_index+10] == 6
            alert[boss_index+10] |= 0x80
            gates, _ = load_floor(server, bytes(alert))
            cast = request(server, gates + '/move', {'action': 1})
            assert cast['message'].splitlines() == ['Surtur opens a gate!'] * 2 + [message]
            check(cast['state'], (27, 35, 11, 38388, 45), '2e458f8cc974b87d8214522990049c15ab551b786d9238d7a437b8a0560c555a')
            gated = request(server, gates + '/save', binary_response=True)
            start = int.from_bytes(gated[12:14], 'little')
            assert gated[start+60:start+64].hex() == '6d561b73'
            boss_index = gated.index(bytes.fromhex('1083fa00fa004b32'))
            assert gated[boss_index+30:boss_index+34] == bytes((3, 0, 1, 0))
            for species, hp, y in ((118, 67, 6), (118, 71, 7), (121, 108, 8)):
                prefix = bytes((14, species, hp, 0, hp, 0, 50, 50))
                assert any(gated[i+21:i+26] == bytes((255, y, 36, 11, 35)) for i in range(len(gated))
                           if gated.startswith(prefix, i))
            resumed_gate, restored = load_floor(restart_server, gated)
            assert comparable_floor(restored) == comparable_floor(cast['state'])
            for base, game in ((server, gates), (restart_server, resumed_gate)):
                frame = request(base, game + '/scene')['operations']
                draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
                assert len(draws) == 211 and hashlib.sha256(json.dumps(draws).encode()).hexdigest() == '11e2dec7dcdf056bd03bdbe1b843361671fc330e971533eed76313c0f6627fc3'
                pursuit_turn = request(base, game + '/move', {'action': 5})
                assert not pursuit_turn['message']
                check(pursuit_turn['state'], (27, 35, 12, 38425, 46), 'da3b5b1f78ff2cbeb83235847399719db16de4014c260b25b2533f14128a37dd')
                moved = request(base, game + '/save', binary_response=True)
                start = int.from_bytes(moved[12:14], 'little')
                assert moved[start+60:start+64].hex() == 'a8a319c4'
            # Lower only Surtur's HP in a disposable copy. First he pursues, then he escapes.
            check_native_floor(saved, '--check-twenty-seven-escape')
            wounded = bytearray(ready)
            boss = bytes.fromhex('1083fa00fa004b32')
            assert wounded.count(boss) == 1
            index = wounded.index(boss)
            wounded[index+2:index+4] = bytes((10, 0))
            chase, _ = load_floor(server, bytes(wounded))
            chase_step = request(server, chase + '/move', {'action': 1})
            assert not chase_step['message']
            check(chase_step['state'], (27, 35, 11, 38388, 7), 'fc59b2208fd3cd16c9e3f7f90ddc5ea4e3606703be2bf342ab35e8c4831d2aa4')
            pursuit = request(server, chase + '/save', binary_response=True)
            assert pursuit.count(bytes.fromhex('10830c00fa004b32')) == 1
            start = int.from_bytes(pursuit[12:14], 'little')
            assert pursuit[start+60:start+64].hex() == 'a0978fe6'
            reloaded, restored = load_floor(restart_server, pursuit)
            assert comparable_floor(restored) == comparable_floor(chase_step['state'])
            for base, game in ((server, chase), (restart_server, reloaded)):
                escape = request(base, game + '/move', {'action': 5})
                assert escape['message'] == 'Surtur Vanishes!'
                check(escape['state'], (27, 35, 12, 38425, 8), 'e76e14cd3897060329874013667c435d645292a1ac026133085ba24ae8b926c8')
                vanished = request(base, game + '/save', binary_response=True)
                start = int.from_bytes(vanished[12:14], 'little')
                assert vanished[start+60:start+64].hex() == '7d176198'
                record = vanished.index(bytes.fromhex('10830e00fa004b32'))
                assert int.from_bytes(vanished[record+14:record+18], 'little') == 38446
                assert vanished[record+21:record+26] == bytes((5, 46, 8, 11, 35))
            check_native_floor(saved, '--check-twenty-seven-direct')
            # The story flags are in the 128-byte player header starting at DS:4dee.
            first_attack = 128 + 0x4e4b - 0x4dee
            assert pursuit[first_attack] == 0
            for introduced in (False, True):
                fixture = bytearray(pursuit)
                fixture[first_attack] = int(introduced)
                duel, _ = load_floor(server, bytes(fixture))
                blow = request(server, duel + '/move', {'action': 1})
                assert blow['message'].splitlines() == ['Surtur evades your clumsy blow!', 'Surtur Vanishes!']
                page = blow['state']['story']
                if introduced:
                    assert page is None
                    closed = blow['state']
                else:
                    assert page['page'] == 23 and page['text'].startswith('As you attack Surtur for the first time')
                    closed = request(server, duel + '/story/advance', {})
                assert closed['story'] is None
                check(closed, (27, 35, 11, 38463, 8), '079ea22d1794167b4a2a88e857a87d0fd4c4362b23ab2cbb91076ac4d0bac428')
                after = request(server, duel + '/save', binary_response=True)
                assert after[first_attack] == 1
                start = int.from_bytes(after[12:14], 'little')
                assert after[start+60:start+64].hex() == 'f875113c'
                record = after.index(bytes.fromhex('10830e00fa004b32'))
                assert after[record+10] == 0x87 and after[record+21:record+26] == bytes((5, 38, 2, 11, 35))
                _, restored = load_floor(restart_server, after)
                assert comparable_floor(restored) == comparable_floor(closed)
            for case in ('hit', 'defeat', 'progression'):
                if case != 'progression':
                    check_native_floor(saved, '--check-twenty-seven-' + case)
                # Only disposable combat copies receive accuracy, damage and level overrides.
                fixture = bytearray(pursuit)
                fixture[168:170] = (100).to_bytes(2, 'little')
                if case != 'hit':
                    fixture[170:172] = (12).to_bytes(2, 'little')
                if case == 'defeat':
                    fixture[156:158] = (29).to_bytes(2, 'little')
                duel, _ = load_floor(server, bytes(fixture))
                blow = request(server, duel + '/move', {'action': 1})
                result = blow['state']
                if case == 'progression':
                    assert blow['message'].splitlines() == ['You hit Surtur!', 'Welcome to Level 2']
                    for index in range(4):
                        assert result['story'] is None and result['levelUpChoices'][0]['index'] == index
                        result = request(server, duel + '/spells/learn', {'index': index})['state']
                    assert not result['levelUpChoices']
                elif case == 'hit':
                    assert blow['message'].splitlines() == ['You hit Surtur!', 'Surtur Vanishes!']
                else:
                    assert blow['message'] == 'You hit Surtur!'
                    check(result, (27, 35, 11, 38463, 8), '8cfa27b10807ae6ce45031d174c1e8757a7d4a4529e7de0df58fe4d35831ce04')
                assert result['story']['page'] == (23 if case == 'hit' else 24)
                closed = request(server, duel + '/story/advance', {})
                assert closed['story'] is None
                after = request(server, duel + '/save', binary_response=True)
                start = int.from_bytes(after[12:14], 'little')
                if case == 'hit':
                    assert after.count(bytes.fromhex('10830c00fa004b32')) == 1
                    assert after[start+60:start+64].hex() == 'f875113c'
                    assert after[first_attack:first_attack+2] == bytes((1, 0))
                else:
                    assert after[first_attack:first_attack+2] == bytes((1, 1))
                    assert after[158:166] == (344).to_bytes(4, 'little') * 2
                    assert int.from_bytes(after[156:158], 'little') == (5 if case == 'progression' else 29)
                    if case == 'defeat':
                        assert after[start+60:start+64].hex() == 'd36e59e7'
                _, restored = load_floor(restart_server, after)
                assert comparable_floor(restored) == comparable_floor(closed)
                if case == 'progression':
                    check_fire_giants(restart_server, after)
            # Isolated combat test. Keep the unmodified approach for the earned-health branch below.
            check_native_floor(saved, '--check-twenty-seven-survival')
            controlled = bytearray(ready)
            assert controlled[148:152] == bytes((7, 0, 10, 0))
            controlled[148:152] = bytes((60, 0, 60, 0))
            survivor, _ = load_floor(server, bytes(controlled))
            cast = request(server, survivor + '/move', {'action': 1})
            assert cast['message'] == message
            check(cast['state'], (27, 35, 11, 38388, 33), '090e2a345a99bd190f732a83fc9fadfac3ef533ebefa156a075f1d9f892b8854')
            struck = request(server, survivor + '/save', binary_response=True)
            start = int.from_bytes(struck[12:14], 'little')
            assert struck[start+60:start+64].hex() == '990ff172'
            restarted, restored = load_floor(restart_server, struck)
            assert comparable_floor(restored) == comparable_floor(cast['state'])
            for base, game in ((server, survivor), (restart_server, restarted)):
                hit = request(base, game + '/move', {'action': 1})
                assert hit['message'].splitlines() == ['You miss the Abyss Fiend by a league!', 'Surtur burns you!',
                                                       'The Abyss Fiend hits you!', 'The Abyss Fiend hits you!']
                check(hit['state'], (27, 35, 11, 38463, -6), '035ca6066b2be364412a1b643da647ecb861ee48d6de10140dc73c1f4dcfffa2',
                      'Killed by an Abyss Fiend')
        again, restored = load_floor(restart_server, ready)
        assert comparable_floor(restored) == comparable_floor(step['state'])
        for base, game in ((server, walk), (restart_server, again)):
            cast = request(base, game + '/move', {'action': 1})
            assert cast['message'] == message
            check(cast['state'], (27, 35, 11, 36538 + 74 * turns, health), digest, 'Killed by The Demon Lord Surtur')
    step = request(server, resumed + '/move', {'action': 1})
    assert not step['message']
    check(step['state'], (27, 35, 11, 36538, 4), 'd9ab74ab2ab254fb3f9ad082293461647ae497fb5c81a0c300c9f5e428d70954')
    doorway = request(server, resumed + '/save', binary_response=True)
    offset = int.from_bytes(doorway[12:14], 'little')
    assert doorway[offset+60:offset+64].hex() == '561d25e6'
    for base, game in ((server, resumed), (restart_server, load_floor(restart_server, doorway)[0])):
        attack = request(base, game + '/move', {'action': 1})
        assert attack['message'].splitlines() == ['You missed the Abyss Fiend!'] + ['The Abyss Fiend hits you!'] * 2
        check(attack['state'], (27, 35, 11, 36613, -12), 'd95f29ec436e547fd4a62f20245714ddfde3d9f2dfa3f43a224c68a371f7f25d',
              'Killed by an Abyss Fiend')
    waiting, _ = load_floor(restart_server, doorway)
    interrupted = request(restart_server, waiting + '/move', {'action': 42})
    assert interrupted['message'].splitlines() == ['The Abyss Fiend hits you!'] * 2 + ['You are interrupted!']
    check(interrupted['state'], (27, 35, 11, 36588, -10), 'd9ab74ab2ab254fb3f9ad082293461647ae497fb5c81a0c300c9f5e428d70954',
          'Killed by an Abyss Fiend')
    retreat, _ = load_floor(restart_server, doorway)
    step = request(restart_server, retreat + '/move', {'action': 5})
    assert not step['message']
    check(step['state'], (27, 35, 12, 36575, 4), 'e0581cb49e1759f71b8fe5384387a140b0e9d4e58dff8fd00f3640e0f9e680fe')
    south = request(restart_server, retreat + '/save', binary_response=True)
    offset = int.from_bytes(south[12:14], 'little')
    assert south[offset+60:offset+64].hex() == 'dfdb8b4b'
    again, restored = load_floor(server, south)
    assert comparable_floor(step['state']) == comparable_floor(restored)
    frame = request(server, again + '/scene')['operations']
    assert frame == request(restart_server, retreat + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert len(draws) == 203 and hashlib.sha256(json.dumps(draws).encode()).hexdigest() == '709118b7f5028bbadf5fb88d8cc996abde0919cf2e5c696c44858e53d076aaef'
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (26, 6, 10, 35538, 3), '7009e7211cd7754720f96ae6e8ae6bbb9cbf7c5fa6083864752c349e0405549e')
    down = request(server, path + '/move', {'action': 10})['state']
    check(down, (27, 42, 38, 35575, 3), '211502610f260f5aa10dd108b95fd2f796305811ebb189f94ec33c8d376c6f60')


def check_twenty_six_descent(server, restart_server, path, check):
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (26, 39, 4, 31368, 5), '259a2a4bad238b35b88efb8abd5c599190e1179c3394ef89e5834a3ea5110c4e')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-twenty-six-entry')
    check_native_floor(saved, '--check-twenty-six-west')
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(restart_server, again + '/scene')['operations']
    assert frame == request(server, path + '/scene')['operations']
    draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored')] for op in frame]
    assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == 'c29cf88176b0c22e075937321a460aa942180c146860075391fa3f1493f9d650'
    messages = []
    for _ in range(3):
        south = request(restart_server, again + '/move', {'action': 5})
        messages.extend((south['message'] or '').splitlines())
    assert messages == ['You missed the Abyss Fiend!', 'The Abyss Fiend hits you!', 'The Abyss Fiend hits you!']
    check(south['state'], (26, 39, 6, 31517, -7), '5c1f1288d15290d4afe3678a8c26cd710949a6d7ce8fc965a5d6bb5fd98ba80d',
          'Killed by an Abyss Fiend')
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (25, 39, 7, 31405, 5), 'f8540b38c47f08056d97d217cfc0ef726e3b46b80b6b648e73848f71e4eef973')
    down = request(server, path + '/move', {'action': 10})['state']
    check(down, (26, 39, 4, 31442, 5), '05a2c4763c2e3c1b991c61c41b265af36333e4579537e6c92f38a97002eb84c8')
    walk, _ = load_floor(server, saved)
    for _ in range(4):
        west = request(server, walk + '/move', {'action': 6})
        assert not west['message']
    check(west['state'], (26, 35, 8, 31516, 5), '88c9c2e5b34e0d946d747a16683c2c92af1385831c8c990eca69e87efb9fc6c4')
    moved = request(server, walk + '/save', binary_response=True)
    offset = struct.unpack_from('<H', moved, 12)[0]
    assert moved[offset+60:offset+64].hex() == '554511fb'


def check_sixteen_descent(server, restart_server, fifteen, check):
    path, _ = load_floor(server, fifteen)
    for direction in '22222222222222287777778187887':
        stair = request(server, path + '/move', {'action': int(direction)})['state']
    check(stair, (15, 39, 7, 20426, 2), 'a6ce0c8a114d2afc443cac38be63dabac76640afed63a2774cfa15f806c8cc11')
    landing = request(server, path + '/move', {'action': 10})['state']
    check(landing, (16, 44, 13, 20451, 2), '0cadd749020c2c7c890b00b4c89c6bd4051d8d984d2da051a0f16d321f1f25a1')
    saved = request(server, path + '/save', binary_response=True)
    check_native_floor(saved, '--check-sixteen-entry')
    check_seventeen_descent(server, restart_server, saved, check)
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    # Original painter operation kinds, resources and rectangles on the same saves.
    for y, clock, digest in (
        (13, 20451, '1607cc32941a44d08a3ecb6db31363d92e83d3b45711ba956603d0db3b592b35'),
        (12, 20476, '8c3c1146fe9bd847feda3d75c9090c9555626aefd9e61c5a8686917c7c7523b6'),
        (11, 20501, '6a7a79d22ffb11195259c1c2335ef36e64dbef53340d637d0d95f0863b737c56'),
    ):
        if y != 13:
            step = request(restart_server, again + '/move', {'action': 1})['state']
            assert (step['x'], step['y'], step['clock']) == (44, y, clock)
            if y == 11:
                assert step['story']['page'] == 12
                assert request(restart_server, again + '/story/advance', {})['story'] is None
        frame = request(restart_server, again + '/scene')['operations']
        draws = [[op[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height')] for op in frame]
        assert hashlib.sha256(json.dumps(draws).encode()).hexdigest() == digest
    after = request(restart_server, again + '/save', binary_response=True)
    walk, _ = load_floor(server, after)
    for action in (1, 5):
        step = request(server, walk + '/move', {'action': action})['state']
        assert step['story'] is None
    check(step, (16, 44, 11, 20551, 2), '76955d336ed3fa9a843f7b668cefd406618055983985a0a29361aea4c8fc48a6')
    up = request(server, path + '/move', {'action': 9})['state']
    check(up, (15, 39, 7, 20476, 2), '42e36f25bca68eca43ff8e5ec47866347f09cd952946cdf8e9aa1f41eeea5678')
    back, _ = load_floor(restart_server, request(server, path + '/save', binary_response=True))
    down = request(restart_server, back + '/move', {'action': 10})['state']
    check(down, (16, 44, 13, 20501, 2), '7590aedbdb4c50532f225e6db08ffac484593501ac52ff76d1f5596b9a273731')


def check_fifteen_descent(restart_server, thirteen, check):
    for second, route, expected, digest, native in (
        (53, (3, 10), (15, 5, 50, 19576, 2), 'a8a8a9c39ae4b77b1e0a2eb5279d403e4766b40239017dec3ef303cc873f6a2c', '--check-fifteen-entry'),
        (17, (6, 6, 7, 8, 8, 10), (15, 37, 28, 19676, 2), '88fe6ebcdfe355329098cf7c864dc4c641f921513114f353b5e95774ae673629', '--check-fifteen-west'),
    ):
        process, server = start_server(f'1993-08-07T14:23:{second}Z')
        try:
            path, _ = load_floor(server, thirteen)
            for action in (8, 7, 10):
                landing = request(server, path + '/move', {'action': action})['state']
            if second == 17:
                check(landing, (14, 17, 15, 19526, 2), '6a478f41093200ee647cdd1fffa791f98e2d0a7d9b58651124141bed7f7f56ce')
                fight = request(server, path + '/move', {'action': 6})
                check(fight['state'], (14, 17, 15, 19576, 0), 'c3aee6b89f0f504f22a2fdb8c02ea39baab659c664c07798f8f25030ea8e8b86',
                      'Killed by a Carrion Creeper')
                assert fight['message'] == ('You missed the Barrow Wight!\n'
                                            'The Carrion Creeper attacks you 6 times and hits you 2 times!')
                # The western stair route starts on the earlier layout without the Wight.
                path, _ = load_floor(server, gzip.decompress(
                    Path(__file__).with_name('fixtures').joinpath('staff-legacy14-west.sav.gz').read_bytes()))
            for action in route:
                landing = request(server, path + '/move', {'action': action})['state']
            check(landing, expected, digest)
            frame = request(server, path + '/scene')['operations']
            saved = request(server, path + '/save', binary_response=True)
            check_native_floor(saved, native)
            again, restored = load_floor(restart_server, saved)
            assert comparable_floor(landing) == comparable_floor(restored)
            assert frame and request(restart_server, again + '/scene')['operations'] == frame
            if second == 17:
                check_sixteen_descent(server, restart_server, saved, check)
            if second == 53:
                walk, _ = load_floor(restart_server, saved)
                north = request(restart_server, walk + '/move', {'action': 1})['state']
                check(north, (15, 5, 49, 19601, 2), '27d47970a24e3ae03335fc90df63fe582cc0f2f5f89e85b476a03b72b727708c')

            # Reload with Level 15 inactive, then descend into its preserved cache.
            for action in (9, 10):
                state = request(server, path + '/move', {'action': action})['state']
                other = request(restart_server, again + '/move', {'action': action})['state']
                assert state['level'] == (14 if action == 9 else 15)
                assert state['clock'] == expected[3] + (25 if action == 9 else 50)
                assert comparable_floor(state) == comparable_floor(other)
                frame = request(server, path + '/scene')['operations']
                assert frame and request(restart_server, again + '/scene')['operations'] == frame
                saved = request(server, path + '/save', binary_response=True)
                again, restored = load_floor(restart_server, saved)
                assert comparable_floor(state) == comparable_floor(restored)
        finally:
            stop_server(process)


def check_fourteen_descent(server, restart_server, thirteen, check):
    path, _ = load_floor(server, thirteen)
    for action in (8, 7, 10):
        landing = request(server, path + '/move', {'action': action})['state']
    check(landing, (14, 19, 27, 19526, 2), 'ca46232bd5b35db5c365d82db498f276830bd8c13427e2c1e2ad8a57f74f61b1')
    saved = request(server, path + '/save', binary_response=True)
    offset = struct.unpack_from('<H', saved, 12)[0]
    assert saved[offset + 60:offset + 64].hex() == '419b25c8'
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    frame = request(server, path + '/scene')['operations']
    assert frame and request(restart_server, again + '/scene')['operations'] == frame

    # Retain the Creeper, glyph and cached return from the older generated layout.
    saved = gzip.decompress(Path(__file__).with_name('fixtures').joinpath('staff-legacy14.sav.gz').read_bytes())
    path, landing = load_floor(server, saved)
    check(landing, (14, 7, 23, 19526, 2), '75d15a9154ba93165c7b2bef51dc026881e295eaa118b93ad8757a29b877dda9')
    frame = request(server, path + '/scene')['operations']
    saved = request(server, path + '/save', binary_response=True)
    again, restored = load_floor(restart_server, saved)
    assert comparable_floor(landing) == comparable_floor(restored)
    assert frame and request(restart_server, again + '/scene')['operations'] == frame
    for actions, expected, digest, cause, message in (
        ((1, 1, 1), (14, 7, 21, 19626, 0), '710558459994496f9edec65762c2b2bcd574c34031dec24e216c8208ad616ca4',
         'Killed by a Carrion Creeper', 'You barely hit the Carrion Creeper.\nThe Carrion Creeper attacks you 6 times and hits you 1 time!'),
        ((5,), (14, 7, 24, 19551, -11), '7c39870ac8c524ced09e0cc0a1eaf16ee77172e932567a9929b8e8f399e4c76e',
         'Killed by a glyph of warding', 'You trigger a hidden glyph!'),
    ):
        encounter, _ = load_floor(restart_server, saved)
        for action in actions:
            step = request(restart_server, encounter + '/move', {'action': action})
        check(step['state'], expected, digest, cause)
        assert step['message'] == message
        assert request(restart_server, encounter + '/scene')['operations']
    walk, _ = load_floor(restart_server, saved)
    north = request(restart_server, walk + '/move', {'action': 1})['state']
    check(north, (14, 7, 22, 19551, 2), 'c11ee27f2d2e4c9d312e1706ee7d70471d11829662e3170b23aec2ab5a3c5e7a')

    for action, expected, digest in (
        (9, (13, 52, 47, 19551, 2), '69bfb6f8d134d7c67a4a4b855fe1c356abd507dc2cb120a389488adfa429793b'),
        (10, (14, 7, 23, 19576, 2), '6c70394ed1d0706b632a95bed209875f764ef486ea362052ac567028f665ccf1'),
    ):
        for host, game in ((server, path), (restart_server, again)):
            state = request(host, game + '/move', {'action': action})['state']
            check(state, expected, digest)
        frame = request(server, path + '/scene')['operations']
        assert frame and request(restart_server, again + '/scene')['operations'] == frame
        saved = request(server, path + '/save', binary_response=True)
        again, restored = load_floor(restart_server, saved)
        assert comparable_floor(state) == comparable_floor(restored)


def check_thirteen_descent(eleven, restart_server, check):
    process, server = start_server('1993-08-07T14:23:50Z')
    try:
        path, _ = load_floor(server, eleven)
        for actions, expected, digest in (
            ((5, 5, 5, 10), (12, 31, 31, 19251, 2), '736f0a75b487aab0f705e42a292fadde0ee43c419954b516c44ee934ee4f616a'),
            ((6, 7, 8, 8, 8, 8, 8, 10), (13, 54, 48, 19451, 2), 'd75f13dfeed7d41771e777a724d27134adb8fa8d955e22222a9c0296dbe21a52'),
        ):
            for action in actions:
                landing = request(server, path + '/move', {'action': action})['state']
            check(landing, expected, digest)
            frame = request(server, path + '/scene')['operations']
            saved = request(server, path + '/save', binary_response=True)
            again, restored = load_floor(restart_server, saved)
            assert comparable_floor(landing) == comparable_floor(restored)
            assert frame and request(restart_server, again + '/scene')['operations'] == frame

        blocked, _ = load_floor(restart_server, saved)
        bear = request(restart_server, blocked + '/move', {'action': 9})
        assert bear['message'] == 'The Brown Bear dodges your clumsy blow!'
        check(bear['state'], (13, 54, 48, 19501, 2), 'e9b396cb40552895e64b4c69d0d7e721186361f844f62a0a563a5aa8b3210192')

        check_fourteen_descent(server, restart_server, saved, check)
        check_fifteen_descent(restart_server, saved, check)

        # Draw the bear away and return to the cached Level 12.
        for host, game in ((server, path), (restart_server, again)):
            for action in (1, 1, 1, 6, 5, 4, 9):
                step = request(host, game + '/move', {'action': action})
            check(step['state'], (12, 24, 27, 19626, -1),
                  'd0ed6cec6d5cd769102237bf082f9497401bdb69de877225ac500806d956372c', 'Killed by a Gray Wolf')
            assert step['message'] == 'The Gray Wolf bites you!'
            assert request(host, game + '/scene')['operations']
    finally:
        stop_server(process)


def check_twelve_encounters(server, restart_server, twelve, check):
    path, _ = load_floor(server, twelve)
    for action in (6, 6, 7):
        result = request(server, path + '/move', {'action': action})
    assert result['message'] == 'The Tunnel Wight touches you!\nYou feel weaker!\nYou resist the attack!'
    weakened = result['state']
    check(weakened, (12, 38, 25, 19326, 2), '001318b6f1264ac3042db5d19e69d4ec307a0ed3c1372a777df80a59f604fded')
    assert base64.b64decode(weakened['attributes']) == bytes([45] * 4 + [44, 45, 45, 45])
    frame = request(server, path + '/scene')['operations']
    again, restored = load_floor(restart_server, request(server, path + '/save', binary_response=True))
    assert comparable_floor(restored) == comparable_floor(weakened)
    assert frame and request(restart_server, again + '/scene')['operations'] == frame
    for host, game in ((server, path), (restart_server, again)):
        for _ in range(6):
            step = request(host, game + '/move', {'action': 6})['state']
        check(step, (12, 32, 31, 19476, 2), '961f190afc830efe074bfdf1c97cd3e64b1cfbaf3d19caf7bf5d423f09e5e10e')
        assert step['attributes'] == weakened['attributes']


    # The isolated original actor dispatch confirms the stair attack. Complete
    # turns below exercise C# behaviour after the original allocator stalls.
    for actions, message, position, cause, digest in (
        ((42,), 'The Dust Elemental buffets you!\nYou are interrupted!',
         (41, 23, 19301, -14), 'Dust Elemental', '8c193d6c3f989cff436b6c4a89f4b1e341b4d5db00a6dd07357eb68eabac1b83'),
        ((9,), 'The Dust Elemental dodges your attack!\nThe Dust Elemental buffets you!',
         (41, 23, 19301, -3), 'Dust Elemental', '035a59fd7fffa9783573e749cb08cfc7fed00e8bd494a1297fda829953b0cdb3'),
        ((7, 3), 'You missed the Dust Elemental!\nThe Dust Elemental buffets you!',
         (40, 23, 19326, -12), 'Dust Elemental', '539a19227e555ad8d92d2c2a6a7147c0ee43e1000c68e3f43e86a0f60cc7a261'),
        ((5, 5, 5), 'You missed the Gruesome Troll!\nThe Gruesome Troll hits you!',
         (41, 25, 19351, -6), 'Gruesome Troll', '0c664389b360358d70cdc73ebb9687c4da6a61f501cfb2e79ecfa4af7af6b12f'),
        ((7, 7, 7), 'You missed the Tunnel Wight!\nThe Young Adult Green Dragon lashes you!\n'
         'The Young Adult Green Dragon tramples you!', (39, 23, 19351, -13), 'Young Adult Green Dragon',
         'd2a5e4d75bc05a80fe8fa370abc525bd071f4351156a5b508331eba5e687b9b1'),
    ):
        path, _ = load_floor(server, twelve)
        for action in actions:
            result = request(server, path + '/move', {'action': action})
        assert result['message'] == message
        check(result['state'], (12, *position), digest, 'Killed by a ' + cause)
        assert request(server, path + '/scene')['operations']


def check_fresh_ten(base, server, nine, check):
    for approach, health, message, cause, digest in (
        ([3], -4, 'The Shadow hits you!', 'Killed by a Shadow',
         'f6bef460a69ba6fb7eb3265344dfb032adba6c77a1365e3db63c1898a79fad03'),
        ([1, 4], -3, 'The Wild Dog bites you!', 'Killed by a Wild Dog',
         '872b1621c1da8f41db40b2421d95340eef472f02fed887f491dca70df90a1f57'),
        ([1, 5, 1, 5, 1, 4], 3, None, None,
         'ae213d8798d8789397e8393b051c02db2dd3ecc8be8af39c026a0f47d48df52a'),
    ):
        path, _ = load_floor(server, nine)
        for action in approach + [10]:
            result = request(server, path + '/move', {'action': action})
        assert result['message'] == message
        check(result['state'], (10, 51, 46, 10451 + len(approach) * 25, health), digest, cause)
        frame = request(server, path + '/scene')['operations']
    ten = request(server, path + '/save', binary_response=True)
    check_native_floor(ten, '--check-ten-entry')
    for action, y, digest in (
        (2, 45, '2e2e090b2bc083693ded9795296fc6ffa16e001a6067d88bee3fe8276386dac9'),
        (4, 47, '060c934616fcf074378c3d9cd4b6b12a144e0df7fc43c81a81b081c4be942d2a'),
    ):
        again, other = load_floor(base, ten)
        assert comparable_floor(other) == comparable_floor(result['state'])
        assert request(base, again + '/scene')['operations'] == frame
        move = request(base, again + '/move', {'action': action})
        assert move['message'] is None
        check(move['state'], (10, 52, y, 10626, 3), digest)
    for action, opening in (
        (3, 'You hit the Wild Dog in the leg!'),
        (7, 'The Shadow ignores your feeble flailings.'),
        (8, 'The Shadow ignores your feeble flailings.'),
    ):
        again, _ = load_floor(base, ten)
        hit = request(base, again + '/move', {'action': action})
        assert hit['message'] == opening + '\nThe Wild Dog bites you!\nThe Shadow hits you!'
        check(hit['state'], (10, 51, 46, 10651, -5), '895780a6ea46f2af81b982d9e797d7362fb3ffb73425d2060c5f221f5a59997d',
              'Killed by a Shadow')
    # A Walking Corpse occupies the trap. Its fatal reply precedes day rollover.
    again, _ = load_floor(base, ten)
    for action in (2, 2, 2, 1, 1, 8, 8):
        step = request(base, again + '/move', {'action': action})
    check(step['state'], (10, 52, 39, 10776, 3), 'ee29fa726fc6f136be8540bb56a76fc51633fa15b23f9136da24d3e771eb101a')
    hit = request(base, again + '/move', {'action': 7})
    assert hit['message'] == 'You hit the Walking Corpse!\nThe Walking Corpse hits you!'
    check(hit['state'], (10, 52, 39, 10826, -4), 'ba236d7b607bc811c2c927d6db0de5157c8956eb0719dc5f54347902c1663ae8',
          'Killed by a Walking Corpse')
    for direction, target in ((1, 'Gruesome Troll'), (3, 'Viper')):
        again, _ = load_floor(base, ten)
        request(base, again + '/move', {'action': 2})
        hit = request(base, again + '/move', {'action': direction})
        assert hit['message'] == (f'You hit the {target}!\nThe Viper poisons you!\n'
                                  'The Wild Dog attacks you 2 times and claws you 1 time!\nThe Wild Dog bites you!')
        check(hit['state'], (10, 52, 45, 10676, 0), '866f25326f968d63103ecafa2c38a9730853ec7e978e4f666e0faf0f9df6c065',
              'Killed by a Wild Dog')
    # The original marks poison death before regeneration restores one HP.
    again, _ = load_floor(base, ten)
    for action in (2, 2, 2, 8, 1, 1, 8):
        step = request(base, again + '/move', {'action': action})
    check(step['state'], (10, 52, 39, 10776, 3), '328793ab82de4c7474cd2ed64a0b2c0493ac13ed293a5761b583c8338938d506')
    poisoned = request(base, again + '/move', {'action': 8})
    assert poisoned['message'] == 'The Walking Corpse hits you!'
    check(poisoned['state'], (10, 51, 38, 10801, 1), '6ac09d8aaec2e82188e1341dae110ec8a8df9fc08ab01bebc00035d367273472',
          'Killed by a poison')
    try:
        request(base, again + '/move', {'action': 8})
    except RuntimeError as error:
        assert 'HTTP 409' in str(error) and 'A dead Episode Two character cannot move.' in str(error)
    else:
        raise AssertionError('Poison death allowed another move')
    # The stationary Slime attacks only when the player reaches the adjacent tile.
    again, _ = load_floor(base, ten)
    for action in [2, 2, 2, 1, 1] + [8] * 9:
        step = request(base, again + '/move', {'action': action})
    slime_map = 'bb0d6d5e59fe5bdbbb4ad2450d8407b2abff1d99bba5b69b8e6e326d63d05455'
    check(step['state'], (10, 45, 32, 10951, 2), slime_map)
    hit = request(base, again + '/move', {'action': 8})
    assert hit['message'] == 'The Slime hit you!\nYou are covered with acid!'
    check(hit['state'], (10, 44, 31, 10976, -6), slime_map, 'Killed by a Slime')
    again, _ = load_floor(base, ten)
    back = request(base, again + '/move', {'action': 9})
    assert back['message'] == 'The Gelatinous Glob hits you!'
    # Keep the follower at (38,5) instead of overwriting the resident Snake.
    check(back['state'], (9, 38, 2, 10626, 0), '0a9ef0ec8ae616eb61ce046de4251ba9fa508e2f361880aefcea3326a7f6243d',
          'Killed by a Gelatinous Glob')
    native = bytearray(base64.b64decode(back['state']['map']))
    native[(5 * 64 + 38) * 3 + 2] = 0
    assert hashlib.sha256(native).hexdigest() == '7beced2322fa0b4571beb11d970257fdb4ffcf0418f20eb93c5d4b47aaee367d'


def check_five_combat(base, server, five):
    path, _ = load_floor(server, five)
    for action in [2] * 5 + [3] + [4] * 3:
        state = request(server, path + '/move', {'action': action})['state']
    assert state['clock'] == 5526
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
        '750695c635b5b7d6e3ef55bfaefd1841d53bd9a1ebd46d65cc8e99e09229443a')
    loot = request(server, path + '/save', binary_response=True)
    check_native_floor(loot, '--check-five-loot')
    path, _ = load_floor(base, loot)
    request(base, path + '/scene')
    for _ in range(6):
        state = request(base, path + '/move', {'action': 4})['state']
    assert (state['x'], state['y'], state['clock'], state['health']) == (40, 27, 5676, 10)
    assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
        'd1ac8d8833247eec08e2dd94483eacc2d5508f3349155fb1bd0b3853d80baac1')
    missed = 'You missed the Wild Dog!\nThe Wild Dog bites you!'
    hit = 'You hit the Wild Dog!\nThe Wild Dog attacks you 2 times and claws you 2 times!'
    for tick, hp, message, digest in (
        (5726, 9, missed, '72ac04e22752b151fac09767e554b5b13e658ba8aff7a23c8bcc020257c2621f'),
        (5776, 2, hit, '2147d571ef7eae8b501b5feac37a71245b90156f244ddec35f16fc5b7995eff9'),
        (5826, -4, missed, '78ffa271acc7f42dce2259346904953e57ea4e847ff3d637c17bb2d45cd785b5'),
    ):
        saved = request(base, path + '/save', binary_response=True)
        base, server = server, base
        path, loaded = load_floor(base, saved)
        assert comparable_floor(loaded) == comparable_floor(state)
        assert request(base, path + '/scene')['operations']
        result = request(base, path + '/move', {'action': 4})
        assert result['message'] == message
        state = result['state']
        assert (state['clock'], state['health']) == (tick, hp)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
    assert state['deathReason'] == 'Killed by a Wild Dog'


def comparable_floor(state):
    # Actor and item heap handles are allocated anew by the loader.
    def object_key(obj):
        raw = base64.b64decode(obj['state'])
        return obj['index'], any(raw[:2]), any(raw[2:4]), raw[4:]
    return dict(state, objects=list(map(object_key, state['objects'])))


def load_floor(server, stream):
    game = request(server, '/api/2/games/load', stream, 'application/octet-stream')
    return '/api/2/games/' + game['id'], game['state']


def check_native_floor(stream, case):
    with tempfile.TemporaryDirectory() as directory:
        file = Path(directory) / 'floor.sav'
        file.write_bytes(stream)
        native = subprocess.check_output([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                          case, str(file)])
        result = json.loads(native)
        assert result['sha256'] == hashlib.sha256(stream).hexdigest()
        return result


def check_fresh_four(base, saved, clock):
    path, _ = load_floor(base, saved)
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

    check_native_floor(floor, '--check-fresh-four')

    process, server = start_server(clock)
    try:
        check_fresh_five(base, server, floor, fields)
        # A fresh ascent regenerates the smaller third floor over the wider fourth floor.
        climbed, _ = load_floor(server, floor)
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
        check_native_floor(upstairs, '--check-four-return')
        restored, other = load_floor(base, upstairs)
        assert request(base, restored + '/scene')['operations'] == frame
        # The Mace also receives a new heap handle.
        def without_ground_handles(state):
            return dict(comparable_floor(state), ground=[dict(item, handle=None) for item in state['ground']])
        assert without_ground_handles(other) == without_ground_handles(returned)
        check_return_moves(base, server, upstairs, fields)

        for action, message, x, tick, digest in (
            (3, 'You are barely missed by falling rocks!', 27, 5026,
             '7b92c8a93e7c39ad72b2688c75e64375f1b195dd99a589b5ed1499c1fe9b5128'),
            (42, 'You find a trap!', 26, 5601,
             'd1e15b217f54205dab3cb6ff439c8526fda540c52056808a382915627bd0b76f'),
        ):
            restarted, state = load_floor(server, floor)
            assert comparable_floor(state) == comparable_floor(arrival)
            assert request(server, restarted + '/scene')['operations'] == draws
            result = request(server, restarted + '/move', {'action': action})
            assert result['message'] == message
            state = result['state']
            assert (state['x'], state['y'], state['clock'], state['health']) == (x, 24, tick, 10)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
            if action == 3:
                assert comparable_floor(request(base, path + '/move', {'action': action})['state']) == comparable_floor(state)
            after = request(server, restarted + '/save', binary_response=True)
            restored, other = load_floor(base, after)
            assert comparable_floor(other) == comparable_floor(state)
            assert request(base, restored + '/scene')['operations'] == request(server, restarted + '/scene')['operations']
    finally:
        stop_server(process)


def check_fire_giants(base, after):
    # Disposable post-Surtur copy. Two northward attacks clear the Abyss Fiend.
    fixture = bytearray(after)
    fixture[148:152] = bytes((200, 0, 200, 0))
    fixture[170:172] = (100).to_bytes(2, 'little')
    game, _ = load_floor(base, bytes(fixture))
    for hp in (154, 114):
        assert request(base, game + '/move', {'action': 1})['state']['health'] == hp
    saved = request(base, game + '/save', binary_response=True)
    game, _ = load_floor(base, saved)
    # Original dispatcher from that cold save. Each giant occupies the loot square in turn.
    for clock, hp, attack, burns, hits, digest, random in (
        (38688, 71, 'You pound the Fire Giant until it stops moving.', 1, 4,
         'c724e038b29baabffc891dc7ce3d6ed753b5e01907de9b2dfc3a282e8160d666', '0f8954ec'),
        (38763, 11, 'You hit the Fire Giant!', 3, 2,
         '47c6f0e74b7091dc496d59a711e7f51840308f5cfdcdb6154999efb2f3b725fa', 'c1bead01'),
    ):
        result = request(base, game + '/move', {'action': 1})
        state = result['state']
        assert result['message'].splitlines() == (
            [attack, 'The Fire Giant falls dead with a mighty crash!'] +
            ['The Fire Elemental burns you!'] * burns + ['The Abyss Fiend hits you!'] * hits)
        assert (state['x'], state['y'], state['clock'], state['health']) == (35, 11, clock, hp)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        saved = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little')
        assert saved[offset+60:offset+64].hex() == random
        assert saved.count(bytes.fromhex('090840420f')) == 1


    # Reset only the controlled character's health and level in a separate copy.
    # Level 29 keeps the original dispatcher out of the spell selection dialog.
    fixture = bytearray(saved)
    fixture[148:152] = (311).to_bytes(2, 'little') + (500).to_bytes(2, 'little')
    fixture[156:158] = (29).to_bytes(2, 'little')
    branch, _ = load_floor(base, bytes(fixture))
    for clock, hp, digest, rng in (
        (38838, 274, '072a725b0597f474f2f4a4afd69b168adda8afaf3a01ef164e4761567c132d24', '7099106f'),
        (38913, 236, '8d66b44a9dab3a1e261a5a357fda8b84044a3fa678f0b8708af859a0babf18c2', 'a15ab2ba'),
        (38988, 195, '19d9aba005a4fa497c6a1ff3d852340772d072855e22f366ea0009e0993a89f3', '74ef3e0d'),
        (39063, 168, '7ba33239e0ad05d2ef1505e81446661aaa36591c40c44e412689c3e42aa5317e', 'd57ce9ec'),
        (39138, 131, '5574e36d545d6136a0b4c1b7b6784ac41dcfae647d4ea0ddb1db6715fbeede06', 'aeb47582'),
        (39175, 106, 'b667fcfd01be2119b0e2348660555a39c39ff93be22b89c5ca76223191e0c1fe', 'b5e25b96'),
    ):
        state = request(base, branch + '/move', {'action': 1})['state']
        assert (state['clock'], state['health']) == (clock, hp)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
        stream = request(base, branch + '/save', binary_response=True)
        offset = int.from_bytes(stream[12:14], 'little')
        assert stream[offset+60:offset+64].hex() == rng
    assert (state['x'], state['y']) == (35, 10)
    pickup = request(base, branch + '/items/get', {})
    assert pickup['messages'] == ['Large Bag', "There's no room in your Small Pack", 'Helm of Storms']
    stream = request(base, branch + '/save', binary_response=True)
    process, other = start_server()
    try:
        resumed, restored = load_floor(other, stream)
        for screen in (pickup['state'], restored):
            assert [item['name'] for item in screen['bag']] == ['Large Bag', 'Helm of Storms']
            assert [item['name'] for item in screen['ground']] == ['Large Wooden Shield']
            assert screen['map'] == state['map'] and screen['clock'] == 39175
        retry = request(other, resumed + '/items/get', {})
        assert retry['messages'] == ["There's no room in your Small Pack"]
        assert retry['state'] == restored
        assert request(other, resumed + '/save', binary_response=True).count(bytes.fromhex('090840420f')) == 1
        check_helm_return(other, stream)
    finally:
        stop_server(process)


def check_helm_return(base, stream):
    # Original dispatcher from the post-pickup save, including the doorway Necromancer.
    for fight in (False, True):
        game, _ = load_floor(base, stream)
        digest = hashlib.sha256()
        route = [5] * 3 + [4] * 3 + [5] * 19
        route += [3] + [5] * 4 + [4] * 4 + [1] * 4 if fight else [5]
        for action in route:
            result = request(base, game + '/move', {'action': action})
            state = result['state']
            row = (state['clock'], state['health'], state['x'], state['y'],
                   (result['message'] or '').splitlines(), hashlib.sha256(base64.b64decode(state['map'])).hexdigest())
            digest.update(json.dumps(row).encode())
        if not fight:
            assert state['deathReason'] == 'Killed by an Ancient White Dragon'
            assert digest.hexdigest() == '3983e8504bc4d8edb30de516a168fa3eac9341a0372c4c2e7ca4002b52128180'
            continue
        assert digest.hexdigest() == 'f07a5ab86a0d110732a481af124dc67ff0463aadc6b36a0f87cd85a8f21eaacd'
        assert (state['x'], state['y'], state['health'], state['clock']) == (42, 38, 37, 40657)
        # Original cached ascent, including the active map and random state.
        up = request(base, game + '/move', {'action': 9})['state']
        assert (up['level'], up['x'], up['y'], up['clock']) == (26, 6, 10, 40694)
        assert [item['name'] for item in up['bag']] == ['Large Bag', 'Helm of Storms']
        saved = request(base, game + '/save', binary_response=True)
        assert hashlib.sha256(base64.b64decode(up['map'])).hexdigest() == (
            '4b5d5ba8e963033c1049e4a1977d397c87e6a8847c3f0c8662c1e885c5d8741a')
        offset = int.from_bytes(saved[12:14], 'little')
        assert saved[offset+60:offset+64].hex() == '7d262d78'
        _, restored = load_floor(base, saved)
        assert restored['map'] == up['map']
        assert [item['name'] for item in restored['bag']] == ['Large Bag', 'Helm of Storms']
        check_helm_level_26(base, saved)


def check_helm_level_26(base, stream):
    game, _ = load_floor(base, stream)
    digest = hashlib.sha256()
    # Original dispatcher from the cold Level 26 save, including the RNG after every turn.
    for action in map(int, '4433332333222288'):
        result = request(base, game + '/move', {'action': action})
        state = result['state']
        saved = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little')
        row = (state['clock'], state['health'], state['x'], state['y'],
               (result['message'] or '').splitlines(), hashlib.sha256(base64.b64decode(state['map'])).hexdigest(),
               saved[offset+60:offset+64].hex())
        digest.update(json.dumps(row).encode())
        if state['clock'] == 40954:
            assert [item['name'] for item in state['ground']] == ['44 pieces of Gold']
            gold = saved
    assert digest.hexdigest() == '80182a1e6dedd2e6ad096098d974b430ac8b28b46dad448e63360bc0baa3a63b'
    assert (state['x'], state['y'], state['health']) == (15, 6, 14)
    check_helm_level_25(base, game)

    # Branch before leaving the dropped coins. The loaded pack already contains the helm.
    branch, _ = load_floor(base, gold)
    assert gold[1504:1506] == bytes((18, 3)) and gold[1522:1526] == bytes(4)
    pickup = request(base, branch + '/items/get', {})
    assert pickup['messages'] == ['44 pieces of Gold']
    assert hashlib.sha256(base64.b64decode(pickup['state']['map'])).hexdigest() == (
        'a236cd712f7c73ca3ef838279c3072ec210798882d1b74697ae58ed70deb1c9c')
    collected = request(base, branch + '/save', binary_response=True)
    assert collected[1522:1526] == (44).to_bytes(4, 'little')
    process, other = start_server()
    try:
        again, restored = load_floor(other, collected)
        assert not restored['ground']
        assert request(other, again + '/items/get', {})['messages'] == ['Floor is Empty!']
        assert request(other, again + '/save', binary_response=True)[1522:1526] == (44).to_bytes(4, 'little')
    finally:
        stop_server(process)


def check_helm_level_25(base, game):
    # The campaign cache already cleared the Old Blue Dragon's remembered row on the outbound trip.
    route = [9] + [1]*13 + [2] + [3]*39 + [5]*8 + [3]*8 + [5] + [6]*6 + [7]*8 + [8]*3 + [7]*7 + [6]*2
    digest = hashlib.sha256()
    process = None
    try:
        for action in route:
            result = request(base, game + '/move', {'action': action})
            state = result['state']
            saved = request(base, game + '/save', binary_response=True)
            offset = int.from_bytes(saved[12:14], 'little')
            row = (state['clock'], state['health'], state['x'], state['y'],
                   (result['message'] or '').splitlines(), hashlib.sha256(base64.b64decode(state['map'])).hexdigest(),
                   saved[offset+60:offset+64].hex())
            digest.update(json.dumps(row).encode())
            if state['clock'] == 44153:
                assert result['message'].splitlines() == ['A cloud of gas surrounds you!', 'You feel slower']
                auxiliary = int.from_bytes(saved[16:20], 'little')
                end = int.from_bytes(saved[20:24], 'little') - 256
                assert saved[auxiliary+12:end].hex() == '0100010016004000ceff00000000'
                process, base = start_server()
                game, restored = load_floor(base, saved)
                assert restored['map'] == state['map'] and restored['clock'] == 44153
        assert process is not None
        assert digest.hexdigest() == 'a9b39e41374075689d6a527ea3ccd842185405cf7d55a852c76bc76e865d5019'
        up = request(base, game + '/move', {'action': 9})['state']
        assert (up['level'], up['x'], up['y'], up['clock'], up['health']) == (24, 20, 44, 45453, 13)
        assert hashlib.sha256(base64.b64decode(up['map'])).hexdigest() == (
            'ed701f2448f6058dd339a266ccb3a2f48463fdd656284be5e4eac3206ff0c236')
        assert [item['name'] for item in up['bag']] == ['Large Bag', 'Helm of Storms']
        check_helm_ascent(base, request(base, game + '/save', binary_response=True))
    finally:
        if process is not None:
            stop_server(process)


def check_helm_ascent(base, stream):
    # Native cold loads at each landing. Compare every turn, including the cached population rolls.
    for level, route, expected in (
        (24, '434433333333333321112222218888119', 'ef54dd8260db47c96329f980a670be3709c0e430da2575f8311a62af4d60b842'),
        (23, '555554475555555444566673737373737379', '777b8c10d13c2526deb1d6e3e3eef93a983448713a2b345068949c10399c1d1b'),
        (22, '677777777666666765543333333333333333333333333333344444444432222221888119', 'b00506b52b53aad899e0dab5ec1e43fda2b794dce2fc0878343b5a2039b5d48a'),
        (21, '18777777777777777878777777379', '460825e3dcaf7b175edd6e38550a725c7a30b0640f42ba0a44c32f8e687aac1b'),
        (20, '43443333333333333211111121111111119', '756ac21ce7ce7b3aeb49c46d5add5d3ab79dc2aad67166e371e61b8f94183028'),
    ):
        stream, state = check_helm_floor(base, stream, level, route, expected)
    assert (state['clock'], state['health'], state['x'], state['y']) == (53895, 14, 19, 10)
    _, restored = load_floor(base, stream)
    assert comparable_floor(restored) == comparable_floor(state)

    # From the same Level 19 landing, compare two shorter routes with the original deaths.
    direct, _ = load_floor(base, stream)
    for _ in range(9):
        fatal = request(base, direct + '/move', {'action': 5})['state']
    assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (54228, -9, 'Killed by a Very Old Red Dragon')
    assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
        '712e482d55aec7d174c4d857faeb5dea3f182c1929729994876ac26a88018a37')

    south = '555755555555'
    short, landing = check_helm_floor(base, stream, 19, south + '15159',
        '23e66e8d44ca0675851b85a894b7f2b070cf356b8ffe07b815c642109051eef5')
    assert (landing['clock'], landing['health']) == (54600, 1)
    game, _ = load_floor(base, short)
    fatal = request(base, game + '/move', {'action': 1})['state']
    assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (54637, -13, 'Killed by a Hill Giant')
    assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
        'b19aa1017b1aa88bdc2c980e4460f847d1b5730c657221db291201343d4bafbb')

    # Recover by walking on the cleared corridor before facing both giants.
    recovered, landing = check_helm_floor(base, stream, 19, south + '15' * 159 + '9',
        '58e7165c4b57176365632cc9e7fb4856a5e873d09d8306a88214d36806512e35')
    assert (landing['clock'], landing['health']) == (64790, 11)
    seventeen, arrival = check_helm_floor(base, recovered, 18, '1119',
        '74984461258e53c1883c02e9fd553d067296e1731b5573b9bcd153f6b76c889d')
    assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == (64890, 1, 39, 7)
    _, restored = load_floor(base, seventeen)
    assert comparable_floor(restored) == comparable_floor(arrival)

    sixteen, arrival = check_helm_floor(base, seventeen, 17, '34434543333334666666777777778887777777669',
        '469338a64a7b8af4ad0a47982798b6b28df84e7bf6adafa844ba9b00c91ebb5a')
    assert (arrival['clock'], arrival['health']) == (65915, 2)
    game, _ = load_floor(base, sixteen)
    for _ in range(2):
        lethal = request(base, game + '/move', {'action': 4})
    fatal = lethal['state']
    assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (65990, 0, 'Killed by a Carrion Creeper')
    assert lethal['message'].splitlines() == [
        'You hit the Eerie Ghost!', 'The Eerie Ghost is destroyed!',
        'The Carrion Creeper attacks you 6 times and hits you 2 times!']
    assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
        '343b9287c492e00f0f286735f381095b6c9dfdec92ec090448ade7fefa53a191')

    fifteen, arrival = check_helm_floor(base, sixteen, 16, '34443444322322222222222222222228888111111111111112222229',
        'ff4497af36ac43c295f9d49e952da600aee04452b39be2958193440ed0bf3f57')
    assert (arrival['clock'], arrival['health']) == (67365, 5)
    fourteen, arrival = check_helm_floor(base, fifteen, 15, '344345433333346666666666666669',
        '6c2f850305bbcaaa2af937b6c8a2e2f1b0635f011716390d8d777febc2c76030')
    assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == (68115, 2, 5, 45)
    _, restored = load_floor(base, fourteen)
    assert comparable_floor(restored) == comparable_floor(arrival)

    stream = seventeen
    for level, route, expected in (
        (17, '34434543333334666666777777778887777777669', '469338a64a7b8af4ad0a47982798b6b28df84e7bf6adafa844ba9b00c91ebb5a'),
        (16, '34443444322322222222222222222228888111111111111112222229', 'ff4497af36ac43c295f9d49e952da600aee04452b39be2958193440ed0bf3f57'),
        (15, '344345433333346666666666666669', '6c2f850305bbcaaa2af937b6c8a2e2f1b0635f011716390d8d777febc2c76030'),
        (14, '443229', 'f8cf7c6ed65f277872a35818b89826adea3bf8a5d2010204662e6ad6eb866ba3'),
        (13, '3734' + '84' * 14 + '9', '0008984c693f641a0bcedc292e372771eb3eb38f0032597a9fd884d699c38fe0'),
    ):
        if level == 16:
            game, _ = load_floor(base, stream)
            for _ in range(2):
                lethal = request(base, game + '/move', {'action': 4})
            fatal = lethal['state']
            assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (65990, 0, 'Killed by a Carrion Creeper')
            assert lethal['message'].splitlines() == [
                'You hit the Eerie Ghost!', 'The Eerie Ghost is destroyed!',
                'The Carrion Creeper attacks you 6 times and hits you 2 times!']
            assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
                '343b9287c492e00f0f286735f381095b6c9dfdec92ec090448ade7fefa53a191')
        if level == 13:
            thirteen = stream
            # Vacating the bear's tile leaves two linked spare records in the live session.
            live, _ = load_floor(base, stream)
            request(base, live + '/move', {'action': 3})
            cold, _ = load_floor(base, request(base, live + '/save', binary_response=True))
            for action in (3, 4, 9):
                a, b = [request(base, game + '/move', {'action': action}) for game in (live, cold)]
                assert comparable_floor(a['state']) == comparable_floor(b['state'])
                assert a['message'] == b['message']
            fatal = a['state']
            assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (68390, -3, 'Killed by a Gray Wolf')
            assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
                'a985a05ac4916d478b54af037e36ea8bbec2807912211a91eac8d5e3fd173d87')
        stream, arrival = check_helm_floor(base, stream, level, route, expected)
    assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == (69140, 4, 24, 27)
    _, restored = load_floor(base, stream)
    assert comparable_floor(restored) == comparable_floor(arrival)

    # Both attack orders are fatal on the poisoned landing.
    for route, hp, cause, digest in (
        ('4', -1, 'Killed by a Viper', '32f410dfec0cdfd8a42e89d05b6aac3ae63f122547e0746442d0884fbfb417ca'),
        ('34', -7, 'Killed by a Dust Elemental', '0a02fb39141cff86bdae20d80edc75a3621896eed6c8fd8e7e5a2ebdb2885e0b'),
    ):
        game, _ = load_floor(base, stream)
        for action in map(int, route):
            state = request(base, game + '/move', {'action': action})['state']
        assert (state['health'], state['deathReason']) == (hp, cause)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest

    recovered, arrival = check_helm_floor(base, thirteen, 13, '3734' + '84' * 57 + '814' + '84' * 133 + '9',
        '7458a4cfb67f935719c0f1d9175a21492e634c137fcdd808441bdde0a11ef8c4')
    assert (arrival['clock'], arrival['health']) == (78040, 19)
    for route, expected, hp, cause, digest in (
        ('32443', 'f5e9d9671f153a0a4a649c17ef4d40407d1243a84d7dc08d5792c5c9a31cf65d',
         -5, 'Killed by an Evil Warrior', '7498f64f2e314f7daa96247be9121c05c89e44140ae2c9b64664b428be56ff18'),
        ('3242', '8ae08eb9eeabb5df4db0d2b1caaed672dc86679cd09ed613e9ecb106b0162ee6',
         0, 'Killed by a Shadow', '3444e4b1381d733582d9b58fd35fa77d1ca3bcdc209c6013ea9911464a4ae8ab'),
    ):
        before, _ = check_helm_floor(base, recovered, 12, route, expected, ascend=False)
        game, _ = load_floor(base, before)
        fatal = request(base, game + '/move', {'action': 4})['state']
        assert (fatal['health'], fatal['deathReason']) == (hp, cause)
        assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == digest

    # More recovery time changes which wandering creatures exhaust the map slots.
    rested, landing = check_helm_floor(base, thirteen, 13, '3734' + '84' * 57 + '814' + '84' * 253 + '9',
        '0a681c7bf7c183f129199fa92dfd22f8d91c73425817e2a84c61589b548bde20')
    assert (landing['clock'], landing['health']) == (84040, 29)
    before, _ = check_helm_floor(base, rested, 12, '32424',
        'fabfdeca8fc92180901d2bebf6d340d8831d6298fb74abde55872f1b34cffde3', ascend=False)
    game, _ = load_floor(base, before)
    fatal = request(base, game + '/move', {'action': 3})['state']
    assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (84340, -8, 'Killed by an Evil Warrior')
    assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
        '6072301d2d40a11f1f42a9762e45329075fbe0f9d216537f3d42c1ed2e6bc499')

    # Original dispatcher with the Episode II test clock, 1993-08-07 14:22:09 UTC.
    eleven, arrival = check_helm_floor(base, rested, 12, '46444433239',
        'd6f83e8f7baac84fb7161c5177f962903e76e9b031a3b501b81f526925980de7')
    assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == (84340, 26, 11, 14)
    _, restored = load_floor(base, eleven)
    for key in ('level', 'clock', 'health', 'x', 'y', 'map', 'bag'):
        assert restored[key] == arrival[key], key

    # The first Search misses the hidden door. The second reveals the east passage.
    route = [2, 2] + [3] * 13 + [4] + [3] * 13 + [42, 42] + [3] * 5 + [5] * 11 + [9]
    ten, arrival = check_helm_floor(base, eleven, 11, route,
        '80ccc3300b340bcafd266c509f10b921edcaaecd4524aa526c785d821ce6e6cb')
    assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == (86790, 22, 46, 49)
    _, restored = load_floor(base, ten)
    for key in ('level', 'clock', 'health', 'x', 'y', 'map', 'bag'):
        assert restored[key] == arrival[key], key

    nine, arrival = check_helm_floor(base, ten, 10, '1888243333333333343221119',
        '0e7a906a0125615af6d48a1010903abf2359a7dd670b3eeab883d90a39b73f49')
    assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == (87440, 22, 11, 14)
    # The Slime survives both hits. The second exchange crosses the day boundary.
    before, hurt = check_helm_floor(base, nine, 9, '223333',
        'b9e099f4b57ef02b3072f8b17a34e81153a604bd4018fbd7d736fdbd957b3e12', ascend=False)
    assert (hurt['clock'], hurt['health']) == (87640, 5)
    game, _ = load_floor(base, before)
    fatal = request(base, game + '/move', {'action': 3})['state']
    assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (87690, -1, 'Killed by a Goblin Fighter')
    assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
        '867f240307be828d254704c784701da42635df02d1316326a1f754873737318b')

    # Pass south of the Slime, cross the fire glyph and search the eastern wall.
    route = [3] * 6 + [2, 2] + [3] * 6 + [4] + [3] * 14 + [42, 42] + [3] * 5 + [5] * 11 + [9]
    eight, arrival = check_helm_floor(base, nine, 9, route,
        '3d6145735c8890656e3cfda4fb6a7a83cdb6ad12eb44990b84e7f4dd3b5273ee')
    assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == (89865, 18, 14, 11)
    check_native_floor(eight, '--check-eight-helm')
    route = [2, 2, 2, 3, 3, 42, 42] + list(map(int, '33444333323344')) + [42]
    before, interrupted = check_helm_floor(base, eight, 8, route,
        '92f0d4d412ba0ee5fdd71099827c33932176fa96958137917dfc5ab5165ca810', ascend=False)
    assert (interrupted['clock'], interrupted['health']) == (91640, 5)
    game, _ = load_floor(base, before)
    fatal = request(base, game + '/move', {'action': 42})['state']
    assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (91690, 0, 'Killed by an Evil Warrior')
    assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
        '14792df33e489079fb38c8627d14274e00717bdd990defe8f4a50ddb36018208')

    # The empty Intelligence glyph record must disappear before Search and reload.
    route = [2, 2, 2, 3, 3, 42, 3, 3, 4, 4, 4] + [3] * 9 + [42]
    before, interrupted = check_helm_floor(base, eight, 8, route,
        '243b843e79fd08af2b1abb43dc022bc7abe0419a746df1b2b51f400e62455f95', ascend=False)
    assert base64.b64decode(interrupted['map'])[3 * (64 * 11 + 32) + 2] == 0
    game, _ = load_floor(base, before)
    fatal = request(base, game + '/move', {'action': 42})['state']
    assert (fatal['clock'], fatal['health'], fatal['deathReason']) == (91090, -4, 'Killed by an Evil Warrior')
    assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
        'cb57639825008e89f6274132a89dfeb04344f6688c3363cf86401ebb8e819c15')

    # The other Level 9 stair bypasses the interrupted searches. Reload on every floor.
    stream = nine
    for level, route, expected, landing in (
        (9, '33333322333333433333333333333ss333335555555555556667777777777776555555555566666666433333333333333323244445559',
         'f25df8f8f1ee6de84e314fb3cc413a87aa0cede3cd29e08ad1519d986f19543a', (91415, 15, 43, 14)),
        (8, '6666666645555433333444s5666655577777777777787777777777776667777777775555559',
         'd1bbb6e6118bca5bc95f82618f2da248c77622d45e09b74189270ca53f0c9bbd', (93940, 19, 11, 14)),
        (7, '33333322333333433333333333333ss33333555555555559',
         '76fc12f56a87082794ad226ae3b55e6a841af08382b5a84ed683b9592df3cde4', (96365, 10, 54, 3)),
        (6, '79', 'a9a28a49844ad7bec3f7c0caeee097825f6be8ade3103b471c7042d1e0f2adf6', (96415, 10, 4, 31)),
        (5, '55555543324ss334444433333333332221111111111222234443333322219',
         'd7b1541f4c5c92ea42e70a3875781b9f87352c62dd0012e2402088730299a165', (99140, 14, 2, 37)),
        (4, '23444443333333333333333333333333349',
         '6324cb95fcfa79d5fd5c4b63942152e6a32c1970c9272e4365832fb65cdd45fd', (100015, 15, 24, 46)),
        (3, '1122119', 'afc507cedb5ab102157ca072a51ca59058cf134d83ace421d025ba468c07e123', (100215, 16, 9, 14)),
    ):
        actions = [42 if key == 's' else int(key) for key in route]
        stream, arrival = check_helm_floor(base, stream, level, actions, expected)
        assert (arrival['clock'], arrival['health'], arrival['x'], arrival['y']) == landing
    _, restored = load_floor(base, stream)
    for key in ('level', 'clock', 'health', 'x', 'y', 'map', 'bag'):
        assert restored[key] == arrival[key], key

    # Return from the controlled Surtur fight with the actual carried Helm and story flags.
    corridor, _ = check_helm_floor(base, stream, 2, '433' + '5' * 9,
        'ffd77cc337acb4769c15fcc8c705fcc9eaaa427541173aec07e8bfc0f6848a42')
    town, _ = check_helm_floor(base, corridor, 1, '4' * 39,
        '381e36dcaf2bc7253713f87cd7224460458a07d8266fc1b6ffea4fdf585a49e2')
    approach, _ = check_helm_floor(base, town, 0, '5' * 15 + '3' * 8 + '5' * 8,
        '722f76382d5cdea32237753a53e181957fb71d89d1806f63389720947f5f12a8', ascend=False)
    assert approach[222:224] == bytes((1, 0))
    game, _ = load_floor(base, approach)
    visit = request(base, game + '/move', {'action': 8})['state']
    assert (visit['clock'], visit['health'], visit['x'], visit['y']) == (102315, 19, 27, 22)
    assert visit['story']['page'] == 25 and not visit['story']['hasNext']
    assert hashlib.sha256(visit['story']['text'].encode('latin1')).hexdigest() == (
        '75dff68c5a8800485f244339c2542ebd54082d288cb2fcfe81ec6890a182ebdc')
    closed = request(base, game + '/story/advance', {})
    assert closed['story'] is None
    saved = request(base, game + '/save', binary_response=True)
    assert saved[222:224] == bytes((1, 1))
    check_native_floor(saved, '--check-helm-town')
    process, cold = start_server()
    try:
        resumed, restored = load_floor(cold, saved)
        assert comparable_floor(restored) == comparable_floor(closed)
        assert [item['name'] for item in restored['bag']] == ['Large Bag', 'Helm of Storms']
        again = request(cold, resumed + '/save', binary_response=True)
        assert again[222:224] == bytes((1, 1))
        assert again[int.from_bytes(again[12:14], 'little')+60:][:4].hex() == '20496bac'
    finally:
        stop_server(process)

    # Leave the keep after restart. The rebuilt throne room still has the first greeting.
    corridor, _ = check_helm_floor(base, again, 0, '4' + '1' * 8 + '7' * 8 + '1' * 15,
        '798da5bd2d50709c6e443136a786820eaa957586d9ff4914faa9214db6a289f0', destination=1)
    dungeon, _ = check_helm_floor(base, corridor, 1, '8' * 39,
        'e21796d492c3c123f126a56082fe8a79b6bff203d616263d4afdcfd26af7b804', destination=2)
    throne, _ = check_helm_floor(base, dungeon, 2, '1' * 19 + '7' * 8,
        '1b4b93d3704bfd24271cbece1b201c2158738ebd39e5869f8388e3e756e56ea5', ascend=False)
    game, _ = load_floor(base, throne)
    greeting = request(base, game + '/move', {'action': 7})['state']
    assert greeting['story']['page'] == 3 and greeting['clock'] == 104790
    assert request(base, game + '/story/advance', {})['story'] is None
    assert request(base, game + '/move', {'action': 3})['state']['x'] == 4
    visit = request(base, game + '/move', {'action': 7})['state']
    assert (visit['clock'], visit['health'], visit['x'], visit['y']) == (104840, 23, 3, 5)
    assert visit['story']['page'] == 26 and not visit['story']['hasNext']
    assert hashlib.sha256(visit['story']['text'].encode('latin1')).hexdigest() == (
        'b9b7ea6324e083d336115eea75c4b8ff5e0491f9cbe3522100464fdc554adf94')
    closed = request(base, game + '/story/advance', {})
    assert closed['story'] is None
    final = request(base, game + '/save', binary_response=True)
    assert final[222:225] == bytes((1, 1, 1))
    check_native_floor(final, '--check-helm-shade')
    process, cold = start_server()
    try:
        resumed, restored = load_floor(cold, final)
        assert comparable_floor(restored) == comparable_floor(closed)
        assert [item['name'] for item in restored['bag']] == ['Large Bag', 'Helm of Storms']
        assert request(cold, resumed + '/save', binary_response=True)[222:225] == bytes((1, 1, 1))
    finally:
        stop_server(process)

    # Earlier diagnostic landing before the dragon pursuit correction.
    alternate = gzip.decompress((Path(__file__).parent / 'fixtures/level20-dragons.sav.gz').read_bytes())
    assert hashlib.sha256(alternate).hexdigest() == 'c46f21141fc64786d8d95ab0998ce8c47bfb64b47a665c7444dc8de6c635bf1e'
    _, fought = check_helm_floor(base, alternate, 20, '4344333333333333321111112211111111119', 'ccc4a47d7a78b6aed497cc19140304ce19b8d904997d37578947a97a20dbfa9c')
    assert (fought['clock'], fought['health'], fought['x'], fought['y']) == (54045, 15, 19, 10)


def check_helm_floor(base, stream, level, route, expected, *, ascend=True, destination=None):
    game, start = load_floor(base, stream)
    assert start['level'] == level
    digest = hashlib.sha256()
    for action in map(int, route):
        result = request(base, game + '/move', {'action': action})
        state = result['state']
        stream = request(base, game + '/save', binary_response=True)
        offset = int.from_bytes(stream[12:14], 'little')
        row = (state['clock'], state['health'], state['x'], state['y'],
               (result['message'] or '').splitlines(), hashlib.sha256(base64.b64decode(state['map'])).hexdigest(),
               stream[offset+60:offset+64].hex())
        digest.update(json.dumps(row).encode())
        if state['clock'] == 47453:
            branch, _ = load_floor(base, stream)
            fatal = request(base, branch + '/move', {'action': 5})['state']
            assert fatal['deathReason'] == 'Killed by a Horned Devil' and fatal['health'] == -9
        if state['clock'] == 48603:
            assert result['message'] == 'You feel faster'
        if state['clock'] == 52526:
            branch, _ = load_floor(base, stream)
            fatal = request(base, branch + '/move', {'action': 9})['state']
            assert fatal['deathReason'] == 'Killed by an Ice Devil' and fatal['health'] == -1
            assert hashlib.sha256(base64.b64decode(fatal['map'])).hexdigest() == (
                '48c853e278e69b6c12e0ecd0c1108c4f9cf66c42c369137b4c59a844325bf26c')
    assert digest.hexdigest() == expected, level
    assert state['level'] == (destination if destination is not None else level - int(ascend))
    assert [item['name'] for item in state['bag']] == ['Large Bag', 'Helm of Storms']
    if level == 21:
        assert (state['clock'], state['health'], state['x'], state['y']) == (52637, 12, 20, 44)
    return stream, state


def check_shade_returns(base, path):
    # Branch from page 3 without changing the game that continues down the stairs.
    game, _ = load_floor(base, request(base, path + '/save', binary_response=True))
    assert request(base, game + '/move', {'action': 3})['state']['x'] == 4
    first = request(base, game + '/save', binary_response=True)
    hashes = {
        5: '376e96fbae0f54d28cda4d814fd37b2c3a6af06fc7bbb99659e497093c81ebcd',
        26: 'b9b7ea6324e083d336115eea75c4b8ff5e0491f9cbe3522100464fdc554adf94',
    }

    def visit(server, saved, page, helm=False):
        if helm:
            # Controlled inventory predicate only, matching the native slot probe.
            assert saved[1125:1129] == bytes.fromhex('050a204e')
            saved = saved[:1125] + bytes((9, 8)) + saved[1127:]
        branch, before = load_floor(server, saved)
        result = request(server, branch + '/move', {'action': 7})
        state = result['state']
        assert (state['x'], state['y'], state['clock']) == (3, 5, before['clock'] + 25)
        story = state['story']
        if page:
            assert story['page'] == page and not story['hasNext']
            assert hashlib.sha256(story['text'].encode('latin1')).hexdigest() == hashes[page]
            assert request(server, branch + '/story/advance', {})['story'] is None
        else:
            assert story is None and result['message'] == 'The shade ignores you.'
        after = request(server, branch + '/save', binary_response=True)
        assert after[201] == 1 and after[203] == (1 if page == 5 else saved[203])
        assert after[224] == int(helm)
        return after

    warned = visit(base, first, 5)
    greeted = visit(base, first, 26, helm=True)
    process, other = start_server()
    try:
        restored, _ = load_floor(other, greeted)
        assert request(other, restored + '/save', binary_response=True)[224] == 1
        restored, _ = load_floor(other, warned)
        assert request(other, restored + '/move', {'action': 3})['state']['x'] == 4
        repeat = request(other, restored + '/save', binary_response=True)
        visit(other, repeat, None)
        visit(other, repeat, 26, helm=True)
    finally:
        stop_server(process)


def check_victory_keep(base, path):
    # Isolate the original keep dispatcher (1070:2921) without awarding a campaign win.
    saved = request(base, path + '/save', binary_response=True)
    copy = bytearray(saved)
    copy[222] = 1  # DS:4e4c, Surtur defeated
    game, _ = load_floor(base, bytes(copy))
    state = request(base, game + '/move', {'action': 8})['state']
    assert (state['level'], state['x'], state['y'], state['clock']) == (0, 27, 22, 26)
    story = state['story']
    assert story['page'] == 25 and not story['hasNext']
    assert hashlib.sha256(story['text'].encode('latin1')).hexdigest() == (
        '75dff68c5a8800485f244339c2542ebd54082d288cb2fcfe81ec6890a182ebdc')
    closed = request(base, game + '/story/advance', {})
    assert closed['story'] is None
    after = request(base, game + '/save', binary_response=True)
    assert after[222:224] == bytes((1, 1)) and after[200] == saved[200]
    process, other = start_server()
    try:
        resumed, restored = load_floor(other, after)
        assert comparable_floor(restored) == comparable_floor(closed)
        assert request(other, resumed + '/save', binary_response=True)[222:224] == bytes((1, 1))
    finally:
        stop_server(process)


def check_market(base):
    # CASTLE2 segment 14 offset 1b44, in stock order after this exact market walk.
    prices = {
        0: [15750, 2520, 1050, 15750, 6300, 13650, 2520, 3675, 2730, 525, 525, 525, 525, 105, 5460, 3150, 105],
        1: [3240, 4320, 2160, 108, 432, 43200, 13392, 1512, 1944, 108, 2160],
        2: [2080, 1040, 416, 2600, 26, 26, 26, 10400, 52, 26, 52, 52, 312],
        3: [428, 5350, 5350, 1605, 1070, 1605, 1070, 4280, 2140, 5350, 1605, 1070, 856, 428, 1070],
        4: [440, 1100, 7590, 3410, 3685, 7480, 7480, 8140, 11000, 11000, 11000, 3850, 3850, 3850, 3850],
        6: [16200, 2592, 1080, 10800, 6480, 1080, 1080, 3780, 2592, 2592, 5940, 1080, 108, 108, 108, 108, 3780],
        7: [3180, 4240, 2120, 477, 11660, 3180, 3180, 477, 424, 15688, 13144],
        8: [4240, 1272, 3816, 26, 26, 26, 26, 37, 26, 1060, 26, 318, 106],
        9: [416, 5200, 1560, 416, 1560, 416, 1664, 1560, 624, 1560, 1664, 1664, 3744, 1560, 3744],
        10: [5750, 2300, 1380, 1150, 6842, 6325, 6325, 8165, 8165, 11500, 11500, 11500, 8050, 4025, 8050],
    }
    game = '/api/2/games/' + request(base, '/api/2/games', {'attributes': [60, 60, 60, 50]})['id']
    visited = {}
    for action in '33333' + '11555511' + '33311555511' * 4 + '1155':
        state = request(base, game + '/move', {'action': int(action)})['state']
        if state['y'] not in (21, 25):
            assert state['merchant'] is None
            continue
        shop = state['merchant']
        assert (shop['carried'], shop['bank']) == (0, 0)
        key = shop['type']
        names = [item['name'] for item in shop['stock']]
        assert all(names) and names and shop['name']
        assert [item['price'] for item in shop['stock']] == prices[key], key
        assert visited.setdefault(key, names) == names
        request(base, game + '/scene')
        game, restored = load_floor(base, request(base, game + '/save', binary_response=True))
        assert restored['merchant']['name'] == shop['name']
        assert [item['name'] for item in restored['merchant']['stock']] == names
        assert [item['price'] for item in restored['merchant']['stock']] == prices[key]
    assert sorted(visited) == [0, 1, 2, 3, 4, 6, 7, 8, 9, 10]
    # Keep Level 2 live. Reloading there changes the map object allocation order.
    gate = [7]*17 + [1]*7 + [8, 7, 7] + [8]*5 + [1]*10
    corridor = [8]*15 + [7] + [8]*23 + [1]
    for action in gate + corridor + [1]*19 + [7]*9:
        state = request(base, game + '/move', {'action': action})['state']
    assert state['story']['page'] == 3
    request(base, game + '/story/advance', {})
    for action in [3]*9 + [5]*10 + [7]*3 + [1, 10]:
        state = request(base, game + '/move', {'action': action})['state']
    assert (state['level'], state['x'], state['y'], state['clock']) == (3, 28, 23, 4901)
    _, restored = load_floor(base, request(base, game + '/save', binary_response=True))
    assert restored['map'] == state['map'] and restored['clock'] == 4901


def check_town_signs(base):
    fresh = request(base, '/api/2/games', {'attributes': [60, 60, 60, 50]})
    game = '/api/2/games/' + fresh['id']
    saved = request(base, game + '/save', binary_response=True)
    for side in ('west', 'east'):
        exit_turns = check_native_floor(saved, f'--check-{side}-sign')['turns']
        assert exit_turns[-1][1:] == [51, 39, 651]
        branch = request(base, '/api/2/games', {'attributes': [60, 60, 60, 50]})
        path = '/api/2/games/' + branch['id']
        for action, x, y, tick in exit_turns:
            state = request(base, path + '/move', {'action': action})['state']
            assert (state['x'], state['y'], state['clock']) == (x, y, tick)
        assert state['level'] == 1
    turns = check_native_floor(saved, '--check-town-signs')['turns']
    assert turns[-1][1:] == [46, 24, 901]
    for action, x, y, tick in turns:
        result = request(base, game + '/move', {'action': action})
        state = result['state']
        assert (state['x'], state['y'], state['clock'], result['message']) == (x, y, tick, None)
        assert state['map'] == fresh['state']['map'] and state['objects'] == fresh['state']['objects']
        if tick == 901:
            assert state['sign'] == "Vigdis Hallstein's Scroll and Potion"
        if tick == 176:
            assert not state['sign']
        if tick == 151:
            assert state['sign'] == "Steinthor Thorlaksson's House of Magic"
            saved = request(base, game + '/save', binary_response=True)
            game, restored = load_floor(base, saved)
            assert (restored['x'], restored['y'], restored['clock']) == (34, 22, tick)
            assert restored['sign'] == state['sign']
            request(base, game + '/scene')


def check_opening_resistance(base, town):
    def comparable(state):
        # Inventory handles are rebound on load, including the equipped amulet.
        return dict(comparable_floor(state), equipment=[dict(item, handle=bool(item["handle"])) for item in state["equipment"]])

    approach = [step['action'] for step in town['approachActions']] + [town['connectorAction']]
    corridor = [8] * 15 + [7] + [8] * 23 + [1]
    shade = fixture('level-two-story-event')
    for level in (0, 1):
        for spell in (21, 22):
            fresh = request(base, '/api/2/games', {'attributes': [60, 60, 60, 50]})
            game = '/api/2/games/' + fresh['id']
            if level:
                for action in approach:
                    request(base, game + '/move', {'action': action})
            cast = request(base, game + '/spells/cast', {'index': spell})
            saved = request(base, game + '/save', binary_response=True)
            game, state = load_floor(base, saved)
            assert comparable(state) == comparable(cast['state'])
            for action in ([] if level else approach) + corridor + shade['routeActions'] + [7]:
                state = request(base, game + '/move', {'action': action})['state']
            assert state['story']['page'] == 3
            request(base, game + '/story/advance', {})
            for action in shade['descent']['routeActions']:
                request(base, game + '/move', {'action': action})
            if level == 0 and spell == 21:
                stairs = request(base, game + '/save', binary_response=True)
                control, _ = load_floor(base, stairs)
                assert request(base, control + "/move", {"action": 10})["state"]["level"] == 3
                # First expiry timer and Acid counter in the saved player blocks.
                for offset in (int.from_bytes(stairs[16:18], 'little'), 128 + 128 + 80 + 6):
                    invalid = bytearray(stairs)
                    invalid[offset] += 2
                    altered, _ = load_floor(base, invalid)
                    try:
                        request(base, altered + '/move', {'action': 10})
                    except RuntimeError as error:
                        assert 'HTTP 409' in str(error) and 'level-two descent' in str(error)
                    else:
                        raise AssertionError('Inconsistent resistance admitted at the Shade stairs')
            state = request(base, game + '/move', {'action': 10})['state']
            assert (state['level'], state['clock'], state['mana']) == (3, 3001, 7)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
                '16855732ca0d767817825057a4526c1b2219777dad69aafce2643fafcf9bd723')
            saved = request(base, game + '/save', binary_response=True)
            end = int.from_bytes(saved[16:18], 'little')
            assert saved[end-4:end].hex() == 'c48bf018'
            assert saved[end:end+10] == struct.pack('<5H', 6 + level, spell + 17, 65535, 0, 0)
            assert comparable(load_floor(base, saved)[1]) == comparable(state)


def check_fixed_area_search(layout="staff"):
    town = fixture('level-transition')
    clock = {"staff": "2026-10-25T10:20:30.400Z", "lit": "1993-08-07T14:22:09+00:00",
             "background": "1993-08-07T14:22:33+00:00", "blocked": "1993-08-07T14:22:00+00:00"}[layout]
    process, base = start_server(clock)
    try:
        if layout == "staff":
            check_town_signs(base)
            check_market(base)
            check_opening_resistance(base, town)
        game = request(base, '/api/2/games', {'attributes': [45] * 4})
        path = '/api/2/games/' + game['id']
        if layout == "blocked":
            check_victory_keep(base, path)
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
            # Town and the first corridor predate the C2R1 random-state extension.
            offset = int.from_bytes(saved[12:14], 'little')
            assert saved[offset:offset + 2] == bytes((1, 0))
            assert saved[offset + 48:offset + 64] == b'C2F1' + bytes(12)
            legacy = bytearray(saved)
            legacy[offset] = 0
            legacy[offset + 48:offset + 52] = bytes(4)
            previous, restored = load_floor(base, bytes(legacy))
            assert comparable_floor(restored) == comparable_floor(game['state'])
            assert request(base, previous + '/save', binary_response=True) == request(
                base, path + '/save', binary_response=True)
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
        if layout == "blocked":
            check_shade_returns(base, path)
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


def check_route(steps, restart_level_two=False, restart_stair=False, *, mixed_edge=False, bat_arrival=False):
    shade = fixture('level-two-story-event')
    stairs = fixture('level1-stair-route')
    corridor = stairs["actions"] if steps == 77 else [8] * 15 + [1, 5] * ((steps - 39) // 2) + [7] + [8] * 23
    delta = (len(stairs['actions']) - len(corridor)) * 25
    town = fixture('level-transition')
    clock = '2026-12-19T10:40:15Z' if mixed_edge else '2026-10-25T10:20:30.400Z'
    if bat_arrival:
        clock = '2026-12-20T12:56:52Z'
    process, base = start_server(clock)
    try:
        game = request(base, '/api/2/games', {'attributes': [60, 60, 60, 50] if mixed_edge or bat_arrival else [45] * 4})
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
            if mixed_edge or bat_arrival:
                assert comparable_floor(loaded["state"]) == comparable_floor(state)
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
        if bat_arrival:
            # C# corridor fallback. CASTLE2 resumed the downloaded floor for these three moves.
            assert (state['level'], state['x'], state['y'], state['clock']) == (3, 30, 15, 2951)
            arrival = restart()
            assert bytes.fromhex('0a60050005004b3200000f0000008f0b0000010001ff070cffff') in arrival
            for action, tick, rng, digest in (
                (4, 2976, 'b0bf2c45', '7f06366659db9fbd9086aaa1c952e2191eb1c65a1b2f5e23b924aff52efa04a0'),
                (4, 3001, '080007a1', 'bf8df21d4c691ec795f1e05f213624ababe28b41fba11d6e692edf5b7f195346'),
                (3, 3026, '080007a1', '2cfb8aa31721616ac4c47a6be77744d500d0741531191408735b789caa8fb1aa'),
            ):
                state = move(action)['state']
                assert (state['clock'], state['health'], state['mana']) == (tick, 11, 5)
                assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == digest
                save = request(base, path + '/save', binary_response=True)
                offset = int.from_bytes(save[12:14], 'little') + 60
                assert save[offset:offset+4].hex() == rng
            return
        if mixed_edge:
            assert (state['level'], state['x'], state['y'], state['clock']) == (3, 12, 9, 2951)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
                'f3eb0e64c4efadc89f15d91926a5ac8c13f4a44949ace0c433e732c97e2cd6a1')
            restart()
            return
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


def check_trapdoor_thief():
    # CASTLE2 Level 9 east twice, DOS clock at the published-build failure.
    original = (ROOT / 'evidence/ghidra/episode-2-application-save-active-level-9.bin').read_bytes()
    process, server = start_server('2026-12-15T01:24:57Z')
    try:
        path, _ = load_floor(server, original)
        for messages in (['You trigger a hidden glyph!', 'You feel slower'],
                         ['You fall through a trap door!', 'You feel a tug on your purse']):
            request(server, path + '/scene')
            result = request(server, path + '/move', {'action': 3})
            assert result['message'].splitlines() == messages
        state = result['state']
        assert tuple(state[k] for k in ('level', 'x', 'y', 'clock', 'health')) == (10, 35, 27, 2125, 3)
        assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == (
            '87c2e1769628ad3bc20376973e63e4d408d4ecba47b1fa96dfbfe9c2d48b7703')
        frame = request(server, path + '/scene')['operations']
        saved = request(server, path + '/save', binary_response=True)
        offset = int.from_bytes(saved[12:14], 'little') + 60
        assert saved[offset:offset + 4].hex() == '15c140d9'
        # Compare the native thief record after 1088:03e0 except for the relocated heap handles.
        thief = bytes.fromhex('0001240024004b3256610f0100004d080000010001ff1c23ffff000054610000000002000081')
        assert saved.count(thief[:8]) == 1
        start = saved.index(thief[:8])
        assert saved[start + 10:start + 28] == thief[10:28]
        assert saved[start + 30:start + 38] == thief[30:]
    finally:
        stop_server(process)
    process, server = start_server()
    try:
        again, restored = load_floor(server, saved)
        assert comparable_floor(restored) == comparable_floor(state)
        assert request(server, again + '/scene')['operations'] == frame
    finally:
        stop_server(process)


def check_trapdoor_scenes():
    # Original 1088:03e0 draw lists after the Level 9 trapdoor, including
    # the two terrain-33 symbols and the inactive species-0 clock update.
    original = (ROOT / 'evidence/ghidra/episode-2-application-save-active-level-9.bin').read_bytes()
    fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
    for second, x, y, map_hash, draws_hash, actions, tick, count in (
        (20, 9, 55, 'b27768c5ffaa570c055f110d0b219e6a0be37730dd2561c140a6b223cc89e4c5',
         'fc840001c82fa55d69cf3d3a183ad2da6cbe43762df83c03526f095a5cfdc95d', (4, 2), 2101, 75),
        (54, 20, 7, '697f4b5b8d443fd10f4d4d2b04dc250f3401ba81ba7fb4e82347678ddafb7723',
         'c63f5d5d1c2b8c9b4a2cd39b650277f2aa2267366b08ff53f4fb9516c862c456', (4, 2), 2101, 75),
        # Two east moves trigger the slowing glyph before the trapdoor.
        (5, 50, 9, '5a90452091b35f46dfcdc97716524883d0882623232d678155d22c73c385c4e6',
         '2bf141f9e317b67d5d3e080c6e51416de1a5f64eff9286ef963bc78f2ef06ee5', (3, 3), 2125, 78),
        (43, 37, 26, '2d86058137e5fd97cdaba24659bc7044785e08bed7f398c6bafcf00f6bf31acc',
         'faebb3ba55647b43ba508c9a7b94e554646d0fc22f771f5fea99efe0acc6cb77', (3, 3), 2125, 80),
    ):
        minute = '2026-12-14T21:02' if actions == (3, 3) else '2026-12-13T12:13'
        process, server = start_server(f'{minute}:{second:02d}Z')
        try:
            path, _ = load_floor(server, original)
            for action in actions:
                result = request(server, path + '/move', {'action': action})
            state = result['state']
            assert tuple(state[k] for k in ('level', 'x', 'y', 'clock')) == (10, x, y, tick)
            assert hashlib.sha256(base64.b64decode(state['map'])).hexdigest() == map_hash
            frame = request(server, path + '/scene')['operations']
            draws = [[op[key] for key in fields] for op in frame]
            assert len(draws) == count
            assert hashlib.sha256(json.dumps(draws, separators=(',', ':')).encode()).hexdigest() == draws_hash
            saved = request(server, path + '/save', binary_response=True)
        finally:
            stop_server(process)
        process, server = start_server()
        try:
            again, restored = load_floor(server, saved)
            if second == 43:
                # The native landing has one potion. Its heap address changes on reload.
                for floor in (state, restored):
                    assert [item['name'] for item in floor['ground']] == ['A Potion']
                    assert floor['ground'][0]['handle'] > 0
                    floor['ground'][0]['handle'] = True
            assert comparable_floor(restored) == comparable_floor(state)
            assert request(server, again + '/scene')['operations'] == frame
        finally:
            stop_server(process)


if __name__ == '__main__':
    check_trapdoor_thief()
    check_trapdoor_scenes()
    check_fixed_area_search()
    check_fixed_area_search("lit")
    check_fixed_area_search("blocked")
    check_fixed_area_search("background")
    check_route(39, mixed_edge=True)
    check_route(39, bat_arrival=True)
    for steps in (39, 59, 77):
        uninterrupted = check_route(steps)
        resumed = check_route(steps, restart_level_two=True)
        assert resumed == uninterrupted, f"Level 2 restart changed the {steps}-step Staff save"
        at_stair = check_route(steps, restart_stair=True)
        assert at_stair == uninterrupted, f"Stair restart changed the {steps}-step Staff save"

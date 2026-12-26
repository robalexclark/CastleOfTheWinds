"""Build and smoke-test the published app using only the supplied executables."""
import gzip
import hashlib
import json
import os
import shutil
import socket
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def request(base, path, body=None):
    data = body if isinstance(body, bytes) or body is None else json.dumps(body).encode()
    req = urllib.request.Request(base + path, data=data,
                                 headers={'Content-Type': 'application/octet-stream' if isinstance(body, bytes) else 'application/json'} if data else {})
    try:
        with urllib.request.urlopen(req, timeout=10) as response:
            return response.status, response.read()
    except urllib.error.HTTPError as error:
        return error.code, error.read()


with tempfile.TemporaryDirectory(prefix='cotw-distribution-') as temporary:
    base_dir = Path(temporary)
    publish, source = base_dir / 'publish', base_dir / 'game-files'
    for episode, name in ((1, 'CASTLE1.EXE'), (2, 'CASTLE2.EXE')):
        folder = source / f'castle{episode}'
        folder.mkdir(parents=True)
        shutil.copy2(ROOT.parent / 'castwind' / f'castle{episode}' / name, folder / name)

    subprocess.run(['dotnet', 'publish', str(ROOT), '-c', 'Release', '-p:GameDistribution=true',
                    '-o', str(publish)], check=True, cwd=ROOT)
    assemblies = [(publish / name).read_bytes() for name in ('CastleOfTheWinds.dll', 'CastleOfTheWinds.Engine.dll')]
    oracle_paths = (ROOT / 'evidence/ghidra').glob('episode-2-*-oracle.json.gz')
    for oracle in oracle_paths:
        if any(oracle.read_bytes() in assembly for assembly in assemblies):
            raise AssertionError(f'Development oracle shipped in distribution: {oracle.name}')

    with socket.socket() as listener:
        listener.bind(('127.0.0.1', 0))
        port = listener.getsockname()[1]
    base = f'http://127.0.0.1:{port}'
    env = os.environ | {'CASTLE_HTTP_URL': base, 'COTW_DEV_STEP_STATE': '1',
                        'DOTNET_USE_POLLING_FILE_WATCHER': '1', 'Logging__LogLevel__Default': 'Warning'}
    def launch():
        return subprocess.Popen(['dotnet', str(publish / 'CastleOfTheWinds.dll'), '--source', str(source)],
                                cwd=base_dir, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    def wait_ready():
        for _ in range(100):
            if process.poll() is not None:
                raise RuntimeError(f'Published process exited with status {process.returncode}')
            try:
                assert request(base, '/api/episodes')[0] == 200
                break
            except OSError:
                time.sleep(0.1)
        else:
            raise RuntimeError('Published server did not become ready')

    process = launch()
    try:
        wait_ready()
        assert request(base, '/play.html')[0] == 200
        status, player = request(base, '/api/games', {'attributes': [45] * 4, 'female': False})
        assert status == 200 and json.loads(player)['state']['area'] == 0
        status, _ = request(base, f"/__dev/games/{json.loads(player)['id']}/step-state")
        assert status == 404, 'Development step-state endpoint shipped'
        status, episode_two = request(base, '/api/2/games', {'attributes': [45] * 4})
        assert status == 200
        episode_two_id = json.loads(episode_two)['id']
        state_before = request(base, f'/api/2/games/{episode_two_id}')[1]
        status, town = request(base, f'/api/2/games/{episode_two_id}/scene')
        assert status == 200 and len(json.loads(town)['operations']) == 1341, town[:200]
        assert request(base, f'/api/2/games/{episode_two_id}')[1] == state_before
        town_route = [1] * 7 + [8, 7, 7] + [8] * 5 + [1] * 10
        for index, action in enumerate(town_route):
            if index in (0, 7):
                path = f'/api/2/games/{episode_two_id}'
                prior = json.loads(request(base, path)[1])['state']
                status, town_save = request(base, path + '/save')
                assert status == 200, town_save[:200]
                assert json.loads(request(base, path)[1])['state'] == prior
                if index == 0:
                    saved = base_dir / 'town.sav'
                    saved.write_bytes(town_save)
                    subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                    '--check-fresh-town', str(saved)], check=True)
                    offset = int.from_bytes(town_save[12:14], 'little')
                    assert town_save[offset + 56:offset + 64] == bytes(8)
                else:
                    process.terminate()
                    process.wait(timeout=10)
                    process = launch()
                    wait_ready()
                status, loaded = request(base, '/api/2/games/load', town_save)
                assert status == 200, loaded[:200]
                episode_two_id = json.loads(loaded)['id']
                resumed = json.loads(loaded)['state']
                for snapshot in (prior, resumed):
                    # Native reload allocates new handles. Compare each description on its slot.
                    for item in snapshot['equipment']:
                        if item['handle']:
                            item['details'] = snapshot['itemDetails'].pop(str(item['handle']))
                        item['handle'] = bool(item['handle'])
                for key in prior:
                    assert resumed[key] == prior[key], key
            status, step = request(base, f'/api/2/games/{episode_two_id}/move', {'action': action})
            assert status == 200 and json.loads(step)['moved'], step[:200]
        status, fresh = request(base, f'/api/2/games/{episode_two_id}/scene')
        assert status == 200 and len(json.loads(fresh)['operations']) == 689, fresh[:200]
        crossings = [([1, 5], town), ([5, 1], fresh)] * 2 + [([5], town), ([1], fresh)] * 4 + [([5], town)]
        for actions, expected in crossings:
            for action in actions:
                status, step = request(base, f'/api/2/games/{episode_two_id}/move', {'action': action})
                assert status == 200 and json.loads(step)['moved'], step[:200]
            status, returned_save = request(base, f'/api/2/games/{episode_two_id}/save')
            assert status == 200, (len(json.loads(step)["state"]["objects"]),returned_save[:200])
            status, loaded = request(base, '/api/2/games/load', returned_save)
            assert status == 200, loaded[:200]
            episode_two_id = json.loads(loaded)['id']
            assert json.loads(loaded)['state']['map'] == json.loads(step)['state']['map']
            status, returned = request(base, f'/api/2/games/{episode_two_id}/scene')
            assert status == 200, returned[:200]
            assert json.loads(returned)['operations'][:-1] == json.loads(expected)['operations'][:-1]
        assert len(json.loads(returned)['scene']['objects']) == 11
        save = (ROOT / 'evidence/ghidra/episode-2-application-save-page15.bin').read_bytes()
        status, loaded = request(base, '/api/2/games/load', save)
        assert status == 200, loaded
        path = '/api/2/games/' + json.loads(loaded)['id']
        status, reloaded = request(base, path + '/scene')
        assert status == 200 and json.loads(town)['operations'][:-1] == json.loads(reloaded)['operations'][:-1]
        for y in (39, 38):
            status, step = request(base, path + '/move', {'action': 1})
            assert status == 200 and json.loads(step)['moved'], step
            status, scene = request(base, path + '/scene')
            assert status == 200, scene[:200]
            draws = json.loads(scene)['operations']
            assert len(draws) == 635 and (draws[-1]['x'], draws[-1]['y']) == (51 * 32, y * 32)
        status, loaded = request(base, "/api/2/games/load", save)
        path = "/api/2/games/" + json.loads(loaded)["id"]
        descent = [8] * 15 + [7] + [8] * 23 + [1]
        for action in [1] + descent:
            status, step = request(base, path + "/move", {"action": action})
            assert status == 200 and json.loads(step)["moved"], step[:200]
        with gzip.open(ROOT / 'evidence/ghidra/episode-2-level2-scene-oracle.json.gz') as stream:
            frames = json.load(stream)['frames']
        hallway = [1] * 9 + [7] * 7 + [3] * 13 + [7] * 6 + [1] * 10
        def check_frame(i):
            status, scene = request(base, path + '/scene')
            assert status == 200, scene[:200]
            draws2 = json.loads(scene)['operations']
            expected = frames[i]['operations']
            assert len(draws2) == len(expected), (i, len(draws2), len(expected))
            for draw, native in zip(draws2, expected):
                assert not draw['mirrored'] and len(native) in (6, 8)
                assert [draw[k] for k in ('kind', 'resourceId', 'x', 'y', 'width', 'height',
                                          'patternOriginX', 'patternOriginY')] == native + [0] * (8 - len(native)), (i, draw, native)
        for i, action in enumerate([None, *hallway]):
            if action is not None:
                status, step = request(base, path + '/move', {'action': action})
                assert status == 200 and json.loads(step)['moved'], step[:200]
            check_frame(i)
        encounter = [7, 7] + [1] * 5 + [7] + [5] * 5
        status, loaded = request(base, '/api/2/games/load', save)
        assert status == 200
        path = '/api/2/games/' + json.loads(loaded)['id']
        for action in [1] + descent + hallway[:16]:
            status, step = request(base, path + '/move', {'action': action})
            assert status == 200 and json.loads(step)['moved'], step[:200]
        for i, action in enumerate(encounter[:9], 1):
            status, step = request(base, path + '/move', {'action': action})
            assert status == 200 and json.loads(step)['moved'], step[:200]
            state = json.loads(step)['state']
            assert state['clock'] == 1475 + i * 25
            assert state['health'] == (3 if i >= 3 else 10)
            status, scene = request(base, path + '/scene')
            assert status == 200, scene[:200]
            ogre = [op for op in json.loads(scene)['operations'] if op['resourceId'] == 318]
            expected_tile = (2, 14) if i <= 5 else (3, 13) if i <= 8 else (2, 12)
            assert ogre and all((op["x"], op["y"]) == tuple(v * 32 for v in expected_tile) for op in ogre)
        for i, outcome in enumerate(['missed', 'hit', 'missed', 'hit', 'missed'], 1):
            status, step = request(base, path + '/move', {'action': 5})
            assert status == 200, step[:200]
            turn = json.loads(step)
            expected = f'You {outcome} the Huge Ogre!'
            if i in (2, 3):
                expected += '\nThe Huge Ogre missed you!'
            if i == 5:
                expected += '\nThe Huge Ogre hits you!'
            assert not turn['moved'] and turn['message'] == expected, step[:200]
            state = turn['state']
            assert state["health"] == [3, 4, 4, 4, -4][i - 1]
            if i == 2:
                status, checkpoint = request(base, path + '/save')
                assert status == 200 and json.loads(request(base, path)[1])['state'] == state
                saved = base_dir / 'level-two.sav'
                saved.write_bytes(checkpoint)
                subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                '--check-level-two-resume', str(saved)], check=True)
                process.terminate()
                process.wait(timeout=10)
                process = launch()
                wait_ready()
                offset = int.from_bytes(checkpoint[12:14], 'little')
                assert checkpoint[offset + 56:offset + 60] == b'C2R1'
                original_layout = checkpoint[:offset + 56] + bytes(8) + checkpoint[offset + 64:]
                assert request(base, '/api/2/games/load', original_layout)[0] == 200
                corrupt = bytearray(checkpoint)
                corrupt[offset + 11] ^= 1
                assert request(base, '/api/2/games/load', bytes(corrupt))[0] == 400
                status, loaded = request(base, '/api/2/games/load', saved.read_bytes())
                assert status == 200, loaded[:200]
                path = '/api/2/games/' + json.loads(loaded)['id']
                resumed = json.loads(loaded)['state']
                for key in ('clock', 'level', 'x', 'y', 'health', 'mana', 'attributes', 'map'):
                    assert resumed[key] == state[key], key
                assert request(base, path + '/scene')[0] == 200
                assert request(base, path + '/save')[0] == 200
            assert (state['x'], state['y'], state['clock']) == (2, 11, 1700 + 50 * i)
        assert state['deathReason'] == 'Killed by a Huge Ogre'
        status, blocked = request(base, path + '/move', {'action': 5})
        assert status == 409 and b'dead Episode Two character' in blocked
        assert json.loads(request(base, path)[1])['state'] == state
        status, fresh_game = request(base, '/api/2/games', {'attributes': [45] * 4})
        assert status == 200
        path = '/api/2/games/' + json.loads(fresh_game)['id']
        for index, action in enumerate(town_route + descent + hallway[:16], 1):
            status, step = request(base, path + '/move', {'action': action})
            assert status == 200 and json.loads(step)['moved'], step[:200]
            if index in (len(town_route), len(town_route) + 23):
                status, checkpoint1 = request(base, path + '/save')
                assert status == 200, checkpoint1[:200]
                if index == len(town_route):
                    saved = base_dir / 'fresh-level-one.sav'
                    saved.write_bytes(checkpoint1)
                    subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                    '--check-fresh-corridor', str(saved)], check=True)
                status, loaded = request(base, '/api/2/games/load', checkpoint1)
                assert status == 200, loaded[:200]
                path = '/api/2/games/' + json.loads(loaded)['id']
                assert json.loads(loaded)['state']['map'] == json.loads(step)['state']['map']
        for i, action in enumerate(encounter, len(hallway) + 1):
            status, step = request(base, path + '/move', {'action': action})
            assert status == 200 and json.loads(step)['moved'], step[:200]
            if i == 48:
                status, checkpoint2 = request(base, path + '/save')
                assert status == 200, checkpoint2[:200]
                saved = base_dir / 'fresh-level-two.sav'
                saved.write_bytes(checkpoint2)
                subprocess.run([sys.executable, str(ROOT / 'analysis/check_episode_two_application_save.py'),
                                '--check-fresh-encounter', str(saved)], check=True)
                process.terminate()
                process.wait(timeout=10)
                process = launch()
                wait_ready()
                status, loaded = request(base, '/api/2/games/load', saved.read_bytes())
                assert status == 200, loaded[:200]
                path = '/api/2/games/' + json.loads(loaded)['id']
                assert json.loads(loaded)['state']['map'] == json.loads(step)['state']['map']
            check_frame(i)
        # CASTLE2 1088:03e0 after loading each active-floor fixture, with mirrored blits normalized.
        frames = []
        fields = ('kind', 'resourceId', 'x', 'y', 'width', 'height', 'mirrored', 'patternOriginX', 'patternOriginY')
        for level in range(5, 21):
            suffix = {5: 'floor', 6: 'level-six'}.get(level, f'level-{level}')
            original = ROOT / f'evidence/ghidra/episode-2-application-save-active-{suffix}.bin'
            status, loaded = request(base, '/api/2/games/load', original.read_bytes())
            assert status == 200 and json.loads(loaded)['state']['level'] == level, (level, loaded[:200])
            path = '/api/2/games/' + json.loads(loaded)['id']
            status, scene = request(base, path + '/scene')
            assert status == 200, (level, scene[:200])
            frames.append([[op[k] for k in fields] for op in json.loads(scene)['operations']])
        digest = hashlib.sha256(json.dumps(frames, separators=(',', ':')).encode()).hexdigest()
        assert digest == 'c95f6a22e54a49af775d68913238f3ac40b15809880b993394f66e16bd9ea742', digest
        print(json.dumps({'result': 'PASS clean published build', 'gameFiles': ['castle1/CASTLE1.EXE',
                      'castle2/CASTLE2.EXE'], 'developmentOraclesEmbedded': False,
                      'developmentStepEndpoint': 404, 'episodeOneCreated': True,
                      'activeFloorDrawsSha256': digest, 'episodeTwoTownDraws': 1341, 'freshLevelOneDraws': 689, 'stairReturns': 7, 'importedLevelOneDraws': len(draws), 'levelTwoResumeBytes': len(checkpoint), 'levelTwoFrames': len(hallway) + 1 + len(encounter)}))
    finally:
        process.terminate()
        try:
            process.wait(timeout=5)
        except subprocess.TimeoutExpired:
            process.kill()
            process.wait()

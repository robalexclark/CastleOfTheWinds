"""Build and smoke-test the published app using only the supplied executables."""
import json
import os
import shutil
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def request(base, path, body=None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(base + path, data=data,
                                 headers={'Content-Type': 'application/json'} if data else {})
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
    assembly = (publish / 'CastleOfTheWinds.dll').read_bytes()
    oracle_paths = (ROOT / 'evidence/ghidra').glob('episode-2-*-oracle.json.gz')
    for oracle in oracle_paths:
        if oracle.read_bytes() in assembly:
            raise AssertionError(f'Development oracle shipped in distribution: {oracle.name}')

    with socket.socket() as listener:
        listener.bind(('127.0.0.1', 0))
        port = listener.getsockname()[1]
    base = f'http://127.0.0.1:{port}'
    env = os.environ | {'CASTLE_HTTP_URL': base, 'COTW_DEV_STEP_STATE': '1',
                        'DOTNET_USE_POLLING_FILE_WATCHER': '1', 'Logging__LogLevel__Default': 'Warning'}
    process = subprocess.Popen(['dotnet', str(publish / 'CastleOfTheWinds.dll'), '--source', str(source)],
                               cwd=base_dir, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        for _ in range(100):
            if process.poll() is not None:
                raise RuntimeError(f'Published process exited with status {process.returncode}')
            try:
                assert request(base, '/api/episodes')[0] == 200
                break
            except OSError:
                time.sleep(0.1)
        assert request(base, '/play.html')[0] == 200
        status, player = request(base, '/api/games', {'attributes': [45] * 4, 'female': False})
        assert status == 200 and json.loads(player)['state']['area'] == 0
        status, _ = request(base, f"/__dev/games/{json.loads(player)['id']}/step-state")
        assert status == 404, 'Development step-state endpoint shipped'
        status, episode_two = request(base, '/api/2/games', {'attributes': [45] * 4})
        assert status == 200
        episode_two_id = json.loads(episode_two)['id']
        state_before = request(base, f'/api/2/games/{episode_two_id}')[1]
        status, refusal = request(base, f'/api/2/games/{episode_two_id}/scene')
        assert status == 409 and b'1088:03e0' in refusal, refusal
        assert request(base, f'/api/2/games/{episode_two_id}')[1] == state_before
        print(json.dumps({'result': 'PASS clean published build', 'gameFiles': ['castle1/CASTLE1.EXE',
                      'castle2/CASTLE2.EXE'], 'developmentOraclesEmbedded': False,
                      'developmentStepEndpoint': 404, 'episodeOneCreated': True,
                      'episodeTwoSceneRefused': '1088:03e0'}))
    finally:
        process.terminate()
        try:
            process.wait(timeout=5)
        except subprocess.TimeoutExpired:
            process.kill()
            process.wait()

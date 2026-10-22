"""Load and serve native constructor saves for generated levels12–20 over HTTP.

This exercises the public application-save import and scene endpoints on every
deep floor. It deliberately does not claim a floor walk: native saves do not
carry the player position, so restored sessions start at the constructor's
default position. Stairs are compared to the constructor map and a blocked
move is checked for atomic refusal.
"""
import gzip
import json
import os
import urllib.error
import urllib.request
from pathlib import Path

BASE = os.environ.get('CASTLE_HTTP_BASE', 'http://127.0.0.1:5080')
ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / 'CastleOfTheWinds' / 'evidence' / 'ghidra'
with gzip.open(EVIDENCE / 'dungeon-constructor-episode-1.json.gz', 'rt') as stream:
    constructors = json.load(stream)['traces']


def request(path, body=None, content_type='application/json', expected=200):
    data = None if body is None else (body if isinstance(body, bytes) else json.dumps(body).encode())
    req = urllib.request.Request(BASE + path, data=data, headers={'Content-Type': content_type} if data is not None else {})
    try:
        with urllib.request.urlopen(req) as response:
            status, payload = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, payload = error.code, error.read()
    assert status == expected, (path, status, payload[:500])
    return json.loads(payload) if payload else None


loaded_levels = 0
for level in range(12, 21):
    fixture_path = EVIDENCE / f'application-save-generated-level{level}-episode-1.json'
    fixture = json.loads(fixture_path.read_text())
    trace = [entry for entry in constructors if entry['level'] == level and entry['seed'] == fixture['seed']]
    assert len(trace) == 1, (level, 'constructor trace')
    original = bytes.fromhex(trace[0]['after']['data'])
    native_map = original[0xce2:0xce2 + 0x3000]
    assert len(native_map) == 0x3000, level
    native_terrain = [native_map[index * 3] for index in range(64 * 64)]
    up = [(index % 64, index // 64) for index, terrain in enumerate(native_terrain) if terrain == 18]
    down = [(index % 64, index // 64) for index, terrain in enumerate(native_terrain) if terrain == 19]
    assert len(up) == 2, (level, 'up stairs', up)
    assert len(down) == (0 if level == 20 else 2), (level, 'down stairs', down)

    save = (EVIDENCE / f'application-save-generated-level{level}-episode-1.bin').read_bytes()
    start = request('/api/games/load', save, 'application/octet-stream')
    prefix = '/api/games/' + start['id']
    state = request(prefix)['state']
    scene = request(prefix + '/scene')['scene']
    assert state['area'] == level and state['clock'] == 12345678 and state['deathReason'] is None, (level, state)
    assert (scene['width'], scene['height']) == (64, 64)
    assert scene['start'] == {'x': 24, 'y': 39}
    assert [cell['terrain'] for cell in scene['cells']] == native_terrain, (level, 'terrain')
    assert len(scene['objects']) == fixture['restoration']['mapObjectsCompared'], (level, 'objects')
    assert [(state['x'], state['y'])] == [(24, 39)], (level, 'restored position')

    first_scene = json.dumps(scene, sort_keys=True)
    before = json.dumps(state, sort_keys=True)
    moved = request(prefix + '/move', {'action': 1})
    assert moved['message'] == 'That way is blocked.' and (moved['x'], moved['y']) == (24, 39), (level, 'blocked move')
    assert moved['clock'] == 12345678 and moved['health'] == state['health'], (level, 'blocked mutation')
    assert json.dumps(request(prefix)['state'], sort_keys=True) == before, (level, 'state after refusal')
    assert json.dumps(request(prefix + '/scene')['scene'], sort_keys=True) == first_scene, (level, 'scene after refusal')
    loaded_levels += 1

print(f'HTTP loaded and served {loaded_levels} native deep-level constructor saves with exact terrain, object counts, stair metadata and blocked-move atomicity; floor walking is not claimed.')

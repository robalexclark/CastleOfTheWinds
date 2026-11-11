"""Check a public Episode I save across an application-process restart."""
import json
import os
import runpy
import socket
import struct
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DLL = ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll'
SOURCE = ROOT.parent / 'castwind'
TEST_NOW = '1993-08-07T14:22:09+00:00'


def port():
    with socket.socket() as listener:
        listener.bind(('127.0.0.1', 0))
        return listener.getsockname()[1]


def start_server():
    address = f'http://127.0.0.1:{port()}'
    environment = os.environ | {'CASTLE_HTTP_URL': address, 'COTW_DEV_STEP_STATE': '1',
                                'COTW_TEST_NOW': TEST_NOW, 'Logging__LogLevel__Default': 'Warning',
                                'DOTNET_USE_POLLING_FILE_WATCHER': '1'}
    process = subprocess.Popen(['dotnet', str(DLL), '--source', str(SOURCE)], cwd=ROOT,
                               env=environment, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    for _ in range(100):
        if process.poll() is not None:
            raise RuntimeError(f'HTTP server exited with status {process.returncode}')
        try:
            request(address, '/api/episodes')
            return process, address
        except (OSError, RuntimeError):
            time.sleep(0.1)
    process.terminate()
    process.wait(timeout=5)
    raise TimeoutError('HTTP server did not become ready')


def request(base, path, body=None, content_type='application/json', binary_response=False):
    data = body
    if content_type == 'application/json' and body is not None:
        data = json.dumps(body).encode()
    headers = {'Content-Type': content_type} if data is not None else {}
    req = urllib.request.Request(base + path, data=data, headers=headers)
    try:
        with urllib.request.urlopen(req, timeout=10) as response:
            payload = response.read()
            return payload if binary_response else json.loads(payload)
    except urllib.error.HTTPError as error:
        raise RuntimeError(f'{path} returned HTTP {error.code}: {error.read()[:300]!r}') from error


def stop_server(process):
    process.terminate()
    try:
        process.wait(timeout=5)
    except subprocess.TimeoutExpired:
        process.kill()
        process.wait(timeout=5)


def cache_levels(save):
    offset = struct.unpack_from('<H', save, 28)[0]
    return {level for level in range(22) if struct.unpack_from('<I', save, offset + level * 4)[0]}


def effect(save):
    state = struct.unpack_from('<H', save, 12)[0]
    return struct.unpack_from('<5H', save, state + 64)


def story_flags(save):
    marker = save.find(b'COTWCS01')
    if marker < 0:
        raise AssertionError('Managed save continuation block is missing')
    return save[marker + 12]


def cast_shield(base, prefix):
    state = request(base, prefix + '/spells/cast', {'index': 5})
    frame = state['casting']
    if frame is None or frame['phase'] != 'animation':
        raise AssertionError(('Shield cast did not start through the public endpoint', frame))
    for _ in range(40):
        time.sleep(1.02 if frame['sequence'] == 0 else .25)
        state = request(base, prefix + '/spells/frame', {'castId': frame['id'], 'sequence': frame['sequence']})
        if state['deathReason'] or state['casting'] is None:
            break
        frame = state['casting']
    else:
        raise AssertionError('Shield animation did not finish through the public endpoint')
    if state['deathReason'] or state['casting'] is not None or 'You feel protected!' not in state['message']:
        raise AssertionError(('Shield cast did not complete through the public endpoint', state))
    return state


first_process = second_process = None
try:
    first_process, first_base = start_server()
    os.environ['CASTLE_HTTP_BASE'] = first_base
    public = runpy.run_path(str(ROOT / 'analysis/check_opening_http.py'))
    route_env = os.environ | {'CASTLE_HTTP_BASE': first_base, 'COTW_TEST_NOW': TEST_NOW,
                              'COTW_DIFFICULTY': '0', 'COTW_STARTING_SPELL': '5',
                              'COTW_ATTRIBUTES': '[72,20,72,66]', 'COTW_STARTER_GEAR': '1',
                              'COTW_STARTER_WEAPON': 'dagger', 'COTW_INSPECT_LEVEL6_ITEMS': '1',
                              'COTW_CAST_SHIELD_LEVEL6': '1',
                              'COTW_STOP_AFTER_PARCHMENT_RETURN': '1',
                              'COTW_REPORT_GAME_ID': '1'}
    route = subprocess.run([str(ROOT / 'analysis/venv/bin/python'), str(ROOT / 'analysis/check_dungeon_entry_http.py')],
                           cwd=ROOT, env=route_env, text=True, capture_output=True)
    if route.returncode or 'PASS public parchment return checkpoint:' not in route.stdout:
        raise AssertionError('Public parchment pickup, return and story flow did not complete: ' + route.stdout + route.stderr)
    prefix = next(line.split(' ', 1)[1] for line in route.stdout.splitlines() if line.startswith('PUBLIC_GAME_ID '))
    before = request(first_base, prefix)['state']
    if not before['bag']:
        before = request(first_base, prefix + '/equipment/unequip', {'slot': 1})
    assert before['area'] == 1 and before['bag'] and any(gear['handle'] for gear in before['equipment'])
    if before['health'] < before['maximumHealth']:
        before = request(first_base, prefix + '/move', {'action': 59})
    if before['mana'] < before['maximumMana']:
        before = request(first_base, prefix + '/move', {'action': 80})
    assert before['deathReason'] is None and before['health'] == before['maximumHealth'] and before['mana'] == before['maximumMana'], before
    before = cast_shield(first_base, prefix)
    scene_before = request(first_base, prefix + '/scene')['scene']
    saved_state = request(first_base, prefix)['state']

    save = request(first_base, prefix + '/save', binary_response=True)
    with tempfile.NamedTemporaryFile(prefix='cotw-managed-save-', suffix='.sav', delete=False) as saved_file:
        managed_save_path = Path(saved_file.name)
        saved_file.write(save)
finally:
    if first_process is not None:
        stop_server(first_process)

assert len(save) > 128 and effect(save)[0] > 0 and effect(save)[1:3] == (3, 0xfffa)
flags_before = story_flags(save)
cached_before = cache_levels(save)
assert flags_before & 8, f'Public parchment progression flag was not retained: {flags_before:#04x}'
assert {0, 1, 2, 3, 4, 5, 6}.issubset(cached_before), cached_before

second_process, second_base = start_server()
loaded = request(second_base, '/api/games/load', managed_save_path.read_bytes(), 'application/octet-stream')
loaded_prefix = '/api/games/' + loaded['id']
after = request(second_base, loaded_prefix)['state']
assert after['area'] == saved_state['area'] and (after['x'], after['y']) == (saved_state['x'], saved_state['y'])
for key in ('clock', 'health', 'maximumHealth', 'mana', 'maximumMana', 'level', 'wallet', 'bank', 'attributes', 'female'):
    assert after[key] == saved_state[key], (key, saved_state[key], after[key])
assert [(item['name'], item['price']) for item in after['bag']] == [(item['name'], item['price']) for item in saved_state['bag']]
assert [(gear['slot'], gear['name']) for gear in after['equipment']] == [(gear['slot'], gear['name']) for gear in saved_state['equipment']]
scene_after = request(second_base, loaded_prefix + '/scene')['scene']
assert scene_after['width'] == scene_before['width'] and scene_after['height'] == scene_before['height']
assert scene_after['cells'] == scene_before['cells']

save_after = request(second_base, loaded_prefix + '/save', binary_response=True)
assert effect(save_after) == effect(save) and story_flags(save_after) == flags_before
assert cache_levels(save_after) >= cached_before
print(json.dumps({'result': 'PASS fresh-process public Episode I campaign save/load', 'area': after['area'],
                  'position': [after['x'], after['y']], 'cachedLevels': sorted(cached_before),
                  'inventoryItems': len(after['bag']), 'equippedItems': sum(gear['handle'] != 0 for gear in after['equipment']),
                  'shieldRemaining': effect(save_after)[0], 'storyFlagByte': story_flags(save_after), 'source': 'disk',
                  'sceneCellsMatched': len(scene_after['cells'])}))
stop_server(second_process)
managed_save_path.unlink()

native_page15 = (ROOT / 'evidence/ghidra/application-save-page15-winner-episode-1.bin').read_bytes()
third_process, third_base = start_server()
original_loaded = request(third_base, '/api/games/load', native_page15, 'application/octet-stream')
original_prefix = '/api/games/' + original_loaded['id']
original_state = request(third_base, original_prefix)['state']
original_scene = request(third_base, original_prefix + '/scene')['scene']
story_save = request(third_base, original_prefix + '/save', binary_response=True)
assert story_flags(story_save) & 1, 'Original Part One save did not retain its nonzero story flag after C# save.'
story_cached = cache_levels(story_save)
with tempfile.NamedTemporaryFile(prefix='cotw-story-save-', suffix='.sav', delete=False) as saved_file:
    story_save_path = Path(saved_file.name)
    saved_file.write(story_save)
stop_server(third_process)

fourth_process, fourth_base = start_server()
story_reloaded = request(fourth_base, '/api/games/load', story_save_path.read_bytes(), 'application/octet-stream')
story_prefix = '/api/games/' + story_reloaded['id']
story_after = request(fourth_base, story_prefix)['state']
for key in ('area', 'x', 'y', 'clock', 'health', 'maximumHealth', 'mana', 'maximumMana', 'level',
            'wallet', 'bank', 'attributes', 'female'):
    assert story_after[key] == original_state[key], (key, original_state[key], story_after[key])
assert [(item['name'], item['price']) for item in story_after['bag']] == [
    (item['name'], item['price']) for item in original_state['bag']]
story_scene_after = request(fourth_base, story_prefix + '/scene')['scene']
assert story_scene_after['cells'] == original_scene['cells']
story_save_after = request(fourth_base, story_prefix + '/save', binary_response=True)
assert story_flags(story_save_after) == story_flags(story_save) and cache_levels(story_save_after) >= story_cached
print(json.dumps({'result': 'PASS fresh-process public Part One story-save/load', 'area': story_after['area'],
                  'position': [story_after['x'], story_after['y']], 'storyFlagByte': story_flags(story_save_after),
                  'cachedLevels': sorted(story_cached), 'inventoryItems': len(story_after['bag']), 'source': 'disk',
                  'sceneCellsMatched': len(story_scene_after['cells'])}))
stop_server(fourth_process)
story_save_path.unlink()


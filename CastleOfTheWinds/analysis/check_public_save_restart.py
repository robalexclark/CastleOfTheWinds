"""Check a public Episode I save across an application-process restart."""
import hashlib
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


first_process = second_process = None
with tempfile.NamedTemporaryFile(prefix='cotw-ending-save-', suffix='.sav', delete=False) as saved_file:
    managed_save_path = Path(saved_file.name)
with tempfile.NamedTemporaryFile(prefix='cotw-step-mismatch-', suffix='.json', delete=False) as diagnostic_file:
    diagnostic_path = Path(diagnostic_file.name)
try:
    first_process, first_base = start_server()
    os.environ['CASTLE_HTTP_BASE'] = first_base
    public = runpy.run_path(str(ROOT / 'analysis/check_opening_http.py'))
    route_env = os.environ | {'CASTLE_HTTP_BASE': first_base, 'COTW_TEST_NOW': TEST_NOW,
                              'COTW_DIFFICULTY': '0', 'COTW_STARTING_SPELL': '5',
                              'COTW_ATTRIBUTES': '[72,20,72,66]', 'COTW_STARTER_GEAR': '1',
                              'COTW_STARTER_WEAPON': 'dagger', 'COTW_INSPECT_LEVEL6_ITEMS': '1',
                              'COTW_CAST_SHIELD_LEVEL6': '1',
                              'COTW_ENDING_SAVE_PATH': str(managed_save_path),
                              'COTW_STEP_FAILURE_PATH': str(diagnostic_path),
                              'COTW_REPORT_GAME_ID': '1'}
    route = subprocess.run([str(ROOT / 'analysis/venv/bin/python'), str(ROOT / 'analysis/check_dungeon_entry_http.py')],
                           cwd=ROOT, env=route_env, text=True, capture_output=True)
    if route.returncode or 'PASS public Episode I campaign: new character -> Part One winner' not in route.stdout:
        detail = ('Exact step mismatch saved to ' + str(diagnostic_path) + '\n') if diagnostic_path.stat().st_size else ''
        raise AssertionError('Public new-character campaign did not reach the Part One ending: ' + detail + route.stdout + route.stderr)
    ending = json.loads(next(line.split(' ', 1)[1] for line in route.stdout.splitlines()
                             if line.startswith('PUBLIC_PART_ONE_ENDING ')))
    prefix = next(line.split(' ', 1)[1] for line in route.stdout.splitlines() if line.startswith('PUBLIC_GAME_ID '))
    before = request(first_base, prefix)['state']
    assert before['area'] == 20 and before['ending'] is None and before['deathReason'], before
    assert ending['phase'] == 'save' and ending['winnerText'] == before['deathReason'], ending
    scene_before = request(first_base, prefix + '/scene')['scene']
    saved_state = request(first_base, prefix)['state']

    save = managed_save_path.read_bytes()
    completed_save = request(first_base, prefix + '/save', binary_response=True)
    assert hashlib.sha256(save).hexdigest() == ending['saveStreamSha256'] and len(save) == ending['saveStreamBytes']
finally:
    if first_process is not None:
        stop_server(first_process)

assert len(save) > 128 and effect(save)[0] > 0 and effect(save)[1:3] == (3, 0xfffa)
flags_before = story_flags(save)
cached_before = cache_levels(save)
assert flags_before & 1, f'Public Part One completion flag was not retained: {flags_before:#04x}'
assert set(range(3, 20)).issubset(cached_before), cached_before
assert story_flags(completed_save) & 1 and len(completed_save) > 128

second_process, second_base = start_server()
loaded = request(second_base, '/api/games/load', managed_save_path.read_bytes(), 'application/octet-stream')
loaded_prefix = '/api/games/' + loaded['id']
after = request(second_base, loaded_prefix)['state']
assert after['area'] == saved_state['area'] == 20 and (after['x'], after['y']) == (saved_state['x'], saved_state['y'])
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
print(json.dumps({'result': 'PASS fresh-process public Episode I ending save/load', 'area': after['area'],
                  'position': [after['x'], after['y']], 'cachedLevels': sorted(cached_before),
                  'inventoryItems': len(after['bag']), 'equippedItems': sum(gear['handle'] != 0 for gear in after['equipment']),
                  'effectRemaining': effect(save_after)[0], 'storyFlagByte': story_flags(save_after), 'source': 'disk',
                  'saveBytes': len(save), 'saveSha256': hashlib.sha256(save).hexdigest(),
                  'endingPhase': ending['phase'], 'winnerText': ending['winnerText'],
                  'sceneCellsMatched': len(scene_after['cells'])}))
stop_server(second_process)
managed_save_path.unlink()
diagnostic_path.unlink(missing_ok=True)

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


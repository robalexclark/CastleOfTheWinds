"""Replay the documented pre-ending save through public HTTP, including a fresh-process reload."""
import argparse
import hashlib
import json
import os
import socket
import struct
import subprocess
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DLL = ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll'
SOURCE = ROOT.parent / 'castwind'
TEST_NOW = '1993-08-07T14:22:09+00:00'
PREENDING_SAVE = ROOT / 'analysis/recovery/episode-1-pre-ending.sav'
MANIFEST = ROOT / 'analysis/recovery/episode-1-pre-ending-manifest.json'
NATIVE_PAGE15_SAVE = ROOT / 'evidence/ghidra/application-save-page15-winner-episode-1.bin'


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
    offset=struct.unpack_from('<H',save,28)[0]
    return {level for level in range(22) if struct.unpack_from('<I',save,offset+level*4)[0]}


def effect(save):
    state=struct.unpack_from('<H',save,12)[0]
    return struct.unpack_from('<5H',save,state+64)


def story_flags(save):
    marker=save.find(b'COTWCS01')
    if marker<0:raise AssertionError('Managed save continuation block is missing')
    return save[marker+12]


def open_ending_flow(base, save):
    loaded = request(base, '/api/games/load', save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    state = request(base, prefix)['state']
    if state['area'] != 20:
        raise AssertionError(f'Pre-ending save loaded area{state["area"]}, expected area20')
    before_scene = request(base, prefix + '/scene')['scene']
    amulet = next((item for item in state['bag'] if 'amulet' in item['name'].casefold()), None)
    if amulet is None:
        raise AssertionError('Pre-ending save did not restore Hrungnir\'s amulet')
    state = request(base, prefix + '/items/use', {'handle': amulet['handle']})
    if state['story'] is None or state['story']['id'] != 15:
        raise AssertionError(('Second amulet use did not open page15', state['story']))
    page = state['story']
    state = request(base, prefix + '/story/close', {})
    if state['ending'] is None or state['ending']['phase'] != 'save':
        raise AssertionError(('Page15 did not open the Part One save flow', state['ending']))
    phase, prompt = state['ending']['phase'], state['ending']['text']
    stream = request(base, prefix + '/save', binary_response=True)
    completed = request(base, prefix + '/story/ending', {'result': 1})
    if completed['ending'] is not None or not completed['deathReason']:
        raise AssertionError(('Successful Save As response did not resolve Part One', completed))
    after_scene = request(base, prefix + '/scene')['scene']
    if after_scene['cells'] != before_scene['cells']:
        raise AssertionError('The ending flow changed the area20 scene during the save prompt')
    return {'loaded': loaded, 'state': state, 'completed': completed, 'page': page,
            'phase': phase, 'prompt': prompt, 'stream': stream,
            'streamSha256': hashlib.sha256(stream).hexdigest(), 'prefix': prefix}


def read_manifest():
    if not MANIFEST.is_file():
        raise FileNotFoundError(f'Missing accepted-campaign manifest: {MANIFEST}')
    return json.loads(MANIFEST.read_text())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--record-manifest', action='store_true',
                        help='record the first completed campaign checkpoint after two matching HTTP replays')
    args = parser.parse_args()
    if not PREENDING_SAVE.is_file():
        raise FileNotFoundError(f'Missing documented pre-ending save: {PREENDING_SAVE}')
    save = PREENDING_SAVE.read_bytes()
    source_hash = hashlib.sha256(save).hexdigest()
    expected = None if args.record_manifest else read_manifest()
    if expected is not None and expected['preEndingSaveSha256'] != source_hash:
        raise AssertionError('Documented pre-ending save hash differs from its manifest')

    first_process = second_process = None
    roundtrip_process = None
    native_roundtrip_process = None
    try:
        first_process, first_base = start_server()
        first = open_ending_flow(first_base, save)
        second_process, second_base = start_server()
        second = open_ending_flow(second_base, save)
        for key in ('phase', 'prompt', 'streamSha256'):
            if first[key] != second[key]:
                raise AssertionError(('Fresh-process ending flow changed ' + key, first[key], second[key]))
        if first['stream'] != second['stream']:
            raise AssertionError('Fresh-process ending save stream changed bytes')
        for label,check in (('active effects',effect),('story flags',story_flags),('cached floors',cache_levels)):
            if check(first['stream'])!=check(second['stream']):
                raise AssertionError('Fresh-process replay changed '+label)
        winner = first['completed']['deathReason']
        if second['completed']['deathReason'] != winner:
            raise AssertionError('Fresh-process winner text changed')
        roundtrip_process, roundtrip_base = start_server()
        reloaded = request(roundtrip_base, '/api/games/load', first['stream'], 'application/octet-stream')
        reloaded_prefix = '/api/games/' + reloaded['id']
        reloaded_state = request(roundtrip_base, reloaded_prefix)['state']
        source_state = first['state']
        for key in ('area', 'x', 'y', 'clock', 'health', 'maximumHealth', 'mana', 'maximumMana',
                    'level', 'wallet', 'bank', 'attributes', 'female'):
            if reloaded_state[key] != source_state[key]:
                raise AssertionError(('Fresh-process ending-save round-trip changed ' + key,
                                      source_state[key], reloaded_state[key]))
        if [(x['name'], x['price']) for x in reloaded_state['bag']] != [
                (x['name'], x['price']) for x in source_state['bag']]:
            raise AssertionError('Fresh-process ending-save round-trip changed inventory')
        reloaded_scene = request(roundtrip_base, reloaded_prefix + '/scene')['scene']
        source_scene = request(first_base, first['prefix'] + '/scene')['scene']
        if reloaded_scene['cells'] != source_scene['cells']:
            raise AssertionError('Fresh-process ending-save round-trip changed the area20 map')
        roundtripped_stream = request(roundtrip_base, reloaded_prefix + '/save', binary_response=True)
        if roundtripped_stream != first['stream']:
            raise AssertionError('Fresh-process ending-save round-trip changed save bytes')
        for label,check in (('active effects',effect),('story flags',story_flags),('cached floors',cache_levels)):
            if check(roundtripped_stream)!=check(first['stream']):
                raise AssertionError('Fresh-process save round-trip changed '+label)
        original=request(roundtrip_base,'/api/games/load',NATIVE_PAGE15_SAVE.read_bytes(),'application/octet-stream')
        original_prefix='/api/games/'+original['id']
        original_state=request(roundtrip_base,original_prefix)['state']
        original_scene=request(roundtrip_base,original_prefix+'/scene')['scene']
        original_stream=request(roundtrip_base,original_prefix+'/save',binary_response=True)
        if not story_flags(original_stream)&1:
            raise AssertionError('Original Episode I save lost its Part One story flag on C# save')
        native_roundtrip_process,native_roundtrip_base=start_server()
        native_reloaded=request(native_roundtrip_base,'/api/games/load',original_stream,'application/octet-stream')
        native_prefix='/api/games/'+native_reloaded['id']
        native_state=request(native_roundtrip_base,native_prefix)['state']
        for key in ('area','x','y','clock','health','maximumHealth','mana','maximumMana','level',
                    'wallet','bank','attributes','female'):
            if native_state[key]!=original_state[key]:
                raise AssertionError(('Original Episode I save fresh-process round-trip changed '+key,
                                      original_state[key],native_state[key]))
        if [(x['name'],x['price']) for x in native_state['bag']]!=[
                (x['name'],x['price']) for x in original_state['bag']]:
            raise AssertionError('Original Episode I save fresh-process round-trip changed inventory')
        native_scene=request(native_roundtrip_base,native_prefix+'/scene')['scene']
        if native_scene['cells']!=original_scene['cells']:
            raise AssertionError('Original Episode I save fresh-process round-trip changed its map')
        native_stream_after=request(native_roundtrip_base,native_prefix+'/save',binary_response=True)
        if story_flags(native_stream_after)!=story_flags(original_stream) or not cache_levels(native_stream_after).issuperset(cache_levels(original_stream)):
            raise AssertionError('Original Episode I save fresh-process round-trip lost story or floor-cache state')
        if args.record_manifest:
            MANIFEST.write_text(json.dumps({'preEndingSaveSha256': source_hash,
                'saveStreamBytes': len(first['stream']), 'saveStreamSha256': first['streamSha256'],
                'endingPhase': first['phase'], 'endingPrompt': first['prompt'],
                'winnerText': winner, 'source': 'public difficulty0 acceptance run'}, indent=2) + '\n')
        else:
            checks = {'saveStreamBytes': len(first['stream']), 'saveStreamSha256': first['streamSha256'],
                      'endingPhase': first['phase'], 'endingPrompt': first['prompt'], 'winnerText': winner}
            for key, value in checks.items():
                if expected[key] != value:
                    raise AssertionError((f'Prepared ending {key} changed', expected[key], value))
        print(json.dumps({'result': 'PASS prepared public Episode I ending and fresh-process replay',
            'area': first['state']['area'], 'page': first['page']['id'], 'endingPhase': first['phase'],
            'winnerText': winner, 'saveStreamBytes': len(first['stream']),
            'saveStreamSha256': first['streamSha256'], 'preEndingSaveSha256': source_hash,
            'cachedFloors': sorted(cache_levels(first['stream'])), 'effectRecord': effect(first['stream']),
            'storyFlagByte': story_flags(first['stream']), 'freshProcessMatched': True, 'saveRoundTrip': True,
            'originalSaveRoundTrip': True}))
    finally:
        if first_process is not None:
            stop_server(first_process)
        if second_process is not None:
            stop_server(second_process)
        if roundtrip_process is not None:
            stop_server(roundtrip_process)
        if native_roundtrip_process is not None:
            stop_server(native_roundtrip_process)


if __name__ == '__main__':
    main()

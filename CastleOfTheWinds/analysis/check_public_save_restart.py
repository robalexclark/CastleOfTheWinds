"""Replay a pre-ending save composed by the managed suite through public HTTP and a fresh process."""
from datetime import datetime, timezone
import hashlib
import json
import os
import socket
import struct
import subprocess
import sys
import time
import tempfile
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DLL = ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll'
SOURCE = ROOT.parent / 'castwind'
TEST_NOW = '1993-08-07T14:22:09+00:00'
NATIVE_PAGE15_SAVE = ROOT / 'evidence/ghidra/application-save-page15-winner-episode-1.bin'
NATIVE_EFFECT_SAVE = ROOT / 'evidence/ghidra/application-save-effect-lists-episode-1.bin'


def port():
    with socket.socket() as listener:
        listener.bind(('127.0.0.1', 0))
        return listener.getsockname()[1]


def start_server(clock=TEST_NOW):
    address = f'http://127.0.0.1:{port()}'
    score_directory=tempfile.TemporaryDirectory(prefix='cotw-score-http-')
    environment = os.environ | {'CASTLE_HTTP_URL': address, 'COTW_DEV_STEP_STATE': '1',
                                'COTW_TEST_NOW': clock, 'COTW_TEST_SCORE_DIRECTORY':score_directory.name, 'Logging__LogLevel__Default': 'Warning',
                                'DOTNET_USE_POLLING_FILE_WATCHER': '1'}
    process = subprocess.Popen(['dotnet', str(DLL), '--source', str(SOURCE)], cwd=ROOT,
                               env=environment, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    process.score_directory=score_directory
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
    process.score_directory.cleanup()


def cache_levels(save):
    return set(cache_payloads(save))


def cache_payloads(save):
    table = struct.unpack_from('<H', save, 28)[0]
    offsets = struct.unpack_from('<23I', save, table)
    result = {}
    for level, start in enumerate(offsets[:22]):
        if not start:
            continue
        end = next((offset for offset in offsets[level + 1:] if offset), 0)
        if not table + 23 * 4 <= start < end <= len(save):
            raise AssertionError(f'Invalid saved floor{level} payload range')
        result[level] = save[start:end]
    return result


def require_inactive_caches_preserved(before, after, active_level):
    expected, actual = cache_payloads(before), cache_payloads(after)
    # The active floor is reconstructed and serialized with fresh logical handles.
    expected.pop(active_level, None)
    actual.pop(active_level, None)
    if expected.keys() != actual.keys():
        raise AssertionError('Fresh-process save round-trip changed inactive floor membership')
    for level, payload in expected.items():
        if actual[level] != payload:
            raise AssertionError(f'Fresh-process save round-trip changed inactive floor{level} contents')
    return len(expected)


def effect(save):
    state=struct.unpack_from('<H',save,12)[0]
    return struct.unpack_from('<5H',save,state+64)


def story_flags(save):
    marker=save.find(b'COTWCS01')
    if marker<0:raise AssertionError('Managed save continuation block is missing')
    return save[marker+12]


def timed_effect_lists(state):
    data = bytes.fromhex(state['data'])
    records = state['records']
    result = []
    for pointer in (0x504, 0x506):
        handle = struct.unpack_from('<H', data, pointer)[0]
        if handle == 0:
            result.append(None)
            continue
        record = bytes.fromhex(records[str(handle)])
        count, capacity = struct.unpack_from('<HH', record)
        result.append((count, capacity, record))
    return result


def prepare_original_item_use(send, prefix, state, handle):
    """Issue explicit ordinary transfers, then select the current original Use menu."""
    area = state.get('area')
    def interrupted():
        return state.get('area') != area or any(state.get(key) for key in
            ('deathReason', 'story', 'spellChoice', 'casting', 'ending', 'bankDeposit', 'junkSale', 'identification', 'church'))
    def selection():
        entry = next((item for item in state.get('useMenu', []) if item['handle'] == handle), None)
        if entry is not None and not entry['enabled']:
            raise AssertionError('The original Use menu entry is disabled.')
        return entry
    entry = selection()
    if entry is not None:
        return state, entry['selectionIndex']
    if not any(item['handle'] == handle for item in state['bag']):
        raise AssertionError('The requested item is neither in the original Use menu nor the bag.')
    hand = next((item for item in state['equipment'] if item['slot'] == 7), None)
    if hand is None:
        raise AssertionError('The public snapshot does not expose the original free hand.')
    if hand['handle']:
        state = send(prefix + '/items/transfer', {'handle': hand['handle'], 'destination': 'bag'})
        if interrupted(): return state, None
        if next(item for item in state['equipment'] if item['slot'] == 7)['handle']:
            raise AssertionError('The ordinary transfer did not empty the free hand.')
    state = send(prefix + '/items/transfer', {'handle': handle, 'destination': 'hand'})
    if interrupted(): return state, None
    entry = selection()
    if entry is None:
        raise AssertionError('The ordinary transfer did not produce an original Use menu entry.')
    return state, entry['selectionIndex']


def open_ending_flow(base, save, clock=TEST_NOW):
    # Public flow only: native initial-command parity is asserted by the canonical
    # use_original_item_and_compare helper, not claimed by this restart check.
    loaded = request(base, '/api/games/load', save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    state = request(base, prefix)['state']
    if state['area'] != 20:
        raise AssertionError(f'Pre-ending save loaded area{state["area"]}, expected area20')
    amulet = next((item for item in state.get('useMenu', []) + state['bag'] + state['equipment']
                   if 'amulet' in item['name'].casefold()), None)
    if amulet is None:
        raise AssertionError('Pre-ending save did not restore Hrungnir\'s amulet')
    state, selection = prepare_original_item_use(lambda path, body: request(base, path, body), prefix, state, amulet['handle'])
    if selection is None:
        raise AssertionError('The ordinary amulet transfer was interrupted before Use.')
    state = request(base, prefix + '/items/use', {'selectionIndex': selection})
    if state['story'] is None or state['story']['id'] != 15:
        raise AssertionError(('Second amulet use did not open page15', state['story']))
    page = state['story']
    before_refusal=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    try:
        request(base,prefix+'/save',binary_response=True)
        raise AssertionError('Disabled story host accepted Save before page15 closed')
    except RuntimeError as error:
        if not isinstance(error.__cause__,urllib.error.HTTPError) or error.__cause__.code!=409 or 'Close the story page before saving.' not in str(error):raise
    if request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']!=before_refusal:
        raise AssertionError('Story-open Save refusal changed gameplay')
    if request(base,prefix)['state']['story']!=page:raise AssertionError('Save refusal closed or advanced page15')
    state = request(base, prefix + '/story/close', {})
    if state['ending'] is None or state['ending']['phase'] != 'save':
        raise AssertionError(('Page15 did not open the Part One save flow', state['ending']))
    phase, prompt = state['ending']['phase'], state['ending']['text']
    source_scene=request(base,prefix+'/scene')['scene']
    stream = request(base, prefix + '/save', binary_response=True)
    completed = request(base, prefix + '/story/ending', {'result': 1})
    if completed['ending'] is not None or not completed['deathReason']:
        raise AssertionError(('Successful Save As response did not resolve Part One', completed))
    scene=request(base,prefix+'/scene')
    terminal=scene['state']
    date = datetime.fromisoformat(clock).astimezone(timezone.utc)
    if terminal['area'] != 65535 or not terminal['terminal']['winner'] or terminal['terminal']['date'] != f'Victorious this day, {date.month}-{date.day}-{date.year}':
        raise AssertionError(('Public terminal painter did not finalize the winner',terminal))
    if terminal['bag'] or terminal['equipment'] or not terminal['highScores']:
        raise AssertionError('Terminal cleanup/modal projection is incomplete')
    repeated=request(base,prefix+'/scene')['state']
    if repeated != terminal:
        raise AssertionError('Repeated terminal repaint changed public state')
    done=request(base,prefix+'/scores',{'action':'done'})
    if done['highScores'] is not None or not done['terminal']['winner']:
        raise AssertionError('Public Done did not close only the score window')
    return {'loaded': loaded, 'state': state, 'completed': completed, 'page': page,
            'phase': phase, 'prompt': prompt, 'stream': stream, 'sourceScene':source_scene,
            'streamSha256': hashlib.sha256(stream).hexdigest(), 'prefix': prefix}


def main():
    prepared_path = os.environ.get('COTW_PREPARED_ENDING_SAVE_PATH')
    if not prepared_path:
        raise RuntimeError('Aggregate validation must provide its temporary composed-ending save path.')
    prepared_save = Path(prepared_path)
    if not prepared_save.is_file():
        raise FileNotFoundError(f'Managed all suite did not produce its composed pre-ending save: {prepared_save}')
    save = prepared_save.read_bytes()
    source_hash = hashlib.sha256(save).hexdigest()
    ending_path = os.environ.get('COTW_ENDING_SAVE_PATH')
    clock = os.environ['COTW_TEST_NOW'] if ending_path else TEST_NOW
    recorded = Path(ending_path).read_bytes() if ending_path else None

    first_process = second_process = None
    roundtrip_process = None
    native_roundtrip_process = None
    effect_process = None
    effect_roundtrip_process = None
    try:
        first_process, first_base = start_server(clock)
        first = open_ending_flow(first_base, save, clock)
        second_process, second_base = start_server(clock)
        second = open_ending_flow(second_base, save, clock)
        for key in ('phase', 'prompt', 'streamSha256'):
            if first[key] != second[key]:
                raise AssertionError(('Fresh-process ending flow changed ' + key, first[key], second[key]))
        if first['stream'] != second['stream']:
            raise AssertionError('Fresh-process ending save stream changed bytes')
        for label,check in (('active effects',effect),('story flags',story_flags),('cached floors',cache_levels)):
            if check(first['stream'])!=check(second['stream']):
                raise AssertionError('Fresh-process replay changed '+label)
        winner = first['completed']['deathReason']
        if winner != 'A Total Winner':
            raise AssertionError(f'Part One winner text changed: {winner!r}')
        if second['completed']['deathReason'] != winner:
            raise AssertionError('Fresh-process winner text changed')
        if recorded is not None and recorded != first['stream']:
            raise AssertionError('Recorded ending save differs from the fresh-process replay')
        ending = first['stream'] if recorded is None else recorded
        roundtrip_process, roundtrip_base = start_server(clock)
        reloaded = request(roundtrip_base, '/api/games/load', ending, 'application/octet-stream')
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
        source_scene = first['sourceScene']
        if reloaded_scene['cells'] != source_scene['cells']:
            raise AssertionError('Fresh-process ending-save round-trip changed the area20 map')
        roundtripped_stream = request(roundtrip_base, reloaded_prefix + '/save', binary_response=True)
        preserved_floors = require_inactive_caches_preserved(
            first['stream'], roundtripped_stream, source_state['area'])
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
        preserved_native_floors = require_inactive_caches_preserved(
            original_stream, native_stream_after, original_state['area'])
        if story_flags(native_stream_after)!=story_flags(original_stream) or not cache_levels(native_stream_after).issuperset(cache_levels(original_stream)):
            raise AssertionError('Original Episode I save fresh-process round-trip lost story or floor-cache state')

        effect_process,effect_base=start_server()
        effect_loaded=request(effect_base,'/api/games/load',NATIVE_EFFECT_SAVE.read_bytes(),'application/octet-stream')
        effect_prefix='/api/games/'+effect_loaded['id']
        effect_state=request(effect_base,'/__dev/games/'+effect_loaded['id']+'/step-state')['state']
        expected_effects=timed_effect_lists(effect_state)
        if sum(item is not None and item[0] > 0 for item in expected_effects) != 2:
            raise AssertionError('Native effect-list save did not load both populated player queues')
        effect_stream=request(effect_base,effect_prefix+'/save',binary_response=True)
        effect_roundtrip_process,effect_roundtrip_base=start_server()
        effect_reloaded=request(effect_roundtrip_base,'/api/games/load',effect_stream,'application/octet-stream')
        effect_reloaded_prefix='/api/games/'+effect_reloaded['id']
        effect_reloaded_state=request(effect_roundtrip_base,'/__dev/games/'+effect_reloaded['id']+'/step-state')['state']
        if timed_effect_lists(effect_reloaded_state)!=expected_effects:
            raise AssertionError('Fresh-process Episode I save/load changed active timed-effect lists')
        effect_stream_after=request(effect_roundtrip_base,effect_reloaded_prefix+'/save',binary_response=True)
        if timed_effect_lists(request(effect_roundtrip_base,'/__dev/games/'+effect_reloaded['id']+'/step-state')['state']) != expected_effects:
            raise AssertionError('Re-saved Episode I timed effects changed after fresh-process reload')
        print(json.dumps({'result': ('PASS recorded Episode I ending and fresh-process replay' if recorded is not None
                                     else 'PASS prepared public Episode I ending and fresh-process replay'),
            'fixedClock': clock, 'recordedEndingLoaded': recorded is not None,
            'area': first['state']['area'], 'page': first['page']['id'], 'endingPhase': first['phase'],
            'winnerText': winner, 'saveStreamBytes': len(first['stream']),
            'saveStreamSha256': first['streamSha256'], 'preEndingSaveSha256': source_hash,
            'cachedFloors': sorted(cache_levels(first['stream'])), 'effectRecord': effect(first['stream']),
            'storyFlagByte': story_flags(first['stream']), 'freshProcessMatched': True, 'saveRoundTrip': True,
            'originalSaveRoundTrip': True, 'nativeEffectSaveFreshProcess': True,
            'inactiveFloorPayloadsMatched': preserved_floors,
            'originalSaveInactiveFloorPayloadsMatched': preserved_native_floors,
            'timedEffectLists': [{'count': item[0], 'capacity': item[1]} if item else None
                                 for item in expected_effects],
            'timedEffectSaveBytes': len(effect_stream_after)}))
    finally:
        if first_process is not None:
            stop_server(first_process)
        if second_process is not None:
            stop_server(second_process)
        if roundtrip_process is not None:
            stop_server(roundtrip_process)
        if native_roundtrip_process is not None:
            stop_server(native_roundtrip_process)
        if effect_process is not None:
            stop_server(effect_process)
        if effect_roundtrip_process is not None:
            stop_server(effect_roundtrip_process)


if __name__ == '__main__':
    main()

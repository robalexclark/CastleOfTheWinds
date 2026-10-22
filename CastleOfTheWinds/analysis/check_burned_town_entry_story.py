"""Capture native1050:0714 quest flags, burned-town page3, and town event updates."""
import contextlib, gzip, io, json, runpy, struct, hashlib
from pathlib import Path
from unicorn.x86_const import *

root = Path(__file__).resolve().parents[1]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_fixed_area_transition.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})

manifest = json.loads((root / 'CastleOfTheWinds/recovered/episode-1/manifest.json').read_text())
story_pages = {
    int(item['Name']): source[item['Offset']:item['Offset'] + item['Length']]
    for item in manifest['Resources'] if item['Type'] == 'custom-260' and item['Name'] in ('2', '3')
}
cpu.mem_write(0xe0000, story_pages[3] + b'\0')
pages, resources, windows, message_boxes = [], [], [], []
base_hook = transition_hook

def story_hook(cpu, address, size, user):
    if address == segments[17]['address'] + 0x1aee:
        sp = cpu.reg_read(UC_X86_REG_SP)
        pages.append(list(struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6))))
    if address == segments[11]['address'] + 0x1daa:
        ss, bp = cpu.reg_read(UC_X86_REG_SS), cpu.reg_read(UC_X86_REG_BP)
        base = ss << 4
        style, title_id, text_id, owner = struct.unpack('<4H', cpu.mem_read(base + bp + 6, 8))
        title = bytes(cpu.mem_read(base + ((bp - 0x52) & 0xffff), 80)).split(b'\0', 1)[0].decode('cp1252')
        text = bytes(cpu.mem_read(base + ((bp - 0x152) & 0xffff), 256)).split(b'\0', 1)[0].decode('cp1252')
        message_boxes.append(dict(style=style, titleId=title_id, textId=text_id, owner=owner, title=title, text=text))
    if address in stubs:
        module, ordinal = stubs[address]
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = 0xd0000 + sp + 4
        if module == 1:
            if ordinal == 60:
                request = struct.unpack('<5H', cpu.mem_read(args, 10))
                if request[0] != 260 or request[1] != 0 or request[2] not in story_pages or request[3] != 0:
                    raise AssertionError(('unexpected burned-town story resource', request))
                resources.append(list(request))
                cpu.mem_write(0xe0000, story_pages[request[2]] + b'\0')
                ret(10, 0x7777); return
            if ordinal == 61: ret(4, 0x7778); return
            if ordinal == 62: ret(2, 0); cpu.reg_write(UC_X86_REG_DX, 0xe000); return
            if ordinal == 19 and struct.unpack('<H', cpu.mem_read(args, 2))[0] == 0x7778:
                ret(2, 1); return
        if module == 3:
            if ordinal == 1: ret(12, 1); return
            if ordinal == 151: ret(0, 0); return
            if ordinal == 157: ret(2, 0); return
            if ordinal == 159: ret(4, 0); return
            if ordinal == 66: ret(2, 0); return
            if ordinal == 41: ret(30, 0x7779); return
            if ordinal == 34:
                windows.append(list(struct.unpack('<2H', cpu.mem_read(args, 4))))
                ret(4, 1); return
            if ordinal == 124: ret(2, 1); return
    base_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = story_hook

def word(offset):
    return struct.unpack('<H', cpu.mem_read(0xd0000 + offset, 2))[0]

def call_story(level, flags):
    cpu.mem_write(0xd0000 + 0x96, struct.pack('<H', level))
    cpu.mem_write(0xd0000 + 0x4eb7, bytes([flags]))
    pages.clear(); resources.clear(); windows.clear(); message_boxes.clear()
    call(11, 0x714, [0, 0, level])

def trace(name, object_indices=()):
    objects = {}
    for index in object_indices:
        handle = word(0x4960 + index * 2)
        pointer, size = native['heap'][handle]
        objects[str(index)] = bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()
    connection = 0x3d92 + word(0x96) * 36
    return {
        'name': name,
        'level': word(0x96),
        'flags': cpu.mem_read(0xd0000 + 0x4eb7, 1).hex(),
        'history': cpu.mem_read(0xd0000 + 0x4d2e, 16).hex(),
        'firstConnection': cpu.mem_read(0xd0000 + connection, 4).hex(),
        'indices': [cpu.mem_read(0xd0000 + offset, 1)[0] for offset in (0x1d64, 0x1e24)],
        'objects': objects,
        'pageCalls': pages.copy(),
        'resources': resources.copy(),
        'windowCalls': windows.copy(),
        'messageBoxes': message_boxes.copy(),
        'busy': cpu.mem_read(0xd0000 + 0x484, 2).hex(),
    }

traces = []
cpu.mem_write(0xd0000 + 0x4d2e, bytes(16))
call_story(21, 0)
traces.append(trace('burned-town-first-entry'))
call_story(21, 0x10)
traces.append(trace('burned-town-repeat-entry'))
player = word(0x4dea)
player_pointer, player_size = native['heap'][player]
bag = struct.unpack_from('<H', cpu.mem_read(0xd0000 + player_pointer, player_size), 43 + 13 * 5)[0]
call(14, 0x07c2, [0, 2, 20, 1]); other_parchment = cpu.reg_read(UC_X86_REG_AX)
call(14, 0x0162, [1, 0xffff, bag, other_parchment]); assert cpu.reg_read(UC_X86_REG_AX) == 1
other_pointer, other_size = native['heap'][other_parchment]
other_before = bytes(cpu.mem_read(0xd0000 + other_pointer, other_size))
call_story(1, 0)
ignored = trace('town-kind20-subtype2-ignored')
bag_pointer, bag_size = native['heap'][bag]
bag_record = bytes(cpu.mem_read(0xd0000 + bag_pointer, bag_size))
ignored['playerBagHandles'] = [struct.unpack_from('<H', bag_record, 43 + index * 5)[0]
                               for index in range(struct.unpack_from('<H', bag_record, 36)[0])]
ignored['otherParchmentHandle'] = other_parchment
ignored['otherParchmentRecord'] = bytes(cpu.mem_read(0xd0000 + other_pointer, other_size)).hex()
traces.append(ignored)
call(14, 0x07c2, [0, 1, 20, 1]); parchment = cpu.reg_read(UC_X86_REG_AX)
call(14, 0x0162, [1, 0xffff, bag, parchment]); assert cpu.reg_read(UC_X86_REG_AX) == 1
parchment_pointer, parchment_size = native['heap'][parchment]
parchment_before = bytes(cpu.mem_read(0xd0000 + parchment_pointer, parchment_size))
bag_pointer, bag_size = native['heap'][bag]
bag_record = bytes(cpu.mem_read(0xd0000 + bag_pointer, bag_size))
bag_before = [struct.unpack_from('<H', bag_record, 43 + index * 5)[0]
              for index in range(struct.unpack_from('<H', bag_record, 36)[0])]
assert parchment in bag_before
load_before_prompt = struct.unpack('<H', cpu.mem_read(0xd0000 + 0x4d18, 2))[0]
call_story(1, 0)
prompt = trace('town-kind20-entry-prompt')
bag_pointer, bag_size = native['heap'][bag]
bag_record = bytes(cpu.mem_read(0xd0000 + bag_pointer, bag_size))
prompt['playerBagHandlesBeforePrompt'] = bag_before
prompt['playerBagHandles'] = [struct.unpack_from('<H', bag_record, 43 + index * 5)[0]
                              for index in range(struct.unpack_from('<H', bag_record, 36)[0])]
prompt['parchmentHandle'] = parchment
prompt['parchmentAllocated'] = parchment in native['heap']
prompt['parchmentRecord'] = bytes(cpu.mem_read(0xd0000 + parchment_pointer, parchment_size)).hex() if parchment in native['heap'] else None
prompt['otherParchmentRecord'] = bytes(cpu.mem_read(0xd0000 + other_pointer, other_size)).hex() if other_parchment in native['heap'] else None
prompt['loadBeforePrompt'] = load_before_prompt
prompt['loadAfterPrompt'] = struct.unpack('<H', cpu.mem_read(0xd0000 + 0x4d18, 2))[0]
traces.append(prompt)
call_story(1, 0x08)
traces.append(trace('town-flag8-redirect'))
call_story(1, 0x18)
traces.append(trace('town-flag16-events', (3, 4)))

highway_events = []
highway = {
    'object': None,
    'attributes': 0,
    'manaRefreshes': [],
    'dialogs': [],
    'loaderCalls': [],
}
code1088 = segments[17]['address']
code1048 = segments[9]['address']
code1058 = segments[11]['address']

def highway_hook(cpu, address, size, user):
    site = address - code1088
    if site == 0x0c15:
        sp = cpu.reg_read(UC_X86_REG_SP)
        handle = struct.unpack('<H', cpu.mem_read(0xd0000 + sp, 2))[0]
        if handle != highway['object'] or handle not in native['heap']:
            raise AssertionError(('unexpected highway event object handle', handle, highway['object']))
        pointer, _ = native['heap'][handle]
        cpu.reg_write(UC_X86_REG_AX, pointer)
        cpu.reg_write(UC_X86_REG_SP, sp + 2)
        cpu.reg_write(UC_X86_REG_IP, 0x0c1a)
        return
    if site == 0x18bf:
        sp = cpu.reg_read(UC_X86_REG_SP)
        handle = struct.unpack('<H', cpu.mem_read(0xd0000 + sp, 2))[0]
        if handle != highway['object']:
            raise AssertionError(('unexpected highway event unlock handle', handle, highway['object']))
        cpu.reg_write(UC_X86_REG_SP, sp + 2)
        cpu.reg_write(UC_X86_REG_IP, 0x18c4)
        return
    if site == 0x18cb:
        sp = cpu.reg_read(UC_X86_REG_SP)
        highway['loaderCalls'].append(list(struct.unpack('<3H', cpu.mem_read(0xd0000 + sp, 6))))
        cpu.reg_write(UC_X86_REG_SP, sp + 6)
        cpu.reg_write(UC_X86_REG_IP, 0x18d0)
        return
    if address == code1058 + 0x0f56:
        highway['attributes'] += 1
        return
    if address == code1048 + 0x057e:
        sp = cpu.reg_read(UC_X86_REG_SP)
        highway['manaRefreshes'].append(struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0])
        ret(2)
        return
    if address == code1058 + 0x1d72:
        sp = cpu.reg_read(UC_X86_REG_SP)
        highway['dialogs'].append(list(struct.unpack('<4H', cpu.mem_read(0xd0000 + sp + 4, 8))))
        ret(8)
        return
    story_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = highway_hook
for name, index, y, mana, max_mana, health, max_health, clock_low, day in (
    ('highway-link-0', 3, 22, 10, 22, 11, 33, 0x1000, 1),
    ('highway-link-1', 4, 23, 22, 22, 7, 27, 0xe000, 255),
):
    handle = word(0x4960 + index * 2)
    if handle not in native['heap']:
        raise AssertionError(('missing highway event object', index, handle))
    pointer, size = native['heap'][handle]
    highway.update(object=handle, attributes=0, manaRefreshes=[], dialogs=[], loaderCalls=[])
    cell = 0xce2 + y * 64 * 3
    cpu.mem_write(0xd0000 + cell, bytes((cpu.mem_read(0xd0000 + cell, 1)[0], 1, index)))
    cpu.mem_write(0xd0000 + 0x4d1c, bytes((y, 0)))
    cpu.mem_write(0xd0000 + 0x96, struct.pack('<H', 1))
    cpu.mem_write(0xd0000 + 0x98, struct.pack('<H', 2))
    cpu.mem_write(0xd0000 + 0x4eae, struct.pack('<H', 0x1234))
    cpu.mem_write(0xd0000 + 0x3cfa, struct.pack('<I', 0x40000000 | clock_low))
    cpu.mem_write(0xd0000 + 0x4c52, bytes((day,)))
    cpu.mem_write(0xd0000 + 0x4cfc, struct.pack('<HHHH', health, max_health, mana, max_mana))
    cpu.mem_write(0xd0000 + 0x4cf4, bytes(4))
    clock_before = struct.unpack('<I', cpu.mem_read(0xd0000 + 0x3cfa, 4))[0]
    call(18, 0x0b70, [])
    clock_after = struct.unpack('<I', cpu.mem_read(0xd0000 + 0x3cfa, 4))[0]
    object_bytes = bytes(cpu.mem_read(0xd0000 + pointer, size))
    if object_bytes[5] >> 2 != 19 or struct.unpack_from('<H', object_bytes, 6)[0] != 0x36b:
        raise AssertionError(('highway event object changed', index, object_bytes.hex()))
    highway_events.append({
        'name': name,
        'objectIndex': index,
        'position': [0, y],
        'clockBefore': clock_before,
        'clockAfter': clock_after,
        'clockDelta': (clock_after - clock_before) & 0xffffffff,
        'dayBefore': day,
        'dayAfter': cpu.mem_read(0xd0000 + 0x4c52, 1)[0],
        'healthBefore': health,
        'maximumHealth': max_health,
        'healthAfter': word(0x4cfc),
        'manaBefore': mana,
        'maximumMana': max_mana,
        'manaAfter': word(0x4d00),
        'attributeRecoveryCalls': highway['attributes'],
        'manaRefreshes': highway['manaRefreshes'].copy(),
        'dialogCalls': highway['dialogs'].copy(),
        'nativeLoaderArgs': highway['loaderCalls'].copy(),
    })

if [(row['nativeLoaderArgs'], len(row['manaRefreshes']), row['clockDelta'], row['dayAfter'], row['healthAfter'], row['manaAfter']) for row in highway_events] != [
    ([[0, 0, 7]], 12, 0x000d2f00, 2, 33, 22),
    ([[0, 1, 7]], 0, 0x000d2f00, 0, 27, 22),
]:
    raise AssertionError(('native highway event traces changed', highway_events))

with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz', 'rt') as stream:
    fixed_cases = json.load(stream)['cases']
fixed_routes = []
for level, x, y in ((7, 11, 0), (8, 12, 0), (8, 12, 39), (9, 12, 23)):
    state = next(case for case in fixed_cases if case['level'] == level)
    data = bytes.fromhex(state['afterFull'])
    cpu.mem_write(0xd0000, data)
    native['heap'].clear()
    for raw_handle, raw_hex in state['records'].items():
        handle = int(raw_handle); record = bytes.fromhex(raw_hex)
        pointer = struct.unpack_from('<H', data, handle)[0]
        native['heap'][handle] = (pointer, len(record))
        cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
        cpu.mem_write(0xd0000 + pointer, record)
    native['next_handle'] = state['nextHandle']
    cell = 0xce2 + (y * 64 + x) * 3
    index = data[cell + 2]
    object_handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
    object_pointer, _ = native['heap'][object_handle]
    object_bytes = bytes(cpu.mem_read(0xd0000 + object_pointer, 8))
    if object_bytes[5] >> 2 != 7:
        raise AssertionError(('fixed route cell is not a native event7', level, x, y, object_bytes.hex()))
    highway.update(object=object_handle, loaderCalls=[])
    cpu.mem_write(0xd4d1c, bytes((y, x)))
    cpu.mem_write(0xd4eae, struct.pack('<H', 0x1234))
    cpu.mem_write(0xd4eb6, b'\x01')
    cpu.mem_write(0xd4d28, b'\x00')
    cpu.mem_write(0xd098, struct.pack('<H', 2))
    call(18, 0x0b70, [])
    fixed_routes.append({
        'level': level, 'position': [x, y], 'objectIndex': index, 'object': object_bytes.hex(),
        'nativeLoaderArgs': highway['loaderCalls'].copy(),
    })
if [row['nativeLoaderArgs'] for row in fixed_routes] != [[[0, 0, 8]], [[0, 0, 9]], [[0, 2, 7]], [[0, 2, 8]]]:
    raise AssertionError(('fixed event7 routes changed', fixed_routes))

assert traces[0]['pageCalls'] == [[2, 3, 0x1234]]
assert traces[0]['resources'][0][:4] == [260, 0, 3, 0]
assert traces[0]['flags'] == '10' and traces[0]['history'][6:8] == '01' and traces[0]['busy'] == '0000'
assert traces[1]['pageCalls'] == [] and traces[1]['flags'] == '10'
assert traces[2]['pageCalls'] == [] and traces[2]['messageBoxes'] == [] and traces[2]['flags'] == '00'
assert other_parchment in traces[2]['playerBagHandles'] and bytes.fromhex(traces[2]['otherParchmentRecord']) == other_before
assert traces[3]['pageCalls'] == [[1, 2, 0x1234]] and traces[3]['resources'][0][:4] == [260, 0, 2, 0]
assert traces[3]['messageBoxes'] == [dict(style=0, titleId=0x157, textId=0x36a, owner=0x1234,
    title='Castle of the Winds', text='On inspiration, you read the scrap of parchment.')]
assert traces[3]['flags'] == '08' and traces[3]['history'][4:6] == '01' and traces[3]['busy'] == '0000'
assert traces[3]['firstConnection'] == '270a1502', traces[3]
assert parchment in traces[3]['playerBagHandlesBeforePrompt'] and other_parchment in traces[3]['playerBagHandlesBeforePrompt']
assert parchment not in traces[3]['playerBagHandles'] and not traces[3]['parchmentAllocated']
assert other_parchment in traces[3]['playerBagHandles'] and bytes.fromhex(traces[3]['otherParchmentRecord']) == other_before
assert traces[4]['pageCalls'] == [] and traces[4]['flags'] == '08' and traces[4]['firstConnection'] == '270a1502', traces[4]
assert traces[5]['indices'] == [3, 4] and all(bytes.fromhex(raw)[5] & 0xfc == 0x4c for raw in traces[5]['objects'].values())
assert all(bytes.fromhex(raw)[6:8] == b'k\x03' for raw in traces[5]['objects'].values())

result = {
    'sourceSha256': hashlib.sha256(source).hexdigest(),
    'traces': traces,
    'highwayEvents': highway_events,
    'fixedDungeonEvents': fixed_routes,
    'limits': [
        'Actual1050:0714 kind20/subtype1 removal and prompt/page2, subtype2 ignore, flag8 redirect, type7 page3, and flag0x10 object branches execute.',
        'MessageBox, resource/window/menu and graphics calls are bounded presentation shims; window pixels and real Windows input are not compared. Elapsed entity/effect work is skipped with zero saved time.',
        'Actual1088:0b70 event19 branch and1050:097a connection lookup execute for both level7 links. Attribute recovery calls, mana redraws, MessageBox presentation, LOCALLOCK/LOCALUNLOCK and destination1050:0494 are bounded shims; the loader is captured and skipped.',
        'Actual1088:0b70 event7 dispatch and1050:097a connection lookup execute on native-constructed levels7/8/9 at level7 north, level8 north/south and level9 south exits. LOCALLOCK/LOCALUNLOCK and destination1050:0494 are bounded shims; the loader is captured and skipped.',
    ],
}
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/burned-town-entry-story-episode-1.json.gz', 'wt', encoding='utf-8') as stream:
    json.dump(result, stream, separators=(',', ':'))
print(json.dumps({**result, 'traces': [{key: value for key, value in row.items() if key != 'objects'} for row in traces]}, indent=2))

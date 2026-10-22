"""Capture actual 03aa frames for fixed campaign dungeon levels7-9 and burned town21."""
import contextlib, copy, gzip, hashlib, io, json, re, runpy, struct
from pathlib import Path

root = Path(__file__).resolve().parents[1]
evidence = root / 'evidence/ghidra'
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_live_scene_graphics.py')),
                         run_name='fixed_campaign_scene_setup')
with gzip.open(evidence / 'fixed-campaign-dungeons-episode-1.json.gz', 'rt') as stream:
    constructors = json.load(stream)
source, cpu, segments = env['source'], env['cpu'], env['segments']
if hashlib.sha256(source).hexdigest() != constructors['sourceSha256']:
    raise ValueError('Fixed-dungeon constructor fixture source differs.')

api_names = {0x1e4: 'SetRect', 0x148: 'UnrealizeObject', 0x134: 'LPtoDP',
             0x178: 'ClientToScreen', 0x144: 'SetBrushOrg', 0x1f4: 'FillRect',
             0xc4: 'LineTo', 0xc8: 'MoveTo', 0xec: 'SelectObject', 0x128: 'GetStockObject'}
api_addresses = {}
assembly = (evidence / 'episode-1-drawing/10a0_23a6-FUN_10a0_23a6.asm').read_text().splitlines()
for line in assembly:
    match = re.match(r'10a0:([0-9a-f]+)\t[0-9a-f]+\tCALLF 0x2cf0:([0-9a-f]+)$', line)
    if not match:
        continue
    site, target = (int(value, 16) for value in match.groups())
    if target not in api_names or target in api_addresses:
        continue
    offset, segment = struct.unpack_from('<HH', cpu.mem_read(segments[20]['address'] + site, 5), 1)
    address = segment * 16 + offset
    if address not in env['stubs']:
        raise ValueError(f'Unmapped native GDI import at 10a0:{site:04x}.')
    api_addresses[target] = (address, api_names[target])
if set(api_addresses) != set(api_names):
    raise ValueError('The 10a0:23a6 native GDI call list changed.')

brushes = {0x41de: 0x7001, 0x4eaa: 0x7002, 0x495c: 0x7003, 0x3cf8: 0x7004,
           0x3d08: 0x7005, 0x4ea0: 0x7006, 0x4ea2: 0x7007}
brush_ids = {**{0x8000 + index: index for index in range(20)},
             0x7001: 20, 0x7002: 21, 0x7003: 22, 0x7004: 23,
             0x7007: 24, 0x7006: 25, 0x7005: 5}
brush_names = {value: f'10f8:{offset:04x}' for offset, value in brushes.items()}
api_by_address = {address: name for address, name in api_addresses.values()}
paint_api, stock_api = env['paint_api'], env['stock_api']
graphics_hook, ret = env['graphics_hook'], env['ret']
store_hook, render_env = env['store_hook'], env['render_env']
points, selected, origin = {}, {}, (0, 0)

def hook(cpu, address, size, user):
    global origin
    name = api_by_address.get(address)
    if name:
        args = 0xd0000 + cpu.reg_read(env['UC_X86_REG_SP']) + 4
        if name == 'SetRect':
            bottom, right, top, left, offset, segment = struct.unpack('<6H', cpu.mem_read(args, 12))
            cpu.mem_write(segment * 16 + offset, struct.pack('<4H', left, top, right, bottom)); ret(12, 1)
        elif name == 'UnrealizeObject':
            brush = struct.unpack('<H', cpu.mem_read(args, 2))[0]
            if brush not in brush_names: raise ValueError(f'Unknown native pattern brush {brush:04x}.')
            ret(2, 1)
        elif name == 'LPtoDP': ret(8, 1)
        elif name == 'ClientToScreen': ret(6, 1)
        elif name == 'SetBrushOrg':
            y, x, dc = struct.unpack('<3h', cpu.mem_read(args, 6)); origin = (x, y); ret(6, 0)
        elif name == 'FillRect':
            brush, offset, segment, dc = struct.unpack('<4H', cpu.mem_read(args, 8))
            left, top, right, bottom = struct.unpack('<4h', cpu.mem_read(segment * 16 + offset, 8))
            if brush not in brush_ids:
                ip, segment = struct.unpack('<HH', cpu.mem_read(0xd0000 + cpu.reg_read(env['UC_X86_REG_SP']), 4))
                raise ValueError(f'Unknown native scene brush {brush:04x} at {segment:04x}:{ip:04x}, args {bytes(cpu.mem_read(args, 8)).hex()}.')
            brush_id = brush_ids[brush]
            render_env['dcs'][dc].append([1, brush_id, left, top, right - left, bottom - top, False,
                                           origin[0] if brush_id >= 20 else 0,
                                           origin[1] if brush_id >= 20 else 0])
            ret(8, 1)
        elif name == 'GetStockObject':
            selector = struct.unpack('<H', cpu.mem_read(args, 2))[0]; ret(2, 0x8000 + selector)
        elif name == 'SelectObject':
            obj, dc = struct.unpack('<2H', cpu.mem_read(args, 4)); selected[dc] = obj; ret(4, 0)
        elif name in ('MoveTo', 'LineTo'):
            y, x, dc = struct.unpack('<3h', cpu.mem_read(args, 6))
            if name == 'MoveTo': points[dc] = (x, y); ret(6, 1)
            else:
                x1, y1 = points.get(dc, (0, 0)); pen = selected.get(dc, 0)
                render_env['dcs'][dc].append([4, pen, x1, y1, x - x1, y - y1, False, 0, 0])
                points[dc] = (x, y); ret(6, 1)
        return
    sp = cpu.reg_read(env['UC_X86_REG_SP']); args = 0xd0000 + sp + 4
    if address == stock_api:
        selector = struct.unpack('<H', cpu.mem_read(args, 2))[0]; ret(2, 0x8000 + selector); return
    if address in paint_api:
        name = paint_api[address]
        if name == 'begin':
            offset, segment, hwnd = struct.unpack('<3H', cpu.mem_read(args, 6))
            cpu.mem_write(segment * 16 + offset,
                          struct.pack('<6H', 1, 0, 0, 0, env['scene_width'] * 32, env['scene_height'] * 32) + bytes(20))
            ret(6, 1)
        elif name == 'end': ret(6, 1)
        elif name == 'get': ret(2, 1)
        else: ret(4, 1)
        return
    if address in (segments[20]['address'] + 0x137e, segments[20]['address'] + 0x1620,
                   segments[20]['address'] + 0x1326):
        ret({segments[20]['address'] + 0x137e: 2, segments[20]['address'] + 0x1620: 4,
             segments[20]['address'] + 0x1326: 6}[address]); return
    if address == segments[20]['address'] + 0xe3e and struct.unpack('<H', cpu.mem_read(args, 2))[0] == 0:
        ret(8); return
    graphics_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = hook

def normalized(operations):
    result = []
    for operation in operations:
        if len(operation) >= 7 and operation[0] == 1 and operation[1] < 20 and operation[4] % 32 == 0 and operation[5] == 32 and not operation[6]:
            kind, resource, x, y, width, height, mirrored = operation[:7]
            result.extend([[kind, resource, px, y, 32, 32, False] for px in range(x, x + width, 32)])
        else:
            result.append(operation)
    return result

traces = []
for level in (7, 8, 9, 21):
  level_cases = [row for row in constructors['cases'] if row['level'] == level]
  for seed_index, constructor in enumerate(level_cases):
    data = bytearray.fromhex(constructor['afterFull'])
    cpu.mem_write(0xd0000, bytes(data)); env['native']['heap'].clear()
    env['native']['next_handle'] = constructor['nextHandle']
    for handle_text, raw_text in constructor['records'].items():
        handle, raw = int(handle_text), bytes.fromhex(raw_text)
        pointer = struct.unpack_from('<H', data, handle)[0]
        env['native']['heap'][handle] = (pointer, len(raw)); cpu.mem_write(0xd0000 + pointer, raw)
    for index in range(20):
        cpu.mem_write(0xd3cfe + index * 2, struct.pack('<H', 0x8000 + index if index else 0))
    cpu.mem_write(0xd3ce2, struct.pack('<H', 0x8000)); cpu.mem_write(0xd05b2, bytes(4))
    cpu.mem_write(0xd4130, struct.pack('<H', 16))
    for index in range(1, 37): cpu.mem_write(0xd4c70 + index * 2, struct.pack('<H', 0x1000 + 18 + index))
    env['call'](21, 0x212a, [])
    height, width = struct.unpack_from('<HH', data, 0x480)
    env['scene_width'], env['scene_height'] = width, height
    for offset, value in ((0x3d84, 0), (0x4be8, 0), (0x4dde, width), (0x3cf6, height), (0x4942, 0), (0x5b2, 0), (0x5b4, 0)):
        cpu.mem_write(0xd0000 + offset, struct.pack('<H', value))
    scene_data = bytes(cpu.mem_read(0xd0000, 0x10000))
    scene_heap = copy.deepcopy(env['native']['heap'])
    scene_next_handle = env['native']['next_handle']
    map_tiles = bytes(cpu.mem_read(0xd0ce2, 64 * height * 3))
    modes = {'all': lambda x, y, tile: True}
    if seed_index == 0:
        modes['pattern'] = lambda x, y, tile: (x * 17 + y * 31) % 7 < 3
        modes['hidden'] = lambda x, y, tile: False
    if level == 7 and seed_index == 0:
        anchor_tips = set()
        for tile in range(103, 114):
            cells = [(index % 64, index // 64) for index in range(64 * height)
                     if map_tiles[index * 3] == tile and index % 64 < width]
            if cells: anchor_tips.add(max(cells, key=lambda pos: (pos[1], pos[0])))
        modes['anchor-tips'] = lambda x, y, tile: (x, y) in anchor_tips
    for mode, explored in modes.items():
        cpu.mem_write(0xd0000, scene_data); env['native']['heap'].clear()
        env['native']['heap'].update(copy.deepcopy(scene_heap)); env['native']['next_handle'] = scene_next_handle
        for y in range(height):
            for x in range(width):
                offset = 0xce3 + (y * 64 + x) * 3
                flags = cpu.mem_read(0xd0000 + offset, 1)[0] & 0xfd
                cpu.mem_write(0xd0000 + offset, bytes((flags | (2 if explored(x, y, map_tiles[(y * 64 + x) * 3]) else 0),)))
        for offset, handle in brushes.items(): cpu.mem_write(0xd0000 + offset, struct.pack('<H', handle))
        list_handle = struct.unpack('<H', cpu.mem_read(0xd4eba, 2))[0]
        actors = []
        if list_handle:
            list_pointer, list_size = env['native']['heap'][list_handle]
            raw_list = bytes(cpu.mem_read(0xd0000 + list_pointer, list_size))
            actors = list(struct.unpack_from('<' + 'H' * struct.unpack_from('<H', raw_list)[0], raw_list, 4))
        before = {'data': bytes(cpu.mem_read(0xd0000, 0x10000)).hex(),
                  'records': {str(handle): bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()
                              for handle, (pointer, size) in sorted(env['native']['heap'].items())}}
        render_env['dcs'] = {1: []}; render_env['next_dc'] = 0x2000; points.clear(); selected.clear(); origin = (0, 0)
        cpu.mem_write(0xd0000 + 0x5b4, bytes(2))
        env['call'](21, 0x3aa, [0, 1])
        if set(env['native']['heap']) != {int(handle) for handle in before['records']}:
            raise ValueError('Native scene rendering changed the fixed-world heap set.')
        after_data = bytearray(cpu.mem_read(0xd0000, 0x10000)); actual_world = after_data[:0x6000]
        expected_world = bytearray.fromhex(before['data'][:0x6000 * 2])
        after_records = {}
        for handle, (pointer, size) in sorted(env['native']['heap'].items()):
            raw = bytes(cpu.mem_read(0xd0000 + pointer, size)); after_records[str(handle)] = raw.hex()
            if handle not in actors and raw.hex() != before['records'][str(handle)]:
                raise ValueError(f'Native scene rendering changed non-actor record {handle:04x}.')
        expected_world[0x4104:0x4124] = actual_world[0x4104:0x4124]
        expected_world[0x5b4:0x5b6] = actual_world[0x5b4:0x5b6]
        if actual_world != expected_world:
            offset = next(index for index, (actual, expected) in enumerate(zip(actual_world, expected_world)) if actual != expected)
            raise ValueError(f'Native scene rendering changed world byte {offset:04x}: {expected_world[offset]:02x}/{actual_world[offset]:02x}.')
        traces.append({'level': level, 'seed': constructor['seed'], 'mode': mode, 'before': before,
                       'operations': normalized(render_env['dcs'][1]), 'buildingDrawState': after_data[0x4104:0x4124].hex(),
                       'redrawFlag': struct.unpack_from('<H', after_data, 0x5b4)[0],
                       'actors': {str(handle): after_records[str(handle)] for handle in actors}})

if len(traces) != 41 or not any(trace['level'] == 7 and trace['mode'] == 'anchor-tips' and
                                any(operation[0] == 3 for operation in trace['operations']) for trace in traces):
    raise ValueError('Fixed-scene cases did not exercise all fixed campaign levels and a partially revealed building.')
result = {'sourceSha256': hashlib.sha256(source).hexdigest(), 'fogStockObject': env['fog_stock'],
          'traces': traces, 'limits': ['Actual03aa/0720/08c4 paint, all eight constructor seeds for fixed dungeons7-9 and burned town21, plus fog patterns, stateful terrain symbols and level7 building bitmaps.',
                                       'All GDI/DC/resource calls are abstract shims; full client rectangle and zero scroll are supplied. The documented0x20-byte building draw-state scratch at0x4104 and stateful-symbol redraw flag at0x5b4 are allowed to change; other globals, map data and non-actor records are asserted unchanged.',
                                       'No loader or trapdoor transition, game entry, Windows/browser pixels, partial dirty rectangle, map/monochrome view, or deeper level is covered.']}
with gzip.open(evidence / 'fixed-campaign-dungeon-scene-graphics-episode-1.json.gz', 'wt') as stream:
    json.dump(result, stream, separators=(',', ':'))
print(json.dumps({'cases': len(traces), 'draws': sum(len(trace['operations']) for trace in traces),
                  'buildingBitmaps': sum(op[0] == 3 for trace in traces for op in trace['operations'])}))

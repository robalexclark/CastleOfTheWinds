"""Trace native 10a0:23a6 GDI calls for symbols present in fixed levels7-9."""
import contextlib, copy, gzip, hashlib, io, json, re, runpy, struct
from pathlib import Path

root = Path(__file__).resolve().parents[1]
evidence = root / 'evidence/ghidra'
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
with gzip.open(evidence / 'fixed-campaign-dungeons-episode-1.json.gz', 'rt') as stream:
    constructors = json.load(stream)
source = env['source']
if hashlib.sha256(source).hexdigest() != constructors['sourceSha256']:
    raise ValueError('Fixed-dungeon constructor fixture source differs.')

# These import ordinals are taken from the Ghidra 10a0:23a6 call list and assembly.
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
    encoded = bytes(env['cpu'].mem_read(env['segments'][20]['address'] + site, 5))
    offset, segment = struct.unpack_from('<HH', encoded, 1)
    address = segment * 16 + offset
    if address not in env['stubs']:
        raise ValueError(f'Unmapped native GDI import at 10a0:{site:04x}.')
    api_addresses[target] = (address, api_names[target])
if set(api_addresses) != set(api_names):
    raise ValueError('The 10a0:23a6 native GDI call list changed.')

# CreatePatternBrush outputs are display handles; stable IDs make each native brush distinct.
brushes = {0x41de: 0x7001, 0x4eaa: 0x7002, 0x495c: 0x7003, 0x3cf8: 0x7004,
           0x3d08: 0x7005, 0x4ea0: 0x7006, 0x4ea2: 0x7007}
brush_names = {value: f'10f8:{offset:04x}' for offset, value in brushes.items()}
target_glyphs = {ord(char) for char in "!#%'0246"}
code = bytes(env['cpu'].mem_read(env['segments'][20]['address'], len(env['segments'][20]['original'])))
events, points, selected = [], {}, {}
address_names = {address: name for address, name in api_addresses.values()}
original_hook = env['store_hook'].__globals__['hook']

def hook(cpu, address, size, user):
    name = address_names.get(address)
    if name is None:
        return original_hook(cpu, address, size, user)
    args = 0xd0000 + cpu.reg_read(env['UC_X86_REG_SP']) + 4
    if name == 'SetRect':
        bottom, right, top, left, offset, segment = struct.unpack('<6H', cpu.mem_read(args, 12))
        cpu.mem_write(segment * 16 + offset, struct.pack('<4H', left, top, right, bottom))
        events.append([name, left, top, right, bottom])
        env['ret'](12, 1)
    elif name == 'UnrealizeObject':
        brush = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        events.append([name, brush_names.get(brush, f'{brush:04x}')])
        env['ret'](2, 1)
    elif name == 'LPtoDP':
        count, offset, segment, dc = struct.unpack('<4H', cpu.mem_read(args, 8))
        events.append([name, count, *struct.unpack('<2h', cpu.mem_read(segment * 16 + offset, 4)), dc])
        env['ret'](8, 1)
    elif name == 'ClientToScreen':
        offset, segment, window = struct.unpack('<3H', cpu.mem_read(args, 6))
        events.append([name, *struct.unpack('<2h', cpu.mem_read(segment * 16 + offset, 4)), window])
        env['ret'](6, 1)
    elif name == 'SetBrushOrg':
        y, x, dc = struct.unpack('<3h', cpu.mem_read(args, 6))
        events.append([name, dc, x, y])
        env['ret'](6, 0)
    elif name == 'FillRect':
        brush, offset, segment, dc = struct.unpack('<4H', cpu.mem_read(args, 8))
        rect = struct.unpack('<4h', cpu.mem_read(segment * 16 + offset, 8))
        events.append([name, brush_names.get(brush, f'{brush:04x}'), *rect, dc])
        env['ret'](8, 1)
    elif name == 'GetStockObject':
        selector = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        env['ret'](2, 0x8000 + selector)
    elif name == 'SelectObject':
        obj, dc = struct.unpack('<2H', cpu.mem_read(args, 4))
        selected[dc] = obj
        events.append([name, dc, obj])
        env['ret'](4, 0)
    elif name in ('MoveTo', 'LineTo'):
        y, x, dc = struct.unpack('<3h', cpu.mem_read(args, 6))
        if name == 'MoveTo':
            points[dc] = (x, y)
            events.append([name, dc, x, y])
        else:
            start_x, start_y = points.get(dc, (0, 0))
            events.append([name, dc, selected.get(dc, 0), start_x, start_y, x, y])
            points[dc] = (x, y)
        env['ret'](6, 1)

env['store_hook'].__globals__['hook'] = hook
traces = []
for level in (7, 8, 9):
    trace = next(row for row in constructors['cases'] if row['level'] == level)
    data = bytearray(env['cpu'].mem_read(0xd0000, 65536))
    after = bytes.fromhex(trace['after'])
    data[:len(after)] = after
    env['cpu'].mem_write(0xd0000, bytes(data))
    heap = env['native']['heap']
    heap.clear()
    env['native']['next_handle'] = trace['nextHandle']
    for handle_text, raw_text in trace['records'].items():
        handle, raw = int(handle_text), bytes.fromhex(raw_text)
        pointer = struct.unpack_from('<H', data, handle)[0]
        heap[handle] = (pointer, len(raw))
        env['cpu'].mem_write(0xd0000 + pointer, raw)
    for offset, handle in brushes.items():
        env['cpu'].mem_write(0xd0000 + offset, struct.pack('<H', handle))
    terrain = bytes.fromhex(trace['map'])
    seen = set()
    for cell in range(0, len(terrain), 3):
        tile = terrain[cell]
        glyph = code[0x10f + tile * 4]
        if glyph not in target_glyphs or tile in seen:
            continue
        seen.add(tile)
        y, x = divmod(cell // 3, 64)
        events.clear(); points.clear(); selected.clear()
        env['cpu'].mem_write(0xd0000 + 0x5b4, bytes(2))
        # The far-call return selector stands in for the dispatcher's pushed CS word.
        env['call'](21, 0x23a6, [0xce2 + cell, y * 32, x * 32, 1])
        brush_ids = {'8001': 1, '8002': 2, '10f8:41de': 20, '10f8:4eaa': 21,
                     '10f8:495c': 22, '10f8:3cf8': 23, '10f8:4ea2': 24,
                     '10f8:4ea0': 25, '10f8:3d08': 5}
        operations, origin = [], (0, 0)
        for event in events:
            if event[0] == 'SetBrushOrg':
                origin = (event[2], event[3])
            elif event[0] == 'FillRect':
                _, brush, left, top, right, bottom, _ = event
                if brush not in brush_ids:
                    raise ValueError(f'Unmapped native symbol brush {brush}.')
                brush_id = brush_ids[brush]
                operations.append([1, brush_id, left, top,
                                   right - left, bottom - top, False,
                                   origin[0] if brush_id >= 20 else 0,
                                   origin[1] if brush_id >= 20 else 0])
            elif event[0] == 'LineTo':
                _, _, pen, x1, y1, x2, y2 = event
                if pen != 0x8007 or (x1 != x2 and y1 != y2):
                    raise ValueError(f'Unsupported native symbol line {event}.')
                operations.append([4, pen, x1, y1, x2 - x1, y2 - y1, False, 0, 0])
        traces.append({'level': level, 'tile': tile, 'glyph': chr(glyph), 'position': [x, y],
                       'flags': terrain[cell + 1], 'events': copy.deepcopy(events), 'operations': operations,
                       'redrawFlag': struct.unpack('<H', env['cpu'].mem_read(0xd0000 + 0x5b4, 2))[0]})

classes = {row['glyph'] for row in traces}
expected = {'%', '0', '2', '4', '6'}
if classes != expected:
    raise ValueError(f'Expected fixed-level stateful symbols {expected}, got {classes}.')
result = {'sourceSha256': constructors['sourceSha256'], 'renderer': '10a0:23a6', 'brushHandles': brush_names,
          'traces': traces, 'limits': ['One direct native 23a6 call per distinct stateful tile in the first captured constructor for levels7-9; constructor fixtures have eight seeds per level.',
                                       'GDI resource creation, LPtoDP/ClientToScreen transforms and pixel output are shimmed; brush handles are symbolic outputs.',
                                       'This does not execute the 08c4 dispatch gates, full scene renderer, loader, browser, or Windows GDI.']}
with gzip.open(evidence / 'fixed-campaign-dungeon-symbols-episode-1.json.gz', 'wt') as stream:
    json.dump(result, stream, separators=(',', ':'))
print(json.dumps({'traces': len(traces), 'classes': sorted(classes), 'events': sum(len(row['events']) for row in traces)}))

"""Execute generated and fixed-level trap dispatch against the original 1088:0b70 routine."""
import copy, gzip, hashlib, json, struct, sys, xml.etree.ElementTree as ET
from pathlib import Path

root = Path(__file__).resolve().parents[2]
clock_level20_kind13=sys.argv[1:]==['--level20-kind13']
if sys.argv[1:] and not clock_level20_kind13:raise SystemExit('usage: check_dungeon_traps.py [--level20-kind13]')
population_path = root / 'CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz'
population = json.load(gzip.open(population_path, 'rt'))
constructor_path = root / 'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz'
constructor = json.load(gzip.open(constructor_path, 'rt'))
clock_constructor_path = root / 'CastleOfTheWinds/evidence/ghidra/dungeon-level20-clock-constructor-episode-1.json.gz'
clock_constructor = json.load(gzip.open(clock_constructor_path, 'rt'))
fixed_campaign_path = root / 'CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz'
fixed_campaign = json.load(gzip.open(fixed_campaign_path, 'rt'))
setup = Path(__file__).with_name('check_dungeon_item_population.py')
source = setup.read_text().split('memory=bytes(cpu.mem_read(0,0x100000))')[0]
exec(compile(source, str(setup), 'exec'))
source_bytes = source
memory = bytes(cpu.mem_read(0, 0x100000))
base_heap = copy.deepcopy(native['heap'])
base_next_handle = native['next_handle']
base_free_buffers = copy.deepcopy(free_buffers)
base_global_next = global_next
base_globals_heap = copy.deepcopy(globals_heap)

def place_record(handle, raw):
    if handle in native['heap']:
        pointer, size = native['heap'][handle]
        if len(raw) > size:
            pointer = space(len(raw), handle)
    else:
        pointer = space(len(raw))
    native['heap'][handle] = (pointer, len(raw))
    cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
    cpu.mem_write(0xd0000 + pointer, raw)

def restore_trace(trace):
    cpu.mem_write(0, memory)
    native['heap'].clear(); native['heap'].update(copy.deepcopy(base_heap))
    native['next_handle'] = base_next_handle
    free_buffers[:] = copy.deepcopy(base_free_buffers)
    globals_heap.clear(); globals_heap.update(copy.deepcopy(base_globals_heap))
    global global_next
    global_next = base_global_next
    data = bytes.fromhex(trace['after']['data'])
    cpu.mem_write(0xd0000, data)
    for key, value in trace['after']['records'].items():
        place_record(int(key), bytes.fromhex(value))
    native['next_handle'] = trace['after']['nextHandle']

def free_trap_cell(trace, kind):
    data = bytes.fromhex(trace['after']['data'])
    height, width = struct.unpack_from('<HH', data, 0x480)
    records = trace['after']['records']
    for y in range(height):
        for x in range(width):
            cell = 0xce2 + (y * 64 + x) * 3
            if data[cell] not in (34, 161) or not data[cell + 1] & 1:
                continue
            index = data[cell + 2]
            handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
            raw = bytes.fromhex(records[str(handle)])
            if raw[4] & 0x7f == kind:
                return x, y, index
    raise AssertionError(('native trap missing', trace['level'], kind))

case_specs = [
    (1, 2, 20, 11, 45, 0, 100, 0, True, 0),
    (1, 2, 20, 11, 0, 0, 100, 0, False, 0),
    (1, 2, 20, 11, 200, 0, 100, 0, False, 0),
    (12, 2, 20, 11, 45, 0, 100, 0, True, 0),
    (2, 2, 16, 13, 100, 0, 100, 0, True, 0),
    (2, 2, 16, 13, 0, 2, 100, 0, True, 0),
    (3, 1, 16, 18, 45, 0, 100, 0, True, 0),
    (4, 1, 11, 29, 45, 0, 100, 12000, True, 0),
    (5, 1, 15, 4, 100, 0, 100, 0, True, 0),
    (5, 1, 15, 4, 0, 2, 1, 0, True, 0),
    (6, 8, 6, 45, 100, 0, 100, 0, True, 0),
    (6, 8, 6, 45, 0, 0, 100, 0, True, 0),
    (7, 11, 52, 45, 100, 0, 100, 0, True, 0),
    (7, 11, 52, 45, 0, 2, 100, 0, True, 0),
    (1, 2, 20, 11, 45, 0, 100, 0, True, 1),
]
cases = [(population['traces'][case], kind, case, x, y, dex, resistance, health, carried, hidden, area_gate)
    for kind, case, x, y, dex, resistance, health, carried, hidden, area_gate in case_specs]
level6_trace = constructor['traces'][31]
assert level6_trace['level'] == 6 and struct.unpack_from('<H', bytes.fromhex(level6_trace['after']['data']), 0x4c60)[0] == 3
cases.extend((level6_trace, kind, 31, None, None, dex, resistance, health, 0, True, 0)
    for kind, dex, resistance, health in [
        *((kind, 100, 0, 100) for kind in range(1, 10)),
        (8, 100, 2, 100), (9, 100, 2, 1),
        (10, 100, 0, 100), (10, 100, 2, 100), (10, 100, 0, 1),
    ])
level14_trace = next(trace for trace in constructor['traces'] if trace['level'] == 14 and trace['seed'] == 0x12472cff)
cases.extend((level14_trace, 15, 200 + index, None, None, dex, resistance, health, 0, True, 0)
    for index, (dex, resistance, health) in enumerate(((84, 0, 100), (9, 2, 100), (0, 0, 2)))
)
level17_trace = next(trace for trace in constructor['traces'] if trace['level'] == 17 and trace['seed'] == 0x126cda0d)
cases.append((level17_trace, 18, 300, None, None, 0, 0, 100, 0, True, 0))
level18_trace = next(trace for trace in constructor['traces'] if trace['level'] == 18 and trace['seed'] == 0x12472cff)
cases.append((level18_trace, 4, 400, None, None, 0, 0, 100, 0, True, 0))
fixed_level8_case_index = next(index for index, trace in enumerate(fixed_campaign['cases']) if trace['level'] == 8)
fixed_level8 = fixed_campaign['cases'][fixed_level8_case_index]
fixed_level8_trace = dict(level=8, after=dict(data=fixed_level8['afterFull'], records=fixed_level8['records'], nextHandle=fixed_level8['nextHandle']))
cases.extend((fixed_level8_trace, kind, 100 + fixed_level8_case_index, x, y, 0, 0, 100, 0, True, 0)
    for kind, x, y in ((1, 18, 9), (5, 5, 24)))
if clock_level20_kind13:
    cases = [(clock_constructor['traces'][0], 13, 1300, None, None, 100, 0, 100, 0, True, 0)]

native_cases = []
for trace, kind, case, x, y, dex, resistance, health, carried, hidden, area_gate in cases:
    actual_x, actual_y, index = free_trap_cell(trace, 1 if kind in (10, 12) else kind)
    if x is not None:
        assert (x, y) == (actual_x, actual_y), (kind, x, y, actual_x, actual_y)
    x, y = actual_x, actual_y
    restore_trace(trace)
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    data[0x4d1c:0x4d1e] = bytes((y, x))
    cell = 0xce2 + (y * 64 + x) * 3
    if not hidden:
        data[cell + 1] &= 0xef
    if case == 400:
        assert data[cell] == 34 and cpu.mem_read(segments[20]['address'] + 0x10f + 61 * 4, 1)[0] == 11
        data[cell] = 61
    data[0x4cef] = dex
    resistance_address = 0x4918 if kind in (8, 15) else 0x492c if kind == 10 else 0x4926
    struct.pack_into('<h', data, resistance_address, resistance)
    struct.pack_into('<H', data, 0x492e, area_gate)
    if area_gate:
        struct.pack_into('<H', data, 0x330, 0x5678)
    struct.pack_into('<H', data, 0x4cfc, health)
    struct.pack_into('<H', data, 0x98, 2)
    root_handle = struct.unpack_from('<H', data, 0x4dea)[0]
    root_pointer, root_size = native['heap'][root_handle]
    root_record = bytearray(cpu.mem_read(0xd0000 + root_pointer, root_size))
    struct.pack_into('<I', root_record, 0xc, carried)
    capacity = struct.unpack_from('<I', root_record, 0x14)[0]
    if capacity == 0:
        struct.pack_into('<I', root_record, 0x14, 25000)
    cpu.mem_write(0xd0000 + root_pointer, bytes(root_record))
    seed = 0x91e10da5 ^ (kind * 0x01010101) ^ (dex * 0x101)
    struct.pack_into('<I', data, 0x4eb2, seed & 0xffffffff)
    cpu.mem_write(0xd0000, bytes(data))
    if kind in (10, 12):
        handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
        pointer, size = native['heap'][handle]
        trap = bytearray(cpu.mem_read(0xd0000 + pointer, size))
        trap[4] = (trap[4] & 0x80) | kind
        cpu.mem_write(0xd0000 + pointer, bytes(trap))
    before = dict(data=bytes(data).hex(), records={str(h): bytes(cpu.mem_read(0xd0000+p,n)).hex() for h,(p,n) in sorted(native['heap'].items())}, nextHandle=native['next_handle'])
    messages = []
    def trap_hook(cpu, address, size, user):
        if address == segments[9]['address'] + 0x298:
            sp = cpu.reg_read(UC_X86_REG_SP); mode, text_id = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
            messages.append(dict(kind='id', mode=mode, id=text_id)); ret(4); return
        if address == segments[9]['address'] + 0xca:
            sp = cpu.reg_read(UC_X86_REG_SP); mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
            raw = bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0]
            messages.append(dict(kind='text', mode=mode, text=raw.decode('latin1'))); ret(4); return
        if address in stubs:
            module, ordinal = stubs[address]
            if module in (2, 3):
                exports_path = Path('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16') / ('gdi.exports' if module == 2 else 'user.exports')
                exports = ET.parse(exports_path).getroot()
                entry = next(e for e in exports if int(e.attrib['ORDINAL']) == ordinal)
                ret(int(entry.attrib['PURGE']), 0)
                return
        dungeon_hook(cpu, address, size, user)
    store_hook.__globals__['hook'] = trap_hook
    call(18, 0xb70, [])
    after = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(), records={str(h): bytes(cpu.mem_read(0xd0000+p,n)).hex() for h,(p,n) in sorted(native['heap'].items())}, nextHandle=native['next_handle'])
    messages_after_trap = list(messages)
    expiry_after = expiry_messages = None
    if kind == 18:
        messages.clear()
        call(17, 0x02e4, [30, 0x4ce6, 0x4e1e])
        expiry_after = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(), records={str(h): bytes(cpu.mem_read(0xd0000+p,n)).hex() for h,(p,n) in sorted(native['heap'].items())}, nextHandle=native['next_handle'])
        expiry_messages = list(messages)
    native_cases.append(dict(level=trace['level'], kind=kind, traceIndex=case, x=x, y=y, seed=seed & 0xffffffff, dex=dex, resistance=resistance, resistanceAddress=resistance_address, health=health, areaGate=area_gate,
        terrainOverride=61 if case == 400 else None,
        branchId='episode1-trap-kind12-sleep' if kind == 12 else None,
        carriedWeight=carried, hidden=hidden, before=before, after=after, messages=messages_after_trap, expiryAfter=expiry_after, expiryMessages=expiry_messages))

def trapdoor_seed(distance):
    for candidate in range(1, 100000):
        state = (candidate * 69069 + 1) & 0xffffffff
        first = ((state >> 16) * 2) >> 16
        if first == 0 and distance == 1:
            return candidate
        if first != 0:
            state = (state * 69069 + 1) & 0xffffffff
            second = ((state >> 16) * 2) >> 16
            if second == distance - 2:
                return candidate
    raise AssertionError(('trapdoor seed not found', distance))

trapdoor_cases = []
level6_trace = constructor['traces'][31]
for distance in (1, 2, 3):
    restore_trace(level6_trace)
    x, y, index = free_trap_cell(level6_trace, 1)
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    data[0x4d1c:0x4d1e] = bytes((y, x))
    seed = trapdoor_seed(distance)
    struct.pack_into('<I', data, 0x4eb2, seed)
    cpu.mem_write(0xd0000, bytes(data))
    handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
    pointer, size = native['heap'][handle]
    trap = bytearray(cpu.mem_read(0xd0000 + pointer, size)); trap[4] = (trap[4] & 0x80) | 11
    cpu.mem_write(0xd0000 + pointer, bytes(trap))
    before = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                  records={str(h): record(h).hex() for h in sorted(native['heap'])}, nextHandle=native['next_handle'])
    messages, loader_calls = [], []
    def trapdoor_hook(cpu, address, size, user):
        if address == segments[10]['address'] + 0x494:
            sp = cpu.reg_read(UC_X86_REG_SP)
            loader_calls.append(struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6)))
            ret(6); return
        if address == segments[9]['address'] + 0x298:
            sp = cpu.reg_read(UC_X86_REG_SP); mode, text_id = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
            messages.append(dict(kind='id', mode=mode, id=text_id)); ret(4); return
        if address in stubs and stubs[address][0] in (2, 3):
            module, ordinal = stubs[address]
            exports_path = Path('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16') / ('gdi.exports' if module == 2 else 'user.exports')
            exports = ET.parse(exports_path).getroot(); entry = next(e for e in exports if int(e.attrib['ORDINAL']) == ordinal)
            ret(int(entry.attrib['PURGE']), 0); return
        dungeon_hook(cpu, address, size, user)
    store_hook.__globals__['hook'] = trapdoor_hook
    call(18, 0xb70, [])
    after = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                 records={str(h): record(h).hex() for h in sorted(native['heap'])}, nextHandle=native['next_handle'])
    destination = loader_calls[0][2]
    assert loader_calls == [(0, 0xffff, 6 + distance)], ('trapdoor loader request', distance, loader_calls)
    assert any(message.get('kind') == 'id' and message.get('mode') == 0 and message.get('id') == 0x233 for message in messages), ('trapdoor message', messages)
    trapdoor_cases.append(dict(level=6, destination=destination, distance=distance, syntheticType11=True, x=x, y=y, seed=seed,
                               before=before, after=after, loaderCalls=[list(call) for call in loader_calls], messages=messages))

fixture_path = root/'CastleOfTheWinds/evidence/ghidra/dungeon-trap13-level20-episode-1.json.gz' if clock_level20_kind13 else root/'CastleOfTheWinds/evidence/ghidra/dungeon-trap-dispatch-episode-1.json.gz'
coverage = ['One original1088:0b70 kind13 dispatch on the native clock-seeded level20 map at (26,32).', 'The original level20 constructor and visible UI imports retain their separate fixtures and boundaries.'] if clock_level20_kind13 else ['Original generated maps3/4, complete level6 and level18 constructor worlds, a native level14 constructor world, and the fixed level8 map run through the1088:0b70 trap dispatcher. Visible UI imports are skipped; logic, RNG, data-segment bytes and local heap records execute in the original emulator.','The fixture covers types1..10 on levels3/4/6, kind15 on level14, level17 kind18 expiry, one synthetic level18 kind4 dispatch with terrain61/category11, and the fixed level8 type1/type5 traps at their native cells. Three synthetic level6 kind11 records exercise its depth selection and object/message updates, then capture exact1050:0494 requests for destinations7/8/9. Native1050:1e02 rewrites selected kind11 to3 on level6; the generated level3/4/5 thresholds and the level6/20 substitution leave these destination probes outside the natural public route. The loader is covered separately by native constructor, floor-placement and transition fixtures; no complete native trap-to-scene transition is claimed. Other tile actions and levels10–20 remain unclaimed.']
result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(), populationSha256=hashlib.sha256(population_path.read_bytes()).hexdigest(),
    constructorSha256=hashlib.sha256(constructor_path.read_bytes()).hexdigest(), fixedCampaignSha256=hashlib.sha256(fixed_campaign_path.read_bytes()).hexdigest(),
    clockConstructorSha256=hashlib.sha256(clock_constructor_path.read_bytes()).hexdigest(),
    dispatcherSha256=hashlib.sha256(segments[17]['original'][0xb70:0x18f5]).hexdigest(), cases=native_cases, trapdoors=trapdoor_cases,
    limits=coverage)
with gzip.open(fixture_path, 'wt') as output:
    json.dump(result, output, separators=(',', ':'))
print(json.dumps(dict(cases=len(native_cases), trapdoors=[dict(destination=row['destination'], messages=row['messages']) for row in trapdoor_cases], levels=sorted({row['level'] for row in native_cases}), kinds=sorted({row['kind'] for row in native_cases}),
    level6=[dict(kind=row['kind'], messages=row['messages'], health=struct.unpack_from('<H', bytes.fromhex(row['after']['data']), 0x4cfc)[0],
        tile=bytes.fromhex(row['after']['data'])[0xce2 + (row['y'] * 64 + row['x']) * 3:0xce2 + (row['y'] * 64 + row['x']) * 3 + 3].hex())
        for row in native_cases if row['level'] == 6]), indent=2))

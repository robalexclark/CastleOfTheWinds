"""Execute generated-level trap dispatch against the original 1088:0b70 routine."""
import copy, gzip, hashlib, json, struct, xml.etree.ElementTree as ET
from pathlib import Path

root = Path(__file__).resolve().parents[2]
population_path = root / 'CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz'
population = json.load(gzip.open(population_path, 'rt'))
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
            if data[cell] != 34 or not data[cell + 1] & 1:
                continue
            index = data[cell + 2]
            handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
            raw = bytes.fromhex(records[str(handle)])
            if raw[4] & 0x7f == kind:
                return x, y, index
    raise AssertionError(('generated trap missing', trace['level'], kind))

native_cases = []
for kind, case, x, y, dex, resistance, health, carried, hidden, area_gate in [
    (1, 2, 20, 11, 45, 0, 100, 0, True, 0),
    (1, 2, 20, 11, 0, 0, 100, 0, False, 0),
    (1, 2, 20, 11, 200, 0, 100, 0, False, 0),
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
]:
    trace = population['traces'][case]
    actual_x, actual_y, index = free_trap_cell(trace, kind)
    assert (x, y) == (actual_x, actual_y), (kind, x, y, actual_x, actual_y)
    restore_trace(trace)
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    data[0x4d1c:0x4d1e] = bytes((y, x))
    cell = 0xce2 + (y * 64 + x) * 3
    if not hidden:
        data[cell + 1] &= 0xef
    data[0x4cef] = dex
    struct.pack_into('<H', data, 0x4926, resistance)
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
    native_cases.append(dict(kind=kind, populationCase=case, x=x, y=y, seed=seed & 0xffffffff, dex=dex, resistance=resistance, health=health, areaGate=area_gate,
        carriedWeight=carried, hidden=hidden, before=before, after=after, messages=messages))

result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(), populationSha256=hashlib.sha256(population_path.read_bytes()).hexdigest(),
    dispatcherSha256=hashlib.sha256(segments[17]['original'][0xb70:0x18f5]).hexdigest(), cases=native_cases,
    limits=['Original generated maps3/4 run through the 1088:0b70 trap dispatcher. Visible UI imports are skipped; logic, RNG, data-segment bytes and local heap records execute in the original emulator.','The fixture covers generated trap types1..7. Tile actions outside those generated branches, non-trap events, and Windows presentation are not claimed.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-trap-dispatch-episode-1.json.gz', 'wt') as output:
    json.dump(result, output, separators=(',', ':'))
print(json.dumps(dict(cases=len(native_cases), kinds=sorted({row['kind'] for row in native_cases}), messages=[row['messages'] for row in native_cases]), indent=2))

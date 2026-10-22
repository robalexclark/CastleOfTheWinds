"""Execute the original episode-one search action against the fixed level-nine map."""
import copy, gzip, hashlib, json, struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
fixed_path = root / 'CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz'
fixed = json.load(gzip.open(fixed_path, 'rt'))
setup = Path(__file__).with_name('check_dungeon_item_population.py')
setup_source = setup.read_text().split('memory=bytes(cpu.mem_read(0,0x100000))')[0]
environment = {'__file__': str(setup.resolve())}
exec(compile(setup_source, str(setup), 'exec'), environment)
globals().update({key: value for key, value in environment.items() if not key.startswith('__')})

memory = bytes(cpu.mem_read(0, 0x100000))
base_heap = copy.deepcopy(native['heap'])
base_next_handle = native['next_handle']
base_free_buffers = copy.deepcopy(free_buffers)
base_globals_heap = copy.deepcopy(globals_heap)
base_global_next = global_next
level9 = next(trace for trace in fixed['cases'] if trace['level'] == 9 and trace['seed'] == 0x12345678)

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

def snapshot():
    return dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                records={str(handle): record(handle).hex() for handle in sorted(native['heap'])},
                nextHandle=native['next_handle'])

def restore(seed, position, hidden_kind, creature_interrupt=False):
    global global_next
    cpu.mem_write(0, memory)
    native['heap'].clear(); native['heap'].update(copy.deepcopy(base_heap))
    native['next_handle'] = base_next_handle
    free_buffers[:] = copy.deepcopy(base_free_buffers)
    globals_heap.clear(); globals_heap.update(copy.deepcopy(base_globals_heap))
    global_next = base_global_next
    cpu.mem_write(0xd0000, bytes.fromhex(level9['afterFull']))
    for handle, raw in level9['records'].items():
        place_record(int(handle), bytes.fromhex(raw))
    native['next_handle'] = level9['nextHandle']
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    data[0x4d1c:0x4d1e] = bytes((position[1], position[0]))
    struct.pack_into('<I', data, 0x4eb2, seed)
    if hidden_kind == 'hidden-category11':
        offset = 0xce2 + (8 * 64 + 12) * 3
        data[offset:offset + 2] = bytes((34, 0x10))
    if creature_interrupt:
        registry = struct.unpack_from('<H', data, 0x4eba)[0]
        actor_handle = struct.unpack_from('<H', record(registry), 4)[0]
        object_index = next(index for index in range(1, 256)
                            if struct.unpack_from('<H', data, 0x4960 + index * 2)[0] and
                            struct.unpack_from('<H', record(struct.unpack_from('<H', data, 0x4960 + index * 2)[0]))[0] == actor_handle)
        actor = bytearray(record(actor_handle)); actor[10] |= 1; actor[22:24] = bytes((9, 13))
        struct.pack_into('<I', actor, 14, struct.unpack_from('<I', data, 0x3cfa)[0] + 50)
        place_record(actor_handle, bytes(actor))
        source = next(offset for offset in range(0xce2, 0xce2 + 0x3000, 3) if data[offset + 2] == object_index)
        target = 0xce2 + (9 * 64 + 13) * 3
        if data[target + 2]: raise RuntimeError('synthetic active-actor target is occupied')
        data[source + 2] = 0; data[target + 2] = object_index
    cpu.mem_write(0xd0000, bytes(data))

cases = []
for name, seed, position, hidden_kind in (
    ('secret-wall-found', 0x12345678, (12, 9), 'tile25'),
    ('secret-wall-roll-misses', 0x33333333, (12, 9), 'tile25'),
    ('hidden-category11-found', 0x12345678, (12, 9), 'hidden-category11'),
    ('no-hidden-cell-nearby', 0x12345678, (12, 12), 'none'),
    ('creature-turn-interrupts-search', 0x12345678, (12, 9), 'tile25'),
):
    restore(seed, position, hidden_kind, creature_interrupt=name == 'creature-turn-interrupts-search')
    before = snapshot(); messages = []; redraws = []; random_bounds = []

    def search_hook(cpu, address, size, user):
        if stubs.get(address) == (3, 109):
            ret(14, 0); return
        if address == segments[9]['address'] + 0x298:
            sp = cpu.reg_read(UC_X86_REG_SP)
            mode, text_id = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
            messages.append(dict(mode=mode, id=text_id)); ret(4); return
        if address == segments[11]['address'] + 0x314:
            sp = cpu.reg_read(UC_X86_REG_SP)
            random_bounds.append(struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0])
        if address == segments[20]['address'] + 0x1326:
            sp = cpu.reg_read(UC_X86_REG_SP)
            redraws.append(list(struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6))))
            ret(6); return
        dungeon_hook(cpu, address, size, user)

    store_hook.__globals__['hook'] = search_hook
    call(9, 0x1686, [])
    cases.append(dict(name=name, position=list(position), seed=seed, hiddenKind=hidden_kind,
                      before=before, after=snapshot(), messages=messages,
                      redraws=redraws, randomBounds=random_bounds))

dispatcher = segments[8]['original']
result = dict(sourceSha256=hashlib.sha256(source).hexdigest(),
              fixedCampaignSha256=hashlib.sha256(fixed_path.read_bytes()).hexdigest(),
              dispatcherSha256=hashlib.sha256(dispatcher[0x1686:0x17f7]).hexdigest(), cases=cases,
              limits=['Original1040:1686, 1058:10b8/0bb0/0314, 10a0:2210 and the level-nine creature turns execute. The success, miss, hidden category-11 flag and empty-neighborhood cases start from the retained native level-nine constructor world; the category-11 cell and the due active creature are labelled synthetic state. PEEKMESSAGE returns false because no Win16 messages are injected; message-window drawing, tile drawing and invalidation are shimmed at their native call boundaries.'])
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/secret-door-search-episode-1.json.gz', 'wt') as output:
    json.dump(result, output, separators=(',', ':'))
print(json.dumps(dict(cases=len(cases), summaries=[dict(name=case['name'], messages=case['messages'],
    redraws=case['redraws'], randomBounds=case['randomBounds'], clock=struct.unpack_from('<I', bytes.fromhex(case['after']['data']), 0x3cfa)[0],
    target=bytes.fromhex(case['after']['data'])[0xce2 + (8 * 64 + 12) * 3:0xce2 + (8 * 64 + 12) * 3 + 2].hex()) for case in cases]), indent=2))

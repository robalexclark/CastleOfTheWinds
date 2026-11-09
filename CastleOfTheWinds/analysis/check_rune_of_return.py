"""Run native item creation, use and Rune of Return expiry with bounded UI/loader shims."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct, xml.etree.ElementTree as ET
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *

root = Path(__file__).resolve().parents[2]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})
native = hook.__globals__
source = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
memory = bytes(cpu.mem_read(0, 0x200000)); heap = copy.deepcopy(native['heap']); next_handle = native['next_handle']
refresh = native['refresh'][:]
registers = [UC_X86_REG_AX, UC_X86_REG_BX, UC_X86_REG_CX, UC_X86_REG_DX, UC_X86_REG_SI, UC_X86_REG_DI,
             UC_X86_REG_BP, UC_X86_REG_SP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_ES, UC_X86_REG_SS, UC_X86_REG_EFLAGS]
register_values = [cpu.reg_read(register) for register in registers]
old_hook = native['hook']; user_exports = {
    int(entry.attrib['ORDINAL']): entry.attrib
    for entry in ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()
}
message_display = segments[9]['address'] + 0x00ca
return_transition = segments[10]['address'] + 0x0494
messages = []; freed = []; user_calls = []; transition_args = []

def word(offset): return struct.unpack('<H', cpu.mem_read(0xd0000 + offset, 2))[0]
def dword(offset): return struct.unpack('<I', cpu.mem_read(0xd0000 + offset, 4))[0]
def data(offset, length): return bytes(cpu.mem_read(0xd0000 + offset, length))
def record(handle):
    pointer, size = native['heap'][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, size))

def native_hook(cpu, address, size, user):
    if address == message_display:
        sp = cpu.reg_read(UC_X86_REG_SP); mode, pointer = struct.unpack('<HH', cpu.mem_read(0xd0000 + sp + 4, 4))
        text = bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0', 1)[0].decode('cp1252')
        messages.append(dict(mode=mode, text=text)); ret(4); return
    if address == return_transition:
        sp = cpu.reg_read(UC_X86_REG_SP); args = struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6))
        transition_args.append(args); cpu.mem_write(0xd0000 + 0x96, struct.pack('<H', args[2])); ret(6); return
    if address in native['stubs']:
        module, ordinal = native['stubs'][address]; sp = cpu.reg_read(UC_X86_REG_SP); args = 0xd0000 + sp + 4
        if module == 1 and ordinal == 7:
            handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
            native['heap'].pop(handle, None); cpu.mem_write(0xd0000 + handle, b'\0\0'); freed.append(handle); ret(2, 0); return
        if module == 3:
            entry = user_exports[ordinal]; user_calls.append(entry['NAME']); ret(int(entry['PURGE']), 0); return
    old_hook(cpu, address, size, user)

cpu.hook_del(hook_handle); hook_handle = cpu.hook_add(UC_HOOK_CODE, native_hook)

def run_case(name, source_level, seed=0x6a09e667, cached_floors=(), blocker_at_use=False, blocker_at_expiry=False, item_value_override=None):
    global messages, freed, user_calls, transition_args
    cpu.mem_write(0, memory); native['heap'].clear(); native['heap'].update(copy.deepcopy(heap)); native['next_handle'] = next_handle
    native['refresh'][:] = refresh; messages = []; freed = []; user_calls = []; transition_args = []
    for register, value in zip(registers, register_values): cpu.reg_write(register, value)
    for floor in range(3, 7):
        cpu.mem_write(0xd0000 + 0x3d8c + floor * 36, bytes(4))
    for floor in cached_floors:
        cpu.mem_write(0xd0000 + 0x3d8c + floor * 36, struct.pack('<H', 0x4000 + floor * 2))
    cpu.mem_write(0xd0000 + 0x0096, struct.pack('<H', source_level))
    cpu.mem_write(0xd0000 + 0x4eb2, struct.pack('<I', seed))
    cpu.mem_write(0xd0000 + 0x00b6, b'\0\0')
    player = word(0x4dea); player_pointer, player_size = native['heap'][player]
    bag = struct.unpack_from('<H', record(player), 43 + 13 * 5)[0]
    call(14, 0x07c2, [64, 10, 2, 0]); scroll = cpu.reg_read(UC_X86_REG_AX)
    if item_value_override is not None:
        pointer, _ = native['heap'][scroll]
        cpu.mem_write(0xd0000 + pointer + 2, struct.pack('<I', item_value_override))
    item_hex = record(scroll).hex()
    call(14, 0x0162, [1, 0xffff, bag, scroll]); assert cpu.reg_read(UC_X86_REG_AX) == 1
    cpu.mem_write(0xd0000 + player_pointer + 0x3f, struct.pack('<H', bag))

    def add_helm_blocker():
        call(14, 0x07c2, [64, 10, 2, 0]); handle = cpu.reg_read(UC_X86_REG_AX)
        pointer, length = native['heap'][handle]; raw = bytearray(cpu.mem_read(0xd0000 + pointer, length))
        raw[0:2] = b'\x09\x08'; cpu.mem_write(0xd0000 + pointer, bytes(raw))
        call(14, 0x0162, [1, 0xffff, bag, handle]); assert cpu.reg_read(UC_X86_REG_AX) == 1

    if blocker_at_use: add_helm_blocker()
    random_before = dword(0x4eb2); clock_before = dword(0x3cfa)
    call(14, 0x1522, [15])
    after_use = dict(level=word(0x96), random=dword(0x4eb2), clock=dword(0x3cfa), pendingFlag=word(0x508),
                     current=data(0x4e1e, 10).hex(), queueHandle=word(0x4ce6),
                     itemFreed=scroll not in native['heap'], messages=messages[:])
    if blocker_at_expiry and after_use['queueHandle'] == 0 and word(0x4e1e) == 0:
        raise AssertionError('Expiry blocker case did not schedule the Rune first.')
    if blocker_at_expiry: add_helm_blocker()
    expiry_messages = []
    if word(0x4e1e) != 0:
        before = len(messages); queue = word(0x4ce6)
        call(17, 0x02e4, [10, queue, 0x4e1e])
        expiry_messages = messages[before:]
    after_expiry = dict(level=word(0x96), random=dword(0x4eb2), clock=dword(0x3cfa), pendingFlag=word(0x508), current=data(0x4e1e, 10).hex(),
                        queueHandle=word(0x4ce6), messages=expiry_messages, transitionArgs=[list(args) for args in transition_args],
                        freed=freed[:], userCalls=user_calls[:])
    return dict(name=name, sourceLevel=source_level, cachedFloors=list(cached_floors), blockerAtUse=blocker_at_use,
                blockerAtExpiry=blocker_at_expiry, seed=seed, itemValueOverride=item_value_override,
                randomBefore=random_before, clockBefore=clock_before,
                itemHex=item_hex, afterUse=after_use, afterExpiry=after_expiry)

traces = [
    run_case('level-0-returns-to-cached-floor-3', 0, cached_floors=(3,), item_value_override=0x12345678),
    run_case('active-level-3-returns-to-area-2', 3),
    run_case('area-2-returns-to-highest-cached-floor', 2, cached_floors=(3, 5)),
    run_case('area-2-native-selector-reaches-guarded-level-6', 2, cached_floors=(3, 6)),
    run_case('fixed-floor8-selects-highest-cached-deep-floor20', 8, cached_floors=(10, 20)),
    run_case('fixed-floor7-with-no-deep-cache-keeps-current-level', 7),
    run_case('heldout-start-selects-highest-shallow-floor6', 0, seed=0x741d2b93, cached_floors=(3, 6)),
    run_case('heldout-area2-selects-highest-shallow-floor6', 2, seed=0xe63a4197, cached_floors=(3, 5, 6)),
    run_case('heldout-fixed-floor-selects-deep-floor20', 8, seed=0x3284c6ef, cached_floors=(10, 12, 20)),
    run_case('heldout-deep-floor-returns-to-fixed-floor9', 15, seed=0x915e247b, cached_floors=(9, 10, 15)),
    run_case('carried-helm-blocks-use', 3, blocker_at_use=True),
    run_case('carried-helm-blocks-expiry', 3, blocker_at_expiry=True),
]
expected = {
    'level-0-returns-to-cached-floor-3': (3, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'active-level-3-returns-to-area-2': (2, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'area-2-returns-to-highest-cached-floor': (5, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'area-2-native-selector-reaches-guarded-level-6': (6, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'fixed-floor8-selects-highest-cached-deep-floor20': (20, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'fixed-floor7-with-no-deep-cache-keeps-current-level': (7, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'heldout-start-selects-highest-shallow-floor6': (6, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'heldout-area2-selects-highest-shallow-floor6': (6, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'heldout-fixed-floor-selects-deep-floor20': (20, 'You feel yourself yanked in a direction you didn\'t know existed!'),
    'heldout-deep-floor-returns-to-fixed-floor9': (9, 'You feel yourself yanked in a direction you didn\'t know existed!'),
}
for trace in traces:
    expected_item = bytearray.fromhex('020ab00400000000540211007e100000000000000000')
    if trace['itemValueOverride'] is not None: struct.pack_into('<I', expected_item, 2, trace['itemValueOverride'])
    if trace['itemHex'] != expected_item.hex(): raise AssertionError('Native Rune item record/value variant changed.')
    if trace['blockerAtUse']:
        if trace['afterUse']['messages'] != [dict(mode=1, text='The charge is absorbed by the helm!')] or trace['afterUse']['pendingFlag'] != 0 or trace['afterUse']['current'][:4] != '0000':
            raise AssertionError('Native carried-helm use guard changed.')
    elif trace['blockerAtExpiry']:
        if trace['afterUse']['messages'] != [dict(mode=1, text='You feel the air charge around you...')] or trace['afterExpiry']['messages'] != [dict(mode=1, text='The charge is absorbed by the helm!')] or trace['afterExpiry']['transitionArgs']:
            raise AssertionError('Native carried-helm expiry guard changed.')
    else:
        target, message = expected[trace['name']]
        expected_transition = [] if target == trace['sourceLevel'] else [[0, 0, target]]
        if trace['afterUse']['messages'] != [dict(mode=1, text='You feel the air charge around you...')] or trace['afterExpiry']['messages'] != [dict(mode=1, text=message)] or trace['afterExpiry']['transitionArgs'] != expected_transition:
            raise AssertionError(f"Native Rune destination/message mismatch: {trace['name']}: use={trace['afterUse']}, expiry={trace['afterExpiry']}")

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces, limits=[
    'Actual native1070:07c2 item creation,1068:0162 nested bag insertion,1068:1522 use/consumption/time path,1058:1b00 carried-helm guard,1080:02e4 expiry and1080:070a Rune cases execute.',
    'The1050:0494 entry call is intercepted after recording its three arguments and setting the destination level word; loader/storage, window/menu/GDI imports and item-name presentation are shims. Cached-floor words are synthetic selector probes, not saved floor payloads; the held-out cases broaden selector ranges and cache combinations only.',
    'The Release replay must use the existing LevelWorld transition path for public destinations. Floors outside the connected route remain guarded; this fixture does not claim them playable.'
])
out = root / 'CastleOfTheWinds/evidence/ghidra/rune-of-return-episode-1.json.gz'
with gzip.open(out, 'wt') as stream: json.dump(result, stream, separators=(',', ':'))
print(json.dumps({'traces': [{'name': item['name'], 'afterUse': item['afterUse'], 'afterExpiry': item['afterExpiry']} for item in traces], 'output': str(out)}, indent=2))

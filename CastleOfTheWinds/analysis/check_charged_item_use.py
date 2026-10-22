"""Run native1068:1522 against charged wand/staff records and capture charge, price, identification, effect and time state."""
import contextlib, copy, gzip, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import *

root = Path(__file__).resolve().parents[2]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})
native = hook.__globals__

def word(offset): return struct.unpack('<H', cpu.mem_read(0xd0000 + offset, 2))[0]
def dword(offset): return struct.unpack('<I', cpu.mem_read(0xd0000 + offset, 4))[0]
def record(handle):
    pointer, size = native['heap'][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, size))
def word_at(raw, offset): return struct.unpack_from('<H', raw, offset)[0]

memory = bytes(cpu.mem_read(0, 0x200000)); heap = copy.deepcopy(native['heap']); next_handle = native['next_handle']
refresh = native['refresh'][:]
registers = [UC_X86_REG_AX, UC_X86_REG_BX, UC_X86_REG_CX, UC_X86_REG_DX, UC_X86_REG_SI, UC_X86_REG_DI,
             UC_X86_REG_BP, UC_X86_REG_SP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_ES, UC_X86_REG_SS, UC_X86_REG_EFLAGS]
register_values = [cpu.reg_read(register) for register in registers]
old_hook = native['hook']; hook_addresses = native['stubs']
message_display = segments[9]['address'] + 0x00ca
menu_refresh = segments[5]['address'] + 0x04c4
spell_menu_refresh = segments[21]['address'] + 0x1e5c
animation_address = segments[21]['address'] + 0x2096
freed = []; message_calls = []; animation_calls = []; update_calls = []
def native_hook(cpu, address, size, user):
    if address == animation_address:
        sp = cpu.reg_read(UC_X86_REG_SP)
        animation_calls.append(struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6)))
        old_hook(cpu, address, size, user); return
    if address == message_display:
        sp = cpu.reg_read(UC_X86_REG_SP); mode, pointer = struct.unpack('<HH', cpu.mem_read(0xd0000 + sp + 4, 4))
        text = bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0', 1)[0].decode('cp1252')
        message_calls.append(dict(mode=mode, text=text)); ret(4); return
    if address == menu_refresh: ret(0); return
    if address == spell_menu_refresh: ret(0); return
    if address in hook_addresses and hook_addresses[address] == (3, 157):
        ret(2, 0x2cf0); return
    if address in hook_addresses and hook_addresses[address] == (3, 155):
        ret(6, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 34):
        ret(4, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 160):
        ret(2, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 158):
        ret(4, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 22):
        ret(2, 0); return
    if address in hook_addresses and hook_addresses[address] == (3, 124):
        sp = cpu.reg_read(UC_X86_REG_SP); update_calls.append(struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]); ret(2, 1); return
    if address in hook_addresses and hook_addresses[address] == (1, 7):
        sp = cpu.reg_read(UC_X86_REG_SP); handle = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]
        native['heap'].pop(handle, None); freed.append(handle); ret(2, 0); return
    old_hook(cpu, address, size, user)
cpu.hook_del(hook_handle); hook_handle = cpu.hook_add(UC_HOOK_CODE, native_hook)

# Case list: name, kind, subtype, use count, extra setup.
cases = [
    ('empty3', 3, 0, 1, None), ('empty4', 4, 0, 1, None),
    ('detectObjects', 3, 3, 1, 'objects'), ('detectMonsters', 3, 4, 1, 'monsters'),
    ('detectTraps', 3, 5, 1, 'traps'), ('heal40', 4, 1, 1, None),
    ('heal60', 4, 5, 1, None), ('heal100', 4, 6, 1, None),
    ('healFull', 4, 1, 1, 'full'), ('dead', 3, 3, 0, 'dead'), ('twoUses', 3, 3, 2, None)]
traces = []
for name, kind, subtype, uses, extra in cases:
    cpu.mem_write(0, memory); native['heap'].clear(); native['heap'].update(copy.deepcopy(heap)); native['next_handle'] = next_handle
    native['refresh'][:] = refresh; freed.clear(); message_calls.clear(); animation_calls.clear(); update_calls.clear()
    for register, value in zip(registers, register_values): cpu.reg_write(register, value)
    player = word(0x4dea); player_pointer = native['heap'][player][0]; bag = word_at(record(player), 43 + 13 * 5)
    cpu.mem_write(0xd0000 + player_pointer + 0x3f, struct.pack('<H', bag))
    cpu.mem_write(0xd0000 + 0x4cfc, struct.pack('<HH', 100 if extra == 'full' else 10, 100))
    cpu.mem_write(0xd0000 + 0xb6, b'\0\0')
    detection_contents = None
    if extra == 'objects':
        valid = [index for index in range(1, 256) if word(0x4960 + index * 2) != 0]
        assert len(valid) >= 2
        first, second = valid[:2]
        for index, content in ((first, 0x7777), (second, 0)):
            handle = word(0x4960 + index * 2); cpu.mem_write(0xd0000 + native['heap'][handle][0] + 2, struct.pack('<H', content))
        mapping = bytearray(0x3000); mapping[0:3] = bytes((0x13, 0x40, first)); mapping[3:6] = bytes((0x24, 0x80, second))
        cpu.mem_write(0xd0000 + 0xce2, bytes(mapping))
        detection_contents = [0] * 256; detection_contents[first] = 0x7777
    elif extra == 'traps':
        width, height = word(0x482), word(0x480); player_x, player_y = cpu.mem_read(0xd0000 + 0x4d1d, 1)[0], cpu.mem_read(0xd0000 + 0x4d1c, 1)[0]
        mapping = bytearray(0x3000)
        assert player_x + 11 < width
        for offset in (10, 11):
            cell = (player_y * 64 + player_x + offset) * 3; mapping[cell:cell + 3] = bytes((34, 0x10, 0))
        cpu.mem_write(0xd0000 + 0xce2, bytes(mapping)); cpu.mem_write(0xd0000 + 0x4eb2, struct.pack('<I', 1867))
    call(14, 0x07c2, [64, subtype, kind, 0]); item = cpu.reg_read(UC_X86_REG_AX)
    call(14, 0x0162, [1, 0xffff, bag, item]); assert cpu.reg_read(UC_X86_REG_AX) == 1
    if extra == 'dead':
        # Drain the factory record naturally so the zero-charge state carries the native base price.
        uses = (word_at(record(item), 14) >> 2) + 1
    factory_random_after = dword(0x4eb2)
    knowledge_offset = (0x4100 if kind == 3 else 0x3d81) + (subtype >> 3)
    use_traces = []
    for use_index in range(uses):
        item_before = record(item).hex(); bag_before = word_at(record(bag), 36)
        health_before, maximum_health = word(0x4cfc), word(0x4cfe)
        knowledge_before = cpu.mem_read(0xd0000 + knowledge_offset, 1)[0]
        clock_before, random_before = dword(0x3cfa), dword(0x4eb2)
        mapping_before = bytes(cpu.mem_read(0xd0000 + 0xce2, 0x3000)) if extra in ('objects', 'traps') else None
        message_count = len(message_calls); animation_count = len(animation_calls)
        call(14, 0x1522, [15])
        use_traces.append(dict(
            itemBeforeHex=item_before, itemAfterHex=record(item).hex() if item in native['heap'] else None,
            itemFreed=item not in native['heap'] and item in freed, bagCountBefore=bag_before,
            bagCountAfter=word_at(record(bag), 36), healthBefore=health_before, maximumHealth=maximum_health,
            healthAfter=word(0x4cfc), knowledgeBefore=knowledge_before, knowledgeAfter=cpu.mem_read(0xd0000 + knowledge_offset, 1)[0],
            clockBefore=clock_before, clockAfter=dword(0x3cfa), randomBefore=random_before, randomAfter=dword(0x4eb2),
            messages=message_calls[message_count:], animationCalls=[list(call) for call in animation_calls[animation_count:]],
            detectionBeforeHex=None if mapping_before is None else mapping_before.hex(),
            detectionAfterHex=None if mapping_before is None else bytes(cpu.mem_read(0xd0000 + 0xce2, 0x3000)).hex(),
            detectMonstersCounter=word(0x4942), detectMonstersCurrent=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
            detectMonstersQueue=word(0x4ce6)))
    traces.append(dict(name=name, kind=kind, subtype=subtype, factoryRandomAfter=factory_random_after,
        knowledgeOffset=knowledge_offset, detectionContents=detection_contents, uses=use_traces))

# The supplied executable is the recovered source for this fixture.
result = dict(sourceSha256='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0', traces=traces,
    limits=['Actual native 1070:07c2 charged-item creation at mode64, 1068:0162 pack insertion and 1068:1522 use.',
            'Covers kind3/subtypes0,3,4,5 and kind4/subtypes0,1,5,6; detection cases run10a8:0f68/1112/1036 and capture the native ring call, map/RNG and type93 timer at DS:00b6=0.',
            'Charge decrement, per-charge price reduction, kind-specific knowledge byte, zero-charge dead-wand mutation and 100-unit action time are captured over one and two uses.',
            'Targeted spell wands, create-traps, identify, remove-curse and the kind3/subtype7/kind4/subtype3-4 special effects remain unadmitted because their handlers are not connected.'])
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/charged-item-use-episode-1.json.gz', 'wt') as output:
    json.dump(result, output, separators=(',', ':'))
print(json.dumps(result, indent=2))

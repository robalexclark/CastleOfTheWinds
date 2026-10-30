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
freed = []; message_calls = []; animation_calls = []; update_calls = []; cursor = (0, 0)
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
    if address in hook_addresses and hook_addresses[address] == (3, 70):
        ret(0); return
    if address in hook_addresses and hook_addresses[address] == (3, 18):
        ret(2, 0); return
    if address in hook_addresses and hook_addresses[address] == (3, 19):
        ret(0, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 17):
        sp = cpu.reg_read(UC_X86_REG_SP); args = 0xd0000 + sp + 4
        p, seg = struct.unpack('<2H', cpu.mem_read(args, 4)); cpu.mem_write((seg << 4) + p, struct.pack('<2h', *cursor)); ret(4, 1); return
    if address in hook_addresses and hook_addresses[address] in ((3, 28), (3, 29), (3, 69), (3, 158), (3, 22), (3, 104)):
        ret({28: 6, 29: 6, 69: 2, 158: 4, 22: 2, 104: 2}.get(hook_addresses[address][1], 0)); return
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

# Focused native target probe: charged kind3 subtype2 has effect105/parameter3.
cases = [('lightningBoltWand', 3, 10, 1, None)]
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
        cpu.mem_write(0xd0000 + 0x412c, struct.pack('<HH', 48 * 32, 40 * 32))
        pre_use_data = bytes(cpu.mem_read(0xd0000, 65536))
        call(14, 0x1522, [15])
        target_state = cancel_state = pending_state = None
        if word(0x98) == 6 and word(0x830) == 16:
            pending_memory = bytes(cpu.mem_read(0, 0x200000)); pending_heap = copy.deepcopy(native['heap']); pending_next_handle = native['next_handle']
            pending_state = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(), records={str(h): record(h).hex() for h in sorted(native['heap'])})
            target_position = [cpu.mem_read(0xd0000 + 0x4d1d, 1)[0] + 2, cpu.mem_read(0xd0000 + 0x4d1c, 1)[0]]
            cursor = (target_position[0] * 32 + 16, target_position[1] * 32 + 16)
            call(22, 0x0332, [])
            target_state = dict(targetPosition=target_position, data=bytes(cpu.mem_read(0xd0000, 65536)).hex(), records={str(h): record(h).hex() for h in sorted(native['heap'])}, messages=message_calls[:], random=dword(0x4eb2), clock=dword(0x3cfa), selector=word(0x830), mode=word(0x98), queuedAction=word(0x32a), deferredTime=word(0x32e))
            cpu.mem_write(0, pending_memory); native['heap'].clear(); native['heap'].update(pending_heap); native['next_handle'] = pending_next_handle; cursor = (0, 0); message_calls.clear()
            call(8, 0x04a4, [21])
            cancel_state = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(), records={str(h): record(h).hex() for h in sorted(native['heap'])}, messages=message_calls[:], random=dword(0x4eb2), clock=dword(0x3cfa), selector=word(0x830), mode=word(0x98), queuedAction=word(0x32a), deferredTime=word(0x32e))
        use_traces.append(dict(
            preUseData=pre_use_data.hex(), target=target_state, cancel=cancel_state, pendingState=pending_state, pending=word(0x98), selector=word(0x830), queuedAction=word(0x32a), deferredTime=word(0x32e),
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
            'Focused kind3/subtype10 case executes the charged wrapper, Lightning Bolt target entry and target completion/cancel from the same captured pending state.',
            'The focused targeted case captures charge decrement, kind-specific knowledge, deferred 100-unit completion and cancellation; other traces cover one- and two-use price and dead-wand behavior.',
            'Only kind3/subtype10 Lightning Bolt targeting is captured; other targeted wand/staff effects, create-traps, identify, remove-curse, kind3/subtype7 and kind4/subtype3-4 remain unconnected.'])
result['resultSha256'] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(',', ':')).encode()).hexdigest()
output_path = root / 'CastleOfTheWinds/evidence/ghidra/charged-lightning-bolt-wand-episode-1.json.gz'
output_path.write_bytes(gzip.compress(json.dumps(result, separators=(',', ':')).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(output_path), compressedSha256=hashlib.sha256(output_path.read_bytes()).hexdigest(), resultSha256=result['resultSha256']), indent=2))

"""Capture the native save stream through its successful return when supported."""
import contextlib, gzip, hashlib, io, json, runpy, struct, sys, xml.etree.ElementTree as ET
from pathlib import Path
from unicorn import UC_HOOK_CODE, UC_HOOK_MEM_WRITE
from unicorn.x86_const import *

here = Path(__file__).resolve().parent
project = here.parent
workspace = project.parent
managed_save = len(sys.argv) == 3 and sys.argv[1] == '--check-managed-save'
window_contract = managed_save or sys.argv[1:] == ['--window-contract']
cache_copy_probe = sys.argv[1:] == ['--cache-copy-probe']
cache_round_trip_probe = sys.argv[1:] == ['--cache-round-trip-probe']
generated_level_probe = sys.argv[1:] == ['--generated-level-probe']
generated_level4_probe = sys.argv[1:] == ['--generated-level4-probe']
generated_level5_probe = sys.argv[1:] == ['--generated-level5-probe']
generated_level6_probe = sys.argv[1:] == ['--generated-level6-probe']
generated_level10_probe = sys.argv[1:] == ['--generated-level10-probe']
generated_level11_probe = sys.argv[1:] == ['--generated-level11-probe']
generated_constructor_level_probe = len(sys.argv[1:]) == 1 and sys.argv[1].startswith('--generated-constructor-level=')
generated_constructor_level = int(sys.argv[1].split('=', 1)[1]) if generated_constructor_level_probe else None
generated_level_number = (3 if generated_level_probe else 4 if generated_level4_probe else
                          5 if generated_level5_probe else 6 if generated_level6_probe else
                          10 if generated_level10_probe else 11 if generated_level11_probe else generated_constructor_level)
generated_level_fixture = generated_level_number is not None
effect_list_probe = sys.argv[1:] == ['--effect-list-probe']
merchant_tail_probe = sys.argv[1:] == ['--merchant-tail-probe']
page15_winner_probe = sys.argv[1:] == ['--page15-winner-probe']
cache_probe = cache_copy_probe or cache_round_trip_probe
assert sys.argv[1:] in ([], ['--cache-copy-probe'], ['--cache-round-trip-probe'], ['--generated-level-probe'],
                        ['--generated-level4-probe'], ['--generated-level5-probe'], ['--generated-level6-probe'],
                        ['--generated-level10-probe'],
                        ['--generated-level11-probe'],
                        ['--effect-list-probe'], ['--merchant-tail-probe'], ['--page15-winner-probe']) or \
       (generated_constructor_level_probe and generated_constructor_level in range(12, 21)) or window_contract, sys.argv[1:]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(here / 'check_opening_world.py'))
cpu, segments, stubs, call, ret = env['cpu'], env['segments'], env['stubs'], env['call'], env['ret']
original_hook = env['hook']
native, data = original_hook.__globals__, 0xd0000
file_api = segments[2]['address']
page15_save_as = segments[22]['address']
page15_writer_return_site = page15_save_as + 0x1b9
page15_confirmation = segments[11]['address'] + 0x1d72
page15_save_boundary = None
page15_writer_return = None
page15_window_calls = []
page15_message_boxes = []
fixture_stem = 'application-save-page15-winner-episode-1' if page15_winner_probe else 'application-save-stream-episode-1'
stream_path = project / 'evidence/ghidra' / f'{fixture_stem}.bin'
result_path = project / 'evidence/ghidra' / ('application-save-page15-winner-oracle-episode-1.json' if page15_winner_probe else 'application-save-oracle-episode-1.json')
assert bytes(segments[2]['data'][0x01e0:0x01e4]) == bytes.fromhex('45558bec')
assert bytes(segments[2]['data'][0x02ea:0x02f0]) == bytes.fromhex('8cd89045558b')

exports = {
    name: ET.parse(Path('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16') / f'{name}.exports').getroot()
    for name in ('kernel', 'user', 'gdi', 'commdlg')
}
payload = bytearray()
written = bytearray()
position = 0
stream = None
stop_reason = None
load_stop_reason = None
resave_stop_reason = None
file_calls = []
write_source_ranges = []
allocation_calls = []
api_calls = []
local_blocks = {}
global_segment = 0xe000
if managed_save:
    # Deep campaigns need more than one selector for the retained floor caches.
    global_segment = 0xb000
    assert max(s['address'] + len(s['data']) for s in segments[:-1]) < global_segment << 4
global_pointer_next = 0x1000
global_handle_next = 0x4000
global_blocks = {}
source_global_blocks = {}
global_memory_calls = []
container_capacity_normalizations = []
phase = 'save'
writer_pass = 1
file_positions = {}
paths_by_fd = {}
virtual_files = {}
window_state_zeroed = None
window_list_zeroed = None
logical_windows = {}
window_callbacks = []
window_destroy_calls = []
window_story_requests = []
window_message_boxes = []
window_callback_return = 0xfff00
window_load_host_observing = False
window_load_viewport_return = None
window_load_viewport_calls = []
window_load_before_tail = None
window_queued_tail_entries = []
window_random_draws = []
window_pending_random = []
window_cursor_calls = []
window_load_messages = []
window_load_beeps = []
window_disk_cache_restorations = []
window_cursor_screen_point = None
window_save_menu_result = None

def window_host_snapshot():
    def words(*offsets):
        return [struct.unpack('<H', cpu.mem_read(data + offset, 2))[0] for offset in offsets]
    return {'viewportSize': words(0x495e, 0x4d68), 'clientSize': words(0x412c, 0x412e),
            'origin': words(0x3d84, 0x4be8), 'end': words(0x4dde, 0x3cf6),
            'margins': words(0x336, 0x334), 'centers': words(0x33a, 0x338),
            'hero': list(reversed(cpu.mem_read(data + 0x4d1c, 2))),
            'mapSize': words(0x482, 0x480)}
load_reads = []
load_read_destinations = []
cache_file_reads = []
cache_temp_names = []
cache_file_opens = []
cache_file_writes = []
next_generated_cache_token = 2
message_segment = segments[9]
assert message_segment['address'] >> 4 == 0x2239
assert bytes(message_segment['data'][0x298:0x29f]) == bytes.fromhex('1e589045558bec')
metafile_segment = next(segment for segment in segments
                        if segment['original'][0x350c:0x3513] == bytes.fromhex('1e589045558bec'))
metafile_resource_unlocks = {metafile_segment['address'] + 0x3562, metafile_segment['address'] + 0x35a9}

def zero_skipped_window_state(path='COW.SAV'):
    saved = virtual_files[path]
    start = struct.unpack_from('<H', saved, 16)[0] + 12
    end = struct.unpack_from('<H', saved, 20)[0]
    assert end - start == 256 and 0 <= start <= end <= len(saved), (start, end, len(saved))
    original = bytes(saved[start:end])
    saved[start:end] = bytes(256)
    return {'range': [start, end], 'originalSha256': hashlib.sha256(original).hexdigest()}

def zero_serialized_window_list(path='COW.SAV'):
    saved = virtual_files[path]
    start = struct.unpack_from('<H', saved, 24)[0]
    end = struct.unpack_from('<H', saved, 28)[0]
    assert end - start == 0xc6 and 0 <= start <= end <= len(saved), (start, end, len(saved))
    original = bytes(saved[start:end])
    saved[start:end] = bytes(0xc6)
    return {'range': [start, end], 'originalSha256': hashlib.sha256(original).hexdigest()}

def cstring(offset):
    raw = bytearray()
    for index in range(260):
        value = cpu.mem_read(data + offset + index, 1)[0]
        if value == 0:
            return raw.decode('ascii')
        raw.append(value)
    raise AssertionError('unterminated save path')

def far_cstring(segment, offset):
    raw = bytearray()
    for index in range(260):
        value = cpu.mem_read((segment << 4) + offset + index, 1)[0]
        if value == 0:
            return raw.decode('ascii')
        raw.append(value)
    raise AssertionError('unterminated far path')

def allocate_storage(size, excluded=0):
    occupied = [(ptr, ptr + max(length, 1)) for handle, (ptr, length) in native['heap'].items() if handle != excluded]
    occupied.extend((ptr, ptr + max(length, 1)) for ptr, length in local_blocks.items() if ptr != excluded)
    for ptr in range(0x7000, 0xd000 - size + 1, 16):
        if all(ptr + size <= start or end <= ptr for start, end in occupied):
            return ptr
    raise AssertionError(('save heap exhausted', size, occupied[-8:]))

def inventory_snapshot(root_handle=None):
    visited = set()

    def block(handle):
        if handle in native['heap']:
            pointer, length = native['heap'][handle]
        elif handle in local_blocks:
            pointer, length = handle, local_blocks[handle]
        else:
            raise AssertionError(('unknown inventory handle', hex(handle)))
        return bytearray(cpu.mem_read(data + pointer, length))

    def item(handle):
        if handle == 0 or handle in visited:
            raise AssertionError(('invalid inventory ownership', hex(handle)))
        visited.add(handle)
        raw = block(handle)
        if len(raw) < 22:
            raise AssertionError(('short inventory record', hex(handle), len(raw)))
        container = bool(raw[9] & 0x80)
        name_handle = struct.unpack_from('<H', raw, 6)[0]
        name = None if name_handle == 0 else bytes(block(name_handle)).split(b'\0', 1)[0].hex()
        normalized = bytearray(raw)
        normalized[6:8] = b'\0\0'
        slots = []
        if container:
            if len(raw) < 40:
                raise AssertionError(('short inventory container', hex(handle), len(raw)))
            normalized[10:12] = b'\0\0'
            count = struct.unpack_from('<H', raw, 36)[0]
            normalized[38:40] = struct.pack('<H', count)
            for slot in range(count):
                offset = 43 + slot * 5
                child = struct.unpack_from('<H', raw, offset)[0]
                normalized[offset:offset + 2] = b'\0\0'
                if child:
                    slots.append([slot, item(child)])
            size = (count + 8) * 5 if count > 1 else 45
            if len(raw) == 40 and count == 0 and struct.unpack_from('<H', raw, 38)[0] == 0 and raw[:2] == b'\x0f\x00':
                normalized.extend(bytes(5))
            elif len(normalized) < size:
                raise AssertionError(('short serialized container', hex(handle), len(normalized), size))
            else:
                del normalized[size:]
        else:
            normalized[10] = (normalized[10] & 0x0f) * 0x11
            count = raw[10] & 0x0f
            size = count * 10 + 12 if count > 1 else 22
            if len(normalized) < size:
                raise AssertionError(('short serialized item', hex(handle), len(normalized), size))
            del normalized[size:]
        return {'container': container, 'record': normalized.hex(), 'name': name, 'contents': slots}

    root = root_handle if root_handle is not None else struct.unpack('<H', cpu.mem_read(data + 0x4dea, 2))[0]
    return item(root)

def heap_record(handle):
    pointer, length = native['heap'][handle] if handle in native['heap'] else (handle, local_blocks[handle])
    return bytes(cpu.mem_read(data + pointer, length))

def generated_world_snapshot():
    objects = {}
    actors = 0
    for index in range(1, 256):
        handle = struct.unpack('<H', cpu.mem_read(data + 0x4960 + index * 2, 2))[0]
        if not handle:
            continue
        obj = heap_record(handle)
        assert len(obj) == 8, ('invalid generated map-object record', index, len(obj))
        actor, contents = struct.unpack_from('<HH', obj)
        actor_state = None
        if actor:
            entity = bytearray(heap_record(actor))
            inventory = struct.unpack_from('<H', entity, 8)[0]
            entity[8:10] = bytes(2)
            entity[28:30] = bytes(2)
            actor_state = {'record': entity.hex(), 'inventory': None if not inventory else inventory_snapshot(inventory)}
            actors += 1
        objects[index] = {
            'tail': obj[4:].hex(),
            'hasActor': bool(actor),
            'hasContents': bool(contents),
            'actor': actor_state,
            'contents': None if not contents else inventory_snapshot(contents),
        }
    return {
        'map': bytes(cpu.mem_read(data + 0xce2, 0x3000)).hex(),
        'objects': objects,
        'actorCount': actors,
        'playerInventory': inventory_snapshot(),
        'playerState': {
            'health': struct.unpack('<H', cpu.mem_read(data + 0x4cfc, 2))[0],
            'maximumHealth': struct.unpack('<H', cpu.mem_read(data + 0x4cfe, 2))[0],
            'mana': struct.unpack('<h', cpu.mem_read(data + 0x4d00, 2))[0],
            'maximumMana': struct.unpack('<h', cpu.mem_read(data + 0x4d02, 2))[0],
            'position': list(cpu.mem_read(data + 0x4d1c, 2)),
            'level': struct.unpack('<H', cpu.mem_read(data + 0x96, 2))[0],
        },
    }

def map_object_snapshot():
    objects = {}
    for index in range(1, 256):
        handle = struct.unpack('<H', cpu.mem_read(data + 0x4960 + index * 2, 2))[0]
        if not handle:
            continue
        pointer, length = native['heap'][handle] if handle in native['heap'] else (handle, local_blocks[handle])
        raw = bytes(cpu.mem_read(data + pointer, length))
        if length != 8 or raw[:4] != bytes(4):
            raise AssertionError(('unsupported opening map object record', index, handle, length, raw.hex()))
        objects[index] = raw.hex()
    return objects

def inventory_memory_write(cpu, access, address, size, value, user):
    if phase != 'load' or size != 2 or cpu.reg_read(UC_X86_REG_CS) != segments[22]['address'] >> 4 or cpu.reg_read(UC_X86_REG_IP) != 0x1950:
        return
    relative = address - data
    match = next(((start, destination) for start, end, destination, _ in reversed(load_read_destinations)
                  if relative == destination + 38 and relative < destination + end - start), None)
    if match is None:
        return
    start, destination = match
    stream_offset = start + 38
    saved = struct.unpack('<H', virtual_files['COW.SAV'][stream_offset:stream_offset + 2])[0]
    count = struct.unpack('<H', cpu.mem_read(data + destination + 36, 2))[0]
    container_capacity_normalizations.append({
        'streamOffset': stream_offset, 'savedCapacity': saved, 'slotCount': count,
        'loadedCapacity': value, 'cs': hex(cpu.reg_read(UC_X86_REG_CS)), 'ip': hex(cpu.reg_read(UC_X86_REG_IP))
    })

def kernel_heap_call(cpu, address, size, user, ordinal):
    sp = cpu.reg_read(UC_X86_REG_SP)
    args = data + sp + 4
    if ordinal == 5:
        length, flags = struct.unpack('<2H', cpu.mem_read(args, 4))
        ss = cpu.reg_read(UC_X86_REG_SS)
        return_ip, return_cs = struct.unpack('<2H', cpu.mem_read((ss << 4) + sp, 4))
        assert 0 < length <= 0x8000, ('unsupported LocalAlloc size', length, hex(flags), hex(return_cs), hex(return_ip))
        pointer = allocate_storage(length)
        fill = 0 if flags & 0x40 else 0xa5
        cpu.mem_write(data + pointer, bytes((fill,)) * length)
        if flags & 0x2:
            handle = native['next_handle']; native['next_handle'] = handle + 2
            native['heap'][handle] = (pointer, length)
            cpu.mem_write(data + handle, struct.pack('<H', pointer))
        else:
            handle = pointer
            local_blocks[pointer] = length
        allocation_calls.append(('alloc', length, flags))
        ret(4, handle)
    elif ordinal == 6:
        flags, length, handle = struct.unpack('<3H', cpu.mem_read(args, 6))
        fixed = handle in local_blocks
        old_pointer, old_length = (handle, local_blocks[handle]) if fixed else native['heap'][handle]
        assert 0 < length <= 0x8000, ('unsupported LocalReAlloc size', length, hex(flags))
        pointer = old_pointer if length <= old_length else allocate_storage(length, handle)
        if pointer != old_pointer:
            cpu.mem_write(data + pointer, bytes(cpu.mem_read(data + old_pointer, old_length)))
            if not fixed:
                cpu.mem_write(data + handle, struct.pack('<H', pointer))
        if length > old_length:
            fill = 0 if flags & 0x40 else 0xa5
            cpu.mem_write(data + pointer + old_length, bytes((fill,)) * (length - old_length))
        if fixed:
            del local_blocks[handle]
            local_blocks[pointer] = length
        else:
            native['heap'][handle] = (pointer, length)
        allocation_calls.append(('realloc', length, flags))
        ret(6, pointer if fixed else handle)
    elif ordinal == 7:
        handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        local_blocks.pop(handle, None)
        native['heap'].pop(handle, None)
        ret(2, 0)
    elif ordinal == 8:
        handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        ret(2, local_blocks.get(handle, native['heap'].get(handle, (handle, 0))[0]))
    elif ordinal == 9:
        ret(2, 0)
    else:
        return False
    return True

def global_storage(size):
    global global_pointer_next
    if not 0 < size <= 0xffff:
        raise AssertionError(('unsupported GlobalAlloc size', size))
    offset = (global_pointer_next + 15) & ~15
    if offset + size > (0x20000 if managed_save else 0x10000):
        raise AssertionError(('Win16 global arena exhausted', size, hex(offset)))
    global_pointer_next = offset + size
    return offset

def restore_global_block(handle, raw):
    offset = global_storage(len(raw))
    cpu.mem_write((global_segment << 4) + offset, raw)
    global_blocks[handle] = (offset, len(raw), 0)
    source_global_blocks[handle] = bytes(raw)

def kernel_global_call(cpu, ordinal):
    global global_handle_next
    sp = cpu.reg_read(UC_X86_REG_SP)
    args = data + sp + 4
    if ordinal == 15:
        size, high, flags = struct.unpack('<3H', cpu.mem_read(args, 6))
        assert high == 0 and flags == 0x42, ('unsupported GlobalAlloc form', size, high, hex(flags))
        handle = global_handle_next
        global_handle_next += 2
        offset = global_storage(size)
        cpu.mem_write((global_segment << 4) + offset, bytes(size))
        global_blocks[handle] = (offset, size, 0)
        global_memory_calls.append(('GlobalAlloc', handle, size, flags))
        ret(6, handle)
    elif ordinal == 16:
        flags, size, high, handle = struct.unpack('<4H', cpu.mem_read(args, 8))
        assert 0 < size <= 0xffff and flags == 0x42 and high == 0, ('unsupported GlobalReAlloc form', hex(flags), size, high)
        offset, old_size, locks = global_blocks[handle]
        assert locks == 0, ('GlobalReAlloc while locked', handle, locks)
        if size > old_size:
            new_offset = global_storage(size)
            base = global_segment << 4
            cpu.mem_write(base + new_offset, bytes(cpu.mem_read(base + offset, old_size)) + bytes(size - old_size))
            offset = new_offset
        global_blocks[handle] = (offset, size, locks)
        global_memory_calls.append(('GlobalReAlloc', handle, old_size, size, flags))
        ret(8, handle)
    elif ordinal == 17:
        handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        offset, size, locks = global_blocks.pop(handle)
        assert locks == 0, ('GlobalFree while locked', handle, locks)
        global_memory_calls.append(('GlobalFree', handle, size))
        ret(2, 0)
    elif ordinal == 18:
        handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        if handle not in global_blocks:
            ss = cpu.reg_read(UC_X86_REG_SS)
            return_ip, return_cs = struct.unpack('<2H', cpu.mem_read((ss << 4) + sp, 4))
            raise AssertionError(('GlobalLock of an unmodelled handle', hex(handle), hex(return_cs), hex(return_ip)))
        offset, size, locks = global_blocks[handle]
        global_blocks[handle] = (offset, size, locks + 1)
        global_memory_calls.append(('GlobalLock', handle, size))
        ret(2, 0 if managed_save else offset)
        cpu.reg_write(UC_X86_REG_DX, global_segment + (offset >> 4 if managed_save else 0))
    elif ordinal == 19:
        handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        if handle not in global_blocks:
            ss = cpu.reg_read(UC_X86_REG_SS)
            return_ip, return_cs = struct.unpack('<2H', cpu.mem_read((ss << 4) + sp, 4))
            if handle == 1 and (return_cs << 4) + return_ip in metafile_resource_unlocks:
                # Native 1008:350c unlocks the LoadResource handle after SetMetaFileBits; it is not a cache HGLOBAL.
                global_memory_calls.append(('GlobalUnlockResource', handle, return_cs, return_ip))
                ret(2, 0)
                return True
            raise AssertionError(('GlobalUnlock of an unmodelled handle', hex(handle), hex(return_cs), hex(return_ip), global_memory_calls[-12:]))
        offset, size, locks = global_blocks[handle]
        assert locks > 0, ('GlobalUnlock without a matching lock', handle)
        locks -= 1
        global_blocks[handle] = (offset, size, locks)
        global_memory_calls.append(('GlobalUnlock', handle, size, locks))
        ret(2, int(locks != 0))
    elif ordinal == 20:
        handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
        _, size, _ = global_blocks[handle]
        global_memory_calls.append(('GlobalSize', handle, size))
        cpu.reg_write(UC_X86_REG_DX, size >> 16)
        ret(2, size & 0xffff)
    else:
        return False
    return True

def global_memory_summary():
    return {
        'boundary': 'Win16 GlobalAlloc/GlobalReAlloc/GlobalFree/GlobalLock/GlobalUnlock/GlobalSize imports are shimmed; native callers execute unchanged.',
        'backing': 'synthetic selector 0xe000 with a bounded 64 KB arena',
        'sourceBlocks': [{'handle': hex(handle), 'bytes': len(raw), 'sha256': hashlib.sha256(raw).hexdigest()}
                         for handle, raw in sorted(source_global_blocks.items())],
        'calls': global_memory_calls[:],
        'liveBlocks': [{'handle': hex(handle), 'bytes': size, 'lockCount': locks}
                       for handle, (_, size, locks) in sorted(global_blocks.items())],
    }

def native_hook(cpu, address, size, user):
    global position, stream, stop_reason, load_stop_reason, resave_stop_reason, phase, writer_pass, next_generated_cache_token
    global page15_save_boundary, page15_writer_return
    global window_load_viewport_return, window_load_before_tail, window_cursor_screen_point, window_save_menu_result
    if window_contract and phase == 'load' and address == segments[22]['address'] + 0x139b:
        token = cpu.reg_read(UC_X86_REG_AX)
        raw = bytes(virtual_files[f'CW{token:04X}.TMP'])
        descriptor = cpu.reg_read(UC_X86_REG_SI)
        window_disk_cache_restorations.append({'nativeReturn': '10b0:139b', 'token': token,
            'descriptorOffset': descriptor, 'memoryHandle': struct.unpack('<H', cpu.mem_read(data + descriptor, 2))[0],
            'bytes': len(raw), 'sha256': hashlib.sha256(raw).hexdigest(), 'payload': raw.hex()})
    if window_contract and window_load_host_observing:
        if phase == 'save' and address == page15_writer_return_site:
            window_save_menu_result = cpu.reg_read(UC_X86_REG_AX)
        if (specification.get('loadThroughMenu', False) or specification.get('saveThroughMenu', False) or specification.get('preSaveLearnedTarget') is not None or specification.get('preSaveInput') is not None) and address == segments[9]['address'] + 0x00ca:
            sp = cpu.reg_read(UC_X86_REG_SP)
            mode, pointer = struct.unpack('<2H', cpu.mem_read(data + sp + 4, 4))
            window_load_messages.append({'mode': mode, 'text': cstring(pointer)})
            # Existing turn_driver message presentation boundary; command logic executes unchanged.
            ret(4)
            return
        if window_pending_random and address == window_pending_random[-1][0]:
            _return, before_rng, bound = window_pending_random.pop()
            window_random_draws.append({'before': before_rng, 'bound': bound,
                'after': struct.unpack('<I', cpu.mem_read(data + 0x4eb2, 4))[0],
                'value': cpu.reg_read(UC_X86_REG_AX)})
        if address == segments[11]['address'] + 0x0314:
            sp = cpu.reg_read(UC_X86_REG_SP)
            ip, cs, bound = struct.unpack('<3H', cpu.mem_read(data + sp, 6))
            window_pending_random.append(((cs << 4) + ip,
                struct.unpack('<I', cpu.mem_read(data + 0x4eb2, 4))[0], bound))
        if specification.get('loadThroughMenu', False):
            if address == segments[0]['address'] + 0x07d3:
                window_load_before_tail = {
                    'loaderResult': cpu.reg_read(UC_X86_REG_AX),
                    'data': bytes(cpu.mem_read(data, 65536)).hex(),
                    'records': {str(handle): heap_record(handle).hex() for handle in native['heap']},
                    'inventory': inventory_snapshot(), 'windows': window_snapshot(),
                    'host': window_host_snapshot(), 'storyRequests': window_story_requests[:],
                    'rngDrawCount': len(window_random_draws)}
            if address == segments[0]['address'] + 0x0ab7:
                window_queued_tail_entries.append({
                    'queuedAction': struct.unpack('<H', cpu.mem_read(data + 0x32c, 2))[0],
                    'currentAction': struct.unpack('<H', cpu.mem_read(data + 0x32a, 2))[0],
                    'phase': cpu.mem_read(data + 0x4eb6, 1)[0],
                    'rngDrawCount': len(window_random_draws)})
    if window_contract and window_load_host_observing:
        if address == segments[8]['address'] + 0x0444:
            sp = cpu.reg_read(UC_X86_REG_SP)
            ip, cs, mode, x, y = struct.unpack('<5H', cpu.mem_read(data + sp, 10))
            window_load_viewport_return = (cs << 4) + ip
            window_load_viewport_calls.append({'entry': window_host_snapshot(), 'arguments': [mode, x, y],
                                               'callerReturn': {'cs': cs, 'ip': ip}})
        elif address == window_load_viewport_return:
            window_load_viewport_calls[-1]['returned'] = window_host_snapshot()
            window_load_viewport_return = None
    if window_contract and address == window_callback_return:
        continuation = window_callbacks[-1]
        if continuation['messages']:
            dispatch_window_callback(continuation)
        else:
            window_callbacks.pop()
            cpu.context_restore(continuation['context'])
            cpu.reg_write(UC_X86_REG_CS, continuation['cs'])
            cpu.reg_write(UC_X86_REG_IP, continuation['ip'])
            for destroyed in continuation.get('destroyHandles', []):
                logical_windows[destroyed]['alive'] = False
            if 'destroy' in continuation:
                logical_windows[continuation['destroy']]['alive'] = False
        return
    if window_contract and address == segments[17]['address'] + 0x1aee:
        sp = cpu.reg_read(UC_X86_REG_SP)
        mode, page, parent = struct.unpack('<3H', cpu.mem_read(data + sp + 4, 6))
        # Existing story presenter boundary, not an inventory-window callback:
        # native1028:0298 still owns the first-open flag mutation after this call.
        assert mode >= 1 and page >= 1 and page + mode <= 16
        window_story_requests.append({'mode': mode, 'page': page, 'parent': parent})
        cpu.mem_write(data + 0x4d2e + page, b'\x01')  # original1088:1aee history write; same boundary as turn_driver.py
        ret(6)
        return
    if window_contract and address == page15_confirmation:
        sp = cpu.reg_read(UC_X86_REG_SP)
        arguments = list(struct.unpack('<4H', cpu.mem_read(data + sp + 4, 8)))
        assert arguments[:3] == [0, 0x157, 0x404], ('unexpected inventory dialog', arguments)
        window_message_boxes.append(arguments)
        ret(8, 1)  # Native informational message, acknowledged with IDOK.
        return
    if page15_winner_probe and address == page15_save_as:
        page15_save_boundary = {
            'mode': cpu.mem_read(data + 0x4eb6, 1)[0],
            'flags': cpu.mem_read(data + 0x4eb7, 1)[0],
            'endFlags': struct.unpack('<H', cpu.mem_read(data + 0x4d1a, 2))[0],
        }
    if page15_winner_probe and address == page15_writer_return_site:
        page15_writer_return = cpu.reg_read(UC_X86_REG_AX)
    if page15_winner_probe and address == page15_confirmation:
        sp = cpu.reg_read(UC_X86_REG_SP)
        page15_message_boxes.append(list(struct.unpack('<4H', cpu.mem_read(data + sp + 4, 8))))
        ret(8, 6)
        return
    if address == message_segment['address'] + 0x0298:
        sp = cpu.reg_read(UC_X86_REG_SP)
        first, second = struct.unpack('<2H', cpu.mem_read(data + sp + 4, 4))
        if phase == 'save' and first == 0 and second == 0x042e:
            file_calls.append(('status-message-shim', phase, first, second))
            ret(4, 0)
            return
    if address == file_api + 0x097a:
        sp = cpu.reg_read(UC_X86_REG_SP)
        path = struct.unpack('<H', cpu.mem_read(data + sp + 4, 2))[0]
        file_calls.append(('path-missing', cstring(path)))
        ret(0, 2)
        return
    if address == file_api + 0x2308:
        sp = cpu.reg_read(UC_X86_REG_SP)
        path, flags, mode, permissions = struct.unpack('<4H', cpu.mem_read(data + sp + 4, 8))
        file_path = cstring(path)
        assert file_path == 'COW.SAV', (file_path, hex(flags), hex(mode), hex(permissions))
        file_calls.append(('open-new' if phase == 'save' else 'open-existing', file_path, flags, mode, permissions))
        paths_by_fd[3] = file_path
        cpu.reg_write(UC_X86_REG_EFLAGS, cpu.reg_read(UC_X86_REG_EFLAGS) & ~(1 | 0x80 | 0x800))
        ret(0, 3)
        return
    if address == file_api + 0x01fa:
        sp = cpu.reg_read(UC_X86_REG_SP)
        pointer, unit, count, handle = struct.unpack('<4H', cpu.mem_read(data + sp + 4, 8))
        fd = cpu.mem_read(data + handle + 7, 1)[0]
        path = paths_by_fd[fd]
        source = virtual_files[path]
        start = file_positions.setdefault(handle, 0)
        raw = bytes(source[start:min(start + unit * count, len(source))])
        cpu.mem_write(data + pointer, raw)
        file_positions[handle] = start + len(raw)
        elements = len(raw) // unit
        if phase == 'load':
            load_reads.append((start, start + len(raw), elements))
            load_read_destinations.append((start, start + len(raw), pointer, unit))
        elif cache_probe and path == cache_copy_path:
            cache_file_reads.append(raw)
        file_calls.append(('read', phase, path, start, start + len(raw), elements))
        ret(0, elements)
        return
    if address == file_api + 0x02ea:
        sp = cpu.reg_read(UC_X86_REG_SP)
        pointer, unit, count, handle = struct.unpack('<4H', cpu.mem_read(data + sp + 4, 8))
        fd = cpu.mem_read(data + handle + 7, 1)[0]
        path = paths_by_fd[fd]
        if phase == 'load' and path != 'COW.SAV':
            start = file_positions.setdefault(handle, 0)
            raw = bytes(cpu.mem_read(data + pointer, unit * count))
            target = virtual_files[path]
            if start > len(target):
                target.extend(bytes(start - len(target)))
            if start + len(raw) > len(target):
                target.extend(bytes(start + len(raw) - len(target)))
            target[start:start + len(raw)] = raw
            file_positions[handle] = start + len(raw)
            cache_file_writes.append((path, start, start + len(raw)))
            ret(0, count)
            return
        if stream is None:
            stream = handle
        assert handle == stream
        length = unit * count
        raw = bytes(cpu.mem_read(data + pointer, length))
        start = position
        if position > len(payload):
            payload.extend(bytes(position - len(payload)))
            written.extend(bytes(position - len(written)))
        end = position + length
        if end > len(payload):
            payload.extend(bytes(end - len(payload)))
            written.extend(bytes(end - len(written)))
        payload[position:end] = raw
        written[position:end] = bytes((1,)) * length
        write_source_ranges.append((writer_pass, start, end, pointer))
        position = end
        file_calls.append(('write', writer_pass, start, end, length))
        ret(0, count)
        return
    if address == file_api + 0x0522:
        sp = cpu.reg_read(UC_X86_REG_SP)
        handle, low, high, origin = struct.unpack('<4H', cpu.mem_read(data + sp + 4, 8))
        target = low | high << 16
        if phase == 'load':
            if target & 0x80000000:
                target -= 0x100000000
            if origin == 1:
                target += file_positions.setdefault(handle, 0)
            elif origin == 2:
                fd = cpu.mem_read(data + handle + 7, 1)[0]
                target += len(virtual_files[paths_by_fd[fd]])
            else:
                assert origin == 0, origin
            assert target >= 0, target
            file_positions[handle] = target
            file_calls.append(('seek', phase, handle, target, origin))
        else:
            assert handle == stream and origin == 0, (handle, low, high, origin)
            position = target
            file_calls.append(('seek', phase, position, origin))
        ret(0, 0)
        return
    if address == file_api + 0x05a4:
        sp = cpu.reg_read(UC_X86_REG_SP)
        handle = struct.unpack('<H', cpu.mem_read(data + sp + 4, 2))[0]
        if phase == 'load':
            current = file_positions.setdefault(handle, 0)
        else:
            assert handle == stream, (handle, stream)
            current = position
        cpu.reg_write(UC_X86_REG_DX, (current >> 16) & 0xffff)
        ret(0, current & 0xffff)
        return
    if address == file_api + 0x00bc:
        sp = cpu.reg_read(UC_X86_REG_SP)
        handle = struct.unpack('<H', cpu.mem_read(data + sp + 4, 2))[0]
        file_calls.append(('close', phase, handle))
        fd = cpu.mem_read(data + handle + 7, 1)[0]
        if phase == 'load' or cache_probe and paths_by_fd.get(fd) != 'COW.SAV':
            file_positions.pop(handle, None)
        else:
            stream = None
        ret(0, 0)
        return
    if address == file_api + 0x09dc:
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = bytes(cpu.mem_read(data + sp + 4, 8))
        file_calls.append(('path-operation-shim', args.hex()))
        ret(0, 0)
        return
    if address not in stubs:
        return
    module, ordinal = stubs[address]
    if module == 1 and ordinal in (15, 16, 17, 18, 19, 20):
        if kernel_global_call(cpu, ordinal):
            return
    if module == 1 and ordinal in (5, 6, 7, 8, 9):
        if kernel_heap_call(cpu, address, size, user, ordinal):
            return
    library = {1: 'kernel', 2: 'gdi', 3: 'user', 4: 'commdlg'}.get(module)
    assert library in exports, ('unexpected import module', module, ordinal)
    entry = next((item for item in exports[library] if int(item.attrib['ORDINAL']) == ordinal), None)
    assert entry is not None, ('unknown import', library, ordinal)
    name = entry.attrib['NAME']
    if window_contract and window_load_host_observing and library == 'user' and name == 'MESSAGEBEEP':
        sp = cpu.reg_read(UC_X86_REG_SP)
        window_load_beeps.append(struct.unpack('<H', cpu.mem_read(data + sp + 4, 2))[0])
    if window_contract and window_load_host_observing and (specification.get('loadCursor') is not None or phase == 'save' and (specification.get('preSaveLearnedTarget') is not None or specification.get('preSaveInput') is not None)) and library == 'user' and name in ('GETCURSORPOS', 'SCREENTOCLIENT', 'CLIENTTOSCREEN', 'SETCURSORPOS'):
        cursor = (specification.get('preSaveLearnedTarget') or specification.get('preSaveInput'))['menuCursor'] if phase == 'save' and (specification.get('preSaveLearnedTarget') is not None or specification.get('preSaveInput') is not None) else specification['loadCursor']
        sp = cpu.reg_read(UC_X86_REG_SP)
        if name == 'SETCURSORPOS':
            y, x = struct.unpack('<2h', cpu.mem_read(data + sp + 4, 4))
            window_cursor_screen_point = [x, y]
            window_cursor_calls.append({'api': name, 'screenPoint': [x, y]})
        else:
            count = 2 if name == 'GETCURSORPOS' else 3
            args = struct.unpack('<' + 'H' * count, cpu.mem_read(data + sp + 4, count * 2))
            pointer = (args[1] << 4) + args[0]
            if name == 'GETCURSORPOS':
                point = window_cursor_screen_point[:]
            else:
                point = list(struct.unpack('<2h', cpu.mem_read(pointer, 4)))
                sign = -1 if name == 'SCREENTOCLIENT' else 1
                point = [value + sign * origin for value, origin in zip(point, cursor['clientOrigin'])]
            cpu.mem_write(pointer, struct.pack('<2H', *(value & 65535 for value in point)))
            window_cursor_calls.append({'api': name, 'point': point})
        ret(int(entry.attrib['PURGE']), 1)
        return
    if window_contract and window_import(library, name, int(entry.attrib['PURGE'])):
        return
    if page15_winner_probe and library == 'user' and name == 'GETWINDOWWORD':
        sp = cpu.reg_read(UC_X86_REG_SP)
        index, hwnd = struct.unpack('<2H', cpu.mem_read(data + sp + 4, 4))
        result = 15 if index == 0 else 1
        page15_window_calls.append({'hwnd': hwnd, 'index': index, 'result': result})
        ret(int(entry.attrib['PURGE']), result)
        return
    if page15_winner_probe and library == 'user' and name == 'GETWINDOWLONG':
        cpu.reg_write(UC_X86_REG_DX, 0)
        ret(int(entry.attrib['PURGE']), 0)
        return
    api_calls.append((library, name))
    if (cache_probe or window_contract) and library == 'kernel' and name == 'GETTEMPFILENAME':
        sp = cpu.reg_read(UC_X86_REG_SP)
        output_offset, output_segment, unique, prefix_offset, prefix_segment, drive = struct.unpack('<6H', cpu.mem_read(data + sp + 4, 12))
        prefix = far_cstring(prefix_segment, prefix_offset)
        assert prefix == 'cw' and drive & 0xff == 0, (prefix, drive, unique)
        token = unique
        if token == 0:
            while f'CW{next_generated_cache_token:04X}.TMP' in virtual_files:
                next_generated_cache_token += 1
            token = next_generated_cache_token
            next_generated_cache_token += 1
        path = f'CW{token:04X}.TMP'
        cpu.mem_write((output_segment << 4) + output_offset, path.encode('ascii') + b'\0')
        cache_temp_names.append((unique, prefix, path, drive))
        if cache_probe or unique == 0:
            virtual_files.setdefault(path, bytearray())
        ret(int(entry.attrib['PURGE']), token)
        return
    if (cache_probe or window_contract) and library == 'kernel' and name == 'OPENFILE':
        sp = cpu.reg_read(UC_X86_REG_SP)
        style, _, _, path_offset, path_segment = struct.unpack('<5H', cpu.mem_read(data + sp + 4, 10))
        path = far_cstring(path_segment, path_offset).upper()
        if window_contract and path not in virtual_files:
            ret(int(entry.attrib['PURGE']), 0xffff)
            return
        assert path in virtual_files, (path, style, tuple(virtual_files))
        fd = 4 + len(cache_file_opens)
        paths_by_fd[fd] = path
        cache_file_opens.append((style, path))
        if style & 0x1000:
            virtual_files[path] = bytearray()
        ret(int(entry.attrib['PURGE']), fd)
        return
    if window_contract and library == 'commdlg' and name == 'GETSAVEFILENAME' and phase == 'save':
        sp = cpu.reg_read(UC_X86_REG_SP)
        offset, selector = struct.unpack('<2H', cpu.mem_read(data + sp + 4, 4))
        filename, filename_selector = struct.unpack('<2H', cpu.mem_read((selector << 4) + offset + 24, 4))
        cpu.mem_write((filename_selector << 4) + filename, b'COW.SAV\0')
        file_calls.append(('save-dialog-select', 'COW.SAV'))
        ret(int(entry.attrib['PURGE']), 1)
        return
    if library == 'commdlg' and name == 'GETOPENFILENAME' and phase == 'load':
        if window_contract and specification.get('loadChooserCancel', False):
            file_calls.append(('dialog-cancel', 'COW.SAV'))
            ret(int(entry.attrib['PURGE']), 0)
            return
        bp = cpu.reg_read(UC_X86_REG_BP)
        cpu.mem_write(data + bp - 0x11a, b'COW.SAV\0')
        file_calls.append(('dialog-select', 'COW.SAV'))
        ret(int(entry.attrib['PURGE']), 1)
        return
    if library == 'user' and name == 'CREATEWINDOW' and phase == 'load':
        sp = cpu.reg_read(UC_X86_REG_SP)
        ss = cpu.reg_read(UC_X86_REG_SS)
        return_ip, return_cs = struct.unpack('<2H', cpu.mem_read((ss << 4) + sp, 4))
        assert (return_cs, return_ip) == (segments[1]['address'] >> 4, 0x0d89), (hex(return_cs), hex(return_ip))
        cpu.mem_write(data + 0x4d88, struct.pack('<H', 1))
        file_calls.append(('window-handle-shim', return_cs, return_ip, 1))
        ret(int(entry.attrib['PURGE']), 1)
        return
    if library == 'kernel' and name == 'GETTEMPFILENAME':
        if cache_probe:
            raise AssertionError('cache GetTempFileName unexpectedly reached a non-cache branch')
        message = 'Win16 GetTempFileName and its source-file state are not recovered.'
        if phase == 'load':
            load_stop_reason = 'Native load refused at unsupported temporary-file path: ' + message
        elif writer_pass == 2:
            resave_stop_reason = 'Native post-load save refused at unsupported temporary-file path: ' + message
        else:
            stop_reason = 'Native save refused at unsupported temporary-file path: ' + message + ' No complete save stream was emitted.'
        cpu.emu_stop()
        return
    if name in ('GETWINDOWRECT', 'GETCLIENTRECT'):
        sp = cpu.reg_read(UC_X86_REG_SP)
        offset, selector = struct.unpack('<2H', cpu.mem_read(data + sp + 4, 4))
        cpu.mem_write((selector << 4) + offset, bytes(8))
    ret(int(entry.attrib['PURGE']), 1)

cpu.hook_del(env['hook_handle'])
cpu.hook_add(UC_HOOK_CODE, native_hook)

def dispatch_window_callback(continuation):
    hwnd, message, wparam, low, high = continuation['messages'].pop(0)
    outer_sp = continuation['sp']
    sp = outer_sp - 0x60
    cpu.mem_write(data + sp, struct.pack('<7H', 0xff00, 0xf000, low, high, wparam, message, hwnd))
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.reg_write(UC_X86_REG_CS, logical_windows[hwnd]['segment'])
    cpu.reg_write(UC_X86_REG_IP, 0)

def window_import(library, name, purge):
    if library != 'user':
        return False
    if name == 'PEEKMESSAGE':
        sp = cpu.reg_read(UC_X86_REG_SP)
        ip, cs = struct.unpack('<2H', cpu.mem_read(data + sp, 4))
        if cs != segments[0]['address'] >> 4 or ip not in (0x1e6c, 0x1e89):
            raise ValueError(('Unrecovered PeekMessage caller', cs, ip))
        args = struct.unpack('<6H', cpu.mem_read(data + sp + 4, 12))
        expected_filter = (1, 0x108, 0x100, 0) if ip == 0x1e6c else (1, 0x209, 0x200, 0)
        if args[0:4] != expected_filter:
            raise ValueError(('Unexpected original1000:1e46 queue poll', args))
        assert not window_callbacks, 'Native posted/callback work must finish before declaring an empty USER queue'
        file_calls.append(('empty-message-queue', '1000:1e46', list(args)))
        ret(12, 0)
        return True
    if name == 'CREATEWINDOW':
        # Original1008:0d59..0d84/1028:02bb..0303 push15 words. The Ghidra
        # export metadata incorrectly gives CREATEWINDOW the EX variant's34.
        purge = 30
    if name in ('ISWINDOW', 'ISICONIC'):
        # Both take one HWND (1028:0474/04a6); old export metadata says zero.
        purge = 2
    if name == 'SETWINDOWTEXT':
        # Original1020:1b3e..1b45 pushes HWND + far string (six bytes), as
        # native_episode_one.py already models; the export table incorrectly says0.
        ret(6, 1)
        return True
    if name == 'INVALIDATERECT':
        # Original1020:0e6b..0e75: HWND, far RECT, BOOL (eight bytes).
        ret(8, 1)
        return True
    sp = cpu.reg_read(UC_X86_REG_SP)
    raw = bytes(cpu.mem_read(data + sp + 4, purge))
    args = struct.unpack('<' + 'H' * (purge // 2), raw)
    if name == 'CREATEWINDOW':
        param, param_segment, instance, menu, parent, height, width, y, x, style_low, style_high, title, title_segment, klass, klass_segment = args
        assert klass_segment == 0xd000 and klass in (0xe2, 0xec), ('unrecovered window class', args)
        hwnd = 0x1200 + len(logical_windows)
        segment = segments[3 if klass == 0xe2 else 4]['address'] >> 4
        logical_windows[hwnd] = {'segment': segment, 'parent': parent, 'rect': [x, y, width, height], 'words': {}, 'alive': True}
        ret(purge, hwnd)
        continuation = {'context': cpu.context_save(), 'sp': cpu.reg_read(UC_X86_REG_SP),
                        'cs': cpu.reg_read(UC_X86_REG_CS), 'ip': cpu.reg_read(UC_X86_REG_IP), 'messages': []}
        create = continuation['sp'] - 0x30
        cpu.mem_write(data + create, struct.pack('<2H', param, param_segment) + bytes(30))
        continuation['messages'] = [(hwnd, 1, 0, create, 0xd000), (hwnd, 5, 0, width, height)]
        window_callbacks.append(continuation)
        dispatch_window_callback(continuation)
        return True
    if name in ('ISWINDOW', 'ISICONIC'):
        hwnd, = args
        # Original CREATEWINDOW style has no WS_MINIMIZE; these declared child
        # windows are ordinary, live windows until the actual WM_DESTROY returns.
        ret(2, int(name == 'ISWINDOW' and logical_windows.get(hwnd, {}).get('alive', False)))
        return True
    if name == 'DESTROYWINDOW' or name == 'DEFWINDOWPROC' and args[3] == 0x10:
        # Original1018:0f62 destroys non-player-root views on normal inventory
        # exit. The host dispatches the same original WM_DESTROY as WM_CLOSE.
        hwnd = args[0] if name == 'DESTROYWINDOW' else args[4]
        if hwnd not in logical_windows or not logical_windows[hwnd]['alive']:
            raise ValueError(('DestroyWindow requires a declared live owned window', hwnd))
        segment = logical_windows[hwnd]['segment']
        if segment == segments[3]['address'] >> 4:
            assert hwnd == struct.unpack('<H', cpu.mem_read(data + 0x4d88, 2))[0], 'undeclared inventory master ownership'
            # Same declared parent-first USER ordering as Win16InventoryWindows.
            # Actual1018:0202 clears4d88; actual1020 children own row teardown.
            children = [child for child, window in logical_windows.items()
                        if window['parent'] == hwnd and window['alive']]
            assert all(logical_windows[child]['segment'] == segments[4]['address'] >> 4 for child in children)
            destroyed = [hwnd, *children]
        elif segment == segments[4]['address'] >> 4:
            destroyed = [hwnd]
        else:
            raise ValueError(('Unrecovered owned window destroy procedure', hwnd, segment))
        window_destroy_calls.append({'api': name, 'handle': hwnd, 'callbacks': [
            {'handle': child, 'message': 2, 'nativeProcedure': '1018:0000' if logical_windows[child]['segment'] == segments[3]['address'] >> 4 else '1020:0000'}
            for child in destroyed]})
        ret(2, 1) if name == 'DESTROYWINDOW' else ret(10, 0)
        continuation = {'context': cpu.context_save(), 'sp': cpu.reg_read(UC_X86_REG_SP),
                        'cs': cpu.reg_read(UC_X86_REG_CS), 'ip': cpu.reg_read(UC_X86_REG_IP),
                        'messages': [(child, 2, 0, 0, 0) for child in destroyed], 'destroyHandles': destroyed}
        window_callbacks.append(continuation)
        dispatch_window_callback(continuation)
        return True
    if name == 'SETWINDOWWORD':
        value, index, hwnd = args
        previous = logical_windows[hwnd]['words'].get(index, 0)
        logical_windows[hwnd]['words'][index] = value
        ret(purge, previous)
        return True
    if name == 'GETWINDOWWORD':
        index, hwnd = args
        ret(purge, logical_windows[hwnd]['words'].get(index, 0))
        return True
    if name in ('GETCLIENTRECT', 'GETWINDOWRECT'):
        offset, selector, hwnd = args
        if hwnd not in logical_windows:
            sp = cpu.reg_read(UC_X86_REG_SP)
            raise ValueError(('Unbound USER window rectangle', name, hwnd, bytes(cpu.mem_read(data + sp, 10)).hex()))
        x, y, width, height = logical_windows[hwnd]['rect']
        if name == 'GETCLIENTRECT':
            x = y = 0
        cpu.mem_write((selector << 4) + offset, struct.pack('<4H', x, y, (x + width) & 0xffff, (y + height) & 0xffff))
        ret(purge, 1)
        return True
    if name in ('CLIENTTOSCREEN', 'SCREENTOCLIENT'):
        offset, selector, hwnd = args
        base_x, base_y = 0, 0
        while hwnd in logical_windows:
            window = logical_windows[hwnd]
            base_x += window['rect'][0]; base_y += window['rect'][1]
            hwnd = window['parent']
        if name == 'SCREENTOCLIENT': base_x, base_y = -base_x, -base_y
        x, y = struct.unpack('<2H', cpu.mem_read((selector << 4) + offset, 4))
        cpu.mem_write((selector << 4) + offset, struct.pack('<2H', (x + base_x) & 0xffff, (y + base_y) & 0xffff))
        ret(purge, 1)
        return True
    if name == 'MOVEWINDOW':
        repaint, height, width, y, x, hwnd = args
        logical_windows[hwnd]['rect'] = [x, y, width, height]
        ret(purge, 1)
        return True
    if name == 'INTERSECTRECT':
        right, right_segment, left, left_segment, target, target_segment = args
        a = struct.unpack('<4h', cpu.mem_read((left_segment << 4) + left, 8))
        b = struct.unpack('<4h', cpu.mem_read((right_segment << 4) + right, 8))
        result = [max(a[0], b[0]), max(a[1], b[1]), min(a[2], b[2]), min(a[3], b[3])]
        intersects = result[0] < result[2] and result[1] < result[3]
        cpu.mem_write((target_segment << 4) + target, struct.pack('<4h', *(result if intersects else [0] * 4)))
        ret(purge, int(intersects))
        return True
    return False

if window_contract:
    # Parameterised development comparison only: stdin -> stdout, no fixtures or
    # evidence writes. Both window procedures execute original WM_CREATE/WM_SIZE.
    specification = {'views': []} if managed_save else json.load(sys.stdin)
    def resolve_inventory_path(path):
        owner = struct.unpack('<H', cpu.mem_read(data + 0x4dea, 2))[0]
        for slot in path:
            owner = struct.unpack_from('<H', heap_record(owner), 43 + slot * 5)[0]
        return owner

    for request in specification.get('newContainers', []):
        # Original factory plus insertion prepares valid nested ownership; no
        # hand-built records, copied outputs or synthetic parent-byte patches.
        call(14, 0x07c2, [0, request.get('subtype', 1), 16, 1])
        created = cpu.reg_read(UC_X86_REG_AX)
        assert created != 0
        if request.get('ground', False):
            x, y = cpu.mem_read(data + 0x4d1d, 1)[0], cpu.mem_read(data + 0x4d1c, 1)[0]
            index = cpu.mem_read(data + 0xce4 + (y * 64 + x) * 3, 1)[0]
            obj = 0 if index == 0 else struct.unpack('<H', cpu.mem_read(data + 0x4960 + index * 2, 2))[0]
            parent = 0 if obj == 0 else struct.unpack_from('<H', heap_record(obj), 2)[0]
            if parent == 0:
                call(6, 0x07d0, [x, y])
                parent = cpu.reg_read(UC_X86_REG_AX)
            assert parent != 0, 'original ground-container allocation failed'
        else:
            parent = resolve_inventory_path(request['parentPath'])
        call(14, 0x0162, [1, 0xffff, parent, created])
        assert cpu.reg_read(UC_X86_REG_AX) == 1, 'original generated container did not fit its parent'
    dimensions = specification.get('dimensions', [640, 480])
    views = specification['views']
    assert len(dimensions) == 2 and all(0 < value < 32768 for value in dimensions)
    assert len(views) <= 8
    block = bytearray(198)
    struct.pack_into('<3H', block, 0, len(views), *dimensions)
    for index, view in enumerate(views):
        path = view['path']
        assert len(path) <= 7
        struct.pack_into('<4h', block, 6 + index * 24, *view['rect'])
        struct.pack_into('<H', block, 28 + index * 24, 0xffff)
        struct.pack_into('<' + 'H' * (len(path) + 1), block, 14 + index * 24, *path, 0xffff)
    cpu.mem_write(data + 0x4128, struct.pack('<2H', *dimensions))
    # The host has already loaded cursor/metafile resources; handles are incidental.
    cpu.mem_write(data + 0x3d82, struct.pack('<H', 1))
    cpu.mem_write(data + 0x01ca, b'\0')
    for path in specification.get('firstOpenPaths', []):
        owner = resolve_inventory_path(path)
        pointer, _ = native['heap'][owner]
        flags = cpu.mem_read(data + pointer + 8, 1)[0]
        cpu.mem_write(data + pointer + 8, bytes([flags | 8]))
    before_random = bytes(cpu.mem_read(data + 0x4eb2, 4))
    cpu.mem_write(data + 0xd400, bytes(block))
    call(2, 0x0d4c, [0xd400])
    assert cpu.reg_read(UC_X86_REG_AX) == 1

    def window_snapshot():
        count = struct.unpack('<H', cpu.mem_read(data + 0x4cbc, 2))[0]
        result = []
        for index in range(count):
            row = bytes(cpu.mem_read(data + 0x4b60 + index * 17, 17))
            hwnd, owner = struct.unpack_from('<H', row)[0], struct.unpack_from('<H', row, 15)[0]
            ground = bool(row[11] & 1)
            path = []
            if not ground:
                child = owner
                player = struct.unpack('<H', cpu.mem_read(data + 0x4dea, 2))[0]
                while child != player:
                    parent = struct.unpack_from('<H', heap_record(child), 10)[0]
                    if parent == 0:
                        # A live ground-box child has no player-relative save
                        # path. Original1018:0f06 closes it before phase1 Save.
                        path = None
                        break
                    raw_parent = heap_record(parent)
                    slot = next(slot for slot in range(struct.unpack_from('<H', raw_parent, 36)[0])
                                if struct.unpack_from('<H', raw_parent, 43 + slot * 5)[0] == child)
                    path.insert(0, slot); child = parent
            result.append({'owner': owner, 'ground': bool(row[11] & 1), 'selected': struct.unpack_from('<H', row, 13)[0],
                           'path': path, 'rect': [value if value < 0x8000 else value - 0x10000 for value in logical_windows[hwnd]['rect']], 'row': row.hex()})
        return result

    before = window_snapshot()
    before_inventory = inventory_snapshot()
    cpu.mem_write(data + 0x4eb6, b'\x01')
    cpu.mem_write(data + 0x48c2, b'COW.SAV\0')
    if 'currentDiskToken' in specification:
        token = specification['currentDiskToken']
        if type(token) is not int or not 1 <= token <= 65535:
            raise ValueError('Invalid current disk token')
        assert f'CW{token:04X}.TMP' not in virtual_files
        current = struct.unpack('<H', cpu.mem_read(data + 0x96, 2))[0]
        cpu.mem_write(data + 0x3d8e + current * 36, struct.pack('<H', token))
    prepared_command = specification.get('initialCommandState', {})
    if not isinstance(prepared_command, dict) or set(prepared_command) - {'queuedAction', 'currentAction', 'spellIndex'}:
        raise ValueError('Invalid prepared initialCommandState')
    for name, offset in (('queuedAction', 0x32c), ('currentAction', 0x32a), ('spellIndex', 0x830)):
        if name in prepared_command:
            value = prepared_command[name]
            if type(value) is not int or not 0 <= value <= 65535:
                raise ValueError('Invalid prepared command word ' + name)
            cpu.mem_write(data + offset, struct.pack('<H', value))
    if type(specification.get('loadThroughMenu', False)) is not bool:
        raise ValueError('loadThroughMenu must be boolean')
    pre_save_target = None
    after_save_menu = None
    pre_save_input = None
    if specification.get('preSaveLearnedTarget') is not None and specification.get('preSaveInput') is not None:
        raise ValueError('preSaveInput and preSaveLearnedTarget are mutually exclusive')
    if specification.get('preSaveLearnedTarget') is not None or specification.get('preSaveInput') is not None:
        target = specification.get('preSaveLearnedTarget') or specification['preSaveInput']
        ordinary_input = specification.get('preSaveInput') is not None
        if ordinary_input:
            if not isinstance(target, dict) or set(target) != {'character', 'menuCursor'} or type(target['character']) is not int or not 0 <= target['character'] <= 65535:
                raise ValueError('preSaveInput requires uint16 character and menuCursor')
        if not ordinary_input and (not isinstance(target, dict) or not {'index', 'menuCursor'} <= set(target) or set(target) - {'index', 'mana', 'menuCursor'} or target['index'] != 2):
            raise ValueError('preSaveLearnedTarget requires original Light index2 and menuCursor; mana is optional')
        cursor = target['menuCursor']
        if not isinstance(cursor, dict) or set(cursor) != {'screenPoint', 'clientOrigin'} or any(not isinstance(pair, list) or len(pair) != 2 or any(type(value) is not int or not -32768 <= value <= 32767 for value in pair) for pair in cursor.values()):
            raise ValueError('Invalid pre-save menu cursor declaration')
        # USER window handles are process-local host declarations. Dimensions
        # are the same declared client extent used by this window contract.
        for offset, fallback in ((0x4cc0, 0x1230), (0x4eae, 0x1234)):
            hwnd = struct.unpack('<H', cpu.mem_read(data + offset, 2))[0] or fallback
            cpu.mem_write(data + offset, struct.pack('<H', hwnd))
            logical_windows[hwnd] = {'segment': segments[0]['address'] >> 4, 'parent': 0,
                'rect': [0, 0, *dimensions], 'words': {}, 'alive': True}
        cpu.mem_write(data + 0x412c, struct.pack('<2H', *dimensions))
        # Prepared mana funding is explicit. Original Learn owns shortcut insertion.
        if 'mana' in target and target['mana'] is not None:
            mana = target['mana']
            maximum = struct.unpack('<h', cpu.mem_read(data + 0x4d02, 2))[0]
            if type(mana) is not int or not 0 <= mana <= maximum:
                raise ValueError('Declared pre-save mana exceeds the existing native maximum')
            cpu.mem_write(data + 0x4d00, struct.pack('<H', mana))
        window_cursor_screen_point = cursor['screenPoint'][:]
        window_load_host_observing = True
        try:
            if ordinary_input:
                call(1, 0x0b72, [0, 0, target['character'], 0x102, struct.unpack('<H', cpu.mem_read(data + 0x4eae, 2))[0]])
            else:
                call(22, 0x0000, [target['index']])
                cost = struct.unpack('<b', cpu.mem_read(data + 0x63e + target['index'] * 12, 1))[0]
                if struct.unpack('<h', cpu.mem_read(data + 0x4d00, 2))[0] < cost:
                    raise ValueError('Existing native mana cannot fund learned target without overdraw')
                shortcut = list(struct.unpack('<10H', cpu.mem_read(data + 0x81c, 20))).index(target['index'])
                call(1, 0x019c, [0, 0, 0x95 + shortcut, 0x111, struct.unpack('<H', cpu.mem_read(data + 0x4cc0, 2))[0]])
        finally:
            window_load_host_observing = False
        snapshot = {'data': bytes(cpu.mem_read(data, 65536)).hex(), 'windows': window_snapshot(),
                    'rngDrawCount': len(window_random_draws)}
        if ordinary_input:
            pre_save_input = snapshot
        else:
            snapshot['shortcut'] = shortcut
            pre_save_target = snapshot
    if type(specification.get('saveThroughMenu', False)) is not bool:
        raise ValueError('saveThroughMenu must be boolean')
    if specification.get('saveThroughMenu', False):
        window_load_host_observing = True
        try:
            call(1, 0x019c, [0, 0, 0x65, 0x111, struct.unpack('<H', cpu.mem_read(data + 0x4cc0, 2))[0]])
        finally:
            window_load_host_observing = False
        assert window_save_menu_result == 1 and stop_reason is None
        after_save_menu = {'data': bytes(cpu.mem_read(data, 65536)).hex(), 'windows': window_snapshot(),
                           'writerResult': window_save_menu_result, 'rngDrawCount': len(window_random_draws)}
    else:
        call(23, 0x01fe, [0x48c2])
        assert cpu.reg_read(UC_X86_REG_AX) == 1 and stop_reason is None
    assert written and all(written), 'native writer left unwritten application-save bytes'
    saved = bytes(payload)
    current = struct.unpack('<H', cpu.mem_read(data + 0x96, 2))[0]
    current_cache_after_save = list(struct.unpack('<HH', cpu.mem_read(data + 0x3d8c + current * 36, 4)))
    start, end = struct.unpack_from('<H', saved, 24)[0], struct.unpack_from('<H', saved, 28)[0]
    assert end - start == 198
    native_block = saved[start:end]
    expected_block = bytearray(block)
    # Compare only fields the original writer initialized; excluded bytes are
    # per-row path tails and unused rows in this fixed native stack buffer.
    compared = list(range(6)); incidental = []
    for index, view in enumerate(views):
        row = 6 + index * 24; meaningful = 8 + 2 * (len(view['path']) + 1)
        suffix = row + 8 + 2 * (7 - len(view['path']))
        struct.pack_into('<' + 'H' * (len(view['path']) + 1), expected_block, suffix, *view['path'], 0xffff)
        expected_block[row + 8:row + meaningful] = expected_block[suffix:suffix + 2 * (len(view['path']) + 1)]
        compared.extend(range(row, row + meaningful))
        compared.extend(range(suffix, row + 24))
        if row + meaningful < suffix:
            incidental.append([row + meaningful, suffix, 'uninitialized native path stack gap; terminated path and initialized duplicate suffix remain strict'])
    incidental.append([6 + len(views) * 24, 198, 'unused native window-row stack bytes'])
    assert all(native_block[index] == expected_block[index] for index in compared), (native_block.hex(), expected_block.hex())
    if managed_save:
        saved = Path(sys.argv[2]).read_bytes()
    virtual_files['COW.SAV'] = bytearray(saved)
    # Unlike legacy captured regressions, never zero the 198-byte descriptors or
    # suppress the native inventory CREATEWINDOW callback on this scoped path.
    file_positions.clear(); phase = 'load'
    load_dimensions = specification.get('loadDimensions', dimensions)
    cpu.mem_write(data + 0x4128, struct.pack('<2H', *load_dimensions))
    load_host = specification.get('loadHostContext')
    if load_host is not None:
        if not isinstance(load_host, dict) or not {'viewportSize', 'clientSize'} <= set(load_host) or set(load_host) - {'viewportSize', 'clientSize', 'origin', 'margins', 'centers', 'forceDisk'}:
            raise ValueError('loadHostContext requires viewportSize and clientSize')
        if 'forceDisk' in load_host:
            if type(load_host['forceDisk']) is not bool:
                raise ValueError('forceDisk must be boolean')
            cpu.mem_write(data + 0x4c6e, struct.pack('<H', int(load_host['forceDisk'])))
        for name, offsets, maximum in (('viewportSize', (0x495e, 0x4d68), 64),
                                       ('clientSize', (0x412c, 0x412e), 32767)):
            values = load_host[name]
            if not isinstance(values, list) or len(values) != 2 or any(type(value) is not int or not 0 < value <= maximum for value in values):
                raise ValueError('Invalid pre-load host ' + name)
            for offset, value in zip(offsets, values):
                cpu.mem_write(data + offset, struct.pack('<H', value))
        for name, offsets in (('origin', (0x3d84, 0x4be8)), ('margins', (0x336, 0x334)), ('centers', (0x33a, 0x338))):
            if name not in load_host:
                continue
            values = load_host[name]
            if not isinstance(values, list) or len(values) != 2 or any(type(value) is not int or not 0 <= value <= 64 for value in values):
                raise ValueError('Invalid pre-load host ' + name)
            for offset, value in zip(offsets, values):
                cpu.mem_write(data + offset, struct.pack('<H', value))
        if 'origin' in load_host:
            ends = [origin + size for origin, size in zip(load_host['origin'], load_host['viewportSize'])]
            if any(end > 64 for end in ends):
                raise ValueError('Pre-load host viewport extends beyond64 logical cells')
            for offset, value in zip((0x4dde, 0x3cf6), ends):
                cpu.mem_write(data + offset, struct.pack('<H', value))
    if specification.get('loadThroughMenu', False):
        main_hwnd = struct.unpack('<H', cpu.mem_read(data + 0x4eae, 2))[0] or 0x1234
        cpu.mem_write(data + 0x4eae, struct.pack('<H', main_hwnd))
        logical_windows[main_hwnd] = {'segment': segments[0]['address'] >> 4, 'parent': 0,
            'rect': [0, 0, *load_dimensions], 'words': {}, 'alive': True}
    if specification.get('loadCursor') is not None:
        cursor = specification['loadCursor']
        if not isinstance(cursor, dict) or set(cursor) != {'screenPoint', 'clientOrigin'}:
            raise ValueError('loadCursor requires screenPoint and clientOrigin')
        for values in cursor.values():
            if not isinstance(values, list) or len(values) != 2 or any(type(value) is not int or not -32768 <= value <= 32767 for value in values):
                raise ValueError('Invalid loadCursor signed coordinate pair')
    if specification.get('loadCursor') is not None:
        window_cursor_screen_point = specification['loadCursor']['screenPoint'][:]
    if type(specification.get('loadChooserCancel', False)) is not bool:
        raise ValueError('loadChooserCancel must be boolean')
    before_load_input = specification.get('beforeLoadInput')
    if before_load_input is not None:
        if not isinstance(before_load_input, dict) or set(before_load_input) != {'character'} or type(before_load_input['character']) is not int or not 0 <= before_load_input['character'] <= 65535:
            raise ValueError('beforeLoadInput requires uint16 character')
        if specification.get('loadCursor') is None or not specification.get('loadThroughMenu', False):
            raise ValueError('beforeLoadInput requires declared loadCursor and loadThroughMenu')
        window_load_host_observing = True
        try:
            call(1, 0x0b72, [0, 0, before_load_input['character'], 0x102,
                struct.unpack('<H', cpu.mem_read(data + 0x4eae, 2))[0]])
        finally:
            window_load_host_observing = False
    load_host_before = window_host_snapshot()
    before_load_call = {'data': bytes(cpu.mem_read(data, 65536)).hex(),
        'records': {str(handle): heap_record(handle).hex() for handle in native['heap']},
        'inventory': inventory_snapshot(), 'windows': window_snapshot(),
        'rngDrawCount': len(window_random_draws)}
    # Legacy loader probes use a phase0 fixture host. A current-session chooser
    # check retains the actual phase and pending input produced by native code.
    if before_load_input is None and not specification.get('loadChooserCancel', False):
        cpu.mem_write(data + 0x4eb6, b'\0')
    window_load_host_observing = True
    try:
        if specification.get('loadThroughMenu', False):
            call(1, 0x019c, [0, 0, 0x74, 0x111, struct.unpack('<H', cpu.mem_read(data + 0x4eae, 2))[0]])
        else:
            call(23, 0x0ba6, [])
    finally:
        window_load_host_observing = False
    assert not window_pending_random, 'native load returned during an RNG call'
    if specification.get('loadThroughMenu', False):
        assert window_load_before_tail is not None, 'native load never returned to WNDPROC07d3'
        assert window_load_before_tail['loaderResult'] == (0 if specification.get('loadChooserCancel', False) else 1) and load_stop_reason is None
        assert window_queued_tail_entries, 'native load did not reach WNDPROC queued tail'
    else:
        assert cpu.reg_read(UC_X86_REG_AX) == 1 and load_stop_reason is None
    if managed_save:
        from check_public_save_restart import cache_payloads
        health, max_health, mana, max_mana = struct.unpack('<HHhH', cpu.mem_read(data + 0x4cfc, 8))
        y, x = cpu.mem_read(data + 0x4d1c, 2)
        actual = dict(area=struct.unpack('<H', cpu.mem_read(data + 0x96, 2))[0],
                      x=x, y=y, health=health, maximumHealth=max_health, mana=mana, maximumMana=max_mana)
        expected = json.load(sys.stdin)['state']
        assert actual == {key: expected[key] for key in actual}, actual
        caches = cache_payloads(saved)
        caches.pop(actual['area'], None)
        for level, payload_bytes in caches.items():
            handle = struct.unpack('<H', cpu.mem_read(data + 0x3d8c + level * 36, 2))[0]
            offset, size, _ = global_blocks[handle]
            assert cpu.mem_read((global_segment << 4) + offset, size) == payload_bytes, level
        cursor = struct.unpack_from('<I', saved, 32)[0]
        counts = []
        for pointer in (0x504, 0x506):
            present = struct.unpack_from('<H', saved, cursor)[0]
            cursor += 2
            handle = struct.unpack('<H', cpu.mem_read(data + pointer, 2))[0]
            assert bool(handle) == bool(present), hex(pointer)
            if not present:
                counts.append(None)
                continue
            count = struct.unpack_from('<H', saved, cursor)[0]
            length = 4 + max(1, count) * 10
            record = heap_record(handle)
            assert struct.unpack_from('<HH', record) == (count, count), hex(pointer)
            assert record[4:length] == saved[cursor + 4:cursor + length], hex(pointer)
            cursor += length
            counts.append(count)
        assert cursor == len(saved), 'Unexpected trailing data after timed effects'
        print(json.dumps(dict(bytes=len(saved), sha256=hashlib.sha256(saved).hexdigest(),
                              restored=actual, inactiveCachesCompared=len(caches), timedEffectCounts=counts)))
        raise SystemExit(0)
    load_after_queued_tail = None
    if specification.get('loadThroughMenu', False):
        load_after_queued_tail = {'data': bytes(cpu.mem_read(data, 65536)).hex(),
            'records': {str(handle): heap_record(handle).hex() for handle in native['heap']},
            'inventory': inventory_snapshot(), 'windows': window_snapshot(),
            'host': window_host_snapshot(), 'rngDrawCount': len(window_random_draws)}
    if specification.get('loadChooserCancel', False):
        print(json.dumps({'specification': specification, 'save': saved.hex(),
            'beforeLoadCall': before_load_call, 'loadBeforeQueuedTail': window_load_before_tail,
            'loadAfterQueuedTail': load_after_queued_tail, 'rngDraws': window_random_draws,
            'loadCursorCalls': window_cursor_calls, 'loadMessages': window_load_messages,
            'fileCalls': file_calls, 'destroyWindowCalls': window_destroy_calls, 'queuedTailEntries': window_queued_tail_entries,
            'hostScope': 'original MENU74/load chooser cancellation and full WNDPROC return; declared USER/file host'}))
        raise SystemExit(0)
    after_load_input = None
    if specification.get('afterLoadInput') is not None:
        followup = specification['afterLoadInput']
        if not isinstance(followup, dict) or set(followup) != {'character', 'screenPoint'} or followup['character'] not in (13, 27):
            raise ValueError('afterLoadInput requires Enter/Escape character and screenPoint')
        point = followup['screenPoint']
        if not isinstance(point, list) or len(point) != 2 or any(type(value) is not int or not -32768 <= value <= 32767 for value in point):
            raise ValueError('Invalid afterLoadInput signed screenPoint')
        if not specification.get('loadThroughMenu', False) or specification.get('loadCursor') is None:
            raise ValueError('afterLoadInput requires declared menu-load cursor host')
        window_cursor_screen_point = point[:]
        window_load_host_observing = True
        try:
            call(1, 0x0b72, [0, 0, followup['character'], 0x102,
                struct.unpack('<H', cpu.mem_read(data + 0x4eae, 2))[0]])
        finally:
            window_load_host_observing = False
        assert not window_pending_random
        after_load_input = {'data': bytes(cpu.mem_read(data, 65536)).hex(),
            'records': {str(handle): heap_record(handle).hex() for handle in native['heap']},
            'inventory': inventory_snapshot(), 'windows': window_snapshot(),
            'host': window_host_snapshot(), 'rngDrawCount': len(window_random_draws)}
    load_host_after = window_host_snapshot()
    after_load_before_inventory = window_snapshot()
    if specification.get('openInventoryAfterLoad', False):
        # Native load creates windows before the active cache. Ordinary command33
        # performs the subsequent ground refresh and opens inventory mode2.
        call(8, 0x04a4, [0x33])
    after = window_snapshot()
    ground_index = cpu.mem_read(data + 0xce4 + (cpu.mem_read(data + 0x4d1c, 1)[0] * 64 + cpu.mem_read(data + 0x4d1d, 1)[0]) * 3, 1)[0]
    ground_object = 0 if ground_index == 0 else struct.unpack('<H', cpu.mem_read(data + 0x4960 + ground_index * 2, 2))[0]
    ground_owner = 0 if ground_object == 0 else struct.unpack_from('<H', heap_record(ground_object), 2)[0]
    loaded_ground_views = [view for view in after if view['ground']]
    if specification.get('requireGroundBinding', False):
        assert loaded_ground_views and all(view['owner'] == ground_owner for view in loaded_ground_views), (loaded_ground_views, ground_owner)
    after_inventory = inventory_snapshot()
    loader_inventory = window_load_before_tail['inventory'] if window_load_before_tail else after_inventory
    loader_data = bytes.fromhex(window_load_before_tail['data']) if window_load_before_tail else bytes(cpu.mem_read(data, 65536))
    assert before_inventory == loader_inventory, 'native window restoration changed inventory ownership or item properties'
    assert loader_data[0x4eb2:0x4eb6] == before_random, 'native inventory-window save/load consumed randomness'
    loader_stories = window_load_before_tail['storyRequests'] if window_load_before_tail else window_story_requests
    assert [(request['mode'], request['page']) for request in loader_stories] == [
        (1, 6) for _ in specification.get('firstOpenPaths', [])], loader_stories
    expected_paths = [view['path'] for view in views] if load_dimensions == dimensions else [[], [13]]
    restored_views = window_load_before_tail['windows'] if window_load_before_tail else after
    assert [view['path'] for view in restored_views] == expected_paths, (restored_views, expected_paths)
    if load_dimensions == dimensions:
        assert [(view['ground'], view['selected'], view['rect']) for view in before] == [
            (view['ground'], view['selected'], view['rect']) for view in restored_views], (before, restored_views)
    selections = []
    for index in specification.get('selectAfterLoad', []):
        hwnd = struct.unpack('<H', cpu.mem_read(data + 0x4b60 + index * 17, 2))[0]
        call(5, 0x0bb4, [40, 40, hwnd])
        selections.append({'index': index, 'slot': cpu.reg_read(UC_X86_REG_AX)})
    closed = []
    for index in specification.get('closeAfterLoad', []):
        count = struct.unpack('<H', cpu.mem_read(data + 0x4cbc, 2))[0]
        assert 0 <= index < count
        before_rows = bytes(cpu.mem_read(data + 0x4b60, count * 17))
        hwnd = struct.unpack_from('<H', before_rows, index * 17)[0]
        # Focus and close are original child messages; DefWindowProc performs the
        # Win16 destruction callback, and original1028:03f0 owns compaction.
        call(5, 0, [0, 0, 0, 7, hwnd])
        call(5, 0, [0, 0, 0, 0x10, hwnd])
        after_rows = bytes(cpu.mem_read(data + 0x4b60, count * 17))
        expected_rows = bytearray(before_rows)
        expected_rows[index * 17:(count - 1) * 17] = before_rows[(index + 1) * 17:count * 17]
        assert after_rows == expected_rows, 'native child close did not preserve exact row compaction/inactive tail'
        assert struct.unpack('<H', cpu.mem_read(data + 0x4cbc, 2))[0] == count - 1
        assert struct.unpack('<h', cpu.mem_read(data + 0x4914, 2))[0] == index - 1
        survivors = window_snapshot()
        surviving_selections = []
        for survivor in range(count - 1):
            child = struct.unpack_from('<H', after_rows, survivor * 17)[0]
            assert logical_windows[child]['words'][0] == survivor
            call(5, 0x0bb4, [40, 40, child])
            surviving_selections.append(cpu.reg_read(UC_X86_REG_AX))
        closed.append({'index': index, 'rowsBefore': before_rows.hex(), 'rowsAfter': after_rows.hex(),
                       'survivors': survivors, 'selections': surviving_selections})
    opened = []
    for request in specification.get('doubleClickAfterLoad', []):
        if 'retainedShopIndex' in request:
            shop = request['retainedShopIndex']
            assert type(shop) is int and shop in (*range(8), 65535)
            cpu.mem_write(data + 0x5ae, struct.pack('<H', shop))
        source_index, slot = request['sourceIndex'], request.get('slot', 0)
        source_row = bytes(cpu.mem_read(data + 0x4b60 + source_index * 17, 17))
        hwnd, owner = struct.unpack_from('<H', source_row)[0], struct.unpack_from('<H', source_row, 15)[0]
        target = struct.unpack_from('<H', heap_record(owner), 43 + slot * 5)[0]
        assert target and heap_record(target)[9] & 0x80, 'double-click target must be a native container'
        if request.get('markFirstOpen', False):
            pointer, _ = native['heap'][target]
            cpu.mem_write(data + pointer + 8, bytes([heap_record(target)[8] | 8]))
        # Focus is an actual message; the subsequent whole double-click procedure
        # owns hit testing, existing-view lookup, capacity refusal and child creation.
        call(5, 0, [0, 0, 0, 7, hwnd])
        before_open_data = bytes(cpu.mem_read(data, 65536))
        before_open_records = {handle: heap_record(handle) for handle in native['heap']}
        before_open_views = window_snapshot()
        before_notices, before_stories = len(window_message_boxes), len(window_story_requests)
        columns = source_row[10]
        assert columns > 0
        x, y = (slot % columns) * 80 + 40, (slot // columns) * 80 + 40
        call(5, 0, [x, y, 0, 0x203, hwnd])
        after_open_data = bytes(cpu.mem_read(data, 65536))
        after_open_records = {handle: heap_record(handle) for handle in native['heap']}
        after_open_views = window_snapshot()
        notices, stories = window_message_boxes[before_notices:], window_story_requests[before_stories:]
        for offset, length in ((0x3cfa, 4), (0x4eb2, 4), (0x32c, 2), (0x330, 4), (0x830, 2), (0x4eb6, 1)):
            assert before_open_data[offset:offset + length] == after_open_data[offset:offset + length], ('container open changed clock/RNG/queue/phase', hex(offset))
        expected = request['expected']
        if expected == 'merchant-refused':
            assert struct.unpack_from('<H', before_open_data, 0x5ae)[0] != 65535 and source_row[11] & 1
            assert before_open_records == after_open_records
            assert before_open_data[0x4914:0x4916] == after_open_data[0x4914:0x4916]
            assert before_open_views == after_open_views and not notices and not stories
        elif expected == 'capacity-refused':
            assert len(before_open_views) == 8 and after_open_views == before_open_views
            assert before_open_records == after_open_records and not stories
            assert notices == [[0, 0x157, 0x404, struct.unpack_from('<H', before_open_data, 0x4d88)[0]]]
            assert before_open_data[0x4914:0x4916] == after_open_data[0x4914:0x4916]
        elif expected == 'existing-activated':
            existing = next(index for index, view in enumerate(before_open_views) if view['owner'] == target)
            assert after_open_views == before_open_views and before_open_records == after_open_records
            assert not notices and not stories
            assert struct.unpack_from('<H', after_open_data, 0x4914)[0] == existing
        elif expected == 'created':
            assert len(before_open_views) < 8 and len(after_open_views) == len(before_open_views) + 1
            assert after_open_views[-1]['owner'] == target and not notices
            # Original06c5 calls0298/create then0000/layout, without087a;
            # SETWINDOWPOS flags0053 also retain the source's active selection.
            assert before_open_data[0x4914:0x4916] == after_open_data[0x4914:0x4916]
            expected_records = dict(before_open_records)
            target_record = bytearray(expected_records[target]); target_record[8] &= ~8
            expected_records[target] = bytes(target_record)
            assert expected_records == after_open_records
            assert [(story['mode'], story['page']) for story in stories] == ([(1, 6)] if before_open_records[target][8] & 8 else [])
        else:
            raise AssertionError(('unknown native double-click outcome', expected))
        opened.append({'expected': expected, 'target': target, 'countBefore': len(before_open_views),
                       'countAfter': len(after_open_views), 'activeBefore': struct.unpack_from('<H', before_open_data, 0x4914)[0],
                       'activeAfter': struct.unpack_from('<H', after_open_data, 0x4914)[0],
                       'flagsBefore': before_open_records[target][8], 'flagsAfter': after_open_records[target][8],
                       'messages': notices, 'storyRequests': stories, 'views': after_open_views})
    exit_inventory = None
    if specification.get('closeInventoryAfterLoad', False):
        assert specification.get('openInventoryAfterLoad', False)
        before_exit_data = bytes(cpu.mem_read(data, 65536))
        before_exit_inventory = inventory_snapshot()
        before_exit_records = {handle: heap_record(handle) for handle in native['heap']}
        before_exit_views = window_snapshot()
        before_exit_stories = list(window_story_requests)
        call(8, 0x04a4, [0x34])
        after_exit_data = bytes(cpu.mem_read(data, 65536))
        assert before_exit_data[0x4eb6] == 2 and after_exit_data[0x4eb6] == 1
        for offset, length in ((0x3cfa, 4), (0x4eb2, 4), (0x32c, 2), (0x330, 4), (0x830, 2)):
            assert before_exit_data[offset:offset + length] == after_exit_data[offset:offset + length], ('inventory exit changed gameplay clock/RNG/queue', hex(offset))
        assert before_exit_inventory == inventory_snapshot()
        assert before_exit_records == {handle: heap_record(handle) for handle in native['heap']}
        assert before_exit_stories == window_story_requests
        exit_views = window_snapshot()
        assert all(view['owner'] == 0 for view in exit_views if view['ground'])
        assert [(view['owner'], view['selected']) for view in before_exit_views if not view['ground'] and view['path'] is not None] == [
            (view['owner'], view['selected']) for view in exit_views if not view['ground']]
        exit_inventory = {'phaseBefore': 2, 'phaseAfter': 1, 'views': exit_views,
                          'removedOwners': [view['owner'] for view in before_exit_views if not view['ground'] and view['path'] is None],
                          'commandStateBefore': before_exit_data[0x32a:0x334].hex(),
                          'commandStateAfter': after_exit_data[0x32a:0x334].hex(), 'selections': []}
        for index, view in enumerate(exit_views):
            if view['ground']: continue
            child = struct.unpack('<H', cpu.mem_read(data + 0x4b60 + index * 17, 2))[0]
            call(5, 0x0bb4, [40, 40, child])
            exit_inventory['selections'].append({'index': index, 'slot': cpu.reg_read(UC_X86_REG_AX)})
    retained_caches = {'memory': {}, 'disk': {}, 'nextCacheHandle': global_handle_next, 'nextDiskCacheToken': next_generated_cache_token}
    for level in range(22):
        memory_handle, disk_token = struct.unpack('<2H', cpu.mem_read(data + 0x3d8c + level * 36, 4))
        if memory_handle in global_blocks:
            pointer, size, _locks = global_blocks[memory_handle]
            retained_caches['memory'][str(level)] = bytes(cpu.mem_read((global_segment << 4) + pointer, size)).hex()
        if disk_token and f'CW{disk_token:04X}.TMP' in virtual_files:
            retained_caches['disk'][str(disk_token)] = bytes(virtual_files[f'CW{disk_token:04X}.TMP']).hex()
    print(json.dumps({'specification': specification, 'windowBlock': native_block.hex(), 'before': before,
                      'loadHostBefore': load_host_before, 'loadHostAfter': load_host_after,
                      'loadViewportCalls': window_load_viewport_calls, 'fileCalls': file_calls,
                      'destroyWindowCalls': window_destroy_calls,
                      'loadBeforeQueuedTail': window_load_before_tail, 'loadAfterQueuedTail': load_after_queued_tail,
                      'afterLoadInput': after_load_input,
                      'queuedTailEntries': window_queued_tail_entries, 'rngDraws': window_random_draws,
                      'loadCursorCalls': window_cursor_calls, 'loadMessages': window_load_messages, 'loadBeeps': window_load_beeps,
                      'diskCacheRestorations': window_disk_cache_restorations,
                      'saveProvenance': 'native-character-input-menu-save' if pre_save_input and after_save_menu else 'native-learned-target-menu-save' if pre_save_target and after_save_menu else 'prepared-state-native-writer' if prepared_command else 'native-window-contract-setup',
                      'preSaveTarget': pre_save_target, 'preSaveInput': pre_save_input, 'afterSaveMenu': after_save_menu,
                      'beforeLoadCall': before_load_call,
                      'after': after, 'inventoryBefore': before_inventory, 'inventoryAfter': after_inventory,
                      'afterLoadBeforeInventory': after_load_before_inventory,
                      'groundOwnerAfterLoad': ground_owner, 'groundViewsAfterLoad': loaded_ground_views, 'selections': selections,
                      'closed': closed,
                      'opened': opened, 'messageBoxes': window_message_boxes,
                      'inventoryExit': exit_inventory,
                      'storyRequests': window_story_requests, 'incidentalRanges': incidental,
                      'save': saved.hex(), 'currentCacheAfterSave': current_cache_after_save,
                      'data': bytes(cpu.mem_read(data, 65536)).hex(),
                      'nextHandle': native['next_handle'], 'levelCaches': retained_caches,
                      'records': {str(handle): heap_record(handle).hex() for handle in native['heap']}}))
    raise SystemExit(0)

cache_copy_source = None
cache_copy_slot = 1 if cache_copy_probe else 2
cache_copy_token = 1
cache_copy_path = f'CW{cache_copy_token:04X}.TMP'
application_save_current_level = struct.unpack('<H', cpu.mem_read(data + 0x96, 2))[0]
generated_level_source = None
generated_prior_cache_source = None
generated_level_seed = 0x12345678
if generated_level_fixture:
    if generated_level6_probe:
        with gzip.open(project / 'evidence/ghidra/player-dungeon-encounter-episode-1.json.gz', 'rt') as source_file:
            encounters = json.load(source_file)
        with gzip.open(project / 'evidence/ghidra/dungeon-population-combined-episode-1.json.gz', 'rt') as source_file:
            population = json.load(source_file)
        generated_level_source = next(trace['after'] for trace in encounters['traces'] if trace['level'] == 6)
        generated_prior_cache_source = next(trace['after'] for trace in population['traces']
                                            if trace['level'] == 3 and trace['seed'] == 0x12345678)
    elif generated_level_number is not None and generated_level_number >= 10:
        with gzip.open(project / 'evidence/ghidra/dungeon-constructor-episode-1.json.gz', 'rt') as source_file:
            constructors = json.load(source_file)
        generated_level_trace = next(trace for trace in constructors['traces'] if trace['level'] == generated_level_number)
        generated_level_source = generated_level_trace['after']
        generated_level_seed = generated_level_trace['seed']
    else:
        with gzip.open(project / 'evidence/ghidra/dungeon-population-combined-episode-1.json.gz', 'rt') as source_file:
            population = json.load(source_file)
        generated_level_source = next(trace['after'] for trace in population['traces']
                                      if trace['level'] == generated_level_number and trace['seed'] == 0x12345678)
    generated_data = bytes.fromhex(generated_level_source['data'])
    cpu.mem_write(data, generated_data)
    native['heap'].clear()
    native['next_handle'] = generated_level_source['nextHandle']
    occupied_records = []
    for raw_handle, encoded_record in generated_level_source['records'].items():
        handle = int(raw_handle)
        record = bytes.fromhex(encoded_record)
        pointer = struct.unpack_from('<H', generated_data, handle)[0]
        assert 0x7000 <= pointer < 0xd000 and record, ('invalid generated-world heap record', hex(handle), hex(pointer), len(record))
        occupied_records.append((pointer, pointer + len(record), handle))
        native['heap'][handle] = (pointer, len(record))
    global_blocks.clear()
    source_global_blocks.clear()
    global_memory_calls.clear()
    global_pointer_next = 0x1000
    global_memory_source = generated_prior_cache_source or generated_level_source
    global_handle_next = global_memory_source.get('nextGlobalHandle', global_handle_next)
    for raw_handle, encoded_record in global_memory_source.get('globalRecords', {}).items():
        restore_global_block(int(raw_handle), bytes.fromhex(encoded_record))
    occupied_records.sort()
    assert all(left[1] <= right[0] for left, right in zip(occupied_records, occupied_records[1:])), occupied_records
    for _, _, handle in occupied_records:
        pointer, length = native['heap'][handle]
        record = bytes.fromhex(generated_level_source['records'][str(handle)])
        assert len(record) == length
        cpu.mem_write(data + pointer, record)
    application_save_current_level = struct.unpack('<H', cpu.mem_read(data + 0x96, 2))[0]
    expected_source_level = generated_level_number
    assert application_save_current_level == expected_source_level
if cache_probe:
    cache_source_name = 'disk-level-storage-oracle-episode-1.bin' if cache_copy_probe else 'disk-occupied-level-storage-episode-1.bin'
    cache_copy_source = (project / 'evidence/ghidra' / cache_source_name).read_bytes()
    if cache_round_trip_probe:
        source_state = json.loads((project / 'evidence/ghidra/occupied-level-storage-source-episode-1.json').read_text())
        source_data = bytes.fromhex(source_state['data'])
        assert struct.unpack_from('<H', source_data, 0x96)[0] == cache_copy_slot == 2
        assert application_save_current_level != cache_copy_slot
        assert len(cache_copy_source) == 1384
        cpu.mem_write(data + 0x3cfa, source_data[0x3cfa:0x3cfe])
    virtual_files[cache_copy_path] = bytearray(cache_copy_source)
    cpu.mem_write(data + 0x3d8e + cache_copy_slot * 36, struct.pack('<H', cache_copy_token))
if effect_list_probe:
    def install_timed_list(pointer, count, capacity, entries):
        assert len(entries) == count and count <= capacity
        raw = struct.pack('<HH', count, capacity) + b''.join(struct.pack('<5H', *entry) for entry in entries) + bytes((capacity - count) * 10)
        handle = native['next_handle']
        assert handle not in native['heap']
        native['next_handle'] = handle + 2
        address = allocate_storage(len(raw))
        cpu.mem_write(data + handle, struct.pack('<H', address))
        cpu.mem_write(data + address, raw)
        native['heap'][handle] = (address, len(raw))
        cpu.mem_write(data + pointer, struct.pack('<H', handle))
        return handle, raw

    effect_list_sources = {
        0x504: install_timed_list(0x504, 2, 4, [(5, 32, 1, 0, 0), (9, 32, 2, 0, 0)]),
        0x506: install_timed_list(0x506, 1, 1, [(30, 62, 0xffff, 0, 0)]),
    }
if merchant_tail_probe:
    merchant_title = b'Merchant probe'
    title_handle = native['next_handle']
    native['next_handle'] += 2
    title_pointer = allocate_storage(len(merchant_title) + 1)
    cpu.mem_write(data + title_handle, struct.pack('<H', title_pointer))
    cpu.mem_write(data + title_pointer, merchant_title + b'\0')
    native['heap'][title_handle] = (title_pointer, len(merchant_title) + 1)
    stock_raw = bytearray(45)
    stock_raw[9] = 0x80
    struct.pack_into('<H', stock_raw, 38, 1)
    stock_handle = native['next_handle']
    native['next_handle'] += 2
    stock_pointer = allocate_storage(len(stock_raw))
    cpu.mem_write(data + stock_handle, struct.pack('<H', stock_pointer))
    cpu.mem_write(data + stock_pointer, bytes(stock_raw))
    native['heap'][stock_handle] = (stock_pointer, len(stock_raw))
    cpu.mem_write(data + 0x522 + 10, struct.pack('<H', title_handle))
    cpu.mem_write(data + 0x522 + 12, struct.pack('<H', stock_handle))
if page15_winner_probe:
    cpu.mem_write(data + 0x4eb6, b'\x01')
    cpu.mem_write(data + 0x4eb7, b'\0')
    cpu.mem_write(data + 0x4d1a, b'\0\0')
    cpu.mem_write(data + 0x4d8e, bytes(80))
    cpu.mem_write(data + 0xf000, struct.pack('<H', 0x2cf0))
    cpu.mem_write(data + 0x48c2, b'COW.SAV\0')
    try:
        call(18, 0x1c4a, [0xf000, 0xd000, 0, 2, 0x1234])
    except AssertionError:
        if stop_reason is None:
            raise
        completed = False
    else:
        completed = stop_reason is None and page15_writer_return == 1
    page15_completion_after = {
        'mode': cpu.mem_read(data + 0x4eb6, 1)[0],
        'flags': cpu.mem_read(data + 0x4eb7, 1)[0],
        'endFlags': struct.unpack('<H', cpu.mem_read(data + 0x4d1a, 2))[0],
        'winnerText': bytes(cpu.mem_read(data + 0x4d8e, 80)).split(b'\0', 1)[0].decode('latin1'),
    }
    if completed:
        assert page15_save_boundary == {'mode': 1, 'flags': 1, 'endFlags': 2}, page15_save_boundary
        assert page15_completion_after == {'mode': 4, 'flags': 1, 'endFlags': 2, 'winnerText': 'A Total Winner'}, page15_completion_after
        assert page15_window_calls == [{'hwnd': 0x1234, 'index': 0, 'result': 15}], page15_window_calls
        assert not page15_message_boxes
        assert len(payload) == 4213 and payload[178] & 2, (len(payload), payload[178] if len(payload) > 178 else None)
    writer_return = page15_writer_return
else:
    cpu.mem_write(data + 0x4eb6, b'\x01')
    cpu.mem_write(data + 0x48c2, b'COW.SAV\0')
    try:
        call(23, 0x01fe, [0x48c2])
    except AssertionError:
        if stop_reason is None:
            raise
        completed = False
    else:
        completed = stop_reason is None
    writer_return = cpu.reg_read(UC_X86_REG_AX) if completed else None
if effect_list_probe:
    assert completed and cpu.reg_read(UC_X86_REG_AX) == 1, (completed, stop_reason, cpu.reg_read(UC_X86_REG_AX))
    assert written and all(written), 'native writer left a gap in the effect-list application-save stream'
    initial_payload = bytes(payload)
    effects_offset = struct.unpack_from('<H', initial_payload, 32)[0]
    list_payloads = []
    cursor = effects_offset
    for pointer in (0x504, 0x506):
        handle = struct.unpack_from('<H', initial_payload, cursor)[0]
        cursor += 2
        source_handle, raw = effect_list_sources[pointer]
        assert handle == source_handle, (pointer, handle, source_handle)
        count, capacity = struct.unpack_from('<HH', raw)
        serialized_length = max(1, count) * 10 + 4
        payload_record = initial_payload[cursor:cursor + serialized_length]
        assert payload_record == raw[:serialized_length], (pointer, payload_record.hex(), raw[:serialized_length].hex())
        list_payloads.append({
            'dataPointer': hex(pointer), 'sourceHandle': hex(source_handle), 'count': count,
            'capacity': capacity, 'serializedBytes': serialized_length, 'record': payload_record.hex()
        })
        cursor += serialized_length
    assert cursor == len(initial_payload), (cursor, len(initial_payload))

    stream_path = project / 'evidence/ghidra/application-save-effect-lists-episode-1.bin'
    result_path = project / 'evidence/ghidra/application-save-effect-lists-episode-1.json'
    stream_path.write_bytes(initial_payload)
    virtual_files['COW.SAV'] = bytearray(initial_payload)
    window_state_zeroed = zero_skipped_window_state()
    window_list_zeroed = zero_serialized_window_list()
    for pointer, _ in effect_list_sources.items():
        cpu.mem_write(data + pointer, b'\0\0')
    cpu.mem_write(data + 0x4eb6, b'\0')
    file_positions.clear()
    phase = 'load'
    try:
        call(23, 0x0ba6, [])
    except AssertionError:
        if load_stop_reason is None:
            raise
        effect_load_completed = False
    else:
        effect_load_completed = load_stop_reason is None
    assert effect_load_completed and cpu.reg_read(UC_X86_REG_AX) == 1, (effect_load_completed, load_stop_reason, cpu.reg_read(UC_X86_REG_AX))
    restored_lists = []
    for pointer, _ in effect_list_sources.items():
        handle = struct.unpack('<H', cpu.mem_read(data + pointer, 2))[0]
        assert handle != 0 and handle in native['heap'], (hex(pointer), hex(handle), tuple(native['heap']))
        restored = heap_record(handle)
        count, capacity = struct.unpack_from('<HH', restored)
        serialized_length = max(1, count) * 10 + 4
        expected = next(item['record'] for item in list_payloads if item['dataPointer'] == hex(pointer))
        expected_record = bytes.fromhex(expected)
        assert count == struct.unpack_from('<H', expected_record)[0] and capacity >= count, (hex(pointer), count, capacity, expected)
        assert restored[4:serialized_length] == expected_record[4:], (hex(pointer), restored[:serialized_length].hex(), expected)
        restored_lists.append({
            'dataPointer': hex(pointer), 'handle': hex(handle), 'count': count,
            'capacity': capacity, 'record': restored[:serialized_length].hex()
        })
    result = {
        'sourceSha256': hashlib.sha256((workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
        'handler': '10b0:01fe -> 10b0:0ba6',
        'status': 'native-slow-and-fast-effect-lists-saved-and-restored',
        'applicationSaveBytes': len(initial_payload), 'payloadSha256': hashlib.sha256(initial_payload).hexdigest(),
        'payloadFile': stream_path.name, 'effectsOffset': effects_offset,
        'effectLists': list_payloads, 'loadReturnValue': cpu.reg_read(UC_X86_REG_AX),
        'loadBytesRead': sum(end - start for start, end, _ in load_reads),
        'windowStateZeroedBeforeLoad': window_state_zeroed, 'windowListZeroedBeforeLoad': window_list_zeroed,
        'restoredEffectLists': restored_lists,
        'limitations': [
            'The two effect-list records use the native-validated count/capacity/five-word layout; their entries are seeded in the fixture rather than produced by a gameplay action.',
            'Native save/load runs with in-memory files and bounded local-heap/window shims; filesystem errors, Windows-created files and process restart are not covered.'
        ]
    }
    result_path.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps({key: result[key] for key in ('status', 'applicationSaveBytes', 'effectsOffset', 'effectLists', 'restoredEffectLists')}, indent=2))
    raise SystemExit(0)
if merchant_tail_probe:
    assert completed and cpu.reg_read(UC_X86_REG_AX) == 1, (completed, stop_reason, cpu.reg_read(UC_X86_REG_AX))
    assert written and all(written), 'native writer left a gap in the merchant-tail application-save stream'
    initial_payload = bytes(payload)
    shops_offset = struct.unpack_from('<H', initial_payload, 20)[0]
    shops_end = struct.unpack_from('<H', initial_payload, 24)[0]
    assert struct.unpack_from('<H', initial_payload, shops_offset + 10)[0] == title_handle
    assert struct.unpack_from('<H', initial_payload, shops_offset + 12)[0] == stock_handle
    tail_start = shops_offset + 140
    title_length = initial_payload[tail_start]
    title_start = tail_start + 1
    title_end = title_start + title_length
    assert initial_payload[title_start:title_end] == merchant_title
    stock_start = title_end
    stock_end = stock_start + len(stock_raw)
    assert stock_end == shops_end and initial_payload[stock_start:stock_end] == stock_raw, (stock_start, stock_end, shops_end)
    before_stock = inventory_snapshot(stock_handle)
    virtual_files['COW.SAV'] = bytearray(initial_payload)
    window_state_zeroed = zero_skipped_window_state()
    window_list_zeroed = zero_serialized_window_list()
    cpu.mem_write(data + 0x522 + 10, b'\0\0')
    cpu.mem_write(data + 0x522 + 12, b'\0\0')
    cpu.mem_write(data + 0x4eb6, b'\0')
    file_positions.clear()
    phase = 'load'
    write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE, inventory_memory_write)
    try:
        try:
            call(23, 0x0ba6, [])
        except AssertionError:
            if load_stop_reason is None:
                raise
            merchant_load_completed = False
        else:
            merchant_load_completed = load_stop_reason is None
    finally:
        cpu.hook_del(write_hook)
    assert merchant_load_completed and cpu.reg_read(UC_X86_REG_AX) == 1, (merchant_load_completed, load_stop_reason, cpu.reg_read(UC_X86_REG_AX))
    restored_title_handle = struct.unpack('<H', cpu.mem_read(data + 0x522 + 10, 2))[0]
    restored_stock_handle = struct.unpack('<H', cpu.mem_read(data + 0x522 + 12, 2))[0]
    assert restored_title_handle and heap_record(restored_title_handle) == merchant_title + b'\0'
    after_stock = inventory_snapshot(restored_stock_handle)
    assert after_stock == before_stock, (before_stock, after_stock)
    stream_path = project / 'evidence/ghidra/application-save-merchant-tail-episode-1.bin'
    result_path = project / 'evidence/ghidra/application-save-merchant-tail-episode-1.json'
    stream_path.write_bytes(initial_payload)
    result = {
        'sourceSha256': hashlib.sha256((workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
        'handler': '10b0:01fe -> 10b0:0ba6',
        'status': 'native-merchant-title-and-stock-saved-and-restored',
        'applicationSaveBytes': len(initial_payload), 'payloadSha256': hashlib.sha256(initial_payload).hexdigest(),
        'payloadFile': stream_path.name, 'merchantIndex': 0, 'title': merchant_title.decode('ascii'),
        'titleLengthByte': title_length, 'titleStreamRange': [title_start, title_end],
        'stockStreamRange': [stock_start, stock_end], 'stockBytes': len(stock_raw),
        'restoredTitle': heap_record(restored_title_handle).split(b'\0', 1)[0].decode('ascii'),
        'restoredTitleHandle': hex(restored_title_handle), 'restoredStockHandle': hex(restored_stock_handle),
        'stockInventoryRestored': after_stock == before_stock,
        'loadReturnValue': cpu.reg_read(UC_X86_REG_AX), 'loadBytesRead': sum(end - start for start, end, _ in load_reads),
        'windowStateZeroedBeforeLoad': window_state_zeroed, 'windowListZeroedBeforeLoad': window_list_zeroed,
        'limitations': ['The fixture uses one synthetic merchant title and an empty native-format stock container.',
                        'Native save/load runs with bounded Win16 memory, file and window shims; host filesystem behavior is not covered.']
    }
    result_path.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))
    raise SystemExit(0)
if generated_level_fixture:
    assert completed and cpu.reg_read(UC_X86_REG_AX) == 1, (completed, stop_reason, cpu.reg_read(UC_X86_REG_AX))
    assert written and all(written), 'native writer left a gap in the generated-level application-save stream'
    initial_payload = bytes(payload)
    saved_world = generated_world_snapshot()
    expected_world = {
        3: (3, 19), 4: (4, 23), 5: (4, 20), 6: (8, 29), 10: (12, 27), 11: (5, 23),
        12: (5, 23), 13: (7, 22), 14: (3, 16), 15: (9, 28), 16: (3, 16), 17: (8, 25),
        18: (5, 20), 19: (7, 25), 20: (8, 26)
    }[generated_level_number]
    assert (saved_world['actorCount'], len(saved_world['objects'])) == expected_world, (saved_world['actorCount'], len(saved_world['objects']))
    expected_size = {3: 48, 4: 56, 5: 64, 6: 64, **{level: 64 for level in range(10, 21)}}[generated_level_number]
    dimensions = [struct.unpack('<H', cpu.mem_read(data + 0x482, 2))[0], struct.unpack('<H', cpu.mem_read(data + 0x480, 2))[0]]
    assert dimensions == [expected_size, expected_size], (generated_level_number, dimensions)
    virtual_files['COW.SAV'] = bytearray(initial_payload)
    window_state_zeroed = zero_skipped_window_state()
    window_list_zeroed = zero_serialized_window_list()
    file_positions.clear()
    player = saved_world['playerState']
    first_index = next(iter(saved_world['objects']))
    object_handle = struct.unpack('<H', cpu.mem_read(data + 0x4960 + first_index * 2, 2))[0]
    object_pointer, _ = native['heap'][object_handle]
    saved_object_flag = cpu.mem_read(data + object_pointer + 4, 1)[0]
    actor_object_handle = next(struct.unpack('<H', cpu.mem_read(data + 0x4960 + index * 2, 2))[0]
                               for index in range(1, 256)
                               if struct.unpack('<H', cpu.mem_read(data + 0x4960 + index * 2, 2))[0]
                               and struct.unpack_from('<H', heap_record(struct.unpack('<H', cpu.mem_read(data + 0x4960 + index * 2, 2))[0]))[0])
    actor_handle = struct.unpack_from('<H', heap_record(actor_object_handle))[0]
    actor_record = heap_record(actor_handle)
    actor_pointer, _ = native['heap'][actor_handle]
    saved_actor_health = actor_record[2:4]
    saved_map = bytes(cpu.mem_read(data + 0xce2, 0x3000))
    map_offset = (24 * 64 + 24) * 3
    saved_map_byte = saved_map[map_offset]
    cpu.mem_write(data + 0x4cfc, struct.pack('<H', player['health'] ^ 1))
    cpu.mem_write(data + 0x4cfe, struct.pack('<H', player['maximumHealth'] ^ 1))
    cpu.mem_write(data + 0x4d00, struct.pack('<h', player['mana'] ^ 1))
    cpu.mem_write(data + 0x4d1c, b'\x01\x01')
    cpu.mem_write(data + 0xce2 + map_offset, bytes((saved_map_byte ^ 0xff,)))
    cpu.mem_write(data + object_pointer + 4, bytes((saved_object_flag ^ 1,)))
    cpu.mem_write(data + actor_pointer + 2, bytes((saved_actor_health[0] ^ 1, saved_actor_health[1])))
    cpu.mem_write(data + 0x4eb6, b'\0')
    phase = 'load'
    try:
        call(23, 0x0ba6, [])
    except AssertionError:
        if load_stop_reason is None:
            raise
    else:
        load_completed = load_stop_reason is None
    assert load_completed and cpu.reg_read(UC_X86_REG_AX) == 1, (load_completed, load_stop_reason, cpu.reg_read(UC_X86_REG_AX))
    restored_world = generated_world_snapshot()
    assert restored_world == saved_world, ('generated application save/load changed world state',
                                            saved_world['actorCount'], restored_world['actorCount'],
                                            len(saved_world['objects']), len(restored_world['objects']))
    load_mask = bytearray(len(initial_payload))
    for start, end, _ in load_reads:
        load_mask[start:end] = bytes((1,)) * (end - start)
    skipped = []
    cursor = 0
    while cursor < len(load_mask):
        if load_mask[cursor]:
            cursor += 1
            continue
        start = cursor
        while cursor < len(load_mask) and not load_mask[cursor]:
            cursor += 1
        skipped.append([start, cursor])
    assert len(skipped) == 1 and skipped[0][1] - skipped[0][0] == 256, skipped
    fixture_stem = {
        3: 'application-save-generated-level', 4: 'application-save-generated-level4',
        5: 'application-save-generated-level5', 6: 'application-save-generated-level6',
        **{level: f'application-save-generated-level{level}' for level in range(10, 21)}
    }[generated_level_number] + '-episode-1'
    stream_path = project / 'evidence/ghidra' / f'{fixture_stem}.bin'
    stream_path.write_bytes(payload)
    result = {
        'sourceSha256': hashlib.sha256((workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
        'handler': '10b0:01fe',
        'status': 'native-writer-saved-generated-level-and-existing-memory-caches',
        'level': application_save_current_level,
        'seed': generated_level_seed,
        'sourceWorldRecords': len(generated_level_source['records']),
        'sourceWorldRecordBytes': sum(len(bytes.fromhex(raw)) for raw in generated_level_source['records'].values()),
        'mapDimensions': dimensions,
        'applicationSaveBytes': len(payload),
        'payloadSha256': hashlib.sha256(payload).hexdigest(),
        'payloadFile': stream_path.name,
        'applicationLoadReturnValue': cpu.reg_read(UC_X86_REG_AX),
        'loadBytesRead': sum(end - start for start, end, _ in load_reads),
        'loadSkippedRanges': skipped,
        'windowStateZeroedBeforeLoad': window_state_zeroed,
        'windowListZeroedBeforeLoad': window_list_zeroed,
        'restoration': {
            'state': 'all captured active player, map, object, floor-inventory and creature records restored after mutation',
            'mapBytesCompared': 0x3000,
            'mapObjectsCompared': len(saved_world['objects']),
            'creaturesCompared': saved_world['actorCount'],
            'playerInventoryGraphCompared': True,
            'floorInventoryGraphsCompared': True,
            'nativeHandleFieldsNormalized': ['map-object actor/content handles', 'creature inventory/self handles'],
        },
        'writeCalls': [item for item in file_calls if item[0] == 'write'],
        'writeSourceRanges': write_source_ranges,
        'retainedMemoryCacheLevelsAfterLoad': [level for level in range(22)
                                               if struct.unpack('<H', cpu.mem_read(data + 0x3d8c + level * 36, 2))[0]],
        'globalMemory': global_memory_summary(),
        'limitations': [
            ('The active map and eight creatures are from the native level6 fixed-room encounter trace after its species7 melee turn; this is not a player-entered level6 transition.'
             if generated_level6_probe else f'The source state is the original generated level{generated_level_number} constructor/population fixture; the player has not walked into the dungeon.'),
            *(['The level0 and level1 Global* cache payloads are taken from the native level3 application-save fixture because the source encounter fixture preserves their handles and descriptors but not their backing bytes.'] if generated_level6_probe else []),
            'The save/load handlers execute natively with in-memory file/path and bounded heap/window shims; disk errors, Windows-created files and process restart are not covered.',
            'This fixture does not exercise a player-entered generated level, pending scheduler effects or a disk-mode level cache.'
        ]
    }
    (project / 'evidence/ghidra' / f'{fixture_stem}.json').write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))
    raise SystemExit(0)
if cache_copy_probe:
    assert completed and cpu.reg_read(UC_X86_REG_AX) == 1, (completed, stop_reason, cpu.reg_read(UC_X86_REG_AX))
    copied_source = b''.join(cache_file_reads)
    assert copied_source == cache_copy_source, (len(copied_source), len(cache_copy_source))
    cache_copy_offset = bytes(payload).find(cache_copy_source)
    assert cache_copy_offset >= 0 and bytes(payload).count(cache_copy_source) == 1, cache_copy_offset
    assert cache_temp_names == [(cache_copy_token, 'cw', cache_copy_path, segments[31]['address'] >> 4)], cache_temp_names
    assert cache_file_opens == [(0, cache_copy_path)], cache_file_opens
    assert len(cache_file_reads) > 0 and sum(map(len, cache_file_reads)) == len(cache_copy_source)
    cache_read_ranges = [list(call[3:6]) for call in file_calls
                         if call[0] == 'read' and call[2] == cache_copy_path]
    assert len(cache_read_ranges) == len(cache_file_reads)
    cache_copy_result = {
        'sourceSha256': hashlib.sha256((workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
        'handler': '10b0:01fe via 10b0:2b68',
        'status': 'native-cache-file-copied-into-application-save',
        'returnValue': cpu.reg_read(UC_X86_REG_AX),
        'levelCacheSlot': 1,
        'cacheFileBytes': len(cache_copy_source),
        'cacheFileSha256': hashlib.sha256(cache_copy_source).hexdigest(),
        'cacheFileReadCalls': len(cache_file_reads),
        'cacheReadRanges': cache_read_ranges,
        'applicationSaveBytes': len(payload),
        'copiedCacheStreamOffset': cache_copy_offset,
        'tempNameCalls': cache_temp_names,
        'openCalls': cache_file_opens,
        'nativeReadBytes': len(copied_source),
        'globalMemory': global_memory_summary(),
        'limitations': [
            'GetTempFileName and OpenFile use deterministic in-memory shims; the generated Windows path is not verified.',
            'This proves the native writer copies the supplied valid cache payload through 10b0:2b68; it does not validate that payload as the correct cache for level1 or exercise application-load reconstruction.'
        ]
    }
    (project / 'evidence/ghidra/application-save-cache-copy-episode-1.json').write_text(json.dumps(cache_copy_result, indent=2) + '\n')
    print(json.dumps(cache_copy_result, indent=2))
    raise SystemExit(0)
if cache_round_trip_probe:
    assert completed and cpu.reg_read(UC_X86_REG_AX) == 1, (completed, stop_reason, cpu.reg_read(UC_X86_REG_AX))
    assert written and all(written), 'native writer left a gap in the cached application-save stream'
    initial_payload = bytes(payload)
    cache_stream_offset = initial_payload.find(cache_copy_source)
    assert cache_stream_offset >= 0 and initial_payload.count(cache_copy_source) == 1, cache_stream_offset
    assert b''.join(cache_file_reads) == cache_copy_source

    virtual_files['COW.SAV'] = bytearray(initial_payload)
    window_state_zeroed = zero_skipped_window_state()
    window_list_zeroed = zero_serialized_window_list()
    file_positions.clear()
    cpu.mem_write(data + 0x4eb6, b'\0')
    cpu.mem_write(data + 0x4c6e, b'\x01')
    phase = 'load'
    try:
        call(23, 0x0ba6, [])
    except AssertionError:
        if load_stop_reason is None:
            raise
    else:
        load_completed = load_stop_reason is None
    assert load_completed and cpu.reg_read(UC_X86_REG_AX) == 1, (load_completed, load_stop_reason, cpu.reg_read(UC_X86_REG_AX))
    application_load_return = cpu.reg_read(UC_X86_REG_AX)
    restored_token = struct.unpack('<H', cpu.mem_read(data + 0x3d8e + cache_copy_slot * 36, 2))[0]
    restored_path = f'CW{restored_token:04X}.TMP'
    assert restored_token and restored_path in virtual_files, (restored_token, tuple(virtual_files))
    assert bytes(virtual_files[restored_path]) == cache_copy_source
    cache_write_ranges = [(start, end) for path, start, end in cache_file_writes if path == restored_path]
    write_cursor = 0
    for start, end in cache_write_ranges:
        assert start == write_cursor and end >= start, (write_cursor, start, end)
        write_cursor = end
    assert write_cursor == len(cache_copy_source), (write_cursor, len(cache_copy_source))

    application_clock = struct.unpack('<I', cpu.mem_read(data + 0x3cfa, 4))[0]
    cpu.mem_write(data + 0x96, struct.pack('<H', cache_copy_slot))
    call(23, 0x2776, [])
    loaded_clock = cpu.reg_read(UC_X86_REG_AX) | (cpu.reg_read(UC_X86_REG_DX) << 16)
    assert loaded_clock == struct.unpack_from('<I', source_data, 0x3cfa)[0] == 12345678, loaded_clock
    cache_rehydrate_reads = [(item[3], item[4]) for item in file_calls
                             if item[0] == 'read' and item[2] == restored_path]
    read_cursor = 0
    for start, end in cache_rehydrate_reads:
        assert start == read_cursor and end >= start, (read_cursor, start, end)
        read_cursor = end
    assert read_cursor == len(cache_copy_source), (read_cursor, len(cache_copy_source))
    assert bytes(cpu.mem_read(data + 0xce2, 0x3000)) == source_data[0xce2:0x3ce2]

    def restored_record(handle):
        pointer, length = native['heap'][handle] if handle in native['heap'] else (handle, local_blocks[handle])
        return bytes(cpu.mem_read(data + pointer, length))

    before_objects = {}
    after_objects = {}
    creature_clock_changes = []
    for index in range(1, 256):
        old_handle = struct.unpack_from('<H', source_data, 0x4960 + index * 2)[0]
        new_handle = struct.unpack('<H', cpu.mem_read(data + 0x4960 + index * 2, 2))[0]
        if not old_handle:
            assert new_handle == 0, (index, new_handle)
            continue
        old_object = bytes.fromhex(source_state['records'][str(old_handle)])
        new_object = restored_record(new_handle)
        assert old_object[4:] == new_object[4:], (index, old_object.hex(), new_object.hex())
        old_actor = struct.unpack_from('<H', old_object)[0]
        new_actor = struct.unpack_from('<H', new_object)[0]
        assert bool(old_actor) == bool(new_actor), index
        if old_actor:
            old_entity = bytearray.fromhex(source_state['records'][str(old_actor)])
            new_entity = restored_record(new_actor)
            creature_clock_changes.append((struct.unpack_from('<I', old_entity, 14)[0], struct.unpack_from('<I', new_entity, 14)[0]))
            old_entity[8:10] = new_entity[8:10]
            old_entity[14:18] = new_entity[14:18]
            old_entity[28:30] = new_entity[28:30]
            assert bytes(old_entity) == new_entity, (index, bytes(old_entity).hex(), new_entity.hex())
        before_objects[index] = old_object
        after_objects[index] = new_object
    assert len(before_objects) == len(after_objects) == 6
    assert len(creature_clock_changes) == 4 and all(after == loaded_clock and before > after for before, after in creature_clock_changes), creature_clock_changes
    target_index = json.loads((project / 'evidence/ghidra/disk-occupied-level-storage-episode-1.json').read_text())['targetIndex']
    target_actor = struct.unpack_from('<H', after_objects[target_index])[0]
    expected_local = bytearray.fromhex(source_state['localState'])
    expected_local[4:6] = struct.pack('<H', target_actor)
    actual_local = bytes(cpu.mem_read(data + 0x4de0, 10))
    assert actual_local == bytes(expected_local), (actual_local.hex(), bytes(expected_local).hex())
    queue_handle = struct.unpack('<H', cpu.mem_read(data + 0x4154, 2))[0]
    actual_queue = restored_record(queue_handle)
    expected_queue = bytearray.fromhex(source_state['queue']['hex'])
    expected_queue[8:10] = struct.pack('<H', target_actor)
    assert actual_queue == bytes(expected_queue), (actual_queue.hex(), bytes(expected_queue).hex())
    actor_list_handle = struct.unpack('<H', cpu.mem_read(data + 0x4eba, 2))[0]
    actor_list = restored_record(actor_list_handle)
    assert struct.unpack_from('<H', actor_list)[0] == 4
    assert set(struct.unpack_from('<4H', actor_list, 4)) == {
        struct.unpack_from('<H', obj)[0] for obj in after_objects.values() if struct.unpack_from('<H', obj)[0]
    }
    assert cache_temp_names[0] == (1, 'cw', cache_copy_path, segments[31]['address'] >> 4), cache_temp_names
    assert (restored_token, 'cw', restored_path, 0) in cache_temp_names, cache_temp_names
    assert any(unique == 0 and path == restored_path for unique, _, path, _ in cache_temp_names), cache_temp_names
    assert cache_file_opens[0] == (0, cache_copy_path) and cache_file_opens[-1] == (0, restored_path), cache_file_opens
    assert any(style == 0x1002 and path == restored_path for style, path in cache_file_opens), cache_file_opens
    result = {
        'sourceSha256': hashlib.sha256((workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
        'handler': '10b0:01fe -> 10b0:0ba6 -> 10b0:2776',
        'status': 'native-application-save-cache-round-trip-restored',
        'levelCacheSlot': cache_copy_slot,
        'applicationSaveCurrentLevel': application_save_current_level,
        'originLevelIndex': struct.unpack_from('<H', source_data, 0x96)[0],
        'levelStorageMode': cpu.mem_read(data + 0x4c6e, 1)[0],
        'cacheBytes': len(cache_copy_source),
        'cacheSha256': hashlib.sha256(cache_copy_source).hexdigest(),
        'applicationSaveBytes': len(initial_payload),
        'cacheStreamOffset': cache_stream_offset,
        'applicationLoadReturnValue': application_load_return,
        'windowStateZeroedBeforeLoad': window_state_zeroed,
        'windowListZeroedBeforeLoad': window_list_zeroed,
        'restoredTempToken': restored_token,
        'tempNameCalls': cache_temp_names,
        'openCalls': cache_file_opens,
        'cacheWriteRanges': [list(item) for item in cache_write_ranges],
        'cacheRehydrateReadRanges': [list(item) for item in cache_rehydrate_reads],
        'cacheReadBytes': sum(map(len, cache_file_reads)),
        'globalMemory': global_memory_summary(),
        'rehydratedCache': {
            'returnClock': loaded_clock,
            'applicationClock': application_clock,
            'creatureClockChanges': creature_clock_changes,
            'mapBytesCompared': 0x3000,
            'objectRecordsCompared': len(after_objects),
            'creatureRecordsCompared': sum(bool(struct.unpack_from('<H', raw)[0]) for raw in after_objects.values()),
            'localEffectState': actual_local.hex(),
            'queuedEffectRecord': actual_queue.hex(),
            'actorListCount': 4,
        },
        'limitations': [
            'The application-save fixture starts from the opening state and stores the native level2 cache payload in non-current slot2, whose source fixture records current level index2.',
            'GetTempFileName, OpenFile, file streams, and the later transition to level2 use deterministic in-memory shims; host filesystem failures and process restart are not covered.',
            'This proves native application cache copying and rehydration for this occupied level2 fixture; it does not prove full-world save restoration or Windows-created save compatibility.'
        ]
    }
    (project / 'evidence/ghidra/application-save-cache-roundtrip-episode-1.bin').write_bytes(initial_payload)
    (project / 'evidence/ghidra/application-save-cache-roundtrip-episode-1.json').write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))
    raise SystemExit(0)
load_completed = False
load_return = None
round_trip_save = None
load_restore_probe = None
data_restore_probe = None
inventory_restore_probe = None
map_restore_probe = None
map_object_restore_probe = None
if completed:
    assert any(item[0] == 'write' and item[1] == 1 for item in file_calls)
    assert writer_return == 1, hex(writer_return)
    assert written and all(written), 'native writer left a gap in the saved stream'
    assert len(payload) == 4213, len(payload)
    initial_payload = bytes(payload)
    stream_path.write_bytes(payload)
    if page15_winner_probe:
        assert initial_payload[178] & 2, initial_payload[178]
        source = (workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()
        result = {
            'sourceSha256': hashlib.sha256(source).hexdigest(),
            'handler': '1088:1c4a -> 10b0:0000 -> 10b0:01fe',
            'status': 'native-page15-save-writer-returned-success',
            'page15SaveBoundary': page15_save_boundary,
            'page15CompletionAfter': page15_completion_after,
            'page15WindowCalls': page15_window_calls,
            'page15ConfirmationCalls': page15_message_boxes,
            'writerReturnValue': writer_return,
            'bytesWritten': len(initial_payload),
            'payloadFile': stream_path.name,
            'payloadSha256': hashlib.sha256(initial_payload).hexdigest(),
            'writeCalls': [item for item in file_calls if item[0] == 'write'],
            'writeSourceRanges': write_source_ranges,
            'fileCalls': file_calls,
            'importCalls': sorted(set(api_calls)),
            'limitations': [
                'Starts from the recovered opening-world state in phase1 and calls the original page15 window procedure with GETWINDOWWORD returning15; it is not a naturally walked victory.',
                'GETSAVEFILENAME and file/path operations use bounded success/in-memory shims; original Windows dialog selection, filesystem failures and disk persistence are not covered.',
                'This fixture captures the native C1 Save As stream only; native Episode Two import is a separate replay.'
            ]
        }
        result_path.write_text(json.dumps(result, indent=2) + '\n')
        print(json.dumps(result, indent=2))
        raise SystemExit(0)
    virtual_files['COW.SAV'] = bytearray(payload)
    window_state_zeroed = zero_skipped_window_state()
    window_list_zeroed = zero_serialized_window_list()
    file_positions.clear()
    saved_player = {
        'health': struct.unpack('<H', cpu.mem_read(data + 0x4cfc, 2))[0],
        'maximumHealth': struct.unpack('<H', cpu.mem_read(data + 0x4cfe, 2))[0],
        'mana': struct.unpack('<h', cpu.mem_read(data + 0x4d00, 2))[0],
        'maximumMana': struct.unpack('<h', cpu.mem_read(data + 0x4d02, 2))[0],
        'position': list(cpu.mem_read(data + 0x4d1c, 2)),
    }
    saved_data = bytes(cpu.mem_read(data, 0x10000))
    map_height, map_width = struct.unpack('<HH', cpu.mem_read(data + 0x480, 4))
    assert 0 < map_height <= 32 and 0 < map_width <= 64, (map_height, map_width)
    map_length = map_height * 64 * 3
    saved_map = bytes(cpu.mem_read(data + 0xce2, map_length))
    map_cell_offset = ((map_height // 2) * 64 + map_width // 2) * 3
    mutated_map_byte = saved_map[map_cell_offset] ^ 0xff
    inventory_before_load = inventory_snapshot()
    map_objects_before_load = map_object_snapshot()
    assert len(map_objects_before_load) == 13, len(map_objects_before_load)
    mutated_object_index = min(map_objects_before_load)
    object_handle = struct.unpack('<H', cpu.mem_read(data + 0x4960 + mutated_object_index * 2, 2))[0]
    object_pointer, _ = native['heap'][object_handle] if object_handle in native['heap'] else (object_handle, local_blocks[object_handle])
    saved_flags4 = cpu.mem_read(data + object_pointer + 4, 1)[0]
    mutated_flags4 = saved_flags4 ^ 1
    cpu.mem_write(data + 0x4cfc, struct.pack('<H', 1))
    cpu.mem_write(data + 0x4cfe, struct.pack('<H', 2))
    cpu.mem_write(data + 0x4d00, struct.pack('<h', 0))
    cpu.mem_write(data + 0x4d02, struct.pack('<h', 1))
    cpu.mem_write(data + 0x4d1c, b'\x01\x01')
    mutated_player = {
        'health': struct.unpack('<H', cpu.mem_read(data + 0x4cfc, 2))[0],
        'maximumHealth': struct.unpack('<H', cpu.mem_read(data + 0x4cfe, 2))[0],
        'mana': struct.unpack('<h', cpu.mem_read(data + 0x4d00, 2))[0],
        'maximumMana': struct.unpack('<h', cpu.mem_read(data + 0x4d02, 2))[0],
        'position': list(cpu.mem_read(data + 0x4d1c, 2)),
    }
    assert mutated_player == {'health': 1, 'maximumHealth': 2, 'mana': 0, 'maximumMana': 1, 'position': [1, 1]}
    cpu.mem_write(data + 0xce2 + map_cell_offset, bytes((mutated_map_byte,)))
    assert cpu.mem_read(data + 0xce2 + map_cell_offset, 1)[0] == mutated_map_byte
    cpu.mem_write(data + object_pointer + 4, bytes((mutated_flags4,)))
    assert cpu.mem_read(data + object_pointer + 4, 1)[0] == mutated_flags4
    cpu.mem_write(data + 0x4eb6, b'\0')
    phase = 'load'
    write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE, inventory_memory_write)
    try:
        try:
            call(23, 0x0ba6, [])
        except AssertionError:
            if load_stop_reason is None:
                raise
        else:
            load_completed = load_stop_reason is None
    finally:
        cpu.hook_del(write_hook)
    if load_completed:
        load_return = cpu.reg_read(UC_X86_REG_AX)
        assert load_return == 1, hex(load_return)
        restored_player = {
            'health': struct.unpack('<H', cpu.mem_read(data + 0x4cfc, 2))[0],
            'maximumHealth': struct.unpack('<H', cpu.mem_read(data + 0x4cfe, 2))[0],
            'mana': struct.unpack('<h', cpu.mem_read(data + 0x4d00, 2))[0],
            'maximumMana': struct.unpack('<h', cpu.mem_read(data + 0x4d02, 2))[0],
            'position': list(cpu.mem_read(data + 0x4d1c, 2)),
        }
        assert restored_player == saved_player, (saved_player, mutated_player, restored_player)
        load_restore_probe = {'saved': saved_player, 'mutatedBeforeLoad': mutated_player, 'restored': restored_player}
        loaded_data = bytes(cpu.mem_read(data, 0x7000))
        data_differences = [(offset, saved_data[offset], loaded_data[offset]) for offset in range(0x7000)
                            if saved_data[offset] != loaded_data[offset]]
        data_difference_ranges = []
        for offset, _, _ in data_differences:
            if not data_difference_ranges or offset > data_difference_ranges[-1][1]:
                data_difference_ranges.append([offset, offset + 1])
            else:
                data_difference_ranges[-1][1] = offset + 1
        file_handle_table_end = struct.unpack_from('<H', loaded_data, 0x0900)[0]
        assert file_handle_table_end == 0x0ac8, hex(file_handle_table_end)
        runtime_fields = [
            [0x08fe, 0x0900, 'Win16 file-handle lock count incremented by 1010:0724'],
            [0x0a50, 0x0a58, 'Win16 file-handle table entry 4, allocated by 1010:1b0a and populated by 1010:0724'],
            [0x0af2, 0x0af4, 'Win16 file-handle side entry 4, populated by 1010:0724'],
            [0x4962, 0x497c, 'map-object handles; object contents are compared by map slot'],
            [0x4cbe, 0x4cc0, 'metafile handle written by 1008:350c'],
            [0x4d1e, 0x4d20, 'viewport history copied from player coordinates by 1040:0444'],
            [0x4d24, 0x4d26, 'icon handle returned by LOADICON in 10b0:0ba6'],
            [0x4d88, 0x4d8a, 'synthetic window handle supplied at 1008:0d4c'],
            [0x4dea, 0x4dec, 'player inventory root handle; inventory graph is compared separately'],
            [0x602a, 0x6056, 'Win16 GlobalAlloc handle-to-pointer entries'],
            [0x4dec, 0x4dee, 'metafile resource handle managed by 1008:350c'],
        ]
        unexplained_data_differences = [entry for entry in data_differences
                                        if not any(start <= entry[0] < end for start, end, _ in runtime_fields)]
        expected_unexplained_offsets = []
        assert [offset for offset, _, _ in unexplained_data_differences] == expected_unexplained_offsets, unexplained_data_differences
        data_restore_probe = {
            'bytesCompared': len(loaded_data), 'excludes': 'simulated heap and stack at offsets 0x7000 and above',
            'differingByteCount': len(data_differences),
            'differenceRanges': data_difference_ranges,
            'firstDifferences': [[offset, before, after] for offset, before, after in data_differences[:128]],
            'knownRuntimeFields': runtime_fields,
            'win16FileHandleTable': {
                'entryTableStart': 0x0a30, 'entryEndPointerAddress': 0x0900,
                'entryEndPointer': file_handle_table_end, 'entryStride': 8,
                'changedEntryIndex': 4, 'changedEntryAddress': 0x0a50,
                'sideTableStart': 0x0ad0, 'changedSideEntryAddress': 0x0af0,
                'nativeEvidence': [
                    '1010:1b0a scans the eight-byte entries from DS:0a30 through DS:[0900] and initializes a free entry.',
                    '1010:0724 maps an entry at SI to DI=SI-0a30+0ad0, then writes the file state through SI and DI.'
                ],
                'differingBytes': [
                    [offset, before, after] for offset, before, after in data_differences
                    if 0x0a50 <= offset < 0x0a58 or 0x0af2 <= offset < 0x0af4
                ]
            },
            'knownRuntimeDifferenceCount': len(data_differences) - len(unexplained_data_differences),
            'unexplainedDifferences': [[offset, before, after] for offset, before, after in unexplained_data_differences],
        }
        restored_map = bytes(cpu.mem_read(data + 0xce2, map_length))
        assert restored_map == saved_map, (map_height, map_width, map_cell_offset)
        map_restore_probe = {
            'height': map_height, 'width': map_width, 'bytesCompared': map_length,
            'cellOffset': map_cell_offset, 'savedByte': saved_map[map_cell_offset],
            'mutatedByte': mutated_map_byte, 'restoredByte': restored_map[map_cell_offset]
        }
        map_objects_after_load = map_object_snapshot()
        assert map_objects_after_load == map_objects_before_load, (map_objects_before_load, map_objects_after_load)
        restored_object_handle = struct.unpack('<H', cpu.mem_read(data + 0x4960 + mutated_object_index * 2, 2))[0]
        restored_object_pointer, _ = native['heap'][restored_object_handle] if restored_object_handle in native['heap'] else (restored_object_handle, local_blocks[restored_object_handle])
        restored_flags4 = cpu.mem_read(data + restored_object_pointer + 4, 1)[0]
        assert saved_flags4 != mutated_flags4 and restored_flags4 == saved_flags4, (saved_flags4, mutated_flags4, restored_flags4)
        map_object_restore_probe = {
            'recordCount': len(map_objects_before_load), 'sameByMapSlot': True,
            'mutatedIndex': mutated_object_index, 'recordLength': 8,
            'savedFlags4': saved_flags4, 'mutatedFlags4': mutated_flags4, 'restoredFlags4': restored_flags4,
            'normalizations': ['heap handles compared by map slot', 'free-list slot0 excluded', 'the first four bytes are zero in these opening-world records'],
            'before': map_objects_before_load, 'after': map_objects_after_load
        }
        inventory_after_load = inventory_snapshot()
        assert [(item['savedCapacity'], item['slotCount'], item['loadedCapacity'])
                for item in container_capacity_normalizations] == [(15, 15, 15), (1, 0, 0), (4, 4, 4)]
        assert inventory_after_load == inventory_before_load, (inventory_before_load, inventory_after_load)

        def inventory_node_count(item):
            return 1 + sum(inventory_node_count(child) for _, child in item['contents'])

        assert inventory_node_count(inventory_before_load) == 8
        inventory_restore_probe = {
            'recordCount': 8,
            'sameAfterNativeNormalization': True,
            'normalizations': [
                'item byte10 is re-encoded from its low nibble at 10b0:1a82:1ae0-1ae8',
                'container word10 is replaced by its parent handle at 10b0:191c:19b5',
                'container word38 is replaced by word36 at 10b0:191c:1950',
                'name and child handles are compared by text and container slot'
            ],
            'before': inventory_before_load,
            'after': inventory_after_load
        }
        assert load_reads and max(end for _, end, _ in load_reads) == len(payload), load_reads
        assert any(item[0] == 'window-handle-shim' for item in file_calls)
        payload.clear()
        written.clear()
        position = 0
        stream = None
        file_positions.clear()
        writer_pass = 2
        phase = 'save'
        try:
            call(23, 0x01fe, [0x48c2])
        except AssertionError:
            if resave_stop_reason is None:
                raise
        if resave_stop_reason is not None:
            round_trip_save = {
                'status': 'refused',
                'refusal': resave_stop_reason,
                'partialBytesWritten': sum(end - start for tag, pass_number, start, end, _ in file_calls if tag == 'write' and pass_number == 2),
            }
            payload[:] = initial_payload
            written[:] = bytes((1,)) * len(payload)
        else:
            resave_return = cpu.reg_read(UC_X86_REG_AX)
            assert resave_return == 1, hex(resave_return)
            assert written and all(written), 'native post-load save left a gap'
            resaved_payload = bytes(payload)
            assert len(resaved_payload) == len(initial_payload), (len(resaved_payload), len(initial_payload))
            differences = [(index, initial_payload[index], resaved_payload[index]) for index in range(len(initial_payload)) if initial_payload[index] != resaved_payload[index]]
            assert len(differences) == 64, len(differences)
            def write_source(pass_number, offset):
                for candidate_pass, start, end, source in reversed(write_source_ranges):
                    if candidate_pass == pass_number and start <= offset < end:
                        return source + offset - start
                raise AssertionError(('unmapped save byte', pass_number, offset))

            difference_sources = [
                [offset, first, second, write_source(1, offset), write_source(2, offset)]
                for offset, first, second in differences
            ]
            difference_ranges = []
            for index, _, _ in differences:
                if not difference_ranges or index > difference_ranges[-1][1]:
                    difference_ranges.append([index, index + 1])
                else:
                    difference_ranges[-1][1] = index + 1
            round_trip_save = {
                'status': 'completed',
                'returnValue': resave_return,
                'bytesWritten': len(resaved_payload),
                'payloadSha256': hashlib.sha256(resaved_payload).hexdigest(),
                'equalToInitialStream': not differences,
                'differingByteCount': len(differences),
                'differenceRanges': difference_ranges,
                'differenceSources': difference_sources,
            }
            payload[:] = initial_payload
            written[:] = bytes((1,)) * len(payload)
else:
    assert stop_reason is not None
    stream_path.unlink(missing_ok=True)

load_read_mask = bytearray(len(payload))
for start, end, _ in load_reads:
    load_read_mask[start:end] = bytes((1,)) * (end - start)
load_skipped_ranges = []
offset = 0
while offset < len(load_read_mask):
    if load_read_mask[offset]:
        offset += 1
        continue
    start = offset
    while offset < len(load_read_mask) and not load_read_mask[offset]:
        offset += 1
    load_skipped_ranges.append((start, offset))
if load_completed:
    assert load_skipped_ranges == [(1431, 1687)], load_skipped_ranges

source = (workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()
result = {
    'sourceSha256': hashlib.sha256(source).hexdigest(),
    'handler': '1088:1c4a -> 10b0:0000 -> 10b0:01fe' if page15_winner_probe else '10b0:01fe',
    'page15SaveBoundary': page15_save_boundary,
    'page15CompletionAfter': page15_completion_after if page15_winner_probe else None,
    'page15WindowCalls': page15_window_calls,
    'page15ConfirmationCalls': page15_message_boxes,
    'status': 'native-writer-and-reader-returned-success-with-in-memory-file-shims' if load_completed else 'native-writer-returned-but-reader-did-not-complete' if completed else 'refused-at-unrecovered-temporary-file-boundary',
    'returnValue': writer_return if completed else None,
    'loadReturnValue': load_return,
    'loadBytesRead': sum(end - start for start, end, _ in load_reads),
    'loadReadRanges': load_reads,
    'loadSkippedRanges': load_skipped_ranges,
    'windowStateZeroedBeforeLoad': window_state_zeroed,
    'windowListZeroedBeforeLoad': window_list_zeroed,
    'loadRefusal': load_stop_reason,
    'loadRestoreProbe': load_restore_probe,
    'dataRestoreProbe': data_restore_probe,
    'mapRestoreProbe': map_restore_probe,
    'mapObjectRestoreProbe': map_object_restore_probe,
    'inventoryRestoreProbe': inventory_restore_probe,
    'containerCapacityNormalizations': container_capacity_normalizations,
    'roundTripSave': round_trip_save,
    'globalMemory': global_memory_summary(),
    'payloadFile': stream_path.name if completed else None,
    'payloadSha256': hashlib.sha256(payload).hexdigest() if completed else None,
    'bytesWritten': len(payload),
    'refusal': stop_reason,
    'writeCalls': [item for item in file_calls if item[0] == 'write'],
    'writeSourceRanges': write_source_ranges,
    'fileCalls': file_calls,
    'allocationCalls': allocation_calls,
    'localBlocksLeft': sorted((pointer, length) for pointer, length in local_blocks.items()),
    'importCalls': sorted(set(api_calls)),
    'limitations': [
        ('Native 1088:1c4a receives page15 from a GETWINDOWWORD shim; GETSAVEFILENAME and file/path operations are bounded shims, but 10b0:0000 and 10b0:01fe execute unchanged.'
         if page15_winner_probe else 'Native 10b0:01fe returns success after serializing this opening-world state; file open/write stream, seek/tell, close and path operations are in-memory shims.'),
        'The final 1048:0298 status message for resource 0x42e is skipped as presentation; other Win16 memory and window imports use bounded stubs.',
        'The fixture starts from the recovered opening-world state, sets the native active-game flag and uses zero window rectangles; it does not claim a complete Windows startup or original window placement.',
        'The captured stream is replayed through native 10b0:0ba6 with in-memory file operations, a synthetic file-dialog selection and the caller-specific 1008:0d4c window-handle shim; this is not disk persistence or an original Windows session.',
        'Before loading, the fixture changes health, mana and player position, then confirms the reader restores those five saved fields; the rest of the world is not compared as a complete independent-state restore.',
        'A second native save succeeds after loading but is not byte-identical to the original stream; the differing byte count and ranges are recorded without assuming their cause.',
        'The reader seeks over bytes 1431..1686 in this fixture and returns success without reading that range; later cache/temp-file paths and supplied Windows-created saves remain unverified.'
    ]
}
evidence = project / 'evidence/ghidra'
result_path.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))

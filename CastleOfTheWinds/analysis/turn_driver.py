"""Native Episode I JSON-lines step driver. Reads states; writes results to stdout only.

Reuses the existing successful logical heap and presentation boundaries. Unknown
imports/routines fail explicitly. This is a development harness, not a runtime
engine or a claim that the inherited presentation shims are gameplay-independent.
"""
import json
import runpy
import struct
import sys
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SP


def step(request):
    env = runpy.run_path(str(Path(__file__).with_name('native_episode_one.py')))
    cpu, segments = env['cpu'], env['segments']
    machine = env['hook'].__globals__
    data = bytes.fromhex(request['state']['data'])
    if len(data) != 65536:
        raise ValueError('Expected a complete 64K data segment')
    cpu.mem_write(0xd0000, data)
    records = {int(h): bytes.fromhex(raw) for h, raw in request['state']['records'].items()}
    if len(records) != len(request['state']['records']):
        raise ValueError('Duplicate normalized record handles')
    next_handle = request['state']['nextHandle']
    if type(next_handle) is not int or not 0x6000 <= next_handle <= 0xfffe or next_handle & 1 or next_handle < max(records, default=0x5ffe) + 2:
        raise ValueError('Next handle must be aligned and above retained records')
    machine['next_handle'] = next_handle
    heap = machine['heap']

    def reserve(size, excluding=None):
        pointer = max(0x7000, machine['next_handle'] + 2)
        for start, length in sorted(value for h, value in heap.items() if h != excluding):
            if pointer + size <= start:
                break
            pointer = max(pointer, (start + length + 1) & ~1)
        if pointer + size > 0xdc00:
            raise NotImplementedError('Logical heap exceeds the harness local-memory arena')
        return pointer

    for handle, raw in sorted(records.items()):
        if handle < 0x6000 or handle & 1:
            raise ValueError('Expected aligned logical local handles')
        pointer = reserve(len(raw))
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
        if raw:
            cpu.mem_write(0xd0000 + pointer, raw)
    draws, messages = [], []
    visibility_calls = refresh_calls = invalidation_calls = status_calls = sound_calls = 0
    pending_random = []
    original_hook = env['hook']
    ret = env['ret']
    cpu.hook_del(env['hook_handle'])

    def word(offset):
        return struct.unpack('<H', cpu.mem_read(0xd0000 + offset, 2))[0]

    def random_state():
        return struct.unpack('<I', cpu.mem_read(0xd4eb2, 4))[0]

    def hook(cpu, address, size, user):
        nonlocal visibility_calls, refresh_calls, invalidation_calls, status_calls, sound_calls
        if address == segments[11]['address'] + 0x1628:
            visibility_calls += 1
        if address == segments[20]['address'] + 0x1418:
            refresh_calls += 1
        if address == segments[20]['address'] + 0x1326:
            invalidation_calls += 1
        if address == segments[0]['address'] + 0x1e2e:
            sound_calls += 1
        if address == segments[9]['address'] + 0x57e:
            status_calls += 1
            return  # Do not invoke the legacy hook's status-update shortcut.
        if pending_random and address == pending_random[-1][0]:
            _, before, bound = pending_random.pop()
            draws.append(dict(before=before, bound=bound, after=random_state(), value=cpu.reg_read(UC_X86_REG_AX)))
        if address == segments[11]['address'] + 0x314:
            sp = cpu.reg_read(UC_X86_REG_SP)
            ip, cs, bound = struct.unpack('<3H', cpu.mem_read(0xd0000 + sp, 6))
            pending_random.append(((cs << 4) + ip, random_state(), bound))
        if address == segments[9]['address'] + 0xca:
            sp = cpu.reg_read(UC_X86_REG_SP)
            mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
            messages.append(bytes(cpu.mem_read(0xd0000 + pointer, min(4096, 65536-pointer))).split(b'\0')[0].decode('latin1'))
            ret(4)
            return
        if address == segments[21]['address'] + 0x1e5c:
            raise NotImplementedError('Native 10a8:1e5c spell-menu update mutates game data and is not modeled')
        if address == segments[0]['address'] + 0x1e46:
            ret(0)  # The step interface has no pending native window messages.
            return
        if address in env['stubs']:
            module, ordinal = env['stubs'][address]
            if module == 1 and ordinal in (5, 6, 7):
                sp = cpu.reg_read(UC_X86_REG_SP)
                args = 0xd0000 + sp + 4
                if ordinal == 5:
                    length, flags = struct.unpack('<2H', cpu.mem_read(args, 4))
                    if flags != 0x42:
                        raise NotImplementedError('Unrecovered local allocation flags')
                    handle = machine['next_handle']
                    machine['next_handle'] += 2
                    pointer = reserve(length)
                    heap[handle] = (pointer, length)
                    cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
                    cpu.mem_write(0xd0000 + pointer, bytes(length))
                    ret(4, handle)
                elif ordinal == 6:
                    flags, length, handle = struct.unpack('<3H', cpu.mem_read(args, 6))
                    if flags != 0x42:
                        raise NotImplementedError('Unrecovered local resize flags')
                    pointer, old = heap[handle]
                    raw = bytes(cpu.mem_read(0xd0000 + pointer, min(old, length)))
                    pointer = reserve(length, handle)
                    heap[handle] = (pointer, length)
                    cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
                    cpu.mem_write(0xd0000 + pointer, raw + bytes(max(0, length-old)))
                    ret(6, handle)
                else:
                    handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
                    del heap[handle]
                    cpu.mem_write(0xd0000 + handle, bytes(2))
                    ret(2, 0)
                return
        original_hook(cpu, address, size, user)

    cpu.hook_add(UC_HOOK_CODE, hook)
    operation = request.get('operation', 'turn')
    if operation == 'turn':
        elapsed, stop = request['input']['elapsed'], request['input']['stop']
        if type(elapsed) is not int or not 0 <= elapsed <= 65535 or not isinstance(stop, bool):
            raise ValueError('Invalid turn input')
        env['call'](12, 0xbb0, [int(stop), elapsed])
    elif operation == 'random':
        bound = request['input']['bound']
        if type(bound) is not int or not 0 <= bound <= 65535:
            raise ValueError('Invalid random bound')
        env['call'](12, 0x314, [bound])
    else:
        raise ValueError('Unknown step operation')
    # The sentinel stops emulation before its hook can observe the final RNG return.
    if pending_random:
        address, before, bound = pending_random.pop()
        actual = (cpu.reg_read(UC_X86_REG_CS) << 4) + cpu.reg_read(UC_X86_REG_IP)
        if address != actual or pending_random:
            raise RuntimeError('Incomplete native RNG call trace')
        draws.append(dict(before=before, bound=bound, after=random_state(), value=cpu.reg_read(UC_X86_REG_AX)))
    output = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                  records={str(h): bytes(cpu.mem_read(0xd0000+p, n)).hex() for h, (p, n) in sorted(heap.items())},
                  nextHandle=machine['next_handle'])
    return dict(state=output, result=cpu.reg_read(UC_X86_REG_AX), messages=messages, randomDraws=draws,
                nativeVisibilityCalls=visibility_calls, nativeActorRefreshCalls=refresh_calls,
                nativeInvalidationCalls=invalidation_calls, nativeStatusCalls=status_calls,
                nativeSoundCalls=sound_calls)


if __name__ == '__main__':
    for line in sys.stdin:
        try:
            print(json.dumps(step(json.loads(line)), separators=(',', ':')), flush=True)
        except Exception as error:
            print(json.dumps(dict(error=str(error), errorType=type(error).__name__)), flush=True)

"""Capture bounded native ordinary movement from generated level-three through level-five states."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
TRANSITION = EVIDENCE / "episode-2-generated-level-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
POISON_GAS_OUTPUT = EVIDENCE / "episode-2-generated-kind13-poison-gas-oracle.json.gz"
NATURAL_TRAPS_OUTPUT = EVIDENCE / "episode-2-generated-level-three-natural-traps-oracle.json.gz"
KIND15_OUTPUT = EVIDENCE / "episode-2-generated-level-three-kind15-oracle.json.gz"
KIND20_OUTPUT = EVIDENCE / "episode-2-generated-level-three-kind20-oracle.json.gz"
FLOOR_OUTPUT = EVIDENCE / "episode-2-floor-object-movement-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
BASE_FIXTURE_SHA256 = "0bcfc541387075b39b541c0de70ffa8c49e608f34818d314b0d9e2ac64573f42"

original_transition = TRANSITION.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
    generated_transition = TRANSITION.read_bytes()
    transition = json.loads(gzip.decompress(generated_transition))
    native = harness["native"]
    cpu, base, heap = native["cpu"], native["DATA_BASE"], native["heap"]
    runtime = native["hook"].__globals__
    segments = runtime["segments"]
    creature_segment = segments[15]
    random_segment = segments[8]
    data = bytes(cpu.mem_read(base, 0x10000))
    assert transition["sourceSha256"] == SOURCE_HASH
    assert struct.unpack_from("<H", data, 0x0096)[0] == 5
    assert (data[0x0388], data[0x038A]) == (64, 64)

    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    initial = dict(dataSegment=data.hex(), allocations=allocations,
                   nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])
    initial_digest = hashlib.sha256(data)
    for allocation in allocations:
        initial_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        initial_digest.update(bytes.fromhex(allocation["hex"]))
    assert initial_digest.hexdigest() == transition["level5"]["sha256"]

    saved_heap = heap.copy()
    saved_records = {handle: bytes(cpu.mem_read(base + pointer, length))
                     for handle, (pointer, length) in saved_heap.items()}

    handlers = {0x0ED4: "dispatch", 0x1142: "default", 0x15B0: "common",
                0x2206: "type19", 0x3074: "type83"}
    branches = {offset: f"{offset:04x}" for offset in (0x3672, 0x3724, 0x3750, 0x3794,
                0x3986, 0x3ABE, 0x3CDA, 0x4022, 0x4198, 0x4204, 0x4C26, 0x5078)}
    handler_calls = []
    branch_calls = []
    random_calls = []
    attack_calls = []
    current_species = [None]
    current_handle = [None]
    capture_transition_dispatches = [False]
    transition_dispatches = []
    native_pre_actor_turn = [None]
    native_generator_input = [None]
    native_generator_output = [None]
    native_generator_stages = [{}]
    floor_loader_calls = []

    def capture_handler(uc, address, _size, _user):
        name = handlers.get(address - creature_segment["address"])
        if name is None: return
        sp = uc.reg_read(UC_X86_REG_SP)
        words = struct.unpack("<7H", uc.mem_read(base + sp, 14))
        handle = words[6]
        assert handle in heap, ("unknown dispatched actor handle", hex(handle), hex(sp), words)
        pointer, length = heap[handle]
        record = bytes(uc.mem_read(base + pointer, length))
        if name == "dispatch":
            current_species[0] = record[1]
            current_handle[0] = handle
            if capture_transition_dispatches[0]:
                snapshot = bytes(uc.mem_read(base, 0x10000))
                scheduler = struct.unpack_from("<H", snapshot, 0x4FD2)[0]
                if scheduler in heap:
                    scheduler_pointer, scheduler_length = heap[scheduler]
                    scheduler_record = bytes(uc.mem_read(base + scheduler_pointer, scheduler_length))
                    actor_handles = [struct.unpack_from("<H", scheduler_record, 4 + index * 2)[0]
                                     for index in range(struct.unpack_from("<H", scheduler_record, 2)[0])]
                    transition_dispatches.append(dict(mode=words[5], currentSpecies=record[1],
                        dataSha256=hashlib.sha256(snapshot).hexdigest(),
                        level=struct.unpack_from("<H", snapshot, 0x0096)[0],
                        clock=struct.unpack_from("<I", snapshot, 0x3D0A)[0],
                        random=struct.unpack_from("<I", snapshot, 0x4FCA)[0],
                        player=[snapshot[0x4E23], snapshot[0x4E22]],
                        actors=[dict(handle=actor,
                            species=bytes(uc.mem_read(base + heap[actor][0], heap[actor][1]))[1])
                            for actor in actor_handles if actor in heap]))
                    if words[5] == 1 and native_pre_actor_turn[0] is None:
                        native_pre_actor_turn[0] = dict(dataSegment=snapshot.hex(),
                            allocations=[dict(handle=handle, length=length,
                                hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                for handle, (pointer, length) in sorted(heap.items())],
                            nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])
        handler_calls.append(dict(handler=name, mode=words[5], handle=handle, species=record[1]))

    world_segment = segments[7]
    def capture_generator_input(uc, address, _size, _user):
        if not capture_transition_dispatches[0] or native_generator_input[0] is not None:
            return
        snapshot = bytes(uc.mem_read(base, 0x10000))
        native_generator_input[0] = dict(dataSegment=snapshot.hex(),
            allocations=[dict(handle=handle, length=length,
                hex=bytes(uc.mem_read(base + pointer, length)).hex())
                for handle, (pointer, length) in sorted(heap.items())],
            nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

    def capture_generator_output(uc, address, _size, _user):
        if not capture_transition_dispatches[0] or native_generator_output[0] is not None:
            return
        snapshot = bytes(uc.mem_read(base, 0x10000))
        native_generator_output[0] = dict(dataSegment=snapshot.hex(),
            allocations=[dict(handle=handle, length=length,
                hex=bytes(uc.mem_read(base + pointer, length)).hex())
                for handle, (pointer, length) in sorted(heap.items())],
            nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

    def capture_generator_stage(uc, address, _size, _user):
        if not capture_transition_dispatches[0]:
            return
        stage_names = {0x1DA4: "beforeContainers", 0x1EDC: "floorItems", 0x1F24: "beforeTraps"}
        name = stage_names.get(address - world_segment["address"])
        if name is None or name in native_generator_stages[0]:
            return
        snapshot = bytes(uc.mem_read(base, 0x10000))
        native_generator_stages[0][name] = dict(dataSegment=snapshot.hex(),
            allocations=[dict(handle=handle, length=length,
                hex=bytes(uc.mem_read(base + pointer, length)).hex())
                for handle, (pointer, length) in sorted(heap.items())],
            nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

    def capture_floor_loader(uc, address, _size, _user):
        if not capture_transition_dispatches[0]: return
        offset = address - world_segment["address"]
        if offset == 0x0810:
            bp = uc.reg_read(UC_X86_REG_BP)
            floor_loader_calls.append(dict(routine="1038:07d4", arguments=list(
                struct.unpack("<3H", uc.mem_read(base + bp + 6, 6)))))
        elif offset in (0x09D0, 0x0C6C):
            floor_loader_calls.append(dict(routine=f"1038:{offset:04x}"))

    def capture_branch(_uc, address, _size, _user):
        name = branches.get(address - creature_segment["address"])
        if name is not None:
            handle = current_handle[0]
            record = None
            if handle is not None:
                pointer, length = heap[handle]
                raw = bytes(_uc.mem_read(base + pointer, length))
                record = dict(handle=handle, flags=struct.unpack_from("<H", raw, 10)[0],
                              clock=struct.unpack_from("<I", raw, 14)[0],
                              x=raw[23], y=raw[22], heading=raw[21], previousX=raw[24], previousY=raw[25])
            branch_calls.append(dict(routine=name, species=current_species[0], actor=record))

    def capture_random(uc, _address, _size, _user):
        sp = uc.reg_read(UC_X86_REG_SP)
        bound = struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0]
        state = struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]
        random_calls.append(dict(species=current_species[0], handle=current_handle[0], bound=bound, state=state))

    attacks = {0x4204: "descriptor", 0x4374: "hit-test", 0x440C: "damage", 0x484A: "apply-damage"}
    def capture_attack(uc, address, _size, _user):
        routine = attacks.get(address - creature_segment["address"])
        if routine is None: return
        sp = uc.reg_read(UC_X86_REG_SP)
        stack = struct.unpack("<5H", uc.mem_read(base + sp, 10))
        descriptor_index = {"descriptor": 3, "hit-test": 2, "damage": 3}.get(routine)
        descriptor_pointer = stack[descriptor_index] if descriptor_index is not None else 0
        descriptor = bytes(uc.mem_read(base + descriptor_pointer, 4)).hex() if routine != "apply-damage" else None
        actor_index = {"descriptor": 4, "hit-test": 3, "damage": 4}.get(routine)
        actor_pointer = stack[actor_index] if actor_index is not None else 0
        actor_record = bytes(uc.mem_read(base + actor_pointer, 42)) if actor_pointer else b""
        attack_calls.append(dict(routine=routine, species=current_species[0], handle=current_handle[0],
                                 descriptor=descriptor,
                                 attackIndex=actor_record[19] if actor_record else None,
                                 descriptorCount=actor_record[18] if actor_record else None,
                                 deathSubject=stack[2] if routine == "apply-damage" else None,
                                 applyDamage=stack[3] if routine == "apply-damage" else None))

    handler_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_handler,
                                  begin=creature_segment["address"] + offset,
                                  end=creature_segment["address"] + offset)
                     for offset in handlers]
    branch_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_branch,
                                 begin=creature_segment["address"] + offset,
                                 end=creature_segment["address"] + offset)
                    for offset in branches]
    attack_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_attack,
                                begin=creature_segment["address"] + offset,
                                end=creature_segment["address"] + offset)
                    for offset in attacks]
    random_hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
                               begin=random_segment["address"] + 0x031A,
                               end=random_segment["address"] + 0x031A)
    generator_input_hook = cpu.hook_add(UC_HOOK_CODE, capture_generator_input,
                                        begin=world_segment["address"] + 0x0C6C,
                                        end=world_segment["address"] + 0x0C6C)
    generator_output_hook = cpu.hook_add(UC_HOOK_CODE, capture_generator_output,
                                         begin=world_segment["address"] + 0x0A10,
                                         end=world_segment["address"] + 0x0A10)
    generator_stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_generator_stage,
                                        begin=world_segment["address"] + 0x1DA4,
                                        end=world_segment["address"] + 0x1F24)
    floor_loader_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_floor_loader,
                                       begin=world_segment["address"] + offset,
                                       end=world_segment["address"] + offset)
                          for offset in (0x0810, 0x09D0, 0x0C6C)]

    def invoke_with_handler_trace(action, stack=None):
        if stack is None:
            stack = 0xE000
            lower_heap_end = max((pointer + length for pointer, length in heap.values() if pointer < stack), default=0)
            if lower_heap_end > stack or stack - lower_heap_end < 0x100:
                stack = 0xF700
        lower_heap_end = max((pointer + length for pointer, length in heap.values() if pointer < stack), default=0)
        assert lower_heap_end <= stack and stack - lower_heap_end >= 0x100, (
            "native stack can descend into the logical heap", hex(stack), hex(lower_heap_end))
        handler_calls.clear()
        branch_calls.clear()
        random_calls.clear()
        attack_calls.clear()
        current_species[0] = None
        current_handle[0] = None
        cpu.mem_write(base + stack, struct.pack("<HHH", native["WORLD_STOP"], native["movement_selector"], action))
        for register, value in ((UC_X86_REG_CS, segments[5]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, stack + 0x800), (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
        assert cpu.reg_read(UC_X86_REG_CS) == native["movement_selector"]
        assert cpu.reg_read(UC_X86_REG_IP) == native["WORLD_STOP"]
        assert cpu.reg_read(UC_X86_REG_SP) == stack + 6
        return handler_calls.copy(), branch_calls.copy(), random_calls.copy()

    additional_level_traces = []
    additional_level_states = {}
    for level, actions in ((3, (3, 7)), (4, (1, 2, 6, 7))):
        state = harness[f"level{level}"]
        level_data = bytes.fromhex(state["dataSegment"])
        level_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
        additional_level_states[str(level)] = dict(dataSegment=state["dataSegment"], allocations=state["allocations"],
            nextHandle=state["nextHandle"], nextPointer=state["nextPointer"])
        level_heap = {handle: (struct.unpack_from("<H", level_data, handle)[0], len(raw))
                      for handle, raw in level_records.items()}
        for action in actions:
            cpu.mem_write(base, level_data)
            heap.clear()
            heap.update(level_heap)
            for handle, raw in level_records.items():
                cpu.mem_write(base + heap[handle][0], raw)
            runtime["next_handle"], runtime["next_pointer"] = state["nextHandle"], state["nextPointer"]
            native["user_calls"].clear()
            native["status_calls"].clear()
            calls, branches_seen, random_seen = invoke_with_handler_trace(action)
            for call in native["user_calls"]:
                if call["name"] == "SETRECT":
                    bottom, right, top, left, offset, segment = call["arguments"]
                    cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
            after = bytes(cpu.mem_read(base, 0x10000))
            after_allocations = [dict(handle=handle, length=length,
                                      hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                                 for handle, (pointer, length) in sorted(heap.items())]
            additional_level_traces.append(dict(level=level, action=action,
                nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), dataSegment=after.hex(),
                allocations=after_allocations, userCalls=native["user_calls"].copy(),
                statusCalls=native["status_calls"].copy(), handlerCalls=calls, branchCalls=branches_seen,
                randomCalls=random_seen))
            assert len(heap) == len(level_records), (level, action, "unexpected allocation")

    state = harness["level4"]
    source_data = bytearray.fromhex(state["dataSegment"])
    struct.pack_into("<I", source_data, 0x4FCA, 1)
    source_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
    heap.clear()
    heap.update({handle: (struct.unpack_from("<H", source_data, handle)[0], len(raw))
                 for handle, raw in source_records.items()})
    cpu.mem_write(base, bytes(source_data))
    for handle, raw in source_records.items():
        cpu.mem_write(base + heap[handle][0], raw)
    native["user_calls"].clear()
    native["status_calls"].clear()
    calls, branches_seen, random_seen = invoke_with_handler_trace(1)
    for call in native["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    after = bytes(cpu.mem_read(base, 0x10000))
    after_allocations = [dict(handle=handle, length=length,
                              hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
    additional_level_traces.append(dict(case="wake-roll-zero", level=4, action=1,
        sourceDataSegment=bytes(source_data).hex(), sourceAllocations=state["allocations"],
        nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), dataSegment=after.hex(),
        allocations=after_allocations, userCalls=native["user_calls"].copy(),
        statusCalls=native["status_calls"].copy(), handlerCalls=calls, branchCalls=branches_seen,
        randomCalls=random_seen))
    assert all(trace["nativeReturn"] == 1 for trace in additional_level_traces)

    floor_state = harness["level3"]
    floor_source = bytearray.fromhex(floor_state["dataSegment"])
    floor_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in floor_state["allocations"]}
    floor_object_index = next(index for index in range(1, 256)
        if struct.unpack_from("<H", floor_source, 0x4A66 + index * 2)[0] in floor_records and
        struct.unpack_from("<H", floor_records[struct.unpack_from("<H", floor_source, 0x4A66 + index * 2)[0]], 0)[0] == 0 and
        struct.unpack_from("<H", floor_records[struct.unpack_from("<H", floor_source, 0x4A66 + index * 2)[0]], 2)[0] != 0)
    floor_cells = [offset for offset in range(0x0CF2, 0x0CF2 + 64 * 64 * 3, 3)
                   if floor_source[offset + 2] == floor_object_index]
    assert len(floor_cells) == 1
    floor_source[floor_cells[0] + 2] = 0
    floor_target = (30, 32)
    floor_cell = 0x0CF2 + (floor_target[1] * 64 + floor_target[0]) * 3
    assert floor_source[0x4E23] == 29 and floor_source[0x4E22] == 32 and floor_source[floor_cell:floor_cell + 3] == bytes((1, 2, 0))
    floor_source[floor_cell + 2] = floor_object_index
    floor_heap = {handle: (struct.unpack_from("<H", floor_source, handle)[0], len(raw))
                  for handle, raw in floor_records.items()}
    cpu.mem_write(base, bytes(floor_source))
    heap.clear()
    heap.update(floor_heap)
    for handle, raw in floor_records.items():
        cpu.mem_write(base + heap[handle][0], raw)
    runtime["next_handle"], runtime["next_pointer"] = floor_state["nextHandle"], floor_state["nextPointer"]
    native["user_calls"].clear()
    native["status_calls"].clear()
    floor_calls, floor_branches, floor_random = invoke_with_handler_trace(3)
    for call in native["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    floor_after = bytes(cpu.mem_read(base, 0x10000))
    floor_after_records = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    floor_object_trace = dict(level=3, action=3, objectIndex=floor_object_index,
        sourcePosition=[29, 32], destination=floor_target, sourceDataSegment=bytes(floor_source).hex(),
        sourceAllocations=[dict(handle=handle, length=len(raw), hex=raw.hex())
            for handle, raw in sorted(floor_records.items())],
        nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), dataSegment=floor_after.hex(),
        allocations=floor_after_records, userCalls=native["user_calls"].copy(),
        statusCalls=native["status_calls"].copy(), handlerCalls=floor_calls,
        branchCalls=floor_branches, randomCalls=floor_random)
    assert floor_object_trace["nativeReturn"] == 1 and floor_after[0x4E23] == 30 and floor_after[0x4E22] == 32
    assert floor_after[floor_cell + 2] == floor_object_index

    empty_floor_source = bytearray(floor_source)
    empty_floor_records = {handle: bytearray(raw) for handle, raw in floor_records.items()}
    empty_floor_handle = struct.unpack_from("<H", empty_floor_source, 0x4A66 + floor_object_index * 2)[0]
    empty_floor_record = empty_floor_records[empty_floor_handle]
    struct.pack_into("<H", empty_floor_record, 2, 0)
    cpu.mem_write(base, bytes(empty_floor_source))
    heap.clear()
    heap.update(floor_heap)
    for handle, raw in empty_floor_records.items():
        cpu.mem_write(base + heap[handle][0], bytes(raw))
    runtime["next_handle"], runtime["next_pointer"] = floor_state["nextHandle"], floor_state["nextPointer"]
    native["user_calls"].clear()
    native["status_calls"].clear()
    empty_floor_calls, empty_floor_branches, empty_floor_random = invoke_with_handler_trace(3)
    for call in native["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    empty_floor_after = bytes(cpu.mem_read(base, 0x10000))
    empty_floor_after_records = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    empty_floor_object_trace = dict(level=3, action=3, objectIndex=floor_object_index,
        sourcePosition=[29, 32], destination=floor_target, sourceDataSegment=bytes(empty_floor_source).hex(),
        sourceAllocations=[dict(handle=handle, length=len(raw), hex=bytes(raw).hex())
            for handle, raw in sorted(empty_floor_records.items())],
        nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), dataSegment=empty_floor_after.hex(),
        allocations=empty_floor_after_records, userCalls=native["user_calls"].copy(),
        statusCalls=native["status_calls"].copy(), handlerCalls=empty_floor_calls,
        branchCalls=empty_floor_branches, randomCalls=empty_floor_random)
    assert empty_floor_object_trace["nativeReturn"] == 1 and empty_floor_after[0x4E23] == 30 and empty_floor_after[0x4E22] == 32

    additional_floor_object_traces = []
    directions = {1: (0, -1), 2: (1, -1), 3: (1, 0), 4: (1, 1),
                  5: (0, 1), 6: (-1, 1), 7: (-1, 0), 8: (-1, -1)}
    for floor_level in (4, 5):
        state = harness[f"level{floor_level}"]
        source = bytearray.fromhex(state["dataSegment"])
        records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
        floor_cells = []
        for index in range(1, 256):
            handle = struct.unpack_from("<H", source, 0x4A66 + index * 2)[0]
            record = records.get(handle)
            if not record or len(record) < 8 or struct.unpack_from("<H", record, 0)[0] != 0:
                continue
            contents = struct.unpack_from("<H", record, 2)[0]
            if not contents or contents not in records:
                continue
            for y in range(64):
                for x in range(64):
                    offset = 0x0CF2 + (y * 64 + x) * 3
                    if source[offset + 2] == index and source[offset] == 1:
                        for action, (dx, dy) in directions.items():
                            sx, sy = x - dx, y - dy
                            if 0 <= sx < source[0x0388] and 0 <= sy < source[0x038A]:
                                start = 0x0CF2 + (sy * 64 + sx) * 3
                                if source[start] == 1 and source[start + 2] == 0:
                                    distance = abs(sx - source[0x4E23]) + abs(sy - source[0x4E22])
                                    floor_cells.append((distance, x, y, index, action, sx, sy))
        if not floor_cells:
            raise AssertionError(f"level{floor_level} has no adjacent traversable floor-object cell")
        _, x, y, index, action, sx, sy = min(floor_cells)
        source[0x4E23], source[0x4E22] = sx, sy
        floor_heap = {handle: (struct.unpack_from("<H", source, handle)[0], len(raw))
                      for handle, raw in records.items()}
        cpu.mem_write(base, bytes(source))
        heap.clear()
        heap.update(floor_heap)
        for handle, raw in records.items():
            cpu.mem_write(base + heap[handle][0], raw)
        runtime["next_handle"], runtime["next_pointer"] = state["nextHandle"], state["nextPointer"]
        native["user_calls"].clear()
        native["status_calls"].clear()
        calls, branch_calls, random_calls = invoke_with_handler_trace(action)
        for call in native["user_calls"]:
            if call["name"] == "SETRECT":
                bottom, right, top, left, offset, segment = call["arguments"]
                cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
        after = bytes(cpu.mem_read(base, 0x10000))
        after_records = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        additional_floor_object_traces.append(dict(level=floor_level, action=action,
            objectIndex=index, sourcePosition=[sx, sy], destination=[x, y],
            sourceDataSegment=bytes(source).hex(), sourceAllocations=[
                dict(handle=handle, length=len(raw), hex=raw.hex()) for handle, raw in sorted(records.items())],
            nextHandle=state["nextHandle"], nextPointer=state["nextPointer"],
            nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), dataSegment=after.hex(),
            allocations=after_records, userCalls=native["user_calls"].copy(),
            statusCalls=native["status_calls"].copy(), handlerCalls=calls,
            branchCalls=branch_calls, randomCalls=random_calls))
        target = 0x0CF2 + (y * 64 + x) * 3
        assert additional_floor_object_traces[-1]["nativeReturn"] == 1 and after[0x4E23] == x and after[0x4E22] == y
        assert after[target + 2] == index

    cpu.mem_write(base, data)
    heap.clear()
    heap.update(saved_heap)
    for handle, raw in saved_records.items():
        cpu.mem_write(base + heap[handle][0], raw)
    runtime["next_handle"], runtime["next_pointer"] = initial["nextHandle"], initial["nextPointer"]

    traces = []
    for action in range(1, 9):
        cpu.mem_write(base, data)
        heap.clear()
        heap.update(saved_heap)
        for handle, raw in saved_records.items():
            pointer, _ = heap[handle]
            cpu.mem_write(base + pointer, raw)
        runtime["next_handle"] = initial["nextHandle"]
        runtime["next_pointer"] = initial["nextPointer"]
        native["user_calls"].clear()
        native["status_calls"].clear()
        calls, branches_seen, random_seen = invoke_with_handler_trace(action)
        after = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        traces.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                           dataSegment=after.hex(), allocations=after_allocations,
                           userCalls=native["user_calls"].copy(), statusCalls=native["status_calls"].copy(),
                           handlerCalls=calls, branchCalls=branches_seen, randomCalls=random_seen))
    cpu.mem_write(base, data)
    heap.clear()
    heap.update(saved_heap)
    for handle, raw in saved_records.items():
        pointer, _ = heap[handle]
        cpu.mem_write(base + pointer, raw)
    runtime["next_handle"] = initial["nextHandle"]
    runtime["next_pointer"] = initial["nextPointer"]
    due_sequence = []
    for action in (1, 1, 3, 3, 5, 5, 7, 7):
        native["user_calls"].clear()
        native["status_calls"].clear()
        calls, branches_seen, random_seen = invoke_with_handler_trace(action)
        after = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        due_sequence.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                                 dataSegment=after.hex(), allocations=after_allocations,
                                 userCalls=native["user_calls"].copy(), statusCalls=native["status_calls"].copy(),
                                 handlerCalls=calls, branchCalls=branches_seen, randomCalls=random_seen))
    level_four = harness["level4"]
    level_four_data = bytes.fromhex(level_four["dataSegment"])
    level_four_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in level_four["allocations"]}
    heap.clear()
    heap.update({handle: (struct.unpack_from("<H", level_four_data, handle)[0], len(raw))
                 for handle, raw in level_four_records.items()})
    cpu.mem_write(base, level_four_data)
    for handle, raw in level_four_records.items(): cpu.mem_write(base + heap[handle][0], raw)
    runtime["next_handle"], runtime["next_pointer"] = level_four["nextHandle"], level_four["nextPointer"]
    level_four_sequence = []
    level_four_attack_source = None
    for sequence_index, action in enumerate((1, 1, 3, 3, 5, 5, 7, 7)):
        if sequence_index == 7:
            level_four_attack_source = dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
                allocations=[dict(handle=handle, length=length,
                    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                    for handle, (pointer, length) in sorted(heap.items())],
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])
        native["user_calls"].clear()
        native["status_calls"].clear()
        calls, branches_seen, random_seen = invoke_with_handler_trace(action, 0xB000)
        for call in native["user_calls"]:
            if call["name"] == "SETRECT":
                bottom, right, top, left, offset, segment = call["arguments"]
                cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
        after = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        level_four_sequence.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
            dataSegment=after.hex(), allocations=after_allocations, userCalls=native["user_calls"].copy(),
            statusCalls=native["status_calls"].copy(), handlerCalls=calls, branchCalls=branches_seen,
            nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
            randomCalls=random_seen, attackCalls=attack_calls.copy()))

    level_four_stair_route = []
    tile_segment = segments[17]["original"]
    tile_definitions = bytes(tile_segment[0xF6 + tile * 4] for tile in range(256))
    directions = ((-1, -1, 8), (0, -1, 1), (1, -1, 2), (1, 0, 3),
                  (1, 1, 4), (0, 1, 5), (-1, 1, 6), (-1, 0, 7))
    def enterable(cell):
        tile, flags, object_index = cell
        if tile == 0x0D or (flags & 9) != 0 and flags != 0x2C:
            return False
        appearance = tile_definitions[tile] & 0x3F
        if appearance == 0x30:
            appearance = cpu.mem_read(base + 0x411F + tile, 1)[0]
        if appearance != 0 and 103 <= tile <= 128 and object_index != 0:
            return True
        return (tile_definitions[tile] & 0x80) != 0 or tile == 0x10

    stair_table = 0x3DA2 + 4 * 36
    down_stairs = [(cpu.mem_read(base + stair_table + index * 4 + 1, 1)[0],
                    cpu.mem_read(base + stair_table + index * 4, 1)[0])
                   for index in range(7)
                   if cpu.mem_read(base + stair_table + index * 4 + 2, 1)[0] == 5]
    def shortest_path(target):
        source = (cpu.mem_read(base + 0x4E23, 1)[0], cpu.mem_read(base + 0x4E22, 1)[0])
        queue, previous = [source], {source: None}
        for position in queue:
            if position == target:
                break
            for dx, dy, action in directions:
                next_position = (position[0] + dx, position[1] + dy)
                if next_position in previous or not all(0 <= value < 64 for value in next_position):
                    continue
                offset = 0x0CF2 + (next_position[1] * 64 + next_position[0]) * 3
                cell = bytes(cpu.mem_read(base + offset, 3))
                if enterable(cell):
                    previous[next_position] = (position, action)
                    queue.append(next_position)
        if target not in previous:
            return None
        route, position = [], target
        while previous[position] is not None:
            position, action = previous[position]
            route.append(action)
        return list(reversed(route))

    stair_target = min(down_stairs, key=lambda target: len(shortest_path(target) or [999]))
    for _ in range(100):
        position = (cpu.mem_read(base + 0x4E23, 1)[0], cpu.mem_read(base + 0x4E22, 1)[0])
        if position == stair_target:
            break
        route = shortest_path(stair_target)
        if not route:
            break
        action = route[0]
        native["user_calls"].clear()
        native["status_calls"].clear()
        calls, branches_seen, random_seen = invoke_with_handler_trace(action, 0xB000)
        for call in native["user_calls"]:
            if call["name"] == "SETRECT":
                bottom, right, top, left, offset, segment = call["arguments"]
                cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
        after = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        level_four_stair_route.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
            dataSegment=after.hex(), allocations=after_allocations, userCalls=native["user_calls"].copy(),
            statusCalls=native["status_calls"].copy(), handlerCalls=calls, branchCalls=branches_seen,
            randomCalls=random_seen, attackCalls=attack_calls.copy(),
            nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"]))
        if after[0x4FCE] == 4:
            break

    attack_variants = []
    for seed, resistance, health in ((0x7D00DA22, 0, 10), (0x34C9B542, 0, 10),
                                     (0x34C9B542, 1, 10), (0xC7597597, -1, 10),
                                     (0x34C9B542, 0, 1)):
        source_data = bytearray.fromhex(level_four_attack_source["dataSegment"])
        struct.pack_into("<I", source_data, 0x4FCA, seed)
        struct.pack_into("<h", source_data, 0x4A1E + 7 * 2, resistance)
        struct.pack_into("<h", source_data, 0x4E02, health)
        source_records = {item["handle"]: bytes.fromhex(item["hex"])
                         for item in level_four_attack_source["allocations"]}
        heap.clear()
        heap.update({handle: (struct.unpack_from("<H", source_data, handle)[0], len(raw))
                     for handle, raw in source_records.items()})
        cpu.mem_write(base, bytes(source_data))
        for handle, raw in source_records.items(): cpu.mem_write(base + heap[handle][0], bytes(raw))
        runtime["next_handle"], runtime["next_pointer"] = level_four_attack_source["nextHandle"], level_four_attack_source["nextPointer"]
        native["user_calls"].clear()
        native["status_calls"].clear()
        calls, branches_seen, random_seen = invoke_with_handler_trace(7, 0xB000)
        for call in native["user_calls"]:
            if call["name"] == "SETRECT":
                bottom, right, top, left, offset, segment = call["arguments"]
                cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
        after = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        attack_variants.append(dict(inputRandom=seed, inputResistance=resistance, inputHealth=health, action=7,
            nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), dataSegment=after.hex(),
            allocations=after_allocations, userCalls=native["user_calls"].copy(),
            statusCalls=native["status_calls"].copy(), handlerCalls=calls, branchCalls=branches_seen,
            randomCalls=random_seen, attackCalls=attack_calls.copy()))

    stair_state = harness["level3"]
    stair_data = bytearray.fromhex(stair_state["dataSegment"])
    stair_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in stair_state["allocations"]}
    stair_data[0x4E22], stair_data[0x4E23] = 38, 34
    heap.clear()
    heap.update({handle: (struct.unpack_from("<H", stair_data, handle)[0], len(raw))
                 for handle, raw in stair_records.items()})
    cpu.mem_write(base, bytes(stair_data))
    for handle, raw in stair_records.items(): cpu.mem_write(base + heap[handle][0], raw)
    runtime["next_handle"], runtime["next_pointer"] = stair_state["nextHandle"], stair_state["nextPointer"]
    native["user_calls"].clear()
    native["status_calls"].clear()
    stair_handlers, stair_branches, stair_random = invoke_with_handler_trace(3)
    for call in native["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    stair_after = bytes(cpu.mem_read(base, 0x10000))
    stair_after_allocations = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    stair_approach_trace = dict(sourceDataSegment=bytes(stair_data).hex(),
        sourceAllocations=[dict(handle=handle, length=len(raw), hex=raw.hex())
                           for handle, raw in sorted(stair_records.items())],
        action=3, stair=[35, 38], nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
        dataSegment=stair_after.hex(), allocations=stair_after_allocations,
        userCalls=native["user_calls"].copy(), statusCalls=native["status_calls"].copy(),
        handlerCalls=stair_handlers, branchCalls=stair_branches, randomCalls=stair_random)
    assert stair_approach_trace["nativeReturn"] == 1
    assert stair_after[0x4E23] == 35 and stair_after[0x4E22] == 38
    assert len(heap) == len(stair_records)

    trap_state = harness["level3"]
    trap_source_data = bytes.fromhex(trap_state["dataSegment"])
    trap_source_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in trap_state["allocations"]}
    isolated_scheduler = struct.unpack_from("<H", trap_source_data, 0x4FD2)[0]
    isolated_record = bytearray(trap_source_records[isolated_scheduler])
    struct.pack_into("<H", isolated_record, 0, 0)
    trap_source_records[isolated_scheduler] = bytes(isolated_record)
    trap_target = None
    for y in range(48):
        for x in range(48):
            cell = 0x0CF2 + (y * 64 + x) * 3
            object_index = trap_source_data[cell + 2]
            if trap_source_data[cell] != 0x22 or not (trap_source_data[cell + 1] & 1) or object_index == 0:
                continue
            handle = struct.unpack_from("<H", trap_source_data, 0x4A66 + object_index * 2)[0]
            record = trap_source_records.get(handle)
            if record is not None and record[4] & 0x7F == 5:
                trap_target = (x, y, object_index, handle)
                break
        if trap_target is not None:
            break
    assert trap_target is not None
    trap_x, trap_y, trap_index, trap_handle = trap_target

    def capture_trap(seed, dexterity, resistance, health, trap_kind=5, hidden=None, carried_weight=None,
                     source_state=None, fire_resistance=0, impact_resistance=0, natural_kind22=False,
                     source_trap_kind=5, isolate_scheduler=True):
        state = trap_state if source_state is None else source_state
        runtime = native["hook"].__globals__
        global_blocks = runtime["global_blocks"]
        global_blocks.clear()
        for block in state["globalAllocations"]:
            global_blocks[block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
            cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
        runtime["next_global_handle"][0] = state["nextGlobalHandle"]
        runtime["next_global_offset"][0] = state["nextGlobalOffset"]
        runtime["next_global_segment"][0] = state["nextGlobalSegment"]
        source_data = bytearray.fromhex(state["dataSegment"])
        records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
        scheduler = struct.unpack_from("<H", source_data, 0x4FD2)[0]
        scheduler_record = bytearray(records[scheduler])
        scheduled_actor_count = struct.unpack_from("<H", scheduler_record)[0]
        if isolate_scheduler and trap_kind != 11 and not natural_kind22:
            struct.pack_into("<H", scheduler_record, 0, 0)
        records[scheduler] = bytes(scheduler_record)
        target = None
        for y in range(struct.unpack_from("<H", source_data, 0x0388)[0]):
            for x in range(struct.unpack_from("<H", source_data, 0x038A)[0]):
                cell = 0x0CF2 + (y * 64 + x) * 3
                object_index = source_data[cell + 2]
                if source_data[cell] != 0x22 or not (source_data[cell + 1] & 1) or object_index == 0:
                    continue
                handle = struct.unpack_from("<H", source_data, 0x4A66 + object_index * 2)[0]
                record = records.get(handle)
                wanted_kind = 22 if natural_kind22 else source_trap_kind
                if record is not None and record[4] & 0x7F == wanted_kind:
                    target = (x, y, object_index, handle)
                    break
            if target is not None:
                break
        assert target is not None
        tx, ty, trap_object, trap_handle = target
        trap_data = bytearray(source_data)
        trap_data[0x4E22], trap_data[0x4E23] = ty, tx - 1
        trap_cell = 0x0CF2 + (ty * 64 + tx) * 3
        if hidden is not None:
            trap_data[trap_cell + 1] = (trap_data[trap_cell + 1] | 0x10) if hidden else (trap_data[trap_cell + 1] & 0xef)
        trap_data[0x4DF5] = dexterity
        struct.pack_into("<h", trap_data, 0x4A2C, resistance)
        struct.pack_into("<h", trap_data, 0x4A1E, fire_resistance)
        struct.pack_into("<h", trap_data, 0x4A32, impact_resistance)
        struct.pack_into("<h", trap_data, 0x4E02, health)
        struct.pack_into("<I", trap_data, 0x4FCA, seed)
        source_records = {handle: bytearray(raw) for handle, raw in records.items()}
        source_records[trap_handle][4] = (source_records[trap_handle][4] & 0x80) | trap_kind
        if carried_weight is not None:
            player_handle = struct.unpack_from("<H", trap_data, 0x4EF0)[0]
            struct.pack_into("<I", source_records[player_handle], 0x0C, carried_weight)
            player_pointer = struct.unpack_from("<H", trap_data, player_handle)[0]
            struct.pack_into("<I", trap_data, player_pointer + 0x0C, carried_weight)
        heap.clear()
        heap.update({handle: (struct.unpack_from("<H", trap_data, handle)[0], len(raw))
                     for handle, raw in source_records.items()})
        cpu.mem_write(base, bytes(trap_data))
        for handle, raw in source_records.items(): cpu.mem_write(base + heap[handle][0], bytes(raw))
        runtime["next_handle"], runtime["next_pointer"] = state["nextHandle"], state["nextPointer"]
        capture_transition_dispatches[0] = natural_kind22 or trap_kind in (13, 15, 20) or trap_kind == 11 and seed in (0x01010101, 0x392456DE)
        transition_dispatches.clear()
        native_pre_actor_turn[0] = None
        native_generator_input[0] = None
        native_generator_output[0] = None
        native_generator_stages[0].clear()
        floor_loader_calls.clear()
        native["user_calls"].clear()
        native["status_calls"].clear()
        handlers_seen, branches_seen, random_seen = invoke_with_handler_trace(3, 0xB000)
        native_transition_dispatches = transition_dispatches.copy()
        native_return = cpu.reg_read(native["UC_X86_REG_AX"])
        native_user_calls = native["user_calls"].copy()
        native_status_calls = native["status_calls"].copy()
        transition_next_handle, transition_next_pointer = runtime["next_handle"], runtime["next_pointer"]
        after = bytes(cpu.mem_read(base, 0x10000))
        allocations_after = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        global_allocations_after = [dict(handle=handle, **block,
            hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
            for handle, block in sorted(global_blocks.items())]
        followup = None
        if trap_kind == 11 and struct.unpack_from("<H", after, 0x0096)[0] == 5:
            native["user_calls"].clear()
            native["status_calls"].clear()
            followup_handlers, followup_branches, followup_random = invoke_with_handler_trace(3, 0xB000)
            followup_data = bytes(cpu.mem_read(base, 0x10000))
            followup = dict(action=3, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                dataSegment=followup_data.hex(),
                allocations=[dict(handle=handle, length=length,
                    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                    for handle, (pointer, length) in sorted(heap.items())],
                userCalls=native["user_calls"].copy(), statusCalls=native["status_calls"].copy(),
                handlerCalls=followup_handlers, branchCalls=followup_branches, randomCalls=followup_random)
        return dict(sourceDataSegment=bytes(trap_data).hex(),
            sourceAllocations=[dict(handle=handle, length=len(raw), hex=raw.hex())
                               for handle, raw in sorted(source_records.items())],
            sourceNextHandle=state["nextHandle"], sourceNextPointer=state["nextPointer"],
            sourceGlobalAllocations=state["globalAllocations"],
            sourceNextGlobalHandle=state["nextGlobalHandle"],
            sourceNextGlobalOffset=state["nextGlobalOffset"],
            sourceNextGlobalSegment=state["nextGlobalSegment"],
            isolatedScheduler=dict(handle=scheduler, actorCount=0 if isolate_scheduler else scheduled_actor_count),
            level=struct.unpack_from("<H", trap_data, 0x0096)[0],
            action=3, trap=[tx, ty, trap_object, trap_handle], seed=seed,
            trapKind=trap_kind, hidden=bool(trap_data[trap_cell + 1] & 0x10),
            carriedWeight=struct.unpack_from("<I", source_records[struct.unpack_from("<H", trap_data, 0x4EF0)[0]], 0x0C)[0],
            dexterity=dexterity, resistance=resistance, fireResistance=fire_resistance,
            impactResistance=impact_resistance, health=health,
            nativeReturn=native_return, dataSegment=after.hex(),
            nextHandle=transition_next_handle, nextPointer=transition_next_pointer,
            allocations=allocations_after, userCalls=native_user_calls,
            globalAllocations=global_allocations_after,
            nextGlobalHandle=runtime["next_global_handle"][0],
            nextGlobalOffset=runtime["next_global_offset"][0],
            nextGlobalSegment=runtime["next_global_segment"][0],
            destinationLevel=struct.unpack_from("<H", after, 0x0096)[0],
            transitionDispatches=native_transition_dispatches,
            nativeGeneratorInput=native_generator_input[0],
            nativeGeneratorOutput=native_generator_output[0],
            nativeGeneratorStages=native_generator_stages[0].copy(),
            floorLoaderCalls=floor_loader_calls.copy(),
            nativePreActorTurn=native_pre_actor_turn[0],
            statusCalls=native_status_calls, handlerCalls=handlers_seen,
            followup=followup,
            branchCalls=branches_seen, randomCalls=random_seen, attackCalls=attack_calls.copy())

    generator_path = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261103-dragon-candidate.json.gz"
    generator_state = json.loads(gzip.decompress(generator_path.read_bytes()))
    native_gas_state = dict(dataSegment=generator_state["dataSegment"],
        allocations=generator_state["allocations"], nextHandle=generator_state["allocator"]["nextHandle"],
        nextPointer=generator_state["allocator"]["nextPointer"],
        globalAllocations=transition["level3"]["globalAllocations"],
        nextGlobalHandle=transition["level3"]["nextGlobalHandle"],
        nextGlobalOffset=transition["level3"]["nextGlobalOffset"],
        nextGlobalSegment=transition["level3"]["nextGlobalSegment"])
    natural_kind13_trace = capture_trap(0x12345678, 0, 0, 100, 13,
        source_state=native_gas_state, source_trap_kind=13)
    actorful_kind13_trace = capture_trap(0x12345678, 0, 0, 100, 13,
        source_state=native_gas_state, source_trap_kind=13, isolate_scheduler=False)
    natural_traps_path = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261024.json.gz"
    natural_traps_state = json.loads(gzip.decompress(natural_traps_path.read_bytes()))
    native_trap_state = dict(dataSegment=natural_traps_state["dataSegment"],
        allocations=natural_traps_state["allocations"], nextHandle=natural_traps_state["allocator"]["nextHandle"],
        nextPointer=natural_traps_state["allocator"]["nextPointer"],
        globalAllocations=transition["level3"]["globalAllocations"],
        nextGlobalHandle=transition["level3"]["nextGlobalHandle"],
        nextGlobalOffset=transition["level3"]["nextGlobalOffset"],
        nextGlobalSegment=transition["level3"]["nextGlobalSegment"])
    natural_lightning_trace = capture_trap(0x12345678, 0, 0, 100, 16,
        source_state=native_trap_state, source_trap_kind=16)
    natural_cold_trace = capture_trap(0x12345678, 0, 0, 100, 17,
        source_state=native_trap_state, source_trap_kind=17)
    actorful_lightning_trace = capture_trap(0x12345678, 0, 0, 100, 16,
        source_state=native_trap_state, source_trap_kind=16, isolate_scheduler=False)
    actorful_cold_trace = capture_trap(0x12345678, 0, 0, 100, 17,
        source_state=native_trap_state, source_trap_kind=17, isolate_scheduler=False)
    kind15_generator_path = EVIDENCE / "episode-2-generated-level-generator-level3-alt-clock-oracle.json.gz"
    kind15_generator_state = json.loads(gzip.decompress(kind15_generator_path.read_bytes()))
    native_kind15_state = dict(dataSegment=kind15_generator_state["dataSegment"],
        allocations=kind15_generator_state["allocations"], nextHandle=kind15_generator_state["allocator"]["nextHandle"],
        nextPointer=kind15_generator_state["allocator"]["nextPointer"],
        globalAllocations=transition["level3"]["globalAllocations"],
        nextGlobalHandle=transition["level3"]["nextGlobalHandle"],
        nextGlobalOffset=transition["level3"]["nextGlobalOffset"],
        nextGlobalSegment=transition["level3"]["nextGlobalSegment"])
    kind15_traces = [capture_trap(0x12345678, 0, 0, 100, 15,
            source_state=native_kind15_state, source_trap_kind=15),
        capture_trap(0x12345678, 0, 0, 100, 15, source_state=native_kind15_state,
            fire_resistance=1, source_trap_kind=15),
        capture_trap(0x12345678, 0, 0, 1, 15, source_state=native_kind15_state,
            source_trap_kind=15)]
    actorful_kind15_trace = capture_trap(0x12345678, 0, 0, 100, 15,
        source_state=native_kind15_state, source_trap_kind=15, isolate_scheduler=False)
    natural_kind20_trace = capture_trap(0x12345678, 0, 0, 100, 20,
        source_state=native_trap_state, source_trap_kind=20)
    empty_mana_data = bytearray.fromhex(natural_traps_state["dataSegment"])
    struct.pack_into("<H", empty_mana_data, 0x4E06, 0)
    natural_kind20_empty_mana_trace = capture_trap(0x12345678, 0, 0, 100, 20,
        source_state=dict(native_trap_state, dataSegment=empty_mana_data.hex()),
        source_trap_kind=20)
    actorful_kind20_trace = capture_trap(0x12345678, 0, 0, 100, 20,
        source_state=native_trap_state, source_trap_kind=20, isolate_scheduler=False)
    kind20_mana_probes = []
    for mana in (1, 2, 8, 13):
        probe_data = bytearray.fromhex(natural_traps_state["dataSegment"])
        struct.pack_into("<H", probe_data, 0x4E06, mana)
        kind20_mana_probes.append(capture_trap(0x12345678, 0, 0, 100, 20,
            source_state=dict(native_trap_state, dataSegment=probe_data.hex()), source_trap_kind=20))

    def generated_trap_state(name, transition_level):
        path = EVIDENCE / name
        generated = json.loads(gzip.decompress(path.read_bytes()))
        level_state = transition[f"level{transition_level}"]
        state = dict(dataSegment=generated["dataSegment"], allocations=generated["allocations"],
            nextHandle=generated["allocator"]["nextHandle"], nextPointer=generated["allocator"]["nextPointer"],
            globalAllocations=level_state["globalAllocations"], nextGlobalHandle=level_state["nextGlobalHandle"],
            nextGlobalOffset=level_state["nextGlobalOffset"], nextGlobalSegment=level_state["nextGlobalSegment"])
        return state, generated["resultSha256"]

    level4_kind15_state, level4_kind15_hash = generated_trap_state(
        "episode-2-generated-level-generator-level4-alt-clock-oracle.json.gz", 4)
    level4_kind20_state, level4_kind20_hash = generated_trap_state(
        "episode-2-generated-level-generator-level4-alt-seed-20261103.json.gz", 4)
    level5_kind15_state, level5_kind15_hash = generated_trap_state(
        "episode-2-generated-level-generator-level5-oracle.json.gz", 5)
    level5_kind20_state, level5_kind20_hash = generated_trap_state(
        "episode-2-generated-level-generator-level5-alt-seed-20261026.json.gz", 5)
    kind15_more_traces = [
        (capture_trap(0x12345678, 0, 0, 100, 15, source_state=level4_kind15_state, source_trap_kind=15), level4_kind15_hash),
        (capture_trap(0x12345678, 0, 0, 100, 15, source_state=level5_kind15_state, source_trap_kind=15), level5_kind15_hash)]
    actorful_kind15_more_traces = [
        (capture_trap(0x12345678, 0, 0, 100, 15, source_state=level4_kind15_state,
            source_trap_kind=15, isolate_scheduler=False), level4_kind15_hash),
        (capture_trap(0x12345678, 0, 0, 100, 15, source_state=level5_kind15_state,
            source_trap_kind=15, isolate_scheduler=False), level5_kind15_hash)]
    kind20_more_traces = [
        (capture_trap(0x12345678, 0, 0, 100, 20, source_state=level4_kind20_state, source_trap_kind=20), level4_kind20_hash),
        (capture_trap(0x12345678, 0, 0, 100, 20, source_state=level5_kind20_state, source_trap_kind=20), level5_kind20_hash)]
    actorful_kind20_more_traces = [
        (capture_trap(0x12345678, 0, 0, 100, 20, source_state=level4_kind20_state,
            source_trap_kind=20, isolate_scheduler=False), level4_kind20_hash),
        (capture_trap(0x12345678, 0, 0, 100, 20, source_state=level5_kind20_state,
            source_trap_kind=20, isolate_scheduler=False), level5_kind20_hash)]
    level4_gas_state, level4_gas_hash = generated_trap_state(
        "episode-2-generated-level-generator-level4-alt-seed-20261106.json.gz", 4)
    level5_gas_state, level5_gas_hash = generated_trap_state(
        "episode-2-generated-level-generator-level5-alt-seed-20261101.json.gz", 5)
    actorful_kind13_level4_trace = capture_trap(0x12345678, 0, 0, 100, 13,
        source_state=level4_gas_state, source_trap_kind=13, isolate_scheduler=False)
    actorful_kind13_level5_trace = capture_trap(0x12345678, 0, 0, 100, 13,
        source_state=level5_gas_state, source_trap_kind=13, isolate_scheduler=False)
    actorful_kind13_level4_trace["generatedLevelSha256"] = level4_gas_hash
    actorful_kind13_level5_trace["generatedLevelSha256"] = level5_gas_hash
    for trace, generated_hash in kind15_more_traces + actorful_kind15_more_traces + kind20_more_traces + actorful_kind20_more_traces:
        trace["generatedLevelSha256"] = generated_hash
    actorful_kind13_trace["generatedLevelSha256"] = generator_state["resultSha256"]
    actorful_lightning_trace["generatedLevelSha256"] = natural_traps_state["resultSha256"]
    actorful_cold_trace["generatedLevelSha256"] = natural_traps_state["resultSha256"]
    actorful_kind15_trace["generatedLevelSha256"] = kind15_generator_state["resultSha256"]
    actorful_kind20_trace["generatedLevelSha256"] = natural_traps_state["resultSha256"]
    for trace in kind15_traces + [actorful_kind15_trace, natural_kind20_trace, natural_kind20_empty_mana_trace,
            actorful_kind20_trace] + kind20_mana_probes:
        trace["generatedLevelSha256"] = (
            kind15_generator_state["resultSha256"] if trace in kind15_traces or trace is actorful_kind15_trace else natural_traps_state["resultSha256"])

    trap_traces = [capture_trap(0x12345678, 0, 0, 100),
                   capture_trap(0x12345678, 255, 0, 100),
                   capture_trap(0x12345678, 0, 1, 100),
                   capture_trap(0x12345678, 0, 0, 1),
                   capture_trap(0x12345678, 0, 0, 100, 6),
                   capture_trap(0x12345678, 100, 0, 100, 6),
                   capture_trap(0x12345678, 0, 0, 1, 6),
                   capture_trap(0x12345678, 0, 0, 100, 2),
                   capture_trap(0x12345678, 100, 0, 100, 2),
                   capture_trap(0x12345678, 0, 1, 100, 2),
                   capture_trap(0x12345678, 0, 0, 1, 2),
                   capture_trap(0x12345678, 0, 0, 100, 7),
                   capture_trap(0x12345678, 100, 0, 100, 7),
                   capture_trap(0x12345678, 0, 1, 100, 7),
                   capture_trap(0x12345678, 0, 0, 1, 7),
                   capture_trap(0x12345678, 255, 0, 100, 1),
                   capture_trap(0x12345678, 0, 1, 100, 1),
                   capture_trap(0x12345678, 0, 0, 1, 1),
                   capture_trap(0x12345678, 0, 0, 100, 1, False),
                   capture_trap(0x12345678, 255, 0, 100, 1, False),
                   capture_trap(0x12345678, 0, 1, 100, 1, False),
                   capture_trap(1, 0, 0, 100, 1, False),
                   capture_trap(0x12345678, 0, 0, 100, 4),
                   capture_trap(0x12345678, 0, 0, 1, 4),
                   capture_trap(0x12345678, 0, 0, 100, 4, carried_weight=5000),
                   capture_trap(0x12345678, 0, 0, 100, 8),
                   capture_trap(0x12345678, 0, 0, 1, 8),
                   capture_trap(0x12345678, 0, 0, 100, 8, fire_resistance=1),
                   capture_trap(0x12345678, 0, 0, 100, 9),
                   capture_trap(0x12345678, 0, 0, 1, 9),
                   capture_trap(0x12345678, 0, 0, 100, 10),
                   capture_trap(0x12345678, 0, 0, 1, 10),
                   capture_trap(0x12345678, 0, 0, 100, 10, impact_resistance=1),
                   capture_trap(1, 0, 0, 100, 10),
                   capture_trap(0xda9e, 0, 0, 100, 10),
                   capture_trap(0x12345678, 0, 0, 100, 10, impact_resistance=2),
                   capture_trap(0x12345678, 0, 0, 100, 10, impact_resistance=-1),
                   capture_trap(0x12345678, 0, 0, 100, 3),
                   capture_trap(0x01010101, 0, 0, 100, 3),
                   capture_trap(0xdeadbeef, 0, 0, 100, 3),
                   capture_trap(0x0badc0de, 0, 0, 100, 3, source_state=transition["level4"]),
                   capture_trap(0x5eedf00d, 0, 0, 100, 3, source_state=transition["level5"]),
                   capture_trap(0, 0, 0, 100, 11, source_state=transition["level3"]),
                   capture_trap(0x01010101, 0, 0, 100, 11, source_state=transition["level3"]),
                   capture_trap(0x392456DE, 0, 0, 100, 11, source_state=transition["level3"]),
                   capture_trap(0x12345678, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x25, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x3cca, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x7978, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0xb62f, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x4, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x3cbb, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x797b, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0xb632, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x9, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x3cc0, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x7977, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0xb62e, 0, 0, 100, 21, source_state=transition["level3"]),
                   capture_trap(0x12345678, 0, 0, 100, 22, source_state=transition["level3"])]
    natural_kind22_trace = capture_trap(0x12345678, 0, 0, 100, 22,
                                        source_state=transition["level3"], natural_kind22=True)
    kind12_trace = capture_trap(0x12345678, 0, 0, 100, 12,
                                source_state=transition["level3"], source_trap_kind=12)
    actorful_kind12_trace = capture_trap(0x12345678, 0, 0, 100, 12,
        source_state=transition["level3"], source_trap_kind=12, isolate_scheduler=False)
    level4_kind12_state, level4_kind12_hash = generated_trap_state(
        "episode-2-generated-level-generator-level4-oracle.json.gz", 4)
    level5_kind12_state, level5_kind12_hash = generated_trap_state(
        "episode-2-generated-level-generator-level5-alt-seed-20261028.json.gz", 5)
    actorful_kind12_level4_trace = capture_trap(0x12345678, 0, 0, 100, 12,
        source_state=level4_kind12_state, source_trap_kind=12, isolate_scheduler=False)
    actorful_kind12_level5_trace = capture_trap(0x12345678, 0, 0, 100, 12,
        source_state=level5_kind12_state, source_trap_kind=12, isolate_scheduler=False)
    actorful_kind12_level4_trace["generatedLevelSha256"] = level4_kind12_hash
    actorful_kind12_level5_trace["generatedLevelSha256"] = level5_kind12_hash
    time_effect_trap_sources = [
        (14, 3, "episode-2-generated-level-generator-level3-alt-clock-oracle.json.gz"),
        (18, 3, "episode-2-generated-level-generator-level3-alt-seed-20261102.json.gz"),
        (14, 4, "episode-2-generated-level-generator-level4-oracle.json.gz"),
        (18, 4, "episode-2-generated-level-generator-level4-oracle.json.gz"),
        (14, 5, "episode-2-generated-level-generator-level5-alt-seed-20261104.json.gz"),
        (18, 5, "episode-2-generated-level-generator-level5-alt-seed-20261028.json.gz")]
    time_effect_trap_traces = []
    actorful_time_effect_trap_traces = []
    for effect_trap_kind, effect_trap_level, effect_generator in time_effect_trap_sources:
        effect_trap_state, effect_generator_hash = generated_trap_state(effect_generator, effect_trap_level)
        effect_trace = capture_trap(0x12345678, 0, 0, 100, effect_trap_kind,
            source_state=effect_trap_state, source_trap_kind=effect_trap_kind)
        effect_trace["generatedLevelSha256"] = effect_generator_hash
        time_effect_trap_traces.append(effect_trace)
        actorful_trace = capture_trap(0x12345678, 0, 0, 100, effect_trap_kind,
            source_state=effect_trap_state, source_trap_kind=effect_trap_kind, isolate_scheduler=False)
        actorful_trace["generatedLevelSha256"] = effect_generator_hash
        actorful_time_effect_trap_traces.append(actorful_trace)
    alternate_time_effect_trap_sources = [
        (14, 3, "episode-2-generated-level-generator-level3-alt-seed-20261103.json.gz"),
        (14, 3, "episode-2-generated-level-generator-level3-alt-seed-20261029.json.gz"),
        (14, 3, "episode-2-generated-level-generator-level3-alt-seed-20261102.json.gz"),
        (18, 4, "episode-2-generated-level-generator-level4-alt-seed-20261103.json.gz")]
    alternate_time_effect_trap_traces = []
    for effect_trap_kind, effect_trap_level, effect_generator in alternate_time_effect_trap_sources:
        effect_trap_state, effect_generator_hash = generated_trap_state(effect_generator, effect_trap_level)
        trace = capture_trap(0x12345678, 0, 0, 100, effect_trap_kind,
            source_state=effect_trap_state, source_trap_kind=effect_trap_kind, isolate_scheduler=False)
        trace["generatedLevelSha256"] = effect_generator_hash
        alternate_time_effect_trap_traces.append(trace)
    for trap_trace in trap_traces:
        trap_after = bytes.fromhex(trap_trace["dataSegment"])
        tx, ty, trap_object, trap_handle = trap_trace["trap"]
        trap_cell = 0x0CF2 + (ty * 64 + tx) * 3
        trap_result = next((item for item in trap_trace["allocations"] if item["handle"] == trap_handle), None)
        if trap_trace["trapKind"] not in (3, 11, 21, 22):
            assert trap_after[0x4E23] == tx and trap_after[0x4E22] == ty
        else:
            assert trap_after[0x4E23] < struct.unpack_from("<H", trap_after, 0x038A)[0]
            assert trap_after[0x4E22] < struct.unpack_from("<H", trap_after, 0x0388)[0]
        if trap_trace["trapKind"] not in (3, 11, 21, 22):
            expected_cell = (0x23, 0x02, trap_object) if trap_trace["trapKind"] == 5 else (
                (0x24, 0x02, trap_object) if trap_trace["trapKind"] == 8 else
                (0x25, 0x02, trap_object) if trap_trace["trapKind"] == 10 else (0x22, 0x03, trap_object))
            assert trap_after[trap_cell:trap_cell + 3] == bytes(expected_cell)
        expected_trap_state = (0 if trap_trace["trapKind"] == 5 else
                               1 if trap_trace["trapKind"] == 1 and not trap_trace["hidden"] else
                               0x80 if trap_trace["trapKind"] in (8, 10) else 0x80 | trap_trace["trapKind"])
        if trap_result is not None and trap_trace["trapKind"] not in (21, 22):
            assert bytes.fromhex(trap_result["hex"])[4] == expected_trap_state, (trap_trace["trapKind"], bytes.fromhex(trap_result["hex"])[4], expected_trap_state)
    for token in handler_hooks: cpu.hook_del(token)
    for token in branch_hooks: cpu.hook_del(token)
    for token in attack_hooks: cpu.hook_del(token)
    cpu.hook_del(random_hook)
finally:
    TRANSITION.write_bytes(original_transition)

assert all(trace["nativeReturn"] == 1 for trace in traces)
assert all(struct.unpack_from("<H", bytes.fromhex(trace["dataSegment"]), 0x0096)[0] == 5 for trace in traces)
result = dict(sourceSha256=SOURCE_HASH, transitionResultSha256=transition["resultSha256"],
              initial=initial, traces=traces, additionalLevelTraces=additional_level_traces,
              additionalLevelStates=additional_level_states,
              dueSequence=due_sequence, levelFourSequence=level_four_sequence,
              levelFourStairRoute=level_four_stair_route,
              levelFourAttackSource=level_four_attack_source, levelFourAttackVariants=attack_variants,
              stairApproachTrace=stair_approach_trace, trapTraces=trap_traces,
              instructionSlices={
                  "commonCreatureHandler": dict(segmentIndex=15, offset=0x15B0,
                      length=0x1961 - 0x15B0,
                      sha256=hashlib.sha256(segments[15]["original"][0x15B0:0x1961]).hexdigest()),
                  "trapDispatcher": dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
                      sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest())},
              emulator="Original CASTLE2 movement 1028:0000 runs for independent actions1..8 and an eight-move north/east/south/west loop from the direct native level-five stair-loader result, valid independent actions from captured level-three/four results, and one level-three move from (34,38) onto the recorded down stair at (35,38). No RNG return values are forced.",
              limitations=["Level3 was entered by direct loader arguments in the parent fixture and the stair-approach player is placed beside the stair; the trace establishes only the final move, not public level2 entry or the walk to the stair.",
                           "The movement cases use one captured state per generated floor; they do not establish other seeds, every floor cell or all actor paths."])
result["resultSha256"] = hashlib.sha256(
    json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
poison_gas_result = dict(sourceSha256=SOURCE_HASH,
    generatedLevelSha256=generator_state["resultSha256"],
    generatedLevelSha256ByLevel={"3": generator_state["resultSha256"],
        "4": level4_gas_hash, "5": level5_gas_hash},
    instructionSlice=dict(segmentIndex=5, offset=0, length=0x3E2,
        sha256=hashlib.sha256(segments[5]["original"][:0x3E2]).hexdigest()),
    trace=natural_kind13_trace,
    actorfulTrace=actorful_kind13_trace,
    actorfulLevel4Trace=actorful_kind13_level4_trace,
    actorfulLevel5Trace=actorful_kind13_level5_trace,
    limitations=["The isolated source map and kind-thirteen trap record are taken directly from native level-three generator output. Actorful cases use the generated maps at levels3,4,5 with their original schedulers. Native redraw changes unowned eight-byte handle 0x6040; managed replay keeps the source bytes and compares all gameplay data and other logical heap records."])
poison_gas_result["resultSha256"] = hashlib.sha256(
    json.dumps(poison_gas_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
POISON_GAS_OUTPUT.write_bytes(gzip.compress(json.dumps(poison_gas_result, separators=(",", ":")).encode(), mtime=0))
natural_traps_result = dict(sourceSha256=SOURCE_HASH,
    generatedLevelSha256=natural_traps_state["resultSha256"],
    instructionSlice=dict(segmentIndex=5, offset=0, length=0x3E2,
        sha256=hashlib.sha256(segments[5]["original"][:0x3E2]).hexdigest()),
    traces=[natural_lightning_trace, natural_cold_trace, actorful_lightning_trace, actorful_cold_trace],
    limitations=["All trap records are taken directly from the native generated level-three checkpoint. Isolated cases cover trap dispatch; actorful cases preserve the original scheduler and cover only the captured roster."])
natural_traps_result["resultSha256"] = hashlib.sha256(
    json.dumps(natural_traps_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
NATURAL_TRAPS_OUTPUT.write_bytes(gzip.compress(json.dumps(natural_traps_result, separators=(",", ":")).encode(), mtime=0))
kind15_result = dict(sourceSha256=SOURCE_HASH,
    generatedLevelSha256ByLevel={"3": kind15_generator_state["resultSha256"],
        "4": level4_kind15_hash, "5": level5_kind15_hash},
    instructionSlice=dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
        sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest()),
    traces=kind15_traces + [trace for trace, _ in kind15_more_traces] +
        [actorful_kind15_trace] + [trace for trace, _ in actorful_kind15_more_traces],
    limitations=["Each kind-fifteen trap and map is taken directly from the named native generated-floor checkpoint at levels3,4 and5. Each player starts adjacent to the trap and scheduled actors are isolated. The level-three cases also cover fire resistance and lethal cleanup; the separate map-interaction switch case that calls the floor loader is not entered by these trap-record cases."])
kind15_result["resultSha256"] = hashlib.sha256(
    json.dumps(kind15_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
KIND15_OUTPUT.write_bytes(gzip.compress(json.dumps(kind15_result, separators=(",", ":")).encode(), mtime=0))
kind20_result = dict(sourceSha256=SOURCE_HASH,
    generatedLevelSha256ByLevel={"3": natural_traps_state["resultSha256"],
        "4": level4_kind20_hash, "5": level5_kind20_hash},
    instructionSlice=dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
        sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest()),
    traces=[natural_kind20_trace, natural_kind20_empty_mana_trace] + kind20_mana_probes +
        [trace for trace, _ in kind20_more_traces] + [actorful_kind20_trace] +
        [trace for trace, _ in actorful_kind20_more_traces],
    limitations=["Each kind-twenty trap and map is taken directly from the named native generated-floor checkpoint at levels3,4 and5. Each player starts adjacent to the trap and scheduled actors are isolated; mana values0,1,2,5,8 and13 are captured on level3."])
kind20_result["resultSha256"] = hashlib.sha256(
    json.dumps(kind20_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
KIND20_OUTPUT.write_bytes(
    gzip.compress(json.dumps(kind20_result, separators=(",", ":")).encode(), mtime=0))
floor_result = dict(sourceSha256=SOURCE_HASH, baseFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    instructionSlice=dict(segmentIndex=5, offset=0, length=0x3E2,
        sha256=hashlib.sha256(segments[5]["original"][:0x3E2]).hexdigest()), trace=floor_object_trace)
floor_result["emptyContentsTrace"] = empty_floor_object_trace
floor_result["additionalTraces"] = additional_floor_object_traces
floor_result["resultSha256"] = hashlib.sha256(
    json.dumps(floor_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
FLOOR_OUTPUT.write_bytes(gzip.compress(json.dumps(floor_result, separators=(",", ":")).encode(), mtime=0))
kind22_result = dict(sourceSha256=SOURCE_HASH, baseFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    instructionSlice=dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
        sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest()),
    generatedLevelSha256=transition["level3"]["sha256"], trace=natural_kind22_trace,
    limitations=["The source trap is naturally present in the generated level-three map and the actor scheduler is preserved; the trap outcome and subsequent actor behavior remain an oracle capture, not a managed connection."])
kind22_result["resultSha256"] = hashlib.sha256(
    json.dumps(kind22_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
KIND22_OUTPUT = EVIDENCE / "episode-2-generated-kind22-trapdoor-oracle.json.gz"
KIND22_OUTPUT.write_bytes(gzip.compress(json.dumps(kind22_result, separators=(",", ":")).encode(), mtime=0))
kind12_result = dict(sourceSha256=SOURCE_HASH, baseFixtureSha256=BASE_FIXTURE_SHA256,
    instructionSlice=dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
        sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest()),
    generatedLevelSha256=transition["level3"]["sha256"], trace=kind12_trace,
    actorfulTrace=actorful_kind12_trace,
    actorfulLevel4Trace=actorful_kind12_level4_trace,
    actorfulLevel5Trace=actorful_kind12_level5_trace,
    generatedLevelSha256ByLevel={"3": transition["level3"]["sha256"],
        "4": level4_kind12_hash, "5": level5_kind12_hash},
    limitations=["Kind-twelve trap dispatch is captured on one generated map per level. Actorful cases preserve the captured actor rosters and establish only those source states."])
kind12_result["resultSha256"] = hashlib.sha256(
    json.dumps(kind12_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
KIND12_OUTPUT = EVIDENCE / "episode-2-generated-kind12-trap-oracle.json.gz"
KIND12_OUTPUT.write_bytes(gzip.compress(json.dumps(kind12_result, separators=(",", ":")).encode(), mtime=0))
time_effect_result = dict(sourceSha256=SOURCE_HASH, baseFixtureSha256=BASE_FIXTURE_SHA256,
    instructionSlice=dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
        sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest()),
    traces=time_effect_trap_traces,
    actorfulTraces=actorful_time_effect_trap_traces,
    alternateActorfulTraces=alternate_time_effect_trap_traces,
    limitations=["Kinds14 and18 are captured on selected generated maps at levels3,4,5 with isolated and original actor rosters; other seeds and expiry durations remain unproved."])
time_effect_result["resultSha256"] = hashlib.sha256(
    json.dumps(time_effect_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
TIME_EFFECT_OUTPUT = EVIDENCE / "episode-2-generated-time-effect-traps-oracle.json.gz"
TIME_EFFECT_OUTPUT.write_bytes(gzip.compress(json.dumps(time_effect_result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(actions=len(traces), additionalLevelActions=len(additional_level_traces), initialRecords=len(allocations),
                      resultSha256=result["resultSha256"], output=str(OUTPUT),
                      floorObjectFixtureSha256=hashlib.sha256(FLOOR_OUTPUT.read_bytes()).hexdigest(),
                      floorObjectOutput=str(FLOOR_OUTPUT),
                      kind22FixtureSha256=hashlib.sha256(KIND22_OUTPUT.read_bytes()).hexdigest(),
                      kind22Output=str(KIND22_OUTPUT)), indent=2))

"""Capture native CASTLE2 Search and its 600-unit scheduler on a generated level-five state."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_BX, UC_X86_REG_CS,
                               UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP,
                               UC_X86_REG_SS, UC_X86_REG_SI)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
TRANSITION = EVIDENCE / "episode-2-generated-level-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-search-oracle.json.gz"
NO_EFFECT_OUTPUT = EVIDENCE / "episode-2-generated-wizard-no-effect-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

movement = json.loads(gzip.decompress(MOVEMENT.read_bytes()))
transition_bytes = TRANSITION.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
    native = harness["native"]
    runtime = native["hook"].__globals__
    cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
    fixture = movement["initial"]
    data = bytes.fromhex(fixture["dataSegment"])
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base, data)
    heap = runtime["heap"]
    heap.clear()
    for item in fixture["allocations"]:
        handle, raw = item["handle"], bytes.fromhex(item["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        if pointer == 0 or len(raw) != item["length"] or pointer + len(raw) > 0x10000:
            raise AssertionError(("invalid captured local block", handle, pointer, len(raw)))
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)

    handlers = {0x0ED4: "dispatch", 0x1142: "default", 0x15B0: "common",
                0x1D60: "thief",
                0x1AA0: "type21", 0x1A34: "type20", 0x1B8E: "type97",
                0x200E: "type66", 0x2206: "type1", 0x2518: "type118",
                0x278C: "type119", 0x2A66: "type120", 0x2D50: "type121",
                0x3074: "type131", 0x34B2: "type136"}
    creature_segment = segments[15]
    handler_calls = []

    def capture_handler(uc, address, _size, _user):
        name = handlers.get(address - creature_segment["address"])
        if name is None:
            return
        sp = uc.reg_read(UC_X86_REG_SP)
        words = struct.unpack("<7H", uc.mem_read(base + sp, 14))
        handle = words[6]
        if handle not in heap:
            raise AssertionError(("scheduler references an absent local block", name, handle))
        pointer, length = heap[handle]
        record = bytes(uc.mem_read(base + pointer, length))
        handler_calls.append(dict(handler=name, mode=words[5], handle=handle,
            species=record[1], flags=struct.unpack_from("<H", record, 10)[0],
            clock=struct.unpack_from("<I", record, 14)[0], x=record[23], y=record[22],
            worldClock=struct.unpack_from("<I", uc.mem_read(base + 0x3D0A, 4))[0],
            rng=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0], recordHex=record.hex()))

    hooks = [cpu.hook_add(UC_HOOK_CODE, capture_handler,
        begin=creature_segment["address"] + offset, end=creature_segment["address"] + offset)
        for offset in handlers]
    dispatch_returns = []
    def capture_dispatch_return(uc, address, _size, _user):
        if address != creature_segment["address"] + 0x113F:
            return
        sp = uc.reg_read(UC_X86_REG_SP)
        args = struct.unpack("<7H", uc.mem_read(base + sp, 14))
        dispatch_returns.append(dict(ax=uc.reg_read(UC_X86_REG_AX), args=args,
            worldClock=struct.unpack_from("<I", uc.mem_read(base + 0x3D0A, 4))[0]))
    dispatch_return_hook = cpu.hook_add(UC_HOOK_CODE, capture_dispatch_return,
        begin=creature_segment["address"] + 0x113F, end=creature_segment["address"] + 0x113F)
    random_calls = []
    random_segment = segments[8]
    def capture_random(uc, address, _size, _user):
        if address != random_segment["address"] + 0x031A:
            return
        sp = uc.reg_read(UC_X86_REG_SP)
        bound = struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0]
        state = struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]
        random_calls.append(dict(bound=bound, state=state))
    random_hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
        begin=random_segment["address"] + 0x031A, end=random_segment["address"] + 0x031A)
    attack_calls = []
    def capture_descriptor_attack(uc, address, _size, _user):
        if address != creature_segment["address"] + 0x4204:
            return
        actor_pointer = uc.reg_read(UC_X86_REG_SI)
        record = bytes(uc.mem_read(base + actor_pointer, 42))
        index = record[19]
        offset = 34 + index * 4
        attack_calls.append(dict(species=record[1], descriptorIndex=index,
            descriptor=record[offset:offset + 4].hex(), actor=record.hex()))
    attack_hook = cpu.hook_add(UC_HOOK_CODE, capture_descriptor_attack,
        begin=creature_segment["address"] + 0x4204, end=creature_segment["address"] + 0x4204)
    spawn_scan_calls = []
    spawn_segment = segments[8]
    def capture_spawn_scan(uc, address, _size, _user):
        if address != spawn_segment["address"] + 0x072A:
            return
        sp = uc.reg_read(UC_X86_REG_SP)
        args = struct.unpack("<5H", uc.mem_read(base + sp, 10))
        spawn_scan_calls.append(dict(mode=args[2], xPointer=args[3], yPointer=args[4]))
    spawn_hook = cpu.hook_add(UC_HOOK_CODE, capture_spawn_scan,
        begin=spawn_segment["address"] + 0x072A, end=spawn_segment["address"] + 0x072A)
    hooks.append(spawn_hook)
    time_segment = segments[8]
    time_calls = []
    def capture_time_entry(uc, address, _size, _user):
        if address != time_segment["address"] + 0x10B6:
            return
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, raw, mode = struct.unpack("<4H", uc.mem_read(base + sp, 8))
        time_calls.append(dict(raw=raw, mode=mode,
            factor=struct.unpack_from("<H", uc.mem_read(base + 0x4E1A, 4), 0)[0],
            divisor=struct.unpack_from("<H", uc.mem_read(base + 0x4E1C, 2), 0)[0],
            returnIp=return_ip, returnCs=return_cs))
    def capture_time_return(uc, address, _size, _user):
        if address == time_segment["address"] + 0x10F6 and time_calls and "returnValue" not in time_calls[-1]:
            time_calls[-1]["returnValue"] = uc.reg_read(UC_X86_REG_AX)
    time_entry_hook = cpu.hook_add(UC_HOOK_CODE, capture_time_entry,
        begin=time_segment["address"] + 0x10B6, end=time_segment["address"] + 0x10B6)
    time_return_hook = cpu.hook_add(UC_HOOK_CODE, capture_time_return,
        begin=time_segment["address"] + 0x10F6, end=time_segment["address"] + 0x10F6)

    dispatcher = next(segment for segment in segments
        if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
    if len([segment for segment in segments
            if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555")]) != 1:
        raise AssertionError("C2 action dispatcher segment is ambiguous")
    runtime["next_handle"], runtime["next_pointer"] = fixture["nextHandle"], fixture["nextPointer"]
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    sp = 0xAFFA
    cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
    for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
            0xD000, 0xFFF0, 0xB000):
        raise AssertionError("native Search dispatcher did not return to its sentinel")

    after = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    baseline_summary = dict(
        startClock=struct.unpack_from("<I", data, 0x3D0A)[0],
        endClock=struct.unpack_from("<I", after, 0x3D0A)[0],
        actorTurns=len(handler_calls), randomCalls=len(random_calls),
        statusCalls=len(runtime["status_calls"]), userCalls=len(runtime["user_calls"]),
        allocationCount=len(allocations))
    before_allocations = fixture["allocations"]
    def state_digest(segment, blocks):
        digest = hashlib.sha256(segment)
        for block in blocks:
            digest.update(struct.pack("<HH", block["handle"], block["length"]))
            digest.update(bytes.fromhex(block["hex"]))
        return digest.hexdigest()
    result = dict(sourceSha256=SOURCE_HASH,
        inputSha256=state_digest(data, before_allocations),
        resultsSha256=state_digest(after, allocations),
        input=dict(dataSegment=data.hex(), allocations=before_allocations,
                   nextHandle=fixture["nextHandle"], nextPointer=fixture["nextPointer"]),
        result=dict(returnValue=cpu.reg_read(UC_X86_REG_AX), dataSegment=after.hex(),
                    allocations=allocations, nextHandle=runtime["next_handle"],
                    nextPointer=runtime["next_pointer"]),
        handlerCalls=handler_calls.copy(), randomCalls=random_calls.copy(),
        userCalls=runtime["user_calls"].copy(), statusCalls=runtime["status_calls"].copy(),
        limitations=["Actual C2 1020:04a4 action42 dispatch and 1028:16aa Search execute.",
                     "Level-three/four/five constructor states are replayed; no RNG values are forced.",
                     "Successful logical heap and UI imports use the existing native harness shims.",
                     "The baseline scan finds no eligible tile; synthetic tile probes below isolate native reveal outcomes with no actor roster and one scaled tick.",
                     "The wounded species-20 case starts from the native level-three Search input with its HP lowered by one and its growth timer cleared; RNG outputs are never forced.",
                     "These probes do not establish arbitrary scheduler coverage or natural hidden-tile placement."])
    scan_cases = []
    message_segment = segments[6]
    def capture_message(uc, address, _size, _user):
        if address != message_segment["address"] + 0x0298:
            return
        sp = uc.reg_read(UC_X86_REG_SP)
        mode, text_id = struct.unpack("<2H", uc.mem_read(base + sp + 4, 4))
        message_calls.append(dict(mode=mode, textId=text_id))
    message_calls = []
    message_hook = cpu.hook_add(UC_HOOK_CODE, capture_message,
        begin=message_segment["address"] + 0x0298, end=message_segment["address"] + 0x0298)
    # Seed the original RNG state so the real bounded draw succeeds/fails; never replace its return value.
    def next_random(state, bound):
        product = (state * 0x0DCD) & 0xFFFFFFFF
        low = product & 0xFFFF
        next_low = (low + 1) & 0xFFFF
        next_high = ((product >> 16) + (state & 0xFFFF) + (1 if low == 0xFFFF else 0)) & 0xFFFF
        return ((next_high * bound) >> 16), ((next_high << 16) | next_low)
    chance = struct.unpack_from("<b", data, 0x4DF3)[0] // 2 + 40
    seeds = {}
    for seed in range(0x10000):
        value, _ = next_random(seed, 100)
        if value < chance:
            seeds.setdefault("success", seed)
        else:
            seeds.setdefault("failure", seed)
        if len(seeds) == 2:
            break
    if len(seeds) != 2 or segments[17]["original"][0xF7 + 34 * 4] != 11:
        raise AssertionError("Could not establish category-11 tile and both original Search RNG outcomes")
    scan_specs = [("hidden-reveal", 34, 0x11, 0x23B), ("secret-terrain", 0x19, 0, 0x23C)]
    for name, terrain, flags, text_id in scan_specs:
        for outcome, seed in seeds.items():
            scan_data = bytearray(data)
            scan_data[0x4E1C:0x4E1E] = b"\0\0"  # 600 scaled by zero still advances one native tick.
            struct.pack_into("<I", scan_data, 0x4FCA, seed)
            cell = 0x0CF2 + ((32 - 1) * 64 + (59 - 1)) * 3
            scan_data[cell:cell + 3] = bytes((terrain, flags, 0))
            cpu.mem_write(base, bytes(0x10000))
            cpu.mem_write(base, bytes(scan_data))
            heap.clear()
            scan_before_allocations = []
            list_handle = struct.unpack_from("<H", scan_data, 0x4FD2)[0]
            for item in before_allocations:
                handle, raw = item["handle"], bytearray.fromhex(item["hex"])
                if handle == list_handle:
                    struct.pack_into("<H", raw, 0, 0)  # valid empty roster; native scheduler runs no actors.
                pointer = struct.unpack_from("<H", scan_data, handle)[0]
                heap[handle] = (pointer, len(raw))
                cpu.mem_write(base + pointer, bytes(raw))
                scan_before_allocations.append(dict(handle=handle, length=len(raw), hex=raw.hex()))
            runtime["next_handle"], runtime["next_pointer"] = fixture["nextHandle"], fixture["nextPointer"]
            runtime["user_calls"].clear(); runtime["status_calls"].clear(); message_calls.clear(); random_calls.clear()
            cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
            for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                                    (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                    (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
                cpu.reg_write(register, value)
            cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
            if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
                    0xD000, 0xFFF0, 0xB000):
                raise AssertionError(f"Native Search scan probe {name}/{outcome} failed to return")
            scan_after = bytes(cpu.mem_read(base, 0x10000))
            scan_allocations = [dict(handle=handle, length=length,
                hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                for handle, (pointer, length) in sorted(heap.items())]
            expected_value, expected_state = next_random(seed, 100)
            successful = expected_value < chance
            expected_tile = (terrain & 0xFF,
                flags & (0xEF if name == "hidden-reveal" and successful else 0xFF), 0)
            if name == "secret-terrain" and successful:
                expected_tile = (0x10, flags, 0)
            actual_tile = tuple(scan_after[cell:cell + 3])
            if actual_tile != expected_tile or struct.unpack_from("<I", scan_after, 0x4FCA)[0] != expected_state or \
                    [call["textId"] for call in message_calls] != ([text_id] if successful else []) or \
                    len(random_calls) != 1 or random_calls[0] != dict(bound=100, state=seed):
                raise AssertionError((name, outcome, actual_tile, expected_tile, message_calls, random_calls))
            scan_cases.append(dict(name=name, outcome=outcome, seed=seed, chance=chance, textId=text_id,
                input=dict(dataSegment=bytes(scan_data).hex(), allocations=scan_before_allocations),
                result=dict(dataSegment=scan_after.hex(), allocations=scan_allocations,
                    messageCalls=message_calls.copy(), userCalls=runtime["user_calls"].copy(),
                    statusCalls=runtime["status_calls"].copy(), randomCalls=random_calls.copy())))
    result["scanCases"] = scan_cases

    transition = json.loads(gzip.decompress(transition_bytes))
    level_cases = []
    for level in (3, 4):
        source = transition[f"level{level}"]
        level_data = bytes.fromhex(source["dataSegment"])
        cpu.mem_write(base, bytes(0x10000))
        cpu.mem_write(base, level_data)
        heap.clear()
        for item in source["allocations"]:
            handle, raw = item["handle"], bytes.fromhex(item["hex"])
            pointer = struct.unpack_from("<H", level_data, handle)[0]
            if pointer == 0 or len(raw) != item["length"] or pointer + len(raw) > 0x10000:
                raise AssertionError(("invalid generated-level Search block", level, handle, pointer, len(raw)))
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, raw)
        runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
        runtime["user_calls"].clear(); runtime["status_calls"].clear()
        handler_calls.clear(); dispatch_returns.clear(); random_calls.clear(); message_calls.clear(); time_calls.clear()
        cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
        for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
            cpu.reg_write(register, value)
        cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
        if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
                0xD000, 0xFFF0, 0xB000):
            raise AssertionError(f"Native level-{level} Search did not return to its sentinel")
        after = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        level_cases.append(dict(level=level,
            input=dict(dataSegment=level_data.hex(), allocations=source["allocations"],
                       nextHandle=source["nextHandle"], nextPointer=source["nextPointer"]),
            result=dict(dataSegment=after.hex(), allocations=after_allocations,
                        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                        returnValue=cpu.reg_read(UC_X86_REG_AX),
                        messageCalls=message_calls.copy(), statusCalls=runtime["status_calls"].copy(),
                        userCalls=runtime["user_calls"].copy(), randomCalls=random_calls.copy(),
                        timeCalls=time_calls.copy()),
            handlerCalls=handler_calls.copy(), dispatchReturns=dispatch_returns.copy()))
    result["levelCases"] = level_cases

    source = transition["level3"]
    growth_data = bytearray.fromhex(source["dataSegment"])
    growth_allocations = [dict(handle=item["handle"], length=item["length"], hex=item["hex"])
                          for item in source["allocations"]]
    growth_blocks = {item["handle"]: bytearray.fromhex(item["hex"]) for item in growth_allocations}
    actor_list = growth_blocks[struct.unpack_from("<H", growth_data, 0x4FD2)[0]]
    actor_count = struct.unpack_from("<H", actor_list, 0)[0]
    growth_actor = next(struct.unpack_from("<H", actor_list, 4 + index * 2)[0]
                        for index in range(actor_count)
                        if growth_blocks[struct.unpack_from("<H", actor_list, 4 + index * 2)[0]][1] == 20)
    actor = growth_blocks[growth_actor]
    if actor[2] != actor[4]:
        raise AssertionError("The captured species-20 growth probe must start at full health")
    actor[2] -= 1
    struct.pack_into("<H", actor, 30, 0)
    growth_allocations = [dict(handle=handle, length=len(raw), hex=raw.hex())
                          for handle, raw in sorted(growth_blocks.items())]
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base, bytes(growth_data))
    heap.clear()
    for handle, raw in growth_blocks.items():
        pointer = struct.unpack_from("<H", growth_data, handle)[0]
        if pointer == 0 or pointer + len(raw) > 0x10000:
            raise AssertionError(("invalid species-20 growth block", handle, pointer, len(raw)))
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, bytes(raw))
    runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    handler_calls.clear(); dispatch_returns.clear(); random_calls.clear(); message_calls.clear(); time_calls.clear()
    cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
    for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
            0xD000, 0xFFF0, 0xB000):
        raise AssertionError("Native species-20 Search did not return to its sentinel")
    growth_after = bytes(cpu.mem_read(base, 0x10000))
    growth_after_allocations = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    result["growthCases"] = [dict(
        name="wounded-species20", actorHandle=growth_actor,
        input=dict(dataSegment=bytes(growth_data).hex(), allocations=growth_allocations,
                   nextHandle=source["nextHandle"], nextPointer=source["nextPointer"]),
        result=dict(dataSegment=growth_after.hex(), allocations=growth_after_allocations,
                    nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                    returnValue=cpu.reg_read(UC_X86_REG_AX), messageCalls=message_calls.copy(),
                    statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
                    randomCalls=random_calls.copy()),
        handlerCalls=handler_calls.copy(), dispatchReturns=dispatch_returns.copy())]

    thief_source = transition["level3"]

    def capture_thief_common_handler(health, state_word=0, action_counter=0):
        thief_data = bytearray.fromhex(thief_source["dataSegment"])
        thief_blocks = {item["handle"]: bytearray.fromhex(item["hex"]) for item in thief_source["allocations"]}
        actor_list = thief_blocks[struct.unpack_from("<H", thief_data, 0x4FD2)[0]]
        actor_count = struct.unpack_from("<H", actor_list, 0)[0]
        thief_handle = next(struct.unpack_from("<H", actor_list, 4 + index * 2)[0]
                            for index in range(actor_count)
                            if thief_blocks[struct.unpack_from("<H", actor_list, 4 + index * 2)[0]][1] == 20)
        thief_actor = thief_blocks[thief_handle]
        thief_actor[1] = 0
        struct.pack_into("<H", thief_actor, 2, health)
        struct.pack_into("<I", thief_actor, 14, 50)
        struct.pack_into("<H", thief_actor, 30, state_word)
        struct.pack_into("<H", thief_actor, 32, action_counter)
        thief_allocations = [dict(handle=handle, length=len(raw), hex=raw.hex())
                             for handle, raw in sorted(thief_blocks.items())]
        cpu.mem_write(base, bytes(0x10000))
        cpu.mem_write(base, bytes(thief_data))
        heap.clear()
        for handle, raw in thief_blocks.items():
            pointer = struct.unpack_from("<H", thief_data, handle)[0]
            if pointer == 0 or pointer + len(raw) > 0x10000:
                raise AssertionError(("invalid C2 Thief probe block", handle, pointer, len(raw)))
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, bytes(raw))
        runtime["next_handle"], runtime["next_pointer"] = thief_source["nextHandle"], thief_source["nextPointer"]
        runtime["user_calls"].clear(); runtime["status_calls"].clear()
        handler_calls.clear(); dispatch_returns.clear(); random_calls.clear(); message_calls.clear(); time_calls.clear()
        cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
        for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
            cpu.reg_write(register, value)
        cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
        if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
                0xD000, 0xFFF0, 0xB000):
            raise AssertionError("Native C2 Thief Search did not return to its sentinel")
        thief_after = bytes(cpu.mem_read(base, 0x10000))
        thief_after_allocations = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        thief_record = next(item for item in thief_after_allocations if item["handle"] == thief_handle)
        return dict(name=f"thief-counter-{action_counter}-health{health}-state{state_word:04x}-common-handler", actorHandle=thief_handle,
            input=dict(dataSegment=bytes(thief_data).hex(), allocations=thief_allocations,
                       nextHandle=thief_source["nextHandle"], nextPointer=thief_source["nextPointer"]),
            result=dict(dataSegment=thief_after.hex(), allocations=thief_after_allocations,
                        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                        returnValue=cpu.reg_read(UC_X86_REG_AX), messageCalls=message_calls.copy(),
                        statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
                        randomCalls=random_calls.copy()),
            handlerCalls=handler_calls.copy(), dispatchReturns=dispatch_returns.copy(),
            finalActorHex=thief_record["hex"])

    result["thiefCases"] = [capture_thief_common_handler(30), capture_thief_common_handler(20),
                             capture_thief_common_handler(20, 0x80), capture_thief_common_handler(20, 0x200),
                             capture_thief_common_handler(20, action_counter=10)]
    selection_calls = []
    template_segment = segments[16]
    def capture_selection_lookup(uc, address, _size, _user):
        entry = None
        if address == creature_segment["address"] + 0x5578:
            entry = "species-table"
        elif address == template_segment["address"] + 0x0014:
            selection_calls.append(dict(function="template-index", index=uc.reg_read(UC_X86_REG_BX)))
        elif address == template_segment["address"] + 0x0019:
            offset = uc.reg_read(UC_X86_REG_SI)
            selection_calls.append(dict(function="template-offset", offset=offset,
                templateHex=bytes(uc.mem_read(template_segment["address"] + offset, 34)).hex()))
        if entry is not None:
            sp = uc.reg_read(UC_X86_REG_SP)
            stack = bytes(uc.mem_read(base + sp, 12))
            words = struct.unpack("<6H", stack)
            call = dict(function=entry, stackHex=stack.hex())
            if entry == "species-table":
                index = words[3]
                table_word = struct.unpack_from("<H", uc.mem_read(
                    creature_segment["address"] + 0x0C32 + index * 2, 2))[0]
                call.update(index=index, tableWord=table_word, selected=table_word & 0x3FFF)
            else:
                index = words[1]
                template_offset = struct.unpack_from("<H", uc.mem_read(
                    template_segment["address"] + 0x11B8 + index * 2, 2))[0]
                call.update(index=index, templateOffset=template_offset,
                            templateHex=bytes(uc.mem_read(template_segment["address"] + template_offset, 34)).hex())
            selection_calls.append(call)
    cpu.hook_add(UC_HOOK_CODE, capture_selection_lookup,
        begin=creature_segment["address"] + 0x5578, end=creature_segment["address"] + 0x5578)
    for offset in (0x0014, 0x0019):
        cpu.hook_add(UC_HOOK_CODE, capture_selection_lookup,
            begin=template_segment["address"] + offset, end=template_segment["address"] + offset)

    def capture_thief_healing(action, state_word, action_counter=4, health=20, rng_seed=None, mana=None, defense=None,
                              destination_x=28, block_adjacent_spawn=False, maximum_health=30):
        heal_data = bytearray.fromhex(thief_source["dataSegment"])
        heal_blocks = {item["handle"]: bytearray.fromhex(item["hex"]) for item in thief_source["allocations"]}
        actor_list = heal_blocks[struct.unpack_from("<H", heal_data, 0x4FD2)[0]]
        actor_count = struct.unpack_from("<H", actor_list, 0)[0]
        heal_handle = next(struct.unpack_from("<H", actor_list, 4 + index * 2)[0]
                           for index in range(actor_count)
                           if heal_blocks[struct.unpack_from("<H", actor_list, 4 + index * 2)[0]][1] == 20)
        heal_actor = heal_blocks[heal_handle]
        source_cell = 0x0CF2 + (heal_actor[22] * 64 + heal_actor[23]) * 3
        destination_y = 32
        destination_cell = 0x0CF2 + (destination_y * 64 + destination_x) * 3
        object_index = heal_data[source_cell + 2]
        if object_index == 0 or heal_data[destination_cell] == 0 or heal_data[destination_cell + 2] != 0:
            raise AssertionError("C2 Thief healing probe cannot place its actor at the captured adjacent floor cell")
        heal_data[source_cell + 2] = 0
        heal_data[destination_cell + 2] = object_index
        heal_actor[1] = 0
        struct.pack_into("<H", heal_actor, 2, health & 0xffff)
        struct.pack_into("<H", heal_actor, 4, maximum_health)
        heal_actor[10] |= 0x80
        heal_actor[21] = 0
        heal_actor[22], heal_actor[23] = destination_y, destination_x
        struct.pack_into("<I", heal_actor, 14, 50)
        struct.pack_into("<H", heal_actor, 30, state_word)
        struct.pack_into("<H", heal_actor, 32, action_counter)
        if rng_seed is not None:
            struct.pack_into("<I", heal_data, 0x4FCA, rng_seed)
        if mana is not None:
            struct.pack_into("<H", heal_data, 0x4E02, mana)
        if defense is not None:
            struct.pack_into("<H", heal_data, 0x4E14, defense)
        if block_adjacent_spawn:
            player_x, player_y = heal_data[0x4E23], heal_data[0x4E22]
            candidate = 0x0CF2 + (player_y * 64 + player_x + 1) * 3
            if (player_x, player_y, heal_data[candidate:candidate + 3]) != (29, 32, bytes((1, 2, 0))):
                raise AssertionError("C2 summon fallback probe lost its sole open adjacent floor cell")
            heal_data[candidate] = 0
        heal_allocations = [dict(handle=handle, length=len(raw), hex=raw.hex())
                            for handle, raw in sorted(heal_blocks.items())]
        cpu.mem_write(base, bytes(0x10000))
        cpu.mem_write(base, bytes(heal_data))
        heap.clear()
        for handle, raw in heal_blocks.items():
            pointer = struct.unpack_from("<H", heal_data, handle)[0]
            if pointer == 0 or pointer + len(raw) > 0x10000:
                raise AssertionError(("invalid C2 Thief healing block", handle, pointer, len(raw)))
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, bytes(raw))
        runtime["next_handle"], runtime["next_pointer"] = thief_source["nextHandle"], thief_source["nextPointer"]
        runtime["user_calls"].clear(); runtime["status_calls"].clear()
        handler_calls.clear(); dispatch_returns.clear(); random_calls.clear(); message_calls.clear(); time_calls.clear()
        selection_calls.clear(); attack_calls.clear(); spawn_scan_calls.clear()
        selector_loop = []
        selector_loop_hook = None
        if action == 0 and state_word & 0xFFF8 == 0 and action_counter == 4 and rng_seed == 0x4000:
            selector_segment = segments[8]
            def capture_empty_selector_loop(uc, address, _size, _user):
                if address != selector_segment["address"] + 0x1CB2:
                    return
                bp = uc.reg_read(UC_X86_REG_BP)
                if not selector_loop:
                    selector_loop.append(dict(offset=uc.reg_read(UC_X86_REG_IP),
                        arguments=struct.unpack("<2H", uc.mem_read(base + bp + 6, 4)),
                        stackPointer=uc.reg_read(UC_X86_REG_SP), startingBit=uc.reg_read(UC_X86_REG_SI),
                        randomState=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
                selector_loop[0]["entries"] = selector_loop[0].get("entries", 0) + 1
                selector_loop[0]["endingBit"] = uc.reg_read(UC_X86_REG_SI)
                if selector_loop[0]["entries"] == 17:
                    uc.emu_stop()
            selector_loop_hook = cpu.hook_add(UC_HOOK_CODE, capture_empty_selector_loop,
                begin=selector_segment["address"] + 0x1CB2, end=selector_segment["address"] + 0x1CB2)
        cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
        for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
            cpu.reg_write(register, value)
        cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
        if selector_loop_hook is not None:
            cpu.hook_del(selector_loop_hook)
            if not selector_loop or selector_loop[0]["arguments"] != (1, 0) or \
                    selector_loop[0]["entries"] != 17 or selector_loop[0]["startingBit"] != 1 or \
                    selector_loop[0]["endingBit"] != 0:
                raise AssertionError(f"C2 selector did not remain in the native zero-mask loop: {selector_loop}")
        elif (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
                0xD000, 0xFFF0, 0xB000):
            raise AssertionError("Native C2 Thief healing Search did not return to its sentinel")
        heal_after = bytes(cpu.mem_read(base, 0x10000))
        heal_after_allocations = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        name = f"adjacent-thief-healing-action{action}-counter{action_counter}-health{health}"
        if maximum_health != 30:
            name += f"-max{maximum_health}"
        case = dict(name=name, actorHandle=heal_handle,
            input=dict(dataSegment=bytes(heal_data).hex(), allocations=heal_allocations,
                       nextHandle=thief_source["nextHandle"], nextPointer=thief_source["nextPointer"]),
            result=dict(dataSegment=heal_after.hex(), allocations=heal_after_allocations,
                        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                        returnValue=cpu.reg_read(UC_X86_REG_AX), messageCalls=message_calls.copy(),
                        statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
                        randomCalls=random_calls.copy()),
            handlerCalls=handler_calls.copy(), dispatchReturns=dispatch_returns.copy(),
            descriptorAttacks=attack_calls.copy(),
            speciesSelectionCalls=selection_calls.copy(),
            spawnScanCalls=spawn_scan_calls.copy(),
            initialRng=struct.unpack_from("<I", heal_data, 0x4FCA)[0],
            finalActorHex=next(item["hex"] for item in heal_after_allocations if item["handle"] == heal_handle))
        if selector_loop:
            case["selectorLoop"] = selector_loop.copy()
        return case

    result["thiefHealCases"] = [
        capture_thief_healing(2, 4), capture_thief_healing(2, 0x14),
        capture_thief_healing(2, 4, 1), capture_thief_healing(2, 0x14, 9),
        capture_thief_healing(7, 0x80), capture_thief_healing(7, 0x94),
        capture_thief_healing(7, 0x80, 1), capture_thief_healing(7, 0x94, 9),
        capture_thief_healing(2, 4, health=8),
        capture_thief_healing(2, 4, health=-5),
        capture_thief_healing(7, 0x80, maximum_health=20000)]
    result["thiefTeleportCases"] = [capture_thief_healing(8, 0x100, health=8)]
    thief_action3 = capture_thief_healing(3, 8, health=20)
    thief_action3["name"] = "adjacent-thief-selector-action3-counter4-health20"
    thief_action3_distance_two = capture_thief_healing(3, 8, health=20, rng_seed=0x12345678,
                                                        destination_x=27)
    thief_action3_distance_two["name"] = "distance-two-thief-selector-action3-capability8-counter4-health20"
    result["thiefAction3Cases"] = [thief_action3, thief_action3_distance_two]
    thief_action3_no_effect = capture_thief_healing(3, 8, health=20, rng_seed=0)
    thief_action3_no_effect["name"] = "adjacent-thief-selector-action3-no-effect-seed00000000"
    result["thiefActionNoEffectCases"] = [
        thief_action3_no_effect,
        capture_thief_healing(8, 0x100, health=8, rng_seed=0),
        capture_thief_healing(9, 0x200, health=20, rng_seed=0),
        capture_thief_healing(2, 4, health=20, rng_seed=0),
        capture_thief_healing(7, 0x80, health=20, rng_seed=0)]
    for action, case in zip((3, 8, 9, 2, 7), result["thiefActionNoEffectCases"]):
        case["name"] = f"adjacent-thief-selector-action{action}-no-effect-seed00000000"
    thief_action9 = capture_thief_healing(9, 0x200, health=20)
    thief_action9["name"] = "adjacent-thief-selector-action9-counter4-health20"
    result["thiefAction9Cases"] = [thief_action9]
    thief_summons = []
    for action, state_word in ((10, 0x400), (11, 0x800)):
        case = capture_thief_healing(action, state_word, health=20)
        case["name"] = f"adjacent-wizard-selector-action{action}-counter4-health20"
        if action == 11:
            case["expectedSummonedSpecies"] = 74
            case["expectedSelectionIndices"] = [0, 74]
        thief_summons.append(case)
    for seed, expected_species, expected_indices in (
            (0x5678, 78, [0, 78]), (0x13579BDF, 78, [0, 78]),
            (0xDEADBEEF, 72, [0, 72]), (0x3CBE, 83, [0, 92, 83]),
            (0x3CCC, 74, [0, 74]), (0x3CCF, 73, [0, 73]),
            (0x3CC9, 75, [0, 75]), (0x3CC6, 76, [0, 76]),
            (0x3CC3, 77, [0, 77]), (0x3CBA, 79, [0, 79]),
            (0x3CCE, 80, [0, 80]), (0x3CCB, 81, [0, 81]),
            (0x3CC8, 82, [0, 82])):
        case = capture_thief_healing(11, 0x800, rng_seed=seed)
        case["name"] = f"adjacent-wizard-selector-action11-seed{seed:08x}-counter4-health20"
        source_data = bytes.fromhex(case["input"]["dataSegment"])
        result_data = bytes.fromhex(case["result"]["dataSegment"])
        source_roster = next(item for item in case["input"]["allocations"]
            if item["handle"] == struct.unpack_from("<H", source_data, 0x4FD2)[0])
        result_roster = next(item for item in case["result"]["allocations"]
            if item["handle"] == struct.unpack_from("<H", result_data, 0x4FD2)[0])
        old_count = struct.unpack_from("<H", bytes.fromhex(source_roster["hex"]), 0)[0]
        summoned_handle = struct.unpack_from("<H", bytes.fromhex(result_roster["hex"]), 4 + old_count * 2)[0]
        summoned = next(item for item in case["result"]["allocations"] if item["handle"] == summoned_handle)
        actual_species = bytes.fromhex(summoned["hex"])[1]
        if actual_species != expected_species:
            raise AssertionError(f"C2 group-nine summon seed {seed:08x} selected {actual_species}, expected {expected_species}")
        actual_indices = [call["index"] for call in case["speciesSelectionCalls"]
                          if call["function"] == "species-table"]
        if actual_indices != expected_indices:
            raise AssertionError(f"C2 group-nine summon seed {seed:08x} tried indices {actual_indices}, expected {expected_indices}")
        case["expectedSummonedSpecies"] = expected_species
        case["expectedSelectionIndices"] = expected_indices
        thief_summons.append(case)
    fallback_case = capture_thief_healing(11, 0x800, rng_seed=0x3CCC, block_adjacent_spawn=True)
    fallback_case["name"] = "adjacent-wizard-selector-action11-seed00003ccc-full-map-fallback-counter4-health20"
    fallback_case["expectedSummonedSpecies"] = 80
    fallback_case["expectedSelectionIndices"] = [0, 80]
    thief_summons.append(fallback_case)
    result["thiefSummonCases"] = thief_summons
    thief_bolts = [capture_thief_healing(4, 0x10, health=30),
        capture_thief_healing(4, 0x10, health=30, mana=0),
        capture_thief_healing(5, 0x20, health=30),
        capture_thief_healing(6, 0x40, health=30)]
    for action, case in zip((4, 4, 5, 6), thief_bolts):
        case["name"] = f"adjacent-wizard-bolt-action{action}-health30-mana{struct.unpack_from('<H', bytes.fromhex(case['input']['dataSegment']), 0x4E02)[0]}"
    result["thiefBoltCases"] = thief_bolts
    thief_no_cast = [capture_thief_healing(4, 0x10, health=30, rng_seed=0),
                     capture_thief_healing(4, 0x10, health=30, rng_seed=9, defense=300)]
    thief_no_cast[0]["name"] = "adjacent-wizard-bolt-no-cast-seed00000000"
    thief_no_cast[1]["name"] = "adjacent-wizard-bolt-no-cast-miss-seed00000009-defense0300"
    result["thiefNoCastCases"] = thief_no_cast

    slow_expiry_data = bytearray.fromhex(thief_action9["result"]["dataSegment"])
    slow_expiry_data[0x4D5B:0x4D5F] = bytes((1, 11, 4, 5))
    struct.pack_into("<H", slow_expiry_data, 0x4F1E, 1)
    cpu.mem_write(base, bytes(0x10000)); cpu.mem_write(base, bytes(slow_expiry_data))
    heap.clear()
    for item in thief_action9["result"]["allocations"]:
        handle, raw = item["handle"], bytes.fromhex(item["hex"])
        pointer = struct.unpack_from("<H", slow_expiry_data, handle)[0]
        heap[handle] = (pointer, len(raw)); cpu.mem_write(base + pointer, raw)
    runtime["status_calls"].clear(); runtime["user_calls"].clear()
    expiry_stack = 0xE000
    cpu.mem_write(base + expiry_stack, struct.pack("<HHHHH", 0xF000, 0xD000, 1, 0x4DEC, 0x4F1E))
    expiry_segment = segments[13]
    if expiry_segment["original"][0x02E4:0x02E8] != bytes.fromhex("1e589045"):
        raise AssertionError("C2 segment 13 no longer contains native 1068:02e4")
    for register, value in ((UC_X86_REG_CS, expiry_segment["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, expiry_stack)):
        cpu.reg_write(register, value)
    expiry_stop = base + 0xF000
    cpu.hook_add(UC_HOOK_CODE, lambda uc, address, _size, _user: uc.emu_stop() if address == expiry_stop else None)
    cpu.emu_start(expiry_segment["address"] + 0x02E4, expiry_stop, count=500000)
    if cpu.reg_read(UC_X86_REG_CS) != 0xD000 or cpu.reg_read(UC_X86_REG_IP) != 0xF000:
        raise AssertionError("native C2 calendar did not return after the Slow expiry probe")
    expiry_allocations = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    result["thiefSlowExpiryCases"] = [dict(name="slow-expiry-callback",
        input=dict(dataSegment=bytes(slow_expiry_data).hex(), allocations=thief_action9["result"]["allocations"]),
        result=dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=expiry_allocations,
            statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()))]

    slow_tick_data = bytearray.fromhex(thief_action9["result"]["dataSegment"])
    slow_tick_data[0x4D5B:0x4D5F] = bytes((1, 11, 4, 5))
    cpu.mem_write(base, bytes(0x10000)); cpu.mem_write(base, bytes(slow_tick_data))
    heap.clear()
    for item in thief_action9["result"]["allocations"]:
        handle, raw = item["handle"], bytes.fromhex(item["hex"])
        pointer = struct.unpack_from("<H", slow_tick_data, handle)[0]
        heap[handle] = (pointer, len(raw)); cpu.mem_write(base + pointer, raw)
    runtime["status_calls"].clear(); runtime["user_calls"].clear()
    cpu.mem_write(base + expiry_stack, struct.pack("<HHHHH", 0xF000, 0xD000, 1, 0x4DEC, 0x4F1E))
    for register, value in ((UC_X86_REG_CS, expiry_segment["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, expiry_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(expiry_segment["address"] + 0x02E4, expiry_stop, count=500000)
    if cpu.reg_read(UC_X86_REG_CS) != 0xD000 or cpu.reg_read(UC_X86_REG_IP) != 0xF000:
        raise AssertionError("native C2 expiry did not return after the Slow decrement probe")
    tick_allocations = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    result["thiefSlowTickCases"] = [dict(name="slow-decrements-without-expiring",
        input=dict(dataSegment=bytes(slow_tick_data).hex(), allocations=thief_action9["result"]["allocations"]),
        result=dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=tick_allocations,
            statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()))]

    cpu.mem_write(base, bytes(0x10000)); cpu.mem_write(base, bytes(slow_expiry_data))
    heap.clear()
    for item in thief_action9["result"]["allocations"]:
        handle, raw = item["handle"], bytes.fromhex(item["hex"])
        pointer = struct.unpack_from("<H", slow_expiry_data, handle)[0]
        heap[handle] = (pointer, len(raw)); cpu.mem_write(base + pointer, raw)
    runtime["status_calls"].clear(); runtime["user_calls"].clear()
    cpu.mem_write(base + expiry_stack, struct.pack("<HHHH", 0xF000, 0xD000, 1, 50))
    for register, value in ((UC_X86_REG_CS, time_segment["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, expiry_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(time_segment["address"] + 0x0BB6, expiry_stop, count=500000)
    if cpu.reg_read(UC_X86_REG_CS) != 0xD000 or cpu.reg_read(UC_X86_REG_IP) != 0xF000:
        raise AssertionError("native C2 time advancement did not return after the Slow day-tick probe")
    day_allocations = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    result["thiefSlowDayAdvanceCases"] = [dict(name="slow-expires-on-native-day-rollover",
        input=dict(dataSegment=bytes(slow_expiry_data).hex(), allocations=thief_action9["result"]["allocations"]),
        result=dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=day_allocations,
            statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()))]

    # Native 1040:072a mode5 fallback: the seeded scan starts on the player cell.
    spawn_data = bytearray.fromhex(fixture["dataSegment"])
    spawn_allocations = fixture["allocations"]
    spawn_seed = 0x79FE
    struct.pack_into("<I", spawn_data, 0x4FCA, spawn_seed)
    cpu.mem_write(base, bytes(0x10000)); cpu.mem_write(base, bytes(spawn_data))
    heap.clear()
    for allocation in spawn_allocations:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", spawn_data, handle)[0]
        heap[handle] = (pointer, len(raw)); cpu.mem_write(base + pointer, raw)
    spawn_segment = segments[8]
    scan_stack, x_pointer, y_pointer = 0xAFF0, 0xA000, 0xA002
    cpu.mem_write(base + scan_stack, struct.pack("<HHHHH", 0xFFF0, 0xD000, 5, x_pointer, y_pointer))
    random_calls.clear()
    for register, value in ((UC_X86_REG_CS, spawn_segment["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, scan_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(spawn_segment["address"] + 0x072A, 0xDFFF0, count=3_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
        raise AssertionError("native C2 mode-five full-map placement did not return")
    result["spawnModeFiveFallback"] = dict(
        input=dict(dataSegment=bytes(spawn_data).hex(), allocations=spawn_allocations, random=spawn_seed),
        result=dict(found=cpu.reg_read(UC_X86_REG_AX), x=struct.unpack("<H", cpu.mem_read(base + x_pointer, 2))[0],
                    y=struct.unpack("<H", cpu.mem_read(base + y_pointer, 2))[0],
                    random=struct.unpack_from("<I", cpu.mem_read(base + 0x4FCA, 4))[0],
                    randomBounds=[call["bound"] for call in random_calls]))

    cpu.hook_del(message_hook); cpu.hook_del(random_hook)
    for hook in hooks:
        cpu.hook_del(hook)
    cpu.hook_del(dispatch_return_hook); cpu.hook_del(time_entry_hook); cpu.hook_del(time_return_hook)
    no_effect_cases = result.pop("thiefActionNoEffectCases")
    selector_default_case = capture_thief_healing(0, 0, health=20, rng_seed=0)
    selector_default_case["name"] = "adjacent-wizard-random-selector-zero-roll-default-seed00000000"
    selector_loop_cases = []
    for state_word, health in [(state, 20) for state in range(4)] + [(state, 25) for state in range(8)]:
        case = capture_thief_healing(0, state_word, health=health, rng_seed=0x4000)
        case["name"] = f"adjacent-wizard-empty-selector-state{state_word:04x}-health{health}-seed00004000"
        selector_loop_cases.append(case)
    search_fixture = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0)
    OUTPUT.write_bytes(search_fixture)
    NO_EFFECT_OUTPUT.write_bytes(gzip.compress(json.dumps(dict(
        sourceSha256=SOURCE_HASH, searchFixtureSha256=hashlib.sha256(search_fixture).hexdigest(),
        cases=no_effect_cases, selectorLoopCases=selector_loop_cases,
        selectorDefaultCases=[selector_default_case]), separators=(",", ":")).encode(), mtime=0))
    print(json.dumps(dict(inputSha256=result["inputSha256"], resultsSha256=result["resultsSha256"],
        **baseline_summary,
        levelSearches=[dict(level=item["level"], handlerCalls=len(item["handlerCalls"]),
                            randomCalls=len(item["result"]["randomCalls"])) for item in level_cases]), indent=2))
finally:
    TRANSITION.write_bytes(transition_bytes)

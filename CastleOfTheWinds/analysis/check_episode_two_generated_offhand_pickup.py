"""Capture C2 command 0x3a for generated-floor single-item objects."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP,
                               UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-generated-offhand-pickup-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
FIXTURES = {
    3: "episode-2-generated-level-generator-oracle.json.gz",
    4: "episode-2-generated-level-generator-level4-oracle.json.gz",
    5: "episode-2-generated-level-generator-level5-oracle.json.gz",
    6: "episode-2-level-six-transition-episode-2.json.gz",
    7: "episode-2-level-seven-transition-episode-2.json.gz",
    8: "episode-2-level-seven-transition-episode-2.json.gz",
    9: "episode-2-level-seven-transition-episode-2.json.gz",
    10: "episode-2-level-seven-transition-episode-2.json.gz",
    11: "episode-2-level-eleven-transition-oracle.json.gz",
    12: "episode-2-level-twelve-transition-oracle.json.gz",
    13: "episode-2-level-twelve-to-thirteen-oracle.json.gz",
    14: "episode-2-level-thirteen-to-fourteen-oracle.json.gz",
    15: "episode-2-level-fourteen-to-fifteen-oracle.json.gz",
    16: "episode-2-level-fifteen-to-sixteen-oracle.json.gz",
    17: "episode-2-level-sixteen-to-seventeen-oracle.json.gz",
    18: "episode-2-level-seventeen-to-eighteen-oracle.json.gz",
    19: "episode-2-level-eighteen-to-nineteen-oracle.json.gz",
    20: "episode-2-level-nineteen-to-twenty-oracle.json.gz",
}
LEVEL_TEN_RESULT_HASH = "4a2e92da9e17f31cfc80eeea76b27fba45c009dec912d09a2e60e51c3cab7f49"
LEVEL_SIX_RESULT_HASH = "3ca3a0b90cf83f2d7b12ca4d898d776e9d67570032740aece2b7fde6b7b4e7e4"
LEVEL_ELEVEN_RESULT_HASH = "860f0c35b83f68de6445dd6a9da49ebbb34fa05f9bb0e1548e948a01c9f23b67"
LEVEL_TWELVE_RESULT_HASH = "5a11f60f603fc1810eba78a47fdc705697a06e1795436d10aab06a838a0b9bd0"
DEEP_STATE_HASHES = {
    13: "bd60dc40429c0b4e943369a0b3c22d14cbc9a0c89fcee554f871ed68cdb7fc0f",
    14: "ce91d7614771d9f3629cbfe4cdfac17b85c96ba8823c26db07f15c1b00c845ad",
    15: "6359192a1339a525431ce4a1c0a5d5ebd427d31f2d48176e00c66c4dfb4d1744",
    16: "144a10755133e95fabd3cc095d526161a236ccae0b2c4f8a1421cd27488b1da8",
    17: "75cf6694bcc2cbe356f116d43a03bf93cece9b620717b7b099ac6ed2dc12ffec",
    18: "89e299f445584a8957dc31b314b5181d2fbc7c25094e66b23df4c5ca1ef7b8c9",
    19: "c58380e45b73a13579153d6463742f3ca6abc201c42d541215a08ea314c3e2f0",
    20: "ed7d0c9079bed213f43e22e38e1b798fc65e7f94c4d72e23dbef41c58e8be9a0",
}

with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
cpu, base, segments, heap = native["cpu"], native["DATA_BASE"], native["segments"], native["heap"]
hooks = native["hook"].__globals__
assert hashlib.sha256(native["source"]).hexdigest() == SOURCE_HASH
cpu.mem_write(segments[26]["address"] + 0x049E, b"\xcb")

def named(item, data, extended_potions=False):
    if len(item) < 12 or struct.unpack_from("<H", item, 6)[0] != 0:
        return False
    kind, subtype = item[0], item[1]
    return (kind == 1 and len(item) >= 22 and subtype < (43 if extended_potions else 23) or
            kind == 2 and len(item) >= 22 and subtype < 39 and
                (subtype != 1 or (struct.unpack_from("<I", item, 16)[0] < 36 and
                 0x55C + struct.unpack_from("<I", item, 16)[0] * 12 < len(data) and
                 data[0x55C + struct.unpack_from("<I", item, 16)[0] * 12] != 0xFF)) or
            kind == 3 and len(item) >= 16 and subtype < 24 or
            kind == 4 and len(item) >= 16 and subtype < 17 or
            kind == 5 and len(item) >= 22 and subtype < 19 or
            kind == 12 and len(item) >= 22 and subtype < 18 or
            kind == 13 and subtype < 16 or kind == 14 and subtype < 15 or
            kind == 15 and subtype < 11)

def floor_items(data, records, width, height, extended_potions=False):
    result = []
    for y in range(height):
        for x in range(width):
            cell = 0x0CF4 + (y * 64 + x) * 3
            index = data[cell]
            if index == 0:
                continue
            object_handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
            obj = records.get(object_handle)
            if (obj is None or len(obj) != 8 or struct.unpack_from("<H", obj, 0)[0] != 0 or
                    obj[5] & 0xFC or obj[4] & 0x7F or struct.unpack_from("<H", obj, 6)[0] != 0):
                continue
            root = struct.unpack_from("<H", obj, 2)[0]
            container = records.get(root)
            if (container is None or len(container) != 45 or
                    struct.unpack_from("<HH", container, 36) != (1, 1)):
                continue
            item_handle = struct.unpack_from("<H", container, 43)[0]
            item = records.get(item_handle)
            if item is not None and named(item, data, extended_potions):
                result.append((y, x, index, object_handle, root, item_handle, item))
    return result

traces = []
for level, fixture_name in FIXTURES.items():
    fixture_path = EVIDENCE / fixture_name
    with gzip.open(fixture_path, "rt", encoding="utf-8") as stream:
        captured = json.load(stream)
    if level == 6:
        assert captured["sourceSha256"] == SOURCE_HASH and captured["resultSha256"] == LEVEL_SIX_RESULT_HASH
        state = captured["level6"]
        fixture = dict(resultSha256=state["sha256"], dataSegment=state["dataSegment"],
            allocations=state["allocations"], allocator=dict(nextHandle=state["nextHandle"], nextPointer=state["nextPointer"]))
    elif level in (7, 8, 9):
        assert captured["sourceSha256"] == SOURCE_HASH and captured["resultSha256"] == LEVEL_TEN_RESULT_HASH
        section = captured["level7"] if level == 7 else captured[f"level{level}Descent"]
        state = section["state"]
        fixture = dict(resultSha256=state["sha256"], dataSegment=state["dataSegment"],
            allocations=state["allocations"], allocator=dict(nextHandle=state["nextHandle"], nextPointer=state["nextPointer"]))
    elif level == 10:
        assert captured["sourceSha256"] == SOURCE_HASH and captured["resultSha256"] == LEVEL_TEN_RESULT_HASH
        output = captured["level10Descent"]["generationStages"]["output"]
        fixture = dict(resultSha256=LEVEL_TEN_RESULT_HASH, dataSegment=output["dataSegment"],
            allocations=output["allocations"], allocator=dict(nextHandle=output["nextHandle"], nextPointer=output["nextPointer"]))
    elif level in (11, 12):
        expected = LEVEL_ELEVEN_RESULT_HASH if level == 11 else LEVEL_TWELVE_RESULT_HASH
        assert captured["sourceSha256"] == SOURCE_HASH and captured["resultSha256"] == expected
        state = captured["state"]
        fixture = dict(resultSha256=state["sha256"], dataSegment=state["dataSegment"],
            allocations=state["allocations"], allocator=dict(nextHandle=state["nextHandle"], nextPointer=state["nextPointer"]))
    elif level in DEEP_STATE_HASHES:
        if level == 13:
            state = captured["stair"]["state"]
        elif level == 20:
            state = captured["result"]
        else:
            state = captured["state"]
        assert state["sha256"] == DEEP_STATE_HASHES[level]
        fixture = dict(resultSha256=state["sha256"], dataSegment=state["dataSegment"],
            allocations=state["allocations"], allocator=dict(nextHandle=state["nextHandle"], nextPointer=state["nextPointer"]))
    else:
        assert captured["sourceSha256"] == SOURCE_HASH and captured["setup"]["level"] == level
        fixture = captured
    data = bytearray.fromhex(fixture["dataSegment"])
    records = {allocation["handle"]: bytes.fromhex(allocation["hex"])
               for allocation in fixture["allocations"]}
    candidates = floor_items(data, records, data[0x38A], data[0x388], extended_potions=level >= 6)
    if not candidates:
        raise AssertionError(f"No supported single-item floor objects on generated level {level}.")
    if level == 10:
        actual = [(y, x, index, item[0], item[1]) for y, x, index, _, _, _, item in candidates]
        assert actual == [
            (2, 48, 11, 14, 2), (2, 49, 15, 1, 19), (4, 48, 14, 1, 8),
            (6, 21, 7, 1, 32), (17, 23, 4, 1, 2), (22, 52, 13, 1, 28),
            (33, 10, 17, 1, 25), (34, 44, 8, 13, 3), (39, 55, 18, 14, 0),
            (40, 10, 12, 12, 0), (43, 55, 6, 12, 0)], actual
    for y, x, index, object_handle, root, item_handle, item in candidates:
        case_data = bytearray(data)
        case_data[0x4E22], case_data[0x4E23] = y, x
        heap.clear()
        for allocation in fixture["allocations"]:
            handle = allocation["handle"]
            raw = bytes.fromhex(allocation["hex"])
            pointer = struct.unpack_from("<H", data, handle)[0]
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, raw)
        hooks["next_handle"] = fixture["allocator"]["nextHandle"]
        hooks["next_pointer"] = fixture["allocator"]["nextPointer"]
        cpu.mem_write(base, bytes(case_data))
        hooks["status_calls"].clear()
        hooks["user_calls"].clear()
        stack = 0xE000
        cpu.mem_write(base + stack, struct.pack("<HH", 0xFFF0, 0xD000))
        for register, value in ((UC_X86_REG_CS, segments[4]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[4]["address"] + 0x0E2E, 0xDFFF0, count=1_000_000)
        if cpu.reg_read(UC_X86_REG_IP) != 0xFFF0:
            raise AssertionError(f"generated level{level} offhand pickup did not return: ({y},{x})")
        after_data = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        trace = dict(name=f"level-{level}-object-{index}", level=level, constructorFixture=fixture_name,
            constructorResultSha256=fixture["resultSha256"], y=y, x=x, objectIndex=index,
            objectHandle=object_handle, floorList=root, itemHandle=item_handle,
            itemKind=item[0], itemSubtype=item[1], itemHex=item.hex(),
            before=dict(dataSegment=bytes(case_data).hex(), allocations=[
                dict(handle=handle, length=len(raw), hex=raw.hex()) for handle, raw in sorted(records.items())]),
            after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
            nativeReturn=cpu.reg_read(UC_X86_REG_AX), statusCalls=hooks["status_calls"].copy(),
            userCalls=hooks["user_calls"].copy())
        trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        traces.append(trace)

    if level == 10:
        y, x, index, object_handle, root, item_handle, item = candidates[0]
        destination = next((yy, xx) for yy in range(data[0x388]) for xx in range(data[0x38A])
            if (data[cell := 0x0CF2 + (yy * 64 + xx) * 3] in (0x10, 0x13) and
                (data[cell + 1] & 1) == 0 and data[cell + 2] == 0))
        destination_y, destination_x = destination
        case_data = bytearray(data)
        case_data[0x0CF4 + (y * 64 + x) * 3] = 0
        case_data[0x0CF4 + (destination_y * 64 + destination_x) * 3] = index
        case_data[0x4E22], case_data[0x4E23] = destination_y, destination_x
        heap.clear()
        for allocation in fixture["allocations"]:
            handle = allocation["handle"]
            raw = bytes.fromhex(allocation["hex"])
            pointer = struct.unpack_from("<H", data, handle)[0]
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, raw)
        hooks["next_handle"] = fixture["allocator"]["nextHandle"]
        hooks["next_pointer"] = fixture["allocator"]["nextPointer"]
        cpu.mem_write(base, bytes(case_data))
        hooks["status_calls"].clear()
        hooks["user_calls"].clear()
        stack = 0xE000
        cpu.mem_write(base + stack, struct.pack("<HH", 0xFFF0, 0xD000))
        for register, value in ((UC_X86_REG_CS, segments[4]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[4]["address"] + 0x0E2E, 0xDFFF0, count=1_000_000)
        assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0
        after_data = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        trace = dict(name=f"level-{level}-object-{index}-relocated", level=level,
            constructorFixture=fixture_name, constructorResultSha256=fixture["resultSha256"],
            y=destination_y, x=destination_x, objectIndex=index, objectHandle=object_handle,
            floorList=root, itemHandle=item_handle, itemKind=item[0], itemSubtype=item[1], itemHex=item.hex(),
            before=dict(dataSegment=bytes(case_data).hex(), allocations=[
                dict(handle=handle, length=len(raw), hex=raw.hex()) for handle, raw in sorted(records.items())]),
            after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
            nativeReturn=cpu.reg_read(UC_X86_REG_AX), statusCalls=hooks["status_calls"].copy(),
            userCalls=hooks["user_calls"].copy())
        trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        traces.append(trace)

code = segments[4]["original"][0x0E2E:0x0E2E + 306]
fixture = dict(sourceSha256=SOURCE_HASH, instructionSlice=dict(segmentIndex=4, offset=0x0E2E,
    length=len(code), sha256=hashlib.sha256(code).hexdigest()), traces=traces,
    emulator="Unicorn executes native CASTLE2 1020:0e2e against complete captured generated-floor states from levels3 through20.",
    limitations=["The player is placed directly on each captured item; route to the cell is outside this fixture.",
                 "Only generated single-item objects with supported C2 names and empty slot7 are captured from the sampled levels."])
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(output=str(OUTPUT), resultSha256=fixture["resultSha256"],
    traces=[dict(name=t["name"], itemKind=t["itemKind"], itemSubtype=t["itemSubtype"],
                 returned=t["nativeReturn"], statusCalls=t["statusCalls"]) for t in traces]), indent=2))

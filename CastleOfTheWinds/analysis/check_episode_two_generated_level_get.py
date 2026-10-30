"""Capture native C2 Get across the available level-thirteen to twenty constructor outputs."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-generated-level-thirteen-to-twenty-get-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
FIXTURES = {
    13: ("episode-2-level-twelve-to-thirteen-oracle.json.gz", ("stair", "state"), "bd60dc40429c0b4e943369a0b3c22d14cbc9a0c89fcee554f871ed68cdb7fc0f"),
    14: ("episode-2-level-thirteen-to-fourteen-oracle.json.gz", ("state",), "ce91d7614771d9f3629cbfe4cdfac17b85c96ba8823c26db07f15c1b00c845ad"),
    15: ("episode-2-level-fourteen-to-fifteen-oracle.json.gz", ("state",), "6359192a1339a525431ce4a1c0a5d5ebd427d31f2d48176e00c66c4dfb4d1744"),
    16: ("episode-2-level-fifteen-to-sixteen-oracle.json.gz", ("state",), "144a10755133e95fabd3cc095d526161a236ccae0b2c4f8a1421cd27488b1da8"),
    17: ("episode-2-level-sixteen-to-seventeen-oracle.json.gz", ("state",), "75cf6694bcc2cbe356f116d43a03bf93cece9b620717b7b099ac6ed2dc12ffec"),
    18: ("episode-2-level-seventeen-to-eighteen-oracle.json.gz", ("state",), "89e299f445584a8957dc31b314b5181d2fbc7c25094e66b23df4c5ca1ef7b8c9"),
    19: ("episode-2-level-eighteen-to-nineteen-oracle.json.gz", ("state",), "c58380e45b73a13579153d6463742f3ca6abc201c42d541215a08ea314c3e2f0"),
    20: ("episode-2-level-nineteen-to-twenty-oracle.json.gz", ("result",), "ed7d0c9079bed213f43e22e38e1b798fc65e7f94c4d72e23dbef41c58e8be9a0"),
}
PRESERVE = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz", "episode-2-floor-pickup-oracle.json.gz",
    "episode-2-floor-potion-amulet-get-oracle.json.gz", *[value[0] for value in FIXTURES.values()])]
saved = {path: path.read_bytes() for path in PRESERVE if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_floor_pickup.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)
    for path in PRESERVE:
        if path not in saved:
            path.unlink(missing_ok=True)

n = harness["n"]
cpu, segments, base = n["cpu"], n["segments"], n["DATA_BASE"]
allocator = n["hook"].__globals__
heap = allocator["heap"]
instruction = segments[4]["original"][0x0AF6:0x0AF6 + 820]
traces = []
for level, (fixture_name, state_path, expected_state_hash) in FIXTURES.items():
    transition_path = EVIDENCE / fixture_name
    transition_bytes = transition_path.read_bytes()
    transition = json.loads(gzip.decompress(transition_bytes))
    state = transition
    for key in state_path:
        state = state[key]
    assert state["sha256"] == expected_state_hash
    data = bytes.fromhex(state["dataSegment"])
    assert struct.unpack_from("<H", data, 0x0096)[0] == level
    records = {allocation["handle"]: bytes.fromhex(allocation["hex"])
               for allocation in state["allocations"]}
    floor_items, seen = [], set()
    for y in range(64):
        for x in range(64):
            index = data[0x0CF4 + (y * 64 + x) * 3]
            if index == 0 or index in seen:
                continue
            seen.add(index)
            object_handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
            map_object = records.get(object_handle, b"")
            if len(map_object) < 8:
                continue
            root_handle = struct.unpack_from("<H", map_object, 2)[0]
            root = records.get(root_handle, b"")
            if len(root) < 45 or struct.unpack_from("<H", root, 36)[0] == 0:
                continue
            count = struct.unpack_from("<H", root, 36)[0]
            item_handle = struct.unpack_from("<H", root, 43)[0]
            item = records.get(item_handle)
            if count == 1 and item is not None:
                floor_items.append((x, y, index, item_handle, item))
    assert floor_items, (level, "no native single-item floor records")
    for x, y, index, item_handle, item in floor_items:
        current = bytearray(data)
        current[0x4E22], current[0x4E23] = y, x
        cpu.mem_write(base, bytes.fromhex(state["dataSegment"]))
        heap.clear()
        for handle, raw in records.items():
            pointer = struct.unpack_from("<H", data, handle)[0]
            assert pointer != 0
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, raw)
        allocator["next_handle"], allocator["next_pointer"] = state["nextHandle"], state["nextPointer"]
        cpu.mem_write(base, bytes(current))
        before = dict(dataSegment=bytes(current).hex(), allocations=[
            dict(handle=handle, length=len(raw), hex=raw.hex()) for handle, raw in sorted(records.items())])
        stack = 0xE000
        cpu.mem_write(base + stack, struct.pack("<HH", 0xFFF0, 0xD000))
        for register, value in ((UC_X86_REG_CS, segments[4]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        n["status_calls"].clear()
        n["user_calls"].clear()
        cpu.emu_start(segments[4]["address"] + 0x0AF6, base + 0xFFF0, count=2_000_000)
        assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0 and cpu.reg_read(UC_X86_REG_AX) == 1
        after = dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
            dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())])
        trace = dict(name=f"level-{level}-{x}-{y}-kind-{item[0]}-subtype-{item[1]}-get", level=level,
                     x=x, y=y, objectIndex=index, itemHandle=item_handle, itemKind=item[0], itemSubtype=item[1],
                     transitionFixture=fixture_name, transitionFixtureSha256=hashlib.sha256(transition_bytes).hexdigest(),
                     constructorResultSha256=state["sha256"], before=before,
                     nativeReturn=cpu.reg_read(UC_X86_REG_AX), statusCalls=n["status_calls"].copy(), after=after,
                     instructionSlice=dict(segmentIndex=4, offset=0x0AF6, length=820,
                         sha256=hashlib.sha256(instruction).hexdigest()))
        assert len(trace["statusCalls"]) == 1 and trace["statusCalls"][0][0] in (0, 1), (trace["name"], trace["statusCalls"])
        if trace["statusCalls"][0][0] == 1:
            before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
            assert before_data[0x0CF2:0x3CF2] == after_data[0x0CF2:0x3CF2]
            assert before_data[0x4A66:0x4C66] == after_data[0x4A66:0x4C66]
            assert before_data[0x4E22:0x4E24] == after_data[0x4E22:0x4E24]
            assert before["allocations"] == after["allocations"]
        trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        traces.append(trace)
result_hash = hashlib.sha256(b"".join(bytes.fromhex(trace["resultSha256"]) for trace in traces)).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, traces=traces, resultSha256=result_hash,
              limitations=["Only single-item floor lists on the captured level13–20 constructor states are tested.",
                           "Native status mode1 refusals are preserved as explicit C# refusals; alternate seeds and other floor-list shapes remain untested."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(cases=len(traces), resultSha256=result_hash,
    compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    levels={level: sum(trace["level"] == level for trace in traces) for level in FIXTURES},
    outcomes=[(trace["name"], trace["statusCalls"][0]) for trace in traces]), indent=2))

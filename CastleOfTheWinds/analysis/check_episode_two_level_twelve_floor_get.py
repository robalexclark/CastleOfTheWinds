"""Capture native C2 Get for every collectable single-item floor record on the level-twelve constructor state."""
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
TRANSITION = EVIDENCE / "episode-2-level-twelve-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twelve-floor-get-oracle.json.gz"
preserve = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz", "episode-2-floor-pickup-oracle.json.gz", "episode-2-level-twelve-transition-oracle.json.gz",
    "episode-2-floor-potion-amulet-get-oracle.json.gz")]
saved = {path: path.read_bytes() for path in preserve if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_floor_pickup.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)
    for path in preserve:
        if path not in saved:
            path.unlink(missing_ok=True)

n = harness["n"]
cpu, segments, base = n["cpu"], n["segments"], n["DATA_BASE"]
allocator = n["hook"].__globals__
transition_bytes = TRANSITION.read_bytes()
transition = json.loads(gzip.decompress(transition_bytes))
state = transition["state"]
full_data = bytes.fromhex(state["dataSegment"])
data = bytes(full_data[:0x10000])
level = 12
assert struct.unpack_from("<H", data, 0x0096)[0] == level
records = {allocation["handle"]: bytes.fromhex(allocation["hex"]) for allocation in state["allocations"]}
floor_items = []
seen = set()
for y in range(64):
    for x in range(64):
        index = data[0x0CF4 + (y * 64 + x) * 3]
        if index == 0 or index in seen:
            continue
        seen.add(index)
        object_handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
        map_object = records.get(object_handle)
        if map_object is None or len(map_object) < 8:
            continue
        root_handle = struct.unpack_from("<H", map_object, 2)[0]
        root = records.get(root_handle)
        if root is None or len(root) < 45 or struct.unpack_from("<H", root, 36)[0] != 1:
            continue
        item_handle = struct.unpack_from("<H", root, 43)[0]
        item = records.get(item_handle)
        if item is not None:
            floor_items.append((x, y, index, item_handle, item))

heap = allocator["heap"]
instruction = segments[4]["original"][0x0AF6:0x0AF6 + 820]
traces = []
for x, y, index, item_handle, item in floor_items:
    current = bytearray(data)
    current[0x4E22], current[0x4E23] = y, x
    cpu.mem_write(base, full_data)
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
        dict(handle=handle, length=length,
             hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])
    trace = dict(name=f"level-twelve-{x}-{y}-kind-{item[0]}-subtype-{item[1]}-get", level=level,
                 x=x, y=y, objectIndex=index, itemKind=item[0], itemSubtype=item[1], itemHandle=item_handle,
                 transitionFixtureSha256=hashlib.sha256(transition_bytes).hexdigest(),
                 transitionResultSha256=transition["resultSha256"], constructorResultSha256=state["sha256"],
                 before=before, nativeReturn=cpu.reg_read(UC_X86_REG_AX),
                 statusCalls=n["status_calls"].copy(), after=after,
                 instructionSlice=dict(segmentIndex=4, offset=0x0AF6, length=820,
                     sha256=hashlib.sha256(instruction).hexdigest()))
    assert trace["statusCalls"] and trace["statusCalls"][0][0] in (0, 1), (trace["name"], trace["statusCalls"])
    if trace["statusCalls"][0][0] == 1:
        before_data = bytes.fromhex(before["dataSegment"])
        after_data = bytes.fromhex(after["dataSegment"])
        assert before_data[0x0CF2:0x3CF2] == after_data[0x0CF2:0x3CF2]
        assert before_data[0x4A66:0x4C66] == after_data[0x4A66:0x4C66]
        assert before_data[0x4E22:0x4E24] == after_data[0x4E22:0x4E24]
        assert before["allocations"] == after["allocations"]
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)
result_hash = hashlib.sha256(b"".join(bytes.fromhex(trace["resultSha256"]) for trace in traces)).hexdigest()
result = dict(sourceSha256=hashlib.sha256(n["source"]).hexdigest(), traces=traces,
              resultSha256=result_hash,
              limitations=["The native level-twelve constructor state is tested for single-item floor records whose native Get status is successful; three carried containers refuse with capacity/weight messages.",
                           "Other level-twelve floor-list shapes and levels13–20 remain untested."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(cases=len(traces), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      messages=[(trace["name"], trace["statusCalls"]) for trace in traces]), indent=2))

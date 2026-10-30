"""Capture C2 generated-floor movement across a pending player-effect expiry."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-expiry-movement-oracle.json.gz"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path in GENERATED:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

with gzip.open(SOURCE, "rt") as source_file:
    source = json.load(source_file)
assert source["sourceSha256"] == hashlib.sha256(native["source"]).hexdigest()
world = source["additionalLevelStates"]["3"]
world_data = bytes.fromhex(world["dataSegment"])
records = {item["handle"]: bytes.fromhex(item["hex"]) for item in world["allocations"]}
cpu, heap, segments, base = native["cpu"], native["heap"], native["segments"], native["DATA_BASE"]
allocator = native["hook"].__globals__
stop, stop_selector = native["WORLD_STOP"], native["movement_selector"]
order = []
actor_positions = []
actor_clocks = []
expiry_clock = []
scheduler_entries = []

def trace(_cpu, address, _size, _user):
    if address == segments[15]["address"] + 0x0ED4:
        order.append("actor")
        actor_positions.append([cpu.mem_read(base + 0x4E23, 1)[0], cpu.mem_read(base + 0x4E22, 1)[0]])
        actor_clocks.append(struct.unpack("<I", cpu.mem_read(base + 0x3D0A, 4))[0])
    elif address == segments[13]["address"] + 0x0332:
        order.append("expiry")
        expiry_clock.append(struct.unpack("<I", cpu.mem_read(base + 0x3D0A, 4))[0])

for segment, offset in ((15, 0x0ED4), (13, 0x0332)):
    cpu.hook_add(UC_HOOK_CODE, trace, begin=segments[segment]["address"] + offset,
                 end=segments[segment]["address"] + offset)

def scheduler_trace(_cpu, address, _size, _user):
    if address == segments[8]["address"] + 0x0BB6:
        scheduler_entries.append(struct.unpack("<I", cpu.mem_read(base + 0x3D0A, 4))[0])
cpu.hook_add(UC_HOOK_CODE, scheduler_trace, begin=segments[8]["address"] + 0x0BB6,
             end=segments[8]["address"] + 0x0BB6)

def call(segment_index, offset, arguments):
    stack = 0xF000
    cpu.mem_write(base + stack, struct.pack("<HH" + "H" * len(arguments), stop, stop_selector, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xF800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0, count=3_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (
        stop_selector, stop, stack + 4 + 2 * len(arguments))
    return cpu.reg_read(UC_X86_REG_AX)

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
                allocations=[dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())])

traces = []
effects = ((3, 0xFFFA, 0x4E14), (35, 0xFFFF, 0x4A1E), (36, 0xFFFF, 0x4A20),
           (37, 0xFFFF, 0x4A22), (62, 0xFFFF, 0x4A34), (93, 0xFFFF, 0x4A48))
cases = [(actors, effect_type, pending_effect)
         for effect_type, _parameter, _counter in effects
         for actors, pending_effect in ((False, False), (True, False))]
cases.extend((actors, effect_type, True) for effect_type, _parameter, _counter in effects
             for actors in (False, True))
for actors, effect_type, pending_effect in cases:
    parameter, counter = next((parameter, counter) for kind, parameter, counter in effects if kind == effect_type)
    cpu.mem_write(base, world_data)
    heap.clear()
    for handle, raw in records.items():
        pointer = struct.unpack_from("<H", world_data, handle)[0]
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"] = max(heap) + 2
    allocator["next_pointer"] = (max(pointer + length for pointer, length in heap.values()) + 15) & ~15
    assert allocator["next_pointer"] < 0xE000
    cpu.mem_write(base + 0x4D5B, bytes((5, 11, 4, 9)))
    cpu.mem_write(base + 0x4F1E, struct.pack("<HHHHH", 1, effect_type, parameter, 0, 0))
    cpu.mem_write(base + counter, struct.pack("<H", 6 if effect_type == 3 else (2 if pending_effect else 1)))
    cpu.mem_write(base + 0x4DEC, bytes(2))
    if not actors:
        cpu.mem_write(base + 0x4FD2, bytes(2))
    if pending_effect:
        assert call(13, 0, [0, 0, parameter, effect_type, 2, 0x4DEC, 0x4F1E]) == 1
        pending = struct.unpack("<H", cpu.mem_read(base + 0x4DEC, 2))[0]
        assert pending in heap
    before = snapshot()
    order.clear(); actor_positions.clear(); native["status_calls"].clear(); native["user_calls"].clear()
    result = call(5, 0, [3])
    after = snapshot()
    assert result == 1 and struct.unpack("<H", cpu.mem_read(base + 0x4DEC, 2))[0] == 0
    assert order.count("expiry") == 1 and (not actors or order.index("actor") < order.index("expiry"))
    assert all(position == [30, 32] for position in actor_positions)
    traces.append(dict(actors=actors, pending=pending_effect, effectType=effect_type, action=3, before=before, after=after, nativeReturn=result,
                       statusCalls=native["status_calls"].copy(), order=order.copy(), actorPositions=actor_positions.copy()))

# A captured generated spike trap shares the player move's day-boundary path.
def trap_trace(_cpu, address, _size, _user):
    if address == segments[14]["address"] + 0x0C64:
        order.append("trap")
        trap_clock.append(dict(clock=struct.unpack("<I", cpu.mem_read(base + 0x3D0A, 4))[0],
                               calendar=bytes(cpu.mem_read(base + 0x4D5B, 4)).hex(),
                               position=list(cpu.mem_read(base + 0x4E22, 2))))
cpu.hook_add(UC_HOOK_CODE, trap_trace, begin=segments[14]["address"] + 0x0C64,
             end=segments[14]["address"] + 0x0C64)
for actors in (False, True):
    cpu.mem_write(base, world_data)
    heap.clear()
    for handle, raw in records.items():
        pointer = struct.unpack_from("<H", world_data, handle)[0]
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"] = max(heap) + 2
    allocator["next_pointer"] = (max(pointer + length for pointer, length in heap.values()) + 15) & ~15
    cpu.mem_write(base + 0x4E22, bytes((10, 20)))
    cpu.mem_write(base + 0x4D5B, bytes((5, 11, 4, 9)))
    cpu.mem_write(base + 0x4F1E, struct.pack("<HHHHH", 1, 35, 0xFFFF, 0, 0))
    cpu.mem_write(base + 0x4A1E, struct.pack("<H", 2))
    if not actors:
        cpu.mem_write(base + 0x4FD2, bytes(2))
    before = snapshot()
    order.clear(); actor_positions.clear(); actor_clocks.clear(); expiry_clock.clear(); trap_clock = []
    native["status_calls"].clear(); native["user_calls"].clear()
    result = call(5, 0, [3])
    after = snapshot()
    traces.append(dict(actors=actors, pending=False, effectType=35, trap=True, trapKind=5, trapPosition=[21, 10], action=3, before=before, after=after,
                       nativeReturn=result, statusCalls=native["status_calls"].copy(), order=order.copy(), actorPositions=actor_positions.copy(),
                       actorClocks=actor_clocks.copy(), trapClock=trap_clock.copy(), expiryClock=expiry_clock.copy()))
    trap_trace = traces[-1]
    assert trap_trace["order"][0] == "trap" and trap_trace["order"][-1] == "expiry"
    assert trap_trace["trapClock"] == [dict(clock=1, calendar="050b0409", position=[10, 21])]
    assert trap_trace["expiryClock"] == [26]
    assert (not actors or trap_trace["order"].count("actor") == 8 and
            all(position == [21, 10] for position in trap_trace["actorPositions"]) and
            trap_trace["actorClocks"] == [26] * 8)
    assert trap_trace["statusCalls"] == [[0, "You are hit by falling rocks!"],
                                         [1, "You feel less resistant to Fire!"]]

for trap_kind in (1, 2, 3, 4, 6, 7, 8, 9, 10):
    trap_source = next(trace for trace in source["trapTraces"]
                       if trace["trapKind"] == trap_kind and trace["health"] == 100)
    trap_data = bytes.fromhex(trap_source["sourceDataSegment"])
    trap_records = {item["handle"]: bytes.fromhex(item["hex"])
                    for item in trap_source["sourceAllocations"]}
    cpu.mem_write(base, trap_data)
    heap.clear()
    for handle, raw in trap_records.items():
        pointer = struct.unpack_from("<H", trap_data, handle)[0]
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"] = trap_source["sourceNextHandle"]
    allocator["next_pointer"] = trap_source["sourceNextPointer"]
    global_blocks = allocator["global_blocks"]
    global_blocks.clear()
    for block in trap_source["sourceGlobalAllocations"]:
        global_blocks[block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
    allocator["next_global_handle"][0] = trap_source["sourceNextGlobalHandle"]
    allocator["next_global_offset"][0] = trap_source["sourceNextGlobalOffset"]
    allocator["next_global_segment"][0] = trap_source["sourceNextGlobalSegment"]
    cpu.mem_write(base + 0x4D5B, bytes((5, 11, 4, 9)))
    cpu.mem_write(base + 0x4F1E, struct.pack("<HHHHH", 1, 35, 0xFFFF, 0, 0))
    cpu.mem_write(base + 0x4A1E, struct.pack("<H", 1))
    before = snapshot()
    order.clear(); actor_positions.clear(); actor_clocks.clear(); expiry_clock.clear(); trap_clock = []
    native["status_calls"].clear(); native["user_calls"].clear()
    result = call(5, 0, [3])
    after = snapshot()
    assert struct.unpack("<H", cpu.mem_read(base + 0x4F1E, 2))[0] == 0, (trap_kind, result, order)
    assert struct.unpack("<H", cpu.mem_read(base + 0x4A1E, 2))[0] == 0
    assert order[0] == "trap" and order[-1] == "expiry" and expiry_clock == [26]
    traces.append(dict(actors=False, pending=False, effectType=35, trap=True, trapKind=trap_kind,
                       trapPosition=trap_source["trap"][:2],
                       action=3, before=before, after=after, nativeReturn=result,
                       statusCalls=native["status_calls"].copy(), order=order.copy(), actorPositions=[],
                       actorClocks=[], trapClock=trap_clock.copy(), expiryClock=expiry_clock.copy()))

for lethal_source in (trace for trace in source["trapTraces"] if trace["health"] == 1):
    lethal_data = bytes.fromhex(lethal_source["sourceDataSegment"])
    lethal_records = {item["handle"]: bytes.fromhex(item["hex"])
                      for item in lethal_source["sourceAllocations"]}
    for actors in (False, True):
        cpu.mem_write(base, lethal_data)
        heap.clear()
        for handle, raw in lethal_records.items():
            pointer = struct.unpack_from("<H", lethal_data, handle)[0]
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, raw)
        scheduler_handle = struct.unpack_from("<H", lethal_data, 0x4FD2)[0]
        if actors:
            scheduler_pointer = heap[scheduler_handle][0]
            scheduler_record = records[scheduler_handle]
            heap[scheduler_handle] = (scheduler_pointer, len(scheduler_record))
            cpu.mem_write(base + scheduler_pointer, scheduler_record)
        allocator["next_handle"] = lethal_source["sourceNextHandle"]
        allocator["next_pointer"] = lethal_source["sourceNextPointer"]
        global_blocks = allocator["global_blocks"]
        global_blocks.clear()
        for block in lethal_source["sourceGlobalAllocations"]:
            global_blocks[block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
            cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
        allocator["next_global_handle"][0] = lethal_source["sourceNextGlobalHandle"]
        allocator["next_global_offset"][0] = lethal_source["sourceNextGlobalOffset"]
        allocator["next_global_segment"][0] = lethal_source["sourceNextGlobalSegment"]
        cpu.mem_write(base + 0x4D5B, bytes((5, 11, 4, 9)))
        cpu.mem_write(base + 0x4F1E, struct.pack("<HHHHH", 1, 35, 0xFFFF, 0, 0))
        cpu.mem_write(base + 0x4A1E, struct.pack("<H", 1))
        before = snapshot()
        order.clear(); actor_positions.clear(); actor_clocks.clear(); expiry_clock.clear(); scheduler_entries.clear(); trap_clock = []
        native["status_calls"].clear(); native["user_calls"].clear()
        result = call(5, 0, [lethal_source["action"]])
        after = snapshot()
        assert bytes.fromhex(after["dataSegment"])[0x4FCE] == 4, (lethal_source["trapKind"], actors)
        assert order == (["trap", "actor"] if actors else ["trap"]), (lethal_source["trapKind"], actors, order)
        assert not expiry_clock and len(scheduler_entries) == 1
        traces.append(dict(actors=actors, pending=False, effectType=35, trap=True,
                           trapKind=lethal_source["trapKind"], trapPosition=lethal_source["trap"][:2],
                           lethal=True, action=lethal_source["action"], before=before, after=after,
                           nativeReturn=result, statusCalls=native["status_calls"].copy(), order=order.copy(),
                           actorPositions=actor_positions.copy(), actorClocks=actor_clocks.copy(),
                           trapClock=trap_clock.copy(), expiryClock=expiry_clock.copy(),
                           schedulerEntries=scheduler_entries.copy()))

slices = []
for segment, offset, length in ((5, 0, 990), (8, 0x0BB6, 922), (13, 0x02E4, 78),
                                (13, 0x0332, 173), (14, 0x0C64, 0x1A23 - 0x0C64)):
    raw = segments[segment]["original"][offset:offset + length]
    slices.append(dict(segmentIndex=segment, offset=offset, length=length, sha256=hashlib.sha256(raw).hexdigest()))
result = dict(sourceSha256=source["sourceSha256"], inputFixtureSha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
              instructionSlices=slices, traces=traces,
              limitations=["Uses synthetic current and pending player effects over the captured level-three world.",
                           "Trap rollover covers nonlethal kinds1-10 and lethal kinds1,2,4-10 with active Fire; other lethal effect combinations remain unverified.",
                           "Original movement and scheduler execute; Win16 memory and presentation calls use the existing harness shims."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      actorDispatches=[trace["order"].count("actor") for trace in traces]), indent=2))

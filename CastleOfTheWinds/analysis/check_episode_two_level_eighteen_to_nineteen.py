"""Capture CASTLE2's recorded level-eighteen down stair and level-nineteen constructor."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-seventeen-to-eighteen-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-eighteen-to-nineteen-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "c8eb28bd98c7128212be885278901a37ccc96544666e5dfaefa3dccfd7c8d9da":
    raise AssertionError("Level-eighteen source fixture changed; review this probe before reuse.")
source_fixture = json.loads(gzip.decompress(source_bytes))
source = source_fixture["state"]
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
data = bytearray.fromhex(source["dataSegment"])
cpu.mem_write(base, bytes(data))
globals_["heap"].clear()
globals_["global_blocks"].clear()
for allocation in source["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    globals_["heap"][handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
for allocation in source["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    globals_["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"], globals_["next_pointer"] = source["nextHandle"], source["nextPointer"]
globals_["next_global_handle"][0] = source["nextGlobalHandle"]
globals_["next_global_offset"][0] = source["nextGlobalOffset"]
globals_["next_global_segment"][0] = source["nextGlobalSegment"]
harness["reusable_local_blocks"].clear()

stair_descriptor = 0x3DA2 + 18 * 36
down_entry = next((index for index in range(7)
                   if data[stair_descriptor + index * 4 + 2] == 19), None)
if down_entry is None:
    raise AssertionError("The native level-eighteen descriptor has no level-nineteen stair.")
stair_y, stair_x = data[stair_descriptor + down_entry * 4:stair_descriptor + down_entry * 4 + 2]
cell = 0x0CF2 + (stair_y * 64 + stair_x) * 3
if data[cell] != 0x13 or data[cell + 2] != 0:
    raise AssertionError("The recorded level-eighteen down stair no longer matches its map cell.")
data[0x4E22], data[0x4E23] = stair_y, stair_x
cpu.mem_write(base, bytes(data))
positioned_source = native["capture"]()

stages = {}
special_room_calls = []
room_item_factory_calls = []
pending_room_items = {}
container_population = {}
floor_item_population_output = {}
trap_population_input = {}
room_end = {}
room_iterations = []
random_call_sites = []
def capture_stage(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    name = {0x0C6C: "input", 0x0A10: "output"}.get(offset)
    if name is None:
        return
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    stages[name] = dict(dataSegment=current.hex(), allocations=allocations,
                        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

def capture_special_room_call(uc, _address, _size, _user):
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<8H", uc.mem_read(base + sp, 16))
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    digest = hashlib.sha256()
    digest.update(current[:0x6000])
    for allocation in allocations:
        digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        digest.update(bytes.fromhex(allocation["hex"]))
    special_room_calls.append(dict(returnIp=words[0], arguments=list(words[2:]),
                                   random=struct.unpack_from("<I", current, 0x4FCA)[0],
                                   nextHandle=globals_["next_handle"],
                                   logicalSha256=digest.hexdigest(), dataSegment=current.hex(),
                                   allocations=allocations))

def capture_special_room_return(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    call = next((entry for entry in reversed(special_room_calls)
                 if entry["returnIp"] == offset and "result" not in entry), None)
    if call is None:
        return
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    call["result"] = dict(dataSegment=current.hex(), allocations=allocations,
                          nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

base_room_result = {}
def capture_base_room_return(uc, _address, _size, _user):
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    base_room_result.update(dataSegment=current.hex(), allocations=allocations,
                            nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

def capture_container_population_input(uc, _address, _size, _user):
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    container_population["input"] = dict(dataSegment=current.hex(), allocations=allocations,
                                         nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
                                         random=struct.unpack_from("<I", current, 0x4FCA)[0])

def capture_container_population_output(uc, _address, _size, _user):
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    container_population["output"] = dict(dataSegment=current.hex(), allocations=allocations,
                                          nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
                                          random=struct.unpack_from("<I", current, 0x4FCA)[0])

def capture_population_stage(target):
    def capture(uc, _address, _size, _user):
        current = bytes(uc.mem_read(base, 0x10000))
        allocations = [dict(handle=handle, length=length,
                            hex=bytes(uc.mem_read(base + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(globals_["heap"].items())]
        target.update(dataSegment=current.hex(), allocations=allocations,
                      nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
                      random=struct.unpack_from("<I", current, 0x4FCA)[0])
    return capture

def capture_room_end(uc, _address, _size, _user):
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    room_end.update(dataSegment=current.hex(), allocations=allocations,
                    nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
                    random=struct.unpack_from("<I", current, 0x4FCA)[0])

def capture_room_iteration(uc, address, _size, _user):
    current = bytes(uc.mem_read(base, 0x10000))
    room_iterations.append(dict(offset=address - native["segments"][7]["address"],
                                random=struct.unpack_from("<I", current, 0x4FCA)[0],
                                mapSha256=hashlib.sha256(current[0x0CF2:0x3CF2]).hexdigest()))

def capture_random_call_site(uc, _address, _size, _user):
    sp = uc.reg_read(UC_X86_REG_SP)
    return_ip, return_segment, bound = struct.unpack("<3H", uc.mem_read(base + sp, 6))
    current = bytes(uc.mem_read(base + 0x4FCA, 4))
    random_call_sites.append(dict(returnIp=return_ip, returnSegment=return_segment, bound=bound,
                                  state=struct.unpack("<I", current)[0]))

item_factory_segment = next(segment for segment in native["segments"]
                            if segment["original"][0x07C0:0x07C5] == bytes.fromhex("1e58904555"))
def capture_item_factory(uc, address, _size, _user):
    if address != item_factory_segment["address"] + 0x07C0:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<6H", uc.mem_read(base + sp, 12))
    current = bytes(uc.mem_read(base, 0x10000))
    if struct.unpack_from("<H", current, 0x0096)[0] != 19:
        return
    call = dict(returnSegment=words[1], returnIp=words[0], arguments=list(words[2:]),
                randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0],
                nextHandle=globals_["next_handle"], handlesBefore=set(globals_["heap"]))
    room_item_factory_calls.append(call)
    return_address = words[1] * 16 + words[0]
    hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_item_factory_return,
                              begin=return_address, end=return_address))
    pending_room_items.setdefault((words[1], words[0]), []).append(call)

def capture_item_factory_return(uc, address, _size, _user):
    return_segment = uc.reg_read(UC_X86_REG_CS)
    return_ip = uc.reg_read(native["UC_X86_REG_IP"])
    calls = pending_room_items.get((return_segment, return_ip))
    if not calls:
        return
    call = calls.pop()
    if not calls:
        del pending_room_items[(return_segment, return_ip)]
    current = bytes(uc.mem_read(base, 0x10000))
    call.update(result=uc.reg_read(native["UC_X86_REG_AX"]),
                randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0],
                nextHandle=globals_["next_handle"],
                newAllocations=[dict(handle=handle, length=length,
                                     hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                for handle, (pointer, length) in sorted(globals_["heap"].items())
                                if handle not in call["handlesBefore"]])
    call.pop("handlesBefore")

hooks = [cpu.hook_add(UC_HOOK_CODE, capture_stage,
                      begin=native["segments"][7]["address"] + offset,
                      end=native["segments"][7]["address"] + offset)
         for offset in (0x0C6C, 0x0A10)]
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_special_room_call,
                          begin=native["segments"][7]["address"] + 0x21C4,
                          end=native["segments"][7]["address"] + 0x21C4))
for offset in (0x252D, 0x0E3B):
    hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_special_room_return,
                              begin=native["segments"][7]["address"] + offset,
                              end=native["segments"][7]["address"] + offset))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_base_room_return,
                          begin=native["segments"][7]["address"] + 0x0DF2,
                          end=native["segments"][7]["address"] + 0x0DF2))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_container_population_input,
                          begin=native["segments"][7]["address"] + 0x1DA4,
                          end=native["segments"][7]["address"] + 0x1DA4))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_room_end,
                          begin=native["segments"][7]["address"] + 0x0EE7,
                          end=native["segments"][7]["address"] + 0x0EE7))
for offset in (0x0E00, 0x0ED9):
    hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_room_iteration,
                              begin=native["segments"][7]["address"] + offset,
                              end=native["segments"][7]["address"] + offset))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_container_population_output,
                          begin=native["segments"][7]["address"] + 0x1033,
                          end=native["segments"][7]["address"] + 0x1033))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_population_stage(floor_item_population_output),
                          begin=native["segments"][7]["address"] + 0x1036,
                          end=native["segments"][7]["address"] + 0x1036))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_population_stage(trap_population_input),
                          begin=native["segments"][7]["address"] + 0x1F24,
                          end=native["segments"][7]["address"] + 0x1F24))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_item_factory,
                          begin=item_factory_segment["address"] + 0x07C0,
                          end=item_factory_segment["address"] + 0x07C0))
random_segment = next(segment for segment in native["segments"]
                      if segment["original"][0x031A:0x0321] == bytes.fromhex("1e589045558bec"))
hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_random_call_site,
                          begin=random_segment["address"] + 0x031A,
                          end=random_segment["address"] + 0x031A))
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    trace = native["stop_transition_trace"]()
    for hook in hooks:
        cpu.hook_del(hook)
result = native["capture"]()
result_data = bytes.fromhex(result["dataSegment"])
if struct.unpack_from("<H", result_data, 0x0096)[0] != 19 or set(stages) != {"input", "output"}:
    raise AssertionError(f"The native level-eighteen down stair reached level {struct.unpack_from('<H', result_data, 0x0096)[0]} with stages {list(stages)}.")
fixture = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
               nativeSourceSha256=native["native"]["SOURCE_HASH"], source=source,
               positionedSource=positioned_source, stair=dict(index=down_entry, x=stair_x, y=stair_y),
               trace=trace, generationStages=stages, specialRoomCalls=special_room_calls,
               baseRoomResult=base_room_result, roomItemFactoryCalls=[{key: value for key, value in call.items() if key != "handlesBefore"} for call in room_item_factory_calls],
               roomEnd=room_end, roomIterations=room_iterations,
               containerPopulation=container_population,
               randomCallSites=random_call_sites,
               floorItemPopulationOutput=floor_item_population_output,
               trapPopulationInput=trap_population_input, state=result,
               limits=["Uses the native level-eighteen constructor result and its recorded first down-stair descriptor.",
                       "Player coordinates are set to the recorded stair; native walking reachability is not established.",
                       "Captures the original level-nineteen stair transition and constructor for this one input."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=result["sha256"], stair=fixture["stair"],
                      stages=list(stages), specialRoomCalls=len(special_room_calls),
                      roomItemFactoryCalls=len(room_item_factory_calls),
                      containerPopulation={name: dict(random=hex(stage["random"]), nextHandle=hex(stage["nextHandle"]))
                                           for name, stage in container_population.items()},
                      roomEnd=dict(random=hex(room_end["random"]), nextHandle=hex(room_end["nextHandle"])),
                      roomIterations=len(room_iterations),
                      randomCallSites=len(random_call_sites),
                      randomCalls=len(trace["randomCalls"]),
                      handlerCalls=len(trace["handlerCalls"]), allocations=len(result["allocations"])), indent=2))

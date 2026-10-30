"""Capture the native level-nineteen route from the ninth frontier to the level-twenty stair."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE, UC_HOOK_MEM_WRITE
from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_IP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-nineteen-ninth-route-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-nineteen-down-stair-route-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
source_hash = "c5082128bb54dd4f3e5bb140a1946c2f55210e49dfac94618fa498ad35af6c27"
if hashlib.sha256(source_bytes).hexdigest() != source_hash:
    raise AssertionError("Level-nineteen ninth-route fixture changed; review this probe before reuse.")
source_fixture = json.loads(gzip.decompress(source_bytes))
constructor_output = EVIDENCE / "episode-2-level-eighteen-to-nineteen-oracle.json.gz"
constructor_bytes = constructor_output.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        constructor = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_eighteen_to_nineteen.py"))
finally:
    constructor_output.write_bytes(constructor_bytes)
harness, native = constructor["harness"], constructor["harness"]["native"]
reusable_local_blocks = harness["reusable_local_blocks"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]

def restore(state):
    data = bytes.fromhex(state["sourceData"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in state["sourceAllocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        globals_["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in state["sourceGlobalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = state["source"]["nextHandle"], state["nextPointer"]
    globals_["next_global_handle"][0] = state["nextGlobalHandle"]
    globals_["next_global_offset"][0] = state["nextGlobalOffset"]
    globals_["next_global_segment"][0] = state["nextGlobalSegment"]
    reusable_local_blocks[:] = state["reusableLocalBlocks"]

def fingerprint(state):
    digest = hashlib.sha256()
    for allocation in state["allocations"]:
        digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        digest.update(bytes.fromhex(allocation["hex"]))
    return dict(dataSha256=hashlib.sha256(bytes.fromhex(state["dataSegment"])[:0x6000]).hexdigest(),
                heapSha256=digest.hexdigest(), nextHandle=state["nextHandle"])

state = source_fixture
restore(state)
source_data = bytes.fromhex(state["sourceData"])
if struct.unpack_from("<H", source_data, 0x0096)[0] != 19:
    raise AssertionError("The ninth-route source is not level nineteen.")
descriptor = 0x3DA2 + 19 * 36
stairs = [(source_data[descriptor + i * 4], source_data[descriptor + i * 4 + 1])
          for i in range(7) if source_data[descriptor + i * 4 + 2] == 20]
if not stairs:
    raise AssertionError("The level-nineteen descriptor has no down stair to level twenty.")
target_y, target_x = stairs[0]
actions = [1, 1, 1, 2] + [3] * 17 + [4]
directions = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))
steps = []
for index, action in enumerate(actions, 1):
    before = native["capture"]()
    before_data = bytes.fromhex(before["dataSegment"])
    origin = (before_data[0x4E23], before_data[0x4E22])
    dx, dy = directions[action - 1]
    expected = origin[0] + dx, origin[1] + dy
    minimum_sp = [0x10000]
    def track_stack(uc, _address, _size, _user):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
    rng_writes = []
    def track_rng_write(uc, _access, address, size, value, _user):
        if address <= base + 0x4fca < address + size or base + 0x4fca <= address < base + 0x4fce:
            rng_writes.append(dict(cs=uc.reg_read(UC_X86_REG_CS), ip=uc.reg_read(UC_X86_REG_IP),
                                   old=bytes(uc.mem_read(base + 0x4fca, 4)).hex(), size=size, value=value))
    hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    rng_hook = cpu.hook_add(UC_HOOK_MEM_WRITE, track_rng_write)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
        cpu.hook_del(hook)
        cpu.hook_del(rng_hook)
    after = native["capture"]()
    data = bytes.fromhex(after["dataSegment"])
    player = data[0x4E23], data[0x4E22]
    if player != expected:
        raise AssertionError(f"Native route did not move at step {index}: {origin}->{expected}, got {player}.")
    actors = [allocation for allocation in after["allocations"]
              if len(bytes.fromhex(allocation["hex"])) in (38, 42, 46, 50) and
              bytes.fromhex(allocation["hex"])[1] in (24, 119, 121)]
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), player=player,
                      worldClock=struct.unpack_from("<I", data, 0x3D0A)[0],
                      dataSegment=data[:0x6000].hex(),
                      allocations=after["allocations"],
                      rngWrites=rng_writes,
                      observedActors=actors,
                      state=fingerprint(after), trace=trace,
                      statusDelta=after["statusCalls"][len(before["statusCalls"]):],
                      minimumStackPointer=minimum_sp[0]))
    print(f"native route step {index}/{len(actions)}: action {action}, player {player}", flush=True)
if (steps[-1]["player"][1], steps[-1]["player"][0]) != (target_y, target_x):
    raise AssertionError("The captured route did not reach the descriptor's first level-twenty stair.")

result = dict(sourceSha256=source_hash, nativeSourceSha256=native["native"]["SOURCE_HASH"],
              source=state["source"], sourceData=state["sourceData"],
              sourceAllocations=state["sourceAllocations"], sourceGlobalAllocations=state["sourceGlobalAllocations"],
              nextPointer=state["nextPointer"], nextGlobalHandle=state["nextGlobalHandle"],
              nextGlobalOffset=state["nextGlobalOffset"], nextGlobalSegment=state["nextGlobalSegment"],
              reusableLocalBlocks=state["reusableLocalBlocks"], start=(source_data[0x4E23], source_data[0x4E22]),
              target=(target_x, target_y), targetDescriptor=(target_y, target_x, 20), actions=actions,
              steps=steps, final=fingerprint(native["capture"]()),
              limits=["Captures one native movement route from the exact eighth-move level-nineteen source to its first level-twenty stair.",
                      "Other level-nineteen inputs, routes and later actions are not established."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      start=result["start"], target=result["target"], actions=actions, steps=len(steps)), indent=2))

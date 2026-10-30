"""Capture the native 600-tick action queued by a generated-floor Glob."""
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
MOVE_FIXTURE = EVIDENCE / "episode-2-glob-player-move-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-glob-wait-oracle.json.gz"
move_bytes = MOVE_FIXTURE.read_bytes()
move = json.loads(gzip.decompress(move_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_glob_player_move.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
heap = runtime["heap"]
heap.clear()
source_data = bytes.fromhex(move["result"]["dataSegment"])
assert struct.unpack_from("<HH", source_data, 0x023A) == (0x39, 600)
cpu.mem_write(base, source_data)
for allocation in move["result"]["allocations"]:
    handle = allocation["handle"]
    record = bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", source_data, handle)[0]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, record)
runtime["next_handle"] = move["result"]["nextHandle"]
runtime["next_pointer"] = move["result"]["nextPointer"]
runtime["status_calls"].clear()
runtime["user_calls"].clear()
entered, actor_turns, attacks, random_calls, hit_rolls, random_move_runs = [], [], [], [], [], []
current_actor = None
open_random_move = None
pending_candidate = None
def trace(uc, _address, _size, _user):
    global current_actor, open_random_move, pending_candidate
    cs, ip = uc.reg_read(UC_X86_REG_CS), uc.reg_read(UC_X86_REG_IP)
    if cs == segments[4]["address"] >> 4 and 0x04A4 <= ip < 0x0884:
        entered.append((4, ip))
    if cs == segments[8]["address"] >> 4 and 0x0BB6 <= ip < 0x0F52:
        entered.append((8, ip))
    if cs == segments[15]["address"] >> 4 and 0x200E <= ip < 0x217E:
        entered.append((15, ip))
    if cs == segments[15]["address"] >> 4 and ip == 0x0ED4:
        sp = uc.reg_read(UC_X86_REG_SP)
        handle = struct.unpack_from("<H", uc.mem_read(base + sp + 12, 2))[0]
        pointer, length = heap[handle]
        actor = bytes(uc.mem_read(base + pointer, length))
        data = bytes(uc.mem_read(base, 0x10000))
        current_actor = dict(handle=handle, species=actor[1])
        actor_turns.append(dict(clock=struct.unpack_from("<I", data, 0x3D0A)[0], handle=handle,
            species=actor[1], x=actor[23], y=actor[22], flags=struct.unpack_from("<H", actor, 10)[0],
            due=struct.unpack_from("<I", actor, 14)[0]))
    if cs == segments[15]["address"] >> 4 and ip == 0x3672:
        handle = current_actor["handle"]
        pointer, length = heap[handle]
        actor = bytes(uc.mem_read(base + pointer, length))
        origin_cell = 0x0CF2 + (actor[22] * 64 + actor[23]) * 3
        open_random_move = dict(handle=handle, species=actor[1], x=actor[23], y=actor[22],
            originTerrain=uc.mem_read(base + origin_cell, 1)[0],
            due=struct.unpack_from("<I", actor, 14)[0], rng=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0],
            firstRandomCall=len(random_calls), candidates=[])
    if cs == segments[15]["address"] >> 4 and ip == 0x3CDA:
        sp = uc.reg_read(UC_X86_REG_SP)
        ss = uc.reg_read(UC_X86_REG_SS)
        _, _, mode, x, y, actor_pointer = struct.unpack("<6H", uc.mem_read((ss << 4) + sp, 12))
        pending_candidate = dict(mode=mode, x=x, y=y, actorPointer=actor_pointer)
    if cs == segments[15]["address"] >> 4 and ip == 0x36C1:
        assert pending_candidate is not None and open_random_move is not None
        cell = 0x0CF2 + (pending_candidate["y"] * 64 + pending_candidate["x"]) * 3
        object_index = uc.mem_read(base + cell + 2, 1)[0]
        object_first_word = None
        if object_index:
            handle = struct.unpack_from("<H", uc.mem_read(base + 0x4A66 + object_index * 2, 2))[0]
            pointer, _length = heap[handle]
            object_first_word = struct.unpack_from("<H", uc.mem_read(base + pointer, 2))[0]
        pending_candidate.update(terrain=uc.mem_read(base + cell, 1)[0],
            flags=uc.mem_read(base + cell + 1, 1)[0], objectIndex=object_index,
            objectFirstWord=object_first_word,
            accepted=uc.reg_read(UC_X86_REG_AX) != 0)
        open_random_move["candidates"].append(pending_candidate)
        pending_candidate = None
    if cs == segments[15]["address"] >> 4 and ip == 0x36F7:
        assert open_random_move is not None
        handle = open_random_move["handle"]
        pointer, length = heap[handle]
        actor = bytes(uc.mem_read(base + pointer, length))
        random_move_runs.append(dict(**open_random_move, endX=actor[23], endY=actor[22],
            endDue=struct.unpack_from("<I", actor, 14)[0], endRng=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0],
            randomCallCount=len(random_calls) - open_random_move["firstRandomCall"]))
        open_random_move = None
    if cs == segments[15]["address"] >> 4 and ip == 0x4204:
        sp = uc.reg_read(UC_X86_REG_SP)
        charge, descriptor, actor_pointer = struct.unpack("<3H", uc.mem_read(base + sp + 4, 6))
        handle = next(handle for handle, (pointer, _length) in heap.items() if pointer == actor_pointer)
        pointer, length = heap[handle]
        actor = bytes(uc.mem_read(base + pointer, length))
        attacks.append(dict(clock=struct.unpack_from("<I", uc.mem_read(base + 0x3D0A, 4))[0],
            handle=handle, species=actor[1], x=actor[23], y=actor[22], charge=charge,
            descriptor=bytes(uc.mem_read(base + descriptor, 4)).hex()))
    if cs == segments[8]["address"] >> 4 and ip == 0x031A:
        sp = uc.reg_read(UC_X86_REG_SP)
        ss = uc.reg_read(UC_X86_REG_SS)
        return_ip, return_cs = struct.unpack("<2H", uc.mem_read((ss << 4) + sp, 4))
        random_calls.append(dict(bound=struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0],
            state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0],
            actor=current_actor, returnCs=return_cs, returnIp=return_ip))
    if cs == segments[15]["address"] >> 4 and ip == 0x43FA:
        bp = uc.reg_read(UC_X86_REG_BP)
        ss = uc.reg_read(UC_X86_REG_SS)
        hit_rolls.append(dict(threshold=struct.unpack("<H", uc.mem_read((ss << 4) + bp - 6, 2))[0],
            roll=uc.reg_read(UC_X86_REG_AX), actor=current_actor))
cpu.hook_add(UC_HOOK_CODE, trace)
stack, stop = 0xE000, 0x2F00
selector = segments[7]["address"] >> 4
cpu.mem_write(base + stack, struct.pack("<3H", stop, selector, 0x39))
for register, value in ((UC_X86_REG_CS, segments[4]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, stack + 0x800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[4]["address"] + 0x04A4, 0, count=50_000_000)
assert cpu.reg_read(UC_X86_REG_CS) == selector
assert cpu.reg_read(UC_X86_REG_IP) == stop
assert cpu.reg_read(UC_X86_REG_SP) == stack + 6
result_data = bytes(cpu.mem_read(base, 0x10000))
assert struct.unpack_from("<HH", result_data, 0x023A) == (0, 0)
assert struct.unpack_from("<I", result_data, 0x3D0A)[0] == struct.unpack_from("<I", source_data, 0x3D0A)[0] + 600
assert result_data[0x4A4A] == 0
assert [call[1] for call in runtime["status_calls"]] == [
    "The Gelatinous Glob hits you!", "The Gelatinous Glob missed you!",
    "The Gelatinous Glob hits you!", "The Gelatinous Glob hits you!",
    "The Gelatinous Glob hits you!", "The Gelatinous Glob hits you!",
    "The Gelatinous Glob hits you!", "The Gelatinous Glob hits you!"]
assert open_random_move is None
assert pending_candidate is None
assert [run["randomCallCount"] for run in random_move_runs] == [2, 1, 1, 1, 3, 1, 1, 1, 1, 1, 1, 1]
assert [(candidate["x"], candidate["y"], candidate["accepted"])
        for candidate in random_move_runs[0]["candidates"]] == [(1, 38, False), (3, 38, True)]
assert [(candidate["x"], candidate["y"], candidate["accepted"])
        for candidate in random_move_runs[4]["candidates"]] == [(5, 37, False), (5, 37, False), (3, 38, True)]
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())]
slices = {"actionDispatch": (4, 0x04A4, 0x03E0),
          "timeScheduler": (8, 0x0BB6, 0x039C),
          "globQueueGuard": (15, 0x200E, 0x0170),
          "randomMoveHelper": (15, 0x3672, 0x0088),
          "moveCandidate": (15, 0x3CDA, 0x0130)}
instruction_slices = {name: dict(segmentIndex=index, offset=offset, length=length,
    sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in slices.items()}
result = dict(sourceSha256=native["SOURCE_HASH"],
    sourceFixture="episode-2-glob-player-move-oracle.json.gz",
    sourceFixtureSha256=hashlib.sha256(move_bytes).hexdigest(),
    input=dict(dataSegment=source_data.hex(), allocations=move["result"]["allocations"],
        nextHandle=move["result"]["nextHandle"], nextPointer=move["result"]["nextPointer"]),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        statusCalls=runtime["status_calls"].copy()),
    enteredOffsets=entered, actorTurns=actor_turns, attacks=attacks, randomCalls=random_calls,
    hitRolls=hit_rolls, randomMoveRuns=random_move_runs,
    instructionSlices=instruction_slices,
    limitations=["One native action-0x39 follow-up from the captured generated-floor Glob paralysis state."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(output=str(OUTPUT), enteredCount=len(entered),
    statuses=runtime["status_calls"], randomCalls=random_calls, hitRolls=hit_rolls,
    randomMoveRuns=random_move_runs,
    resultSha256=result["resultSha256"],
    fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))

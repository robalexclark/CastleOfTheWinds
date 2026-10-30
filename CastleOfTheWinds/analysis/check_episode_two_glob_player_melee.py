"""Replay a level-three player bump against a captured C2 Gelatinous Glob."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
source_path = EVIDENCE / "episode-2-glob-paralysis-oracle.json.gz"
source_bytes = source_path.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
data = bytearray.fromhex(source["input"]["dataSegment"])
data[0x4FCE] = 1  # The constructor fixture is recorded before the character enters active play.
records = {entry["handle"]: bytes.fromhex(entry["hex"]) for entry in source["input"]["allocations"]}
glob_handle = source["input"]["globHandle"]
glob = records[glob_handle]
assert glob[1] == 66 and data[0x4E23] == glob[23] + 1 and data[0x4E22] == glob[22]
player_cell = 0x0CF2 + (data[0x4E22] * 64 + data[0x4E23]) * 3
assert data[player_cell + 2] == 0

movement_path = ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_movement.py"
movement_fixture = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
movement_bytes = movement_fixture.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(movement_path))
finally:
    movement_fixture.write_bytes(movement_bytes)

native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
cpu.mem_write(base, bytes(data))
runtime["heap"].clear()
for handle, record in records.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    runtime["heap"][handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, record)
runtime["next_handle"] = source["input"]["nextHandle"]
runtime["next_pointer"] = source["input"]["nextPointer"]
runtime["status_calls"].clear()
runtime["user_calls"].clear()
calls, branches, random_calls = harness["invoke_with_handler_trace"](7)

output_data = bytes(cpu.mem_read(base, 0x10000))
output_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(runtime["heap"].items())]
result = dict(
    dataSegment=output_data.hex(), allocations=output_allocations,
    nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
    nativeReturn=cpu.reg_read(UC_X86_REG_AX),
    handlerCalls=calls, branchCalls=branches, randomCalls=random_calls,
    statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy())
instruction_slices = {}
for name, segment_index, offset, length in (
    ("playerActionDispatcher", 5, 0, 0x03DE),
    ("playerBumpAttack", 5, 0x127E, 0x0118),
    ("playerHitCheck", 5, 0x1396, 0x009A),
    ("playerDamage", 5, 0x1430, 145),
    ("damageApplication", 5, 0x14C2, 322),
    ("damageNarrative", 15, 0x561C, 326),
):
    code = segments[segment_index]["original"][offset:offset + length]
    instruction_slices[name] = dict(segmentIndex=segment_index, offset=offset, length=length,
                                    sha256=hashlib.sha256(code).hexdigest())
fixture = dict(sourceSha256=native["SOURCE_HASH"], sourceFixture=source_path.name,
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), action=7,
    setup="Captured level-three constructor and Glob records with active-player phase set to 1.",
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
        for handle, record in sorted(records.items())], nextHandle=source["input"]["nextHandle"],
        nextPointer=source["input"]["nextPointer"], globHandle=glob_handle,
        playerPosition=[data[0x4E23], data[0x4E22]], globPosition=[glob[23], glob[22]]),
    result=result, instructionSlices=instruction_slices,
    limitations=["One captured level-three player bump against the native Glob record; other player attributes, weapons, seeds and Glob records are not covered."])
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, separators=(",", ":")).encode()).hexdigest()
output = EVIDENCE / "episode-2-glob-player-melee-oracle.json.gz"
output.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(resultSha256=fixture["resultSha256"], fixtureSha256=hashlib.sha256(output.read_bytes()).hexdigest(),
                      messages=result["statusCalls"], nativeReturn=result["nativeReturn"],
                      output=str(output)), indent=2))

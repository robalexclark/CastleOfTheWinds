"""Capture native non-stair responses to climb commands on level two."""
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
ENTRY = EVIDENCE / "episode-2-level-two-entry-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-two-stairs-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

entry = json.loads(gzip.decompress(ENTRY.read_bytes()))
if entry["sourceSha256"] != SOURCE_HASH:
    raise AssertionError("level-two entry fixture targets a different executable")

with contextlib.redirect_stdout(io.StringIO()):
    generated = [EVIDENCE / name for name in (
        "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
        "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
        "episode-2-level-two-entry-oracle.json.gz")]
    saved = {path: path.read_bytes() for path in generated if path.exists()}
    try:
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
    finally:
        for path, raw in saved.items():
            path.write_bytes(raw)

cpu, base = harness["cpu"], harness["DATA_BASE"]
data = bytes.fromhex(entry["dataSegment"])
allocations = entry["allocations"]
if data != harness["level_two_data"]:
    raise AssertionError("level-two entry fixture differs from the reconstructed native state")
results = []
for action, input_position in ((9, None), (10, None), (1, (9, 15)), (10, (9, 14))):
    input_data = bytearray(data)
    if input_position is not None:
        input_data[0x4e23], input_data[0x4e22] = input_position
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base, bytes(input_data))
    heap = harness["heap"]
    heap.clear()
    for allocation in allocations:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", input_data, handle)[0]
        if pointer == 0 or len(raw) != allocation["length"] or pointer + len(raw) > 0x10000:
            raise AssertionError(("invalid level-two local block", handle, pointer, len(raw)))
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    harness["next_handle"], harness["next_pointer"] = (
        harness["level_two_next_handle"], harness["level_two_next_pointer"])
    harness["status_calls"].clear()
    harness["user_calls"].clear()
    harness["invoke_transition_action"](action)
    result_data = bytes(cpu.mem_read(base, 0x10000))
    result_allocations = [dict(handle=handle, length=length,
                               hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                          for handle, (pointer, length) in sorted(heap.items())]
    results.append(dict(action=action, inputPosition=input_position, returnAx=cpu.reg_read(UC_X86_REG_AX),
                        dataSegment=result_data.hex(),
                        dataSegmentSha256=hashlib.sha256(result_data).hexdigest(),
                        allocations=result_allocations, statusCalls=harness["status_calls"].copy(),
                        userCalls=harness["user_calls"].copy()))
if results[0]["statusCalls"] != [[0, "No stairs up here"]] or \
        results[1]["statusCalls"] != [[0, "No stairs down here"]] or \
        results[2]["returnAx"] != 0 or results[2]["statusCalls"] or \
        results[3]["statusCalls"] != [[0, "No stairs down here"]]:
    raise AssertionError([case["statusCalls"] for case in results])

instruction = entry["instructionSlices"]["playerAction"]
payload = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=entry["resultSha256"],
               input=dict(dataSegment=data.hex(), dataSegmentSha256=entry["dataSegmentSha256"],
                          allocations=allocations),
               instructionSlices={"playerAction": instruction}, cases=results,
               limitations=["Only the captured level-two entry map is covered; cells containing actual stairs remain separate."])
encoded = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode()
with OUTPUT.open("wb") as output:
    with gzip.GzipFile(fileobj=output, mode="wb", mtime=0, compresslevel=9) as compressed:
        compressed.write(encoded)
print(f"Wrote {OUTPUT.relative_to(ROOT)} ({len(encoded)} bytes uncompressed)")
print(f"action9={results[0]['statusCalls'][0][1]!r}; action10={results[1]['statusCalls'][0][1]!r}")

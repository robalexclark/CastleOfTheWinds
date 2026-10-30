"""Capture native C2 Search from the captured level-two entry state."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
ENTRY = EVIDENCE / "episode-2-level-two-entry-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-two-search-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

fixture = json.loads(gzip.decompress(ENTRY.read_bytes()))
if fixture["sourceSha256"] != SOURCE_HASH:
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

cpu, base, segments = harness["cpu"], harness["DATA_BASE"], harness["segments"]
entry_data = bytes.fromhex(fixture["dataSegment"])
if entry_data != harness["level_two_data"]:
    raise AssertionError("level-two entry fixture differs from the generated native entry state")
dispatcher = [segment for segment in segments
              if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555")]
if len(dispatcher) != 1:
    raise AssertionError("C2 action dispatcher segment is ambiguous")
dispatcher = dispatcher[0]

def capture(name, position=None):
    data = bytearray(entry_data)
    if position is not None:
        x, y = position
        data[0x4E22:0x4E24] = bytes((y, x))
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base, bytes(data))
    heap = harness["heap"]
    heap.clear()
    for allocation in fixture["allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        if pointer == 0 or len(raw) != allocation["length"] or pointer + len(raw) > 0x10000:
            raise AssertionError(("invalid level-two local block", handle, pointer, len(raw)))
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    if len(heap) != len(harness["level_two_heap"]):
        raise AssertionError("level-two entry allocation inventory changed")
    harness["next_handle"], harness["next_pointer"] = (
        harness["level_two_next_handle"], harness["level_two_next_pointer"])
    harness["user_calls"].clear()
    harness["status_calls"].clear()
    sp = 0xAFFA
    cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
    for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
            0xD000, 0xFFF0, 0xB000):
        raise AssertionError(f"native level-two Search {name} did not return to its sentinel")
    result_data = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    result = dict(dataSegment=result_data.hex(),
                  dataSegmentSha256=hashlib.sha256(result_data).hexdigest(),
                  allocations=allocations, statusCalls=harness["status_calls"].copy(),
                  userCalls=harness["user_calls"].copy(),
                  nextHandle=harness["next_handle"], nextPointer=harness["next_pointer"])
    digest = hashlib.sha256(bytes.fromhex(result["dataSegmentSha256"]))
    for allocation in allocations:
        digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        digest.update(bytes.fromhex(allocation["hex"]))
    digest.update(json.dumps(result["statusCalls"], separators=(",", ":")).encode())
    result["resultSha256"] = digest.hexdigest()
    input_state = dict(dataSegment=bytes(data).hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest(),
                       allocations=fixture["allocations"], nextHandle=harness["level_two_next_handle"],
                       nextPointer=harness["level_two_next_pointer"])
    return dict(name=name, input=input_state, result=result)

instruction_slices = {
    "actionDispatcher": (5, 0x04A4, 990),
    "search": (5, 0x16AA, 366),
    "timeAndScheduler": (8, 0x0BB6, 922),
}
slices = {
    name: dict(segmentIndex=index, offset=offset, length=length,
               sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in instruction_slices.items()
}
cases = [capture("level-two-entry", None), capture("adjacent-link-candidate", (9, 15))]
payload = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=fixture["resultSha256"],
               cases=cases, instructionSlices=slices,
               emulator="Original CASTLE2.EXE instructions via Unicorn; fixed level-two entry snapshot.",
               limitations=["The candidate probe is a controlled player-position change from the captured level-two entry state; it does not establish the public route to that corridor."])
payload["resultSha256"] = hashlib.sha256(json.dumps(payload, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
encoded = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode()
with OUTPUT.open("wb") as output:
    with gzip.GzipFile(fileobj=output, mode="wb", mtime=0, compresslevel=9) as compressed:
        compressed.write(encoded)
print(f"Wrote {OUTPUT.relative_to(ROOT)} ({len(encoded)} bytes uncompressed)")
print(f"resultSha256={payload['resultSha256']}")

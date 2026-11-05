"""Capture original C2 movement onto its one-shot generated-floor story event."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-story-page12-event-oracle.json.gz"
TRANSITION = EVIDENCE / "episode-2-generated-level-transition-oracle.json.gz"
RESOURCE = ROOT / "CastleOfTheWinds/recovered/episode-2/resource-1073-custom-260.bin"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

transition_bytes = TRANSITION.read_bytes()
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, heap = native["cpu"], native["DATA_BASE"], runtime["heap"]
segments = runtime["segments"]
page = RESOURCE.read_bytes()
assert hashlib.sha256(page).hexdigest() == "c01b63a789bd1f57ffb3ab7b8705163c98b8f0839115c5860e155f10f61d0481"

runtime["story_page_mode"] = True
runtime["story_page_data"][12] = page

source = harness["level5"]
assert struct.unpack_from("<H", bytes.fromhex(source["dataSegment"]), 0x96)[0] == 5
traces = []
for label, already_seen in (("first-entry", False), ("repeat-entry", True)):
    data = bytearray.fromhex(source["dataSegment"])
    allocations = source["allocations"]
    heap.clear()
    pointer = 0xC000
    for allocation in allocations:
        record = bytes.fromhex(allocation["hex"])
        pointer = (pointer + 1) & ~1
        assert pointer + len(record) < 0xE000
        heap[allocation["handle"]] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
        pointer += len(record)
    runtime["next_handle"] = source["nextHandle"]
    runtime["next_pointer"] = pointer
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    runtime["story_page_calls"].clear()
    start = (data[0x4E23], data[0x4E22])
    action, target = 7, (58, 32)
    cell = 0x0CF2 + (target[1] * 64 + target[0]) * 3
    assert start == (59, 32) and data[cell:cell + 3] == bytes((1, 0x22, 0))
    data[cell:cell + 3] = bytes((0x0D, 6, 0))
    data[0x4E40] = int(already_seen)
    cpu.mem_write(base, bytes(data))
    harness["invoke_player_action"](action)
    output_data = bytes(cpu.mem_read(base, 0x10000))
    output_allocations = [dict(handle=handle, length=length,
                               hex=bytes(cpu.mem_read(base + address, length)).hex())
                          for handle, (address, length) in sorted(heap.items())]
    traces.append(dict(label=label, alreadySeen=already_seen, action=action, start=list(start),
        target=list(target), inputDataSegment=bytes(data).hex(), inputAllocations=allocations,
        outputDataSegment=output_data.hex(), outputAllocations=output_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        nativeReturn=cpu.reg_read(harness["UC_X86_REG_AX"]),
        storyPageCalls=runtime["story_page_calls"].copy(), statusCalls=runtime["status_calls"].copy(),
        userCalls=runtime["user_calls"].copy()))
    assert output_data[0x4E40] == 1 and (output_data[0x4E23], output_data[0x4E22]) == target
    assert bool(runtime["story_page_calls"]) is not already_seen

result = dict(sourceSha256=SOURCE_SHA256,
    transitionFixtureSha256=hashlib.sha256(transition_bytes).hexdigest(),
    generatedLevelSha256=source["sha256"],
    resource=dict(type="custom-260", id=12, sha256=hashlib.sha256(page).hexdigest(), length=len(page)),
    instructionSlices={name: dict(segmentIndex=index, offset=offset, length=length,
        sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
        for name, index, offset, length in (("playerMovement", 5, 0, 0x3E0),
                                             ("storyPageWindow", 14, 0x1BBE, 0x15A))},
    traces=traces,
    limitations=["The native level-five source is captured; only target cell(58,32) is changed from ordinary empty floor(01 22 00) to event tile(0d 06 00). This controlled probe verifies the one-shot page trigger and repeat movement, not natural placement by any generated-level seed."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(output=str(OUTPUT), cases=len(traces), resultSha256=result["resultSha256"]), indent=2))

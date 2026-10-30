"""Capture one player action from an independently seeded native C2 level-five floor."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
BUILDER = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261028.json.gz"
BUILDER_HASH = "644506a68c4ccc43edd618f42be0ca60438ffba5a36088a23c799dfc6fcab779"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-movement-20261028-oracle.json.gz"
TRANSITION_FILES = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in TRANSITION_FILES if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

if hashlib.sha256(BUILDER.read_bytes()).hexdigest() != BUILDER_HASH:
    raise AssertionError("The pinned level-five builder fixture changed; review this route before reuse.")
builder = json.loads(gzip.decompress(BUILDER.read_bytes()))
native = harness["native"]
cpu, base = native["cpu"], native["DATA_BASE"]
runtime = native["hook"].__globals__
heap = runtime["heap"]
data = bytes.fromhex(builder["dataSegment"])
cpu.mem_write(base, data)
heap.clear()
for allocation in builder["allocations"]:
    handle = allocation["handle"]
    pointer = struct.unpack_from("<H", data, handle)[0]
    raw = bytes.fromhex(allocation["hex"])
    if pointer == 0 or len(raw) != allocation["length"]:
        raise AssertionError(f"Invalid logical allocation {handle:#06x} in level-five fixture.")
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(base + pointer, raw)
runtime["next_handle"] = builder["allocator"]["nextHandle"]
runtime["next_pointer"] = builder["allocator"]["nextPointer"]
runtime["status_calls"].clear()
runtime["user_calls"].clear()
harness["transition_handler_calls"].clear()
harness["transition_branch_calls"].clear()
harness["transition_random_calls"].clear()
harness["transition_trace_enabled"][0] = True

minimum_sp = [0x10000]
def track_stack(uc, _address, _size, _user):
    minimum_sp[0] = min(minimum_sp[0], uc.reg_read(UC_X86_REG_SP))

hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
try:
    harness["invoke_player_action"](1)
finally:
    cpu.hook_del(hook)
    harness["transition_trace_enabled"][0] = False

after = bytes(cpu.mem_read(base, 0x10000))
if (after[0x4E22], after[0x4E23]) != (data[0x4E22] - 1, data[0x4E23]):
    raise AssertionError("Native action1 did not move north from the pinned level-five source.")
if minimum_sp[0] < 0x6000:
    raise AssertionError(f"Native stack reached modeled heap memory at {minimum_sp[0]:#06x}.")
allocations = [dict(handle=handle, length=length,
                    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
               for handle, (pointer, length) in sorted(heap.items())]
trace = dict(action=1, nativeReturn=cpu.reg_read(UC_X86_REG_AX), dataSegment=after.hex(), allocations=allocations,
             nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
             statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
             handlerCalls=harness["transition_handler_calls"].copy(),
             branchCalls=harness["transition_branch_calls"].copy(),
             randomCalls=harness["transition_random_calls"].copy(),
             minimumStackPointer=minimum_sp[0])
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
fixture = dict(sourceSha256=builder["sourceSha256"], builderFixtureSha256=BUILDER_HASH,
               builderResultSha256=builder["resultSha256"], source=dict(dataSegment=data.hex(),
               allocations=builder["allocations"], nextHandle=builder["allocator"]["nextHandle"],
               nextPointer=builder["allocator"]["nextPointer"]), trace=trace,
               limits=["This is action1 from the pinned independently clock-seeded level-five constructor result.",
                       "The native transition harness supplies the captured Win16 boundaries; other seeds and actions are not covered."])
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=fixture["resultSha256"], result=trace["resultSha256"],
                      position=[after[0x4E23], after[0x4E22]], actors=len(allocations),
                      handlerCalls=len(trace["handlerCalls"]), randomCalls=len(trace["randomCalls"]),
                      minimumStackPointer=minimum_sp[0]), indent=2))

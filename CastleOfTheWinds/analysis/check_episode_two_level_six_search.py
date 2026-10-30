"""Capture original C2 Search from the fresh level-six stair arrival."""
import contextlib
import gzip
import hashlib
import io
import json
import os
import runpy
import struct
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level-six-search-oracle.json.gz"
transition_path = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
transition_bytes = transition_path.read_bytes()
transition = json.loads(gzip.decompress(transition_bytes))
source = transition["level6FreshEntry"]["state"]

with tempfile.TemporaryDirectory(prefix="cotw-level-six-search-") as temporary:
    old_output = os.environ.get("CASTLE_L6_OUTPUT")
    os.environ["CASTLE_L6_OUTPUT"] = str(Path(temporary) / "level-six.json.gz")
    try:
        with contextlib.redirect_stdout(io.StringIO()):
            harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
    finally:
        if old_output is None:
            os.environ.pop("CASTLE_L6_OUTPUT", None)
        else:
            os.environ["CASTLE_L6_OUTPUT"] = old_output

native = harness["native"]
globals_ = native["globals_"]
cpu, base = native["cpu"], native["base"]
data = bytes.fromhex(source["dataSegment"])
cpu.mem_write(base, data)
heap = globals_["heap"]
heap.clear()
for allocation in source["allocations"]:
    handle = allocation["handle"]
    pointer = struct.unpack_from("<H", data, handle)[0]
    raw = bytes.fromhex(allocation["hex"])
    heap[handle] = pointer, len(raw)
    cpu.mem_write(base + pointer, raw)
global_blocks = globals_["global_blocks"]
global_blocks.clear()
for allocation in source["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    global_blocks[allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"], globals_["next_pointer"] = source["nextHandle"], source["nextPointer"]
globals_["next_global_handle"][0] = source["nextGlobalHandle"]
globals_["next_global_offset"][0] = source["nextGlobalOffset"]
globals_["next_global_segment"][0] = source["nextGlobalSegment"]
harness["reusable_local_blocks"].clear()
if native["capture"]()["sha256"] != source["sha256"]:
    raise RuntimeError("Restored fresh level-six entry differs from its captured source state.")

dispatcher = next(segment for segment in native["segments"]
                  if segment["original"][0x04a4:0x04a9] == bytes.fromhex("1e58904555"))
search_segment_index, search_segment = next((index, segment) for index, segment in enumerate(native["segments"])
    if segment["original"][0x16aa:0x16af] == bytes.fromhex("1e58904555"))

def invoke_dispatcher(action):
    stack = 0xc000
    selector = native["segments"][7]["address"] >> 4
    cpu.mem_write(base + stack, struct.pack("<HHH", 0x2f00, selector, action))
    for register, value in ((native["UC_X86_REG_CS"], dispatcher["address"] >> 4),
                            (native["UC_X86_REG_DS"], 0xd000),
                            (native["UC_X86_REG_SS"], 0xd000),
                            (native["UC_X86_REG_BP"], stack - 0x200),
                            (native["UC_X86_REG_SP"], stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04a4, 0, count=30_000_000)
    if (cpu.reg_read(native["UC_X86_REG_CS"]), cpu.reg_read(native["UC_X86_REG_IP"]),
            cpu.reg_read(native["UC_X86_REG_SP"])) != (selector, 0x2f00, stack + 6):
        raise RuntimeError("Native level-six Search did not return through the original dispatcher.")

globals_["status_calls"].clear()
globals_["user_calls"].clear()
native["start_transition_trace"]()
invoke_dispatcher(42)
trace = native["stop_transition_trace"]()
result = native["capture"]()
if len(trace["handlerCalls"]) != 348 or len(trace["randomCalls"]) != 55 or \
        globals_["status_calls"] != [[1, "You hear somebody screaming for help!"]]:
    raise RuntimeError("Native level-six Search no longer follows the captured scheduler interruption path.")

followups = []
expected_random_calls = [28, 43, 46, 54, 56, 51, 50, 45, 38, 51]
for index, expected_random in enumerate(expected_random_calls):
    globals_["status_calls"].clear()
    globals_["user_calls"].clear()
    native["start_transition_trace"]()
    invoke_dispatcher(42)
    followup_trace = native["stop_transition_trace"]()
    followup_result = native["capture"]()
    expected_event = struct.pack("<5H", 10, 0x90, 2, 0, 0) if index == 9 else \
        struct.pack("<5H", 9 - index, 0x90, 1, 0, 0)
    expected_status = [] if index != 9 else [[1, "You hear screams echoing through the halls!"]]
    if len(followup_trace["handlerCalls"]) != 348 or len(followup_trace["randomCalls"]) != expected_random or \
            globals_["status_calls"] != expected_status or bytes.fromhex(followup_result["dataSegment"])[0x4ee6:0x4ef0] != expected_event:
        raise RuntimeError(f"Native level-six Search follow-up {index + 1} no longer matches the captured day-list sequence.")
    followups.append(dict(result=followup_result, trace=followup_trace, statusCalls=globals_["status_calls"].copy()))

instruction_slices = {
    "searchEntry": dict(segmentIndex=search_segment_index, offset=0x16aa, length=0x80,
                         sha256=hashlib.sha256(search_segment["original"][0x16aa:0x172a]).hexdigest()),
}
dispatcher_index = native["segments"].index(dispatcher)
instruction_slices["actionDispatcher"] = dict(segmentIndex=dispatcher_index, offset=0x04a4, length=0x100,
    sha256=hashlib.sha256(dispatcher["original"][0x04a4:0x05a4]).hexdigest())
def instruction_slice(pattern, length):
    matches = [(index, segment, segment["original"].find(pattern))
               for index, segment in enumerate(native["segments"]) if pattern in segment["original"]]
    matches = [(index, segment, offset) for index, segment, offset in matches if offset >= 0]
    if len(matches) != 1:
        raise RuntimeError(f"Native instruction signature matched {len(matches)} segments: {pattern.hex()}.")
    index, segment, offset = matches[0]
    code = segment["original"][offset:offset + length]
    if len(code) != length:
        raise RuntimeError("Native instruction slice exceeds its segment.")
    return dict(segmentIndex=index, offset=offset, length=length, sha256=hashlib.sha256(code).hexdigest())

instruction_slices["dayEventDispatch"] = instruction_slice(
    bytes.fromhex("ff760eff760cff760a9aa6"), 14)
instruction_slices["dayEventHandler"] = instruction_slice(
    bytes.fromhex("1e589045558bec1e8ed883ec0e57568b460a3d06007603e9e902d1e093"), 765)
monthly_matches = [(index, segment) for index, segment in enumerate(native["segments"])
                   if segment["original"][0x0f9e:0x0fa3] == bytes.fromhex("1e58904555")]
if len(monthly_matches) != 1:
    raise RuntimeError("Native 1040:0f9e monthly creature-health routine is not unique.")
month_segment_index, month_segment = monthly_matches[0]
instruction_slices["monthlyRegeneration"] = dict(segmentIndex=month_segment_index, offset=0x0f9e, length=0x55,
    sha256=hashlib.sha256(month_segment["original"][0x0f9e:0x0ff3]).hexdigest())
month_data = bytes.fromhex(source["dataSegment"])
cpu.mem_write(base, month_data)
heap.clear()
allocation_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in source["allocations"]}
for allocation in source["allocations"]:
    handle = allocation["handle"]
    pointer = struct.unpack_from("<H", month_data, handle)[0]
    raw = allocation_records[handle]
    heap[handle] = pointer, len(raw)
    cpu.mem_write(base + pointer, raw)
global_blocks.clear()
for allocation in source["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    global_blocks[allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"], globals_["next_pointer"] = source["nextHandle"], source["nextPointer"]
globals_["next_global_handle"][0] = source["nextGlobalHandle"]
globals_["next_global_offset"][0] = source["nextGlobalOffset"]
globals_["next_global_segment"][0] = source["nextGlobalSegment"]
harness["reusable_local_blocks"].clear()
roster_handle = struct.unpack_from("<H", month_data, 0x4fd2)[0]
roster = allocation_records[roster_handle]
actor_handles = struct.unpack_from("<" + "H" * struct.unpack_from("<H", roster)[0], roster, 4)
month_actor = next((handle for handle in actor_handles
                    if struct.unpack_from("<H", allocation_records[handle], 4)[0] > 1), None)
if month_actor is None:
    raise RuntimeError("Native level-six source has no healthy actor for the month-regeneration probe.")
month_record = allocation_records[month_actor]
month_pointer = struct.unpack_from("<H", month_data, month_actor)[0]
month_maximum = struct.unpack_from("<H", month_record, 4)[0]
month_before_health = month_maximum - 1
cpu.mem_write(base + month_pointer + 2, struct.pack("<H", month_before_health))
month_before = native["capture"]()
stack = 0xe000
cpu.mem_write(base + stack, struct.pack("<HH", 0xfff0, 0xd000))
for register, value in ((native["UC_X86_REG_CS"], month_segment["address"] >> 4),
                        (native["UC_X86_REG_DS"], 0xd000), (native["UC_X86_REG_SS"], 0xd000),
                        (native["UC_X86_REG_BP"], stack - 0x200), (native["UC_X86_REG_SP"], stack)):
    cpu.reg_write(register, value)
cpu.emu_start(month_segment["address"] + 0x0f9e, 0xdfff0, count=2_000_000)
if (cpu.reg_read(native["UC_X86_REG_CS"]), cpu.reg_read(native["UC_X86_REG_IP"])) != (0xd000, 0xfff0):
    raise RuntimeError("Native 1040:0f9e monthly-regeneration probe did not return.")
month_after = native["capture"]()
month_regeneration = dict(actorHandle=month_actor, beforeHealth=month_before_health, maximumHealth=month_maximum,
    before=month_before, after=month_after)
month_regeneration["resultSha256"] = hashlib.sha256(json.dumps(month_regeneration, sort_keys=True,
    separators=(",", ":")).encode()).hexdigest()
payload = dict(sourceSha256=transition["sourceSha256"],
    sourceFixtureSha256=hashlib.sha256(transition_bytes).hexdigest(), sourceStateSha256=source["sha256"],
    action=42, source=source, result=result, trace=trace,
    statusCalls=[[1, "You hear somebody screaming for help!"]],
    followups=followups, monthRegeneration=month_regeneration,
    instructionSlices=instruction_slices,
    limitations=["Original action dispatcher, Search scheduler, actor handlers and 1040:0f9e monthly routine execute in Unicorn; DOS clock and Win16 UI/presentation use the existing captured shims.",
                  "Eleven consecutive Searches from one fresh level-six arrival and one direct monthly-regeneration case with a wounded scheduled creature are covered; further repeats, other day-list states, year rollover and a natural level-six stair route are not established."])
payload["resultSha256"] = hashlib.sha256(json.dumps(dict(source=source["sha256"], result=result["sha256"],
    trace=trace, statusCalls=payload["statusCalls"], followups=[dict(result=item["result"]["sha256"],
        trace=item["trace"], statusCalls=item["statusCalls"]) for item in followups],
    monthRegeneration=month_regeneration["resultSha256"]),
    separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(payload, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(output=str(OUTPUT), source=source["sha256"], result=result["sha256"],
    followups=[dict(result=item["result"]["sha256"], handlers=len(item["trace"]["handlerCalls"]),
        random=len(item["trace"]["randomCalls"]), statusCalls=item["statusCalls"]) for item in followups],
    handlers=len(trace["handlerCalls"]), random=len(trace["randomCalls"]),
    statusCalls=payload["statusCalls"],
    monthRegeneration=dict(actor=hex(month_actor), beforeHealth=month_before_health,
        afterHealth=struct.unpack_from("<H", bytes.fromhex(month_after["allocations"][[item["handle"] for item in month_after["allocations"]].index(month_actor)]["hex"]), 2)[0]),
    resultSha256=payload["resultSha256"], compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))

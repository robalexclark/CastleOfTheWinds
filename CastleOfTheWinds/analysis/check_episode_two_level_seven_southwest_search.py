"""Capture native Search from the exact southwest level-seven seventeenth-move state."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-seventh-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-search-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
source = next(case["state"] for case in parent["seventeenthCases"] if case["action"] == 5)

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
g, cpu, base = native["globals_"], native["cpu"], native["base"]
data = bytes.fromhex(source["dataSegment"])
cpu.mem_write(base, data)
g["heap"].clear()
g["global_blocks"].clear()
for allocation in source["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    g["heap"][handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
for allocation in source.get("globalAllocations", []):
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    g["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
g["next_handle"], g["next_pointer"] = source["nextHandle"], source["nextPointer"]
for name, key in (("next_global_handle", "nextGlobalHandle"), ("next_global_offset", "nextGlobalOffset"),
                  ("next_global_segment", "nextGlobalSegment")):
    if key in source:
        g[name][0] = source[key]
harness["reusable_local_blocks"].clear()
if native["capture"]()["sha256"] != source["sha256"]:
    raise RuntimeError("Restored native level-seven Search source differs")

dispatcher = next(segment for segment in native["segments"]
                  if segment["original"][0x04a4:0x04a9] == bytes.fromhex("1e58904555"))
search_matches = [(index, segment) for index, segment in enumerate(native["segments"])
                  if segment["original"][0x16aa:0x16af] == bytes.fromhex("1e58904555")]
if len(search_matches) != 1:
    raise RuntimeError(f"Expected one C2 1028:16aa Search entry, found {len(search_matches)}.")
_, search_segment = search_matches[0]
search_entries = []

def capture_search_entry(uc, address, _size, _user):
    if address == search_segment["address"] + 0x16aa:
        search_entries.append(dict(x=uc.mem_read(base + 0x4e23, 1)[0],
                                   y=uc.mem_read(base + 0x4e22, 1)[0],
                                   clock=struct.unpack("<I", uc.mem_read(base + 0x3d0a, 4))[0]))

search_hook = cpu.hook_add(UC_HOOK_CODE, capture_search_entry,
                           begin=search_segment["address"] + 0x16aa,
                           end=search_segment["address"] + 0x16aa)

def invoke_dispatcher(action):
    stack = 0xC000
    selector = native["segments"][7]["address"] >> 4
    cpu.mem_write(base + stack, struct.pack("<HHH", 0x2F00, selector, action))
    for register, value in ((native["UC_X86_REG_CS"], dispatcher["address"] >> 4),
                            (native["UC_X86_REG_DS"], 0xD000),
                            (native["UC_X86_REG_SS"], 0xD000),
                            (native["UC_X86_REG_BP"], stack - 0x200),
                            (native["UC_X86_REG_SP"], stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04a4, 0, count=30_000_000)
    if (cpu.reg_read(native["UC_X86_REG_CS"]), cpu.reg_read(native["UC_X86_REG_IP"]),
            cpu.reg_read(native["UC_X86_REG_SP"])) != (selector, 0x2F00, stack + 6):
        raise RuntimeError("Native Search did not return through the original action dispatcher.")

g["status_calls"].clear()
g["user_calls"].clear()
native["start_transition_trace"]()
try:
    invoke_dispatcher(42)
finally:
    trace = native["stop_transition_trace"]()
cpu.hook_del(search_hook)
if search_entries != [dict(x=48, y=42, clock=901)]:
    raise RuntimeError(f"Native Search entry did not match the captured frontier: {search_entries}.")
state = native["capture"]()
result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"], sourcePrefix=parent["eighteenthSourcePrefix"],
              sourceStateSha256=source["sha256"], source=source, searchEntries=search_entries,
              trace=trace, state=state,
              limitation="One native Search from the exact southwest level-seven state before the blocked eighteenth movement.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(),
                      handlerCalls=len(trace["handlerCalls"]), randomCalls=trace["randomCalls"],
                      finalClock=int.from_bytes(bytes.fromhex(state["dataSegment"])[0x3d0a:0x3d0e], "little")), indent=2))

"""Capture native first moves from the pinned level-twenty stair transition."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-nineteen-to-twenty-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twenty-first-moves-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
source_hash = "9946b457f4bb32f588b4cab12c66f92b52df298c7ed9a6acefcbb2dc319f3a71"
if hashlib.sha256(source_bytes).hexdigest() != source_hash:
    raise AssertionError("Level-twenty transition fixture changed; review this probe before reuse.")
transition = json.loads(gzip.decompress(source_bytes))
source = transition["result"]
with contextlib.redirect_stdout(io.StringIO()):
    route = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_nineteen_down_stair_route.py"))
native, harness = route["native"], route["harness"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]

data = bytes.fromhex(source["dataSegment"])
if struct.unpack_from("<H", data, 0x0096)[0] != 20:
    raise AssertionError("The pinned native transition result is not level twenty.")

def restore_source():
    cpu.mem_write(base, data)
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
    globals_["user_calls"][:] = source["userCalls"]
    globals_["status_calls"][:] = source["statusCalls"]
    harness["reusable_local_blocks"][:] = transition["reusableLocalBlocksAfter"]

restore_source()

actions = []
rng_entry = globals_["segments"][8]["address"] + 0x031A
for action in range(1, 9):
    restore_source()
    minimum_sp = [0x10000]
    rng_call_sites = []

    def track_stack(uc, _address, _size, _user):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))

    def track_rng_call_site(uc, address, _size, _user):
        sp = uc.reg_read(native["UC_X86_REG_SP"])
        return_ip, return_cs, bound = struct.unpack("<3H", uc.mem_read(base + sp, 6))
        handler_calls = native["start_transition_trace"].__globals__["transition_handler_calls"]
        rng_call_sites.append(dict(callerCs=return_cs, callerIp=return_ip, bound=bound,
                                   state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0],
                                   activeHandler=handler_calls[-1] if handler_calls else None))

    hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    rng_hook = cpu.hook_add(UC_HOOK_CODE, track_rng_call_site, begin=rng_entry, end=rng_entry)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
        cpu.hook_del(hook)
        cpu.hook_del(rng_hook)
    trace["randomCallSites"] = rng_call_sites
    state = native["capture"]()
    actions.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                        trace=trace, state=state, minimumStackPointer=minimum_sp[0]))

fixture = dict(sourceFixtureSha256=source_hash, nativeSourceSha256=native["native"]["SOURCE_HASH"],
               source=source, reusableLocalBlocks=transition["reusableLocalBlocksAfter"], actions=actions,
               limits=["Each direction starts independently from the exact captured level-twenty stair transition result.",
                       "Later level-twenty actions and other constructor inputs are not established."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      positions=[(bytes.fromhex(result["state"]["dataSegment"])[0x4E23],
                                  bytes.fromhex(result["state"]["dataSegment"])[0x4E22]) for result in actions],
                      returns=[result["nativeReturn"] for result in actions],
                      handlers=[len(result["trace"]["handlerCalls"]) for result in actions],
                      randomCalls=[len(result["trace"]["randomCalls"]) for result in actions],
                      minimumStackPointers=[result["minimumStackPointer"] for result in actions]), indent=2))

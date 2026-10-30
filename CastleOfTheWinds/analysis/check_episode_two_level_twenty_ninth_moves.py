"""Capture ninth actions after each successful level-twenty eighth action."""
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
EIGHTH_FIXTURE = EVIDENCE / "episode-2-level-twenty-eighth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twenty-ninth-moves-oracle.json.gz"
EIGHTH_HASH = "5934a4fec91c3c17019c897c9ae2192e93ee15bffc66d3c676a261043aeca6c5"
if hashlib.sha256(EIGHTH_FIXTURE.read_bytes()).hexdigest() != EIGHTH_HASH:
    raise AssertionError("The eighth-move fixture changed; review this capture before reuse.")

with contextlib.redirect_stdout(io.StringIO()):
    eighth = json.loads(gzip.decompress(EIGHTH_FIXTURE.read_bytes()))
    first = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_twenty_first_moves.py"))
native = first["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
source = first["source"]
prefix_keys = ("allocations", "nextHandle", "globalAllocations", "nextGlobalHandle",
               "nextGlobalOffset", "nextGlobalSegment", "statusCalls")
rng_entry = globals_["segments"][8]["address"] + 0x031A
frontiers = []

def restore_compact_source():
    first["restore_source"]()
    reusable = native["invoke_player_action"].__globals__["reusable_local_blocks"]
    reusable.clear()
    pointer = 0xD000
    for allocation in sorted(source["allocations"], key=lambda item: item["handle"]):
        handle = allocation["handle"]
        record = bytes.fromhex(allocation["hex"])
        cpu.mem_write(base + pointer, record)
        cpu.mem_write(base + handle, struct.pack("<H", pointer))
        globals_["heap"][handle] = pointer, len(record)
        pointer += (len(record) + 15) & ~15
    if pointer > 0x10000:
        raise AssertionError(f"Compacted native level-twenty heap exceeds DS:ffff: {pointer:#x}.")
    globals_["next_pointer"] = pointer

for eighth_frontier in eighth["frontiers"]:
    for eighth_action in eighth_frontier["actions"]:
        before = bytes.fromhex(eighth_frontier["state"]["dataSegment"])
        after = bytes.fromhex(eighth_action["state"]["dataSegment"])
        if after[0x4e23:0x4e24] == before[0x4e23:0x4e24] and after[0x4e22:0x4e23] == before[0x4e22:0x4e23]:
            continue
        actions = []
        for action in range(1, 9):
            restore_compact_source()
            prefix = (1, 1, 1, eighth_frontier["fourthAction"], eighth_frontier["fifthAction"], eighth_frontier["sixthAction"], eighth_frontier["seventhAction"], eighth_action["action"])
            for prefix_action in prefix:
                native["invoke_player_action"](prefix_action)
            source_state = native["capture"]()
            expected_source_data = bytes.fromhex(eighth_action["state"]["dataSegment"])
            changed = [key for key in prefix_keys if source_state[key] != eighth_action["state"][key]]
            data_diff = next((i for i, (left, right) in enumerate(zip(
                bytes.fromhex(source_state["dataSegment"]), expected_source_data))
                if i < 0x6000 and left != right), None)
            if data_diff is not None or changed:
                raise AssertionError(f"Native prefix through {prefix} changed: data={data_diff}, fields={changed}.")

            minimum_sp = [0x10000]
            random_call_sites = []
            spawn_calls = []

            def track_stack(uc, _address, _size, _user):
                minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))

            def track_rng(uc, _address, _size, _user):
                sp = uc.reg_read(native["UC_X86_REG_SP"])
                return_ip, return_cs, bound = struct.unpack("<3H", uc.mem_read(base + sp, 6))
                active = native["start_transition_trace"].__globals__["transition_handler_calls"]
                random_call_sites.append(dict(callerCs=return_cs, callerIp=return_ip, bound=bound,
                    state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0],
                    activeHandler=active[-1] if active else None))

            def track_spawn(uc, address, _size, _user):
                sp = uc.reg_read(native["UC_X86_REG_SP"])
                args = struct.unpack("<6H", uc.mem_read(base + sp, 12))
                if address == globals_["segments"][16]["address"] + 0x1BF0:
                    spawn_calls.append(dict(function="1080:1bf0", xPointer=args[2], yPointer=args[3],
                        species=args[4], mode=args[5], x=struct.unpack("<H", uc.mem_read(base + args[2], 2))[0],
                        y=struct.unpack("<H", uc.mem_read(base + args[3], 2))[0]))
                elif address == globals_["segments"][16]["address"] + 0x1D06:
                    args = struct.unpack("<7H", uc.mem_read(base + sp, 14))
                    spawn_calls.append(dict(function="1080:1d06", enabled=args[2], species=args[3],
                        mode=args[4], x=args[5], y=args[6]))

            stack_hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
            rng_hook = cpu.hook_add(UC_HOOK_CODE, track_rng, begin=rng_entry, end=rng_entry)
            spawn_hook = cpu.hook_add(UC_HOOK_CODE, track_spawn,
                begin=globals_["segments"][16]["address"] + 0x1BF0,
                end=globals_["segments"][16]["address"] + 0x1D06)
            native["start_transition_trace"]()
            try:
                native["invoke_player_action"](action)
            finally:
                trace = native["stop_transition_trace"]()
                cpu.hook_del(stack_hook)
                cpu.hook_del(rng_hook)
                cpu.hook_del(spawn_hook)
            trace["randomCallSites"] = random_call_sites
            trace["spawnCalls"] = spawn_calls
            actions.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                trace=trace, state=native["capture"](), minimumStackPointer=minimum_sp[0]))
            print(f"native ninth frontier after {prefix}: action {action}, return {actions[-1]['nativeReturn']}, "
                  f"handlers {len(trace['handlerCalls'])}, RNG {len(trace['randomCalls'])}, "
                  f"minimum SP {minimum_sp[0]:#x}", flush=True)
        frontiers.append(dict(fourthAction=eighth_frontier["fourthAction"],
            fifthAction=eighth_frontier["fifthAction"], sixthAction=eighth_frontier["sixthAction"],
            seventhAction=eighth_frontier["seventhAction"], eighthAction=eighth_action["action"],
            state=eighth_action["state"], actions=actions))

fixture = dict(eighthMoveFixtureSha256=EIGHTH_HASH, nativeSourceSha256=native["native"]["SOURCE_HASH"],
              source=source, frontiers=frontiers,
              limits=["Each frontier replays the pinned level-twenty transition and eight-action route.",
                      "Only successful eighth-action inputs and their ninth actions are covered."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      frontiers=len(frontiers), cases=sum(len(frontier["actions"]) for frontier in frontiers)), indent=2))

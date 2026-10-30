"""Capture twelfth actions after each successful level-twenty eleventh action."""
import contextlib
import copy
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
ELEVENTH_FIXTURE = EVIDENCE / "episode-2-level-twenty-eleventh-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twenty-twelfth-moves-oracle.json.gz"
ELEVENTH_HASH = "f523c3462000688aac6f6a75ebc5a155fe708058a56797aaac5b9332d59faad2"
if hashlib.sha256(ELEVENTH_FIXTURE.read_bytes()).hexdigest() != ELEVENTH_HASH:
    raise AssertionError("The eleventh-move fixture changed; review this capture before reuse.")

with contextlib.redirect_stdout(io.StringIO()):
    eleventh = json.loads(gzip.decompress(ELEVENTH_FIXTURE.read_bytes()))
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

def save_machine():
    regions = [(begin, bytes(cpu.mem_read(begin, end - begin + 1)))
               for begin, end, _permissions in cpu.mem_regions()]
    state = dict(heap=globals_["heap"].copy(),
        globalBlocks=copy.deepcopy(globals_["global_blocks"]),
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
        nextGlobalHandle=globals_["next_global_handle"][0],
        nextGlobalOffset=globals_["next_global_offset"][0],
        nextGlobalSegment=globals_["next_global_segment"][0],
        userCalls=globals_["user_calls"].copy(), statusCalls=globals_["status_calls"].copy(),
        reusableLocalBlocks=native["invoke_player_action"].__globals__["reusable_local_blocks"].copy())
    return cpu.context_save(), regions, state

def restore_machine(snapshot):
    context, regions, state = snapshot
    for begin, memory in regions:
        cpu.mem_write(begin, memory)
    cpu.context_restore(context)
    globals_["heap"].clear(); globals_["heap"].update(state["heap"])
    globals_["global_blocks"].clear(); globals_["global_blocks"].update(state["globalBlocks"])
    globals_["next_handle"], globals_["next_pointer"] = state["nextHandle"], state["nextPointer"]
    globals_["next_global_handle"][0] = state["nextGlobalHandle"]
    globals_["next_global_offset"][0] = state["nextGlobalOffset"]
    globals_["next_global_segment"][0] = state["nextGlobalSegment"]
    globals_["user_calls"][:] = state["userCalls"]
    globals_["status_calls"][:] = state["statusCalls"]
    native["invoke_player_action"].__globals__["reusable_local_blocks"][:] = state["reusableLocalBlocks"]

for eleventh_frontier in eleventh["frontiers"]:
    for eleventh_action in eleventh_frontier["actions"]:
        before = bytes.fromhex(eleventh_frontier["state"]["dataSegment"])
        after = bytes.fromhex(eleventh_action["state"]["dataSegment"])
        if after[0x4e23:0x4e24] == before[0x4e23:0x4e24] and after[0x4e22:0x4e23] == before[0x4e22:0x4e23]:
            continue
        actions = []
        restore_compact_source()
        prefix = (1, 1, 1, eleventh_frontier["fourthAction"], eleventh_frontier["fifthAction"],
                  eleventh_frontier["sixthAction"], eleventh_frontier["seventhAction"],
                  eleventh_frontier["eighthAction"], eleventh_frontier["ninthAction"],
                  eleventh_frontier["tenthAction"], eleventh_action["action"])
        for prefix_action in prefix:
            native["invoke_player_action"](prefix_action)
        source_state = native["capture"]()
        expected_source_data = bytes.fromhex(eleventh_action["state"]["dataSegment"])
        changed = [key for key in prefix_keys if source_state[key] != eleventh_action["state"][key]]
        data_diff = next((i for i, (left, right) in enumerate(zip(
            bytes.fromhex(source_state["dataSegment"]), expected_source_data))
            if i < 0x6000 and left != right), None)
        if data_diff is not None or changed:
            raise AssertionError(f"Native prefix through {prefix} changed: data={data_diff}, fields={changed}.")
        prefix_snapshot = save_machine()
        for action in range(1, 9):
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
            restore_machine(prefix_snapshot)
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
            print(f"native twelfth frontier after {prefix}: action {action}, return {actions[-1]['nativeReturn']}, "
                  f"handlers {len(trace['handlerCalls'])}, RNG {len(trace['randomCalls'])}, "
                  f"minimum SP {minimum_sp[0]:#x}", flush=True)
        frontiers.append(dict(fourthAction=eleventh_frontier["fourthAction"],
            fifthAction=eleventh_frontier["fifthAction"], sixthAction=eleventh_frontier["sixthAction"],
            seventhAction=eleventh_frontier["seventhAction"], eighthAction=eleventh_frontier["eighthAction"],
            ninthAction=eleventh_frontier["ninthAction"], tenthAction=eleventh_frontier["tenthAction"],
            eleventhAction=eleventh_action["action"],
            state=eleventh_action["state"], actions=actions))

fixture = dict(eleventhMoveFixtureSha256=ELEVENTH_HASH, nativeSourceSha256=native["native"]["SOURCE_HASH"],
              source=source, frontiers=frontiers,
              limits=["Each frontier replays the pinned level-twenty transition and eleven-action route.",
                      "Only successful eleventh-action inputs and their twelfth actions are covered."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      frontiers=len(frontiers), cases=sum(len(frontier["actions"]) for frontier in frontiers)), indent=2))

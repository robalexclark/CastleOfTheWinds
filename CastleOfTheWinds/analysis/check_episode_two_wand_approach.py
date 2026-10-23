"""Capture the native level-two route onto the Wand floor-item cell."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-wand-approach-oracle.json.gz"
MOVEMENT_OUTPUT = EVIDENCE / "episode-2-level2-movement-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
ENTRY_HASH = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11"

saved = MOVEMENT_OUTPUT.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        movement = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_two_movement.py"))
finally:
    MOVEMENT_OUTPUT.write_bytes(saved)

n = movement["n"]
assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
assert n["level_two_result"]["resultSha256"] == ENTRY_HASH
cpu, heap, base = n["cpu"], n["heap"], n["DATA_BASE"]
cpu.mem_write(base, n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
n["story_page_mode"] = False

actions = [1, 1, 1, 3, 3, 3, 3, 3]
positions = [(12, 23), (12, 22), (12, 21), (13, 21), (14, 21), (15, 21), (16, 21), (17, 21)]
steps = []
digest = hashlib.sha256(bytes.fromhex(ENTRY_HASH))
entries = {"defaultHandler": 0x1142, "attackRound": 0x4198, "descriptorAction": 0x4204,
           "hitCheck": 0x4374, "attackDamage": 0x440c, "followPlayer": 0x3724,
           "selectTarget": 0x3612, "wakeMove": 0x3672, "moveToward": 0x3750, "wander": 0x3986}
code_base = n["segments"][15]["address"]
random_entry = n["segments"][8]["address"] + 0x31a
random_return = n["segments"][8]["address"] + 0x35e
call_entries, random_calls = [], []
current_step = -1
trace_enabled = True

def trace_calls(_cpu, address, _size, _user):
    if trace_enabled and address - code_base in entries.values():
        call_entries[current_step].append(next(name for name, offset in entries.items() if offset == address - code_base))

def trace_random(_cpu, address, _size, _user):
    if not trace_enabled:
        return
    if address == random_entry:
        sp = _cpu.reg_read(UC_X86_REG_SP)
        ss = _cpu.reg_read(UC_X86_REG_SS)
        bound = struct.unpack("<H", _cpu.mem_read(((ss << 4) + sp + 4) & 0xfffff, 2))[0]
        return_ip, return_cs = struct.unpack("<HH", _cpu.mem_read(((ss << 4) + sp) & 0xfffff, 4))
        random_calls[current_step].append(dict(input=bytes(_cpu.mem_read(base + 0x4fca, 4)).hex(),
            bound=bound, output=None, value=None, returnCS=return_cs, returnIP=return_ip))
    elif address == random_return:
        call = random_calls[current_step][-1]
        call["output"] = bytes(_cpu.mem_read(base + 0x4fca, 4)).hex()
        call["value"] = _cpu.reg_read(UC_X86_REG_AX) & 0xffff

cpu.hook_add(UC_HOOK_CODE, trace_calls)
cpu.hook_add(UC_HOOK_CODE, trace_random)
for action, position in zip(actions, positions):
    current_step += 1
    call_entries.append([])
    random_calls.append([])
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](action)
    native_return = cpu.reg_read(UC_X86_REG_AX)
    data, state, calendar, map_hash = movement["capture_state"]()
    assert (data[0x4E23], data[0x4E22]) == position
    allocations = movement["capture_allocations"]()
    step = dict(action=action, nativeReturn=native_return, position=list(position), state=state,
                calendarEffects=calendar, map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy(), allocations=allocations,
                callEntries=call_entries[current_step], rngCalls=random_calls[current_step],
                dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest())
    steps.append(step)
    digest.update(struct.pack("<HB", action, native_return))
    for name in movement["state_ranges"]:
        digest.update(bytes.fromhex(state[name]))
    for name in movement["calendar_ranges"]:
        digest.update(bytes.fromhex(calendar[name]))
    digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["statusCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["callEntries"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["rngCalls"], separators=(",", ":")).encode())
    digest.update(bytes.fromhex(map_hash))
    digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    for item in allocations:
        digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))

assert [step["nativeReturn"] for step in steps] == [1, 1, 1, 1, 1, 1, 1, 0]
assert steps[-1]["statusCalls"] == [[1, "The Rat-Man hits you!"]], steps[-1]["statusCalls"]
assert steps[-1]["map"][((21 * 64 + 17) * 3 + 2) * 2:((21 * 64 + 17) * 3 + 3) * 2] == "29"
sp = 0xE000
cpu.mem_write(base + sp, struct.pack("<HH", 0xFFF0, 0xD000))
for register, value in ((UC_X86_REG_CS, n["segments"][4]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, sp)):
    cpu.reg_write(register, value)
n["user_calls"].clear()
n["status_calls"].clear()
cpu.emu_start(n["segments"][4]["address"] + 0x0AF6, 0xDFFF0, count=2_000_000)
assert cpu.reg_read(UC_X86_REG_AX) == 1
pickup_data = bytes(cpu.mem_read(base, 0x10000))
pickup = dict(nativeReturn=cpu.reg_read(UC_X86_REG_AX), statusCalls=n["status_calls"].copy(),
              map=pickup_data[0x0CF2:0x0CF2 + 0x3000].hex(), dataSegment=pickup_data.hex(),
              dataSegmentSha256=hashlib.sha256(pickup_data).hexdigest(), allocations=movement["capture_allocations"]())
assert pickup["statusCalls"] == [[0, "Wand"]]
pickup["resultSha256"] = hashlib.sha256(json.dumps(pickup, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Replay the same six-step prefix with a seed whose native bound-2 wake result is one.
cpu.mem_write(base, n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
n["story_page_mode"] = False
trace_enabled = False
for action in actions[:6]:
    n["invoke_transition_action"](action)
branch_input = bytes(cpu.mem_read(base, 0x10000))
branch_seed = 0x8000
cpu.mem_write(base + 0x4fca, struct.pack("<I", branch_seed))
current_step = len(call_entries)
call_entries.append([])
random_calls.append([])
trace_enabled = True
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](actions[6])
branch_data, branch_state, branch_calendar, branch_map_hash = movement["capture_state"]()
branch_allocations = movement["capture_allocations"]()
branch = dict(action=actions[6], seed=branch_seed, sourceDataSha256=hashlib.sha256(
                  branch_input[:0x4fca] + struct.pack("<I", branch_seed) + branch_input[0x4fce:]).hexdigest(),
              nativeReturn=cpu.reg_read(UC_X86_REG_AX) & 0xffff, position=[branch_data[0x4e23], branch_data[0x4e22]],
              state=branch_state, calendarEffects=branch_calendar,
              map=branch_data[0x0cf2:0x0cf2 + 0x3000].hex(), mapSha256=branch_map_hash,
              statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy(),
              allocations=branch_allocations, callEntries=call_entries[current_step],
              rngCalls=random_calls[current_step], dataSegment=branch_data.hex(),
              dataSegmentSha256=hashlib.sha256(branch_data).hexdigest())
branch["resultSha256"] = hashlib.sha256(json.dumps(branch, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
continuation_steps = []
continuation_digest = hashlib.sha256(branch_data)
for action in [7, 7, 7, 7]:
    current_step = len(call_entries)
    call_entries.append([])
    random_calls.append([])
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](action)
    continuation_return = cpu.reg_read(UC_X86_REG_AX) & 0xffff
    continuation_data, continuation_state, continuation_calendar, continuation_map_hash = movement["capture_state"]()
    continuation_allocations = movement["capture_allocations"]()
    continuation_step = dict(action=action, nativeReturn=continuation_return,
        position=[continuation_data[0x4e23], continuation_data[0x4e22]], state=continuation_state,
        calendarEffects=continuation_calendar, map=continuation_data[0x0cf2:0x0cf2 + 0x3000].hex(),
        mapSha256=continuation_map_hash, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy(),
        allocations=continuation_allocations, callEntries=call_entries[current_step].copy(),
        rngCalls=random_calls[current_step].copy(), dataSegment=continuation_data.hex(),
        dataSegmentSha256=hashlib.sha256(continuation_data).hexdigest())
    continuation_steps.append(continuation_step)
    continuation_digest.update(struct.pack("<HB", action, continuation_return))
    for name in movement["state_ranges"]:
        continuation_digest.update(bytes.fromhex(continuation_state[name]))
    for name in movement["calendar_ranges"]:
        continuation_digest.update(bytes.fromhex(continuation_calendar[name]))
    continuation_digest.update(json.dumps(continuation_step["userCalls"], separators=(",", ":")).encode())
    continuation_digest.update(json.dumps(continuation_step["statusCalls"], separators=(",", ":")).encode())
    continuation_digest.update(json.dumps(continuation_step["callEntries"], separators=(",", ":")).encode())
    continuation_digest.update(json.dumps(continuation_step["rngCalls"], separators=(",", ":")).encode())
    continuation_digest.update(bytes.fromhex(continuation_map_hash))
    continuation_digest.update(bytes.fromhex(continuation_step["dataSegmentSha256"]))
    for item in continuation_allocations:
        continuation_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))
continuation = dict(sourceDataSha256=branch["dataSegmentSha256"], actions=[7, 7, 7, 7], steps=continuation_steps,
                    resultSha256=continuation_digest.hexdigest())
result = dict(sourceSha256=SOURCE_HASH, entryResultSha256=ENTRY_HASH, actions=actions,
              positions=[list(position) for position in positions], steps=steps, pickup=pickup,
              ratManPursuit=branch, ratManPursuitContinuation=continuation,
              instructionSlices=movement["slices"], resultSha256=digest.hexdigest(),
              emulator="Unicorn UC_MODE_16 executes original C2 player movement, the level-two tile-event dispatcher, scheduler and Rat-Man handler; no RNG values are forced.",
              limitations=["One fresh mode0 level-two route from the arrival archway to the native Wand floor cell (17,21), including the Rat-Man turn on arrival.",
                           "A captured alternate seed wakes the Rat-Man and moves it one cell; four further actions capture two target refreshes and two follow steps. Other species13 states remain unverified.",
                           "The route does not collect the Wand automatically; Get remains a separate native action."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps(dict(actions=actions, positions=positions, finalNativeReturn=steps[-1]["nativeReturn"],
                      finalStatusCalls=steps[-1]["statusCalls"], pickupMessages=pickup["statusCalls"],
                      ratManPursuit=dict(seed=branch_seed, sourceDataSha256=branch["sourceDataSha256"],
                                         position=branch["position"], statusCalls=branch["statusCalls"],
                                         callEntries=branch["callEntries"], rngCalls=branch["rngCalls"],
                                         resultSha256=branch["resultSha256"]),
                      ratManPursuitContinuation=dict(positions=[step["position"] for step in continuation_steps],
                          messages=[step["statusCalls"] for step in continuation_steps],
                          calls=[step["callEntries"] for step in continuation_steps],
                          rngCalls=[step["rngCalls"] for step in continuation_steps],
                          resultSha256=continuation["resultSha256"]),
                      finalCalls=steps[-1]["callEntries"], rngCalls=[step["rngCalls"] for step in steps],
                      pickupResultSha256=pickup["resultSha256"], resultSha256=result["resultSha256"],
                      output=str(OUTPUT)), indent=2))

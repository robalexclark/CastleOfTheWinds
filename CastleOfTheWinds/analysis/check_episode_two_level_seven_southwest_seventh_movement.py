"""Capture all seventh directions after the exact westward southwest prefix."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-sixth-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-seventh-movement-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
source_case = next((case for case in parent["cases"] if case["action"] == 7), None)
if source_case is None:
    raise RuntimeError("The exact westward sixth-action source is absent")
source = source_case["state"]

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
g, cpu, base = native["globals_"], native["cpu"], native["base"]
data = bytes.fromhex(source["dataSegment"])

def restore(state):
    state_data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, state_data)
    g["heap"].clear()
    g["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", state_data, handle)[0]
        g["heap"][handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    for allocation in state.get("globalAllocations", []):
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        g["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    g["next_handle"], g["next_pointer"] = state["nextHandle"], state["nextPointer"]
    for name, key in (("next_global_handle", "nextGlobalHandle"), ("next_global_offset", "nextGlobalOffset"),
                      ("next_global_segment", "nextGlobalSegment")):
        if key in state:
            g[name][0] = state[key]
    harness["reusable_local_blocks"].clear()
    if native["capture"]()["sha256"] != state["sha256"]:
        raise RuntimeError("Restored native southwest frontier source differs")

cases = []
for action in range(1, 9):
    restore(source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    cases.append(dict(action=action, trace=trace, state=native["capture"]()))

eighth_source = next(case["state"] for case in cases if case["action"] == 7)
eighth_cases = []
for action in range(1, 9):
    restore(eighth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    eighth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

ninth_source = next(case["state"] for case in eighth_cases if case["action"] == 7)
ninth_cases = []
for action in range(1, 9):
    restore(ninth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    ninth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

tenth_source = next(case["state"] for case in ninth_cases if case["action"] == 7)
tenth_cases = []
for action in range(1, 9):
    restore(tenth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    tenth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

eleventh_source = next(case["state"] for case in tenth_cases if case["action"] == 7)
eleventh_cases = []
for action in range(1, 9):
    restore(eleventh_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    eleventh_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

twelfth_source = next(case["state"] for case in eleventh_cases if case["action"] == 6)
twelfth_cases = []
for action in range(1, 9):
    restore(twelfth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    twelfth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

thirteenth_source = next(case["state"] for case in twelfth_cases if case["action"] == 5)
thirteenth_cases = []
for action in range(1, 9):
    restore(thirteenth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    thirteenth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

fourteenth_source = next(case["state"] for case in thirteenth_cases if case["action"] == 5)
fourteenth_cases = []
for action in range(1, 9):
    restore(fourteenth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    fourteenth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

fifteenth_source = next(case["state"] for case in fourteenth_cases if case["action"] == 5)
fifteenth_cases = []
for action in range(1, 9):
    restore(fifteenth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    fifteenth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

sixteenth_source = next(case["state"] for case in fifteenth_cases if case["action"] == 5)
sixteenth_cases = []
for action in range(1, 9):
    restore(sixteenth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    sixteenth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

seventeenth_source = next(case["state"] for case in sixteenth_cases if case["action"] == 5)
seventeenth_cases = []
for action in range(1, 9):
    restore(seventeenth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    seventeenth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

eighteenth_source = next(case["state"] for case in seventeenth_cases if case["action"] == 5)
eighteenth_cases = []
for action in range(1, 9):
    restore(eighteenth_source)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    eighteenth_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"],
              sourcePrefix=[6, 6, 6, 7, 7, 7], sourceStateSha256=source["sha256"],
              sourcePosition=[data[0x4e23], data[0x4e22]], cases=cases,
              eighthSourcePrefix=[6, 6, 6, 7, 7, 7, 7], eighthSourceStateSha256=eighth_source["sha256"],
              eighthCases=eighth_cases,
              ninthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7], ninthSourceStateSha256=ninth_source["sha256"],
              ninthCases=ninth_cases,
              tenthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7], tenthSourceStateSha256=tenth_source["sha256"],
              tenthCases=tenth_cases,
              eleventhSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7],
              eleventhSourceStateSha256=eleventh_source["sha256"], eleventhCases=eleventh_cases,
              twelfthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6],
              twelfthSourceStateSha256=twelfth_source["sha256"], twelfthCases=twelfth_cases,
              thirteenthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5],
              thirteenthSourceStateSha256=thirteenth_source["sha256"], thirteenthCases=thirteenth_cases,
              fourteenthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5],
              fourteenthSourceStateSha256=fourteenth_source["sha256"], fourteenthCases=fourteenth_cases,
              fifteenthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5],
              fifteenthSourceStateSha256=fifteenth_source["sha256"], fifteenthCases=fifteenth_cases,
              sixteenthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5],
              sixteenthSourceStateSha256=sixteenth_source["sha256"], sixteenthCases=sixteenth_cases,
              seventeenthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5, 5],
              seventeenthSourceStateSha256=seventeenth_source["sha256"], seventeenthCases=seventeenth_cases,
              eighteenthSourcePrefix=[6, 6, 6, 7, 7, 7, 7, 7, 7, 7, 6, 5, 5, 5, 5, 5, 5],
              eighteenthSourceStateSha256=eighteenth_source["sha256"], eighteenthCases=eighteenth_cases,
              limitation="All seventh through eighteenth directions from one exact southwest frontier chain.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(),
                      actions=[case["action"] for case in cases],
                      positions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                  bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in cases],
                      eighthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                        bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in eighth_cases],
                      ninthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                       bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in ninth_cases],
                      tenthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                       bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in tenth_cases],
                      eleventhPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                          bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in eleventh_cases],
                      twelfthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                         bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in twelfth_cases],
                      thirteenthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                            bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in thirteenth_cases],
                      fourteenthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                            bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in fourteenth_cases],
                      fifteenthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                           bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in fifteenth_cases],
                      sixteenthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                           bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in sixteenth_cases],
                      seventeenthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                             bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in seventeenth_cases],
                      eighteenthPositions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                            bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in eighteenth_cases]), indent=2))

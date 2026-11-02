"""Capture all native tenth moves after another southwest move toward the lower level-six stair."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level6-20261107-north-east-south-south-southwest-southwest-ninth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level6-20261107-north-east-south-south-southwest-southwest-southwest-tenth-moves-oracle.json.gz"
ROUTE_HASH = "414ff686fd6a6f4baf1479b119c7f6b8539e3b1785ded48a8b9a3bc7b62a908e"
route_bytes = PARENT.read_bytes()
if hashlib.sha256(route_bytes).hexdigest() != ROUTE_HASH:
    raise AssertionError("Pinned level-five route fixture changed.")
route = json.loads(gzip.decompress(route_bytes))
source_branch = next(case for case in route["cases"] if case["action"] == 6)
source = source_branch["state"]
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
cpu, base, runtime = native["cpu"], native["base"], native["globals_"]
data = bytes.fromhex(source["dataSegment"])
if struct.unpack_from("<H", data, 0x96)[0] != 6 or (data[0x4e23], data[0x4e22]) != (56, 10):
    raise AssertionError("Pinned third-southwest branch did not reach the expected tenth-move state.")

def restore():
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base, data)
    runtime["heap"].clear()
    runtime["global_blocks"].clear()
    for allocation in source["allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        assert pointer and len(raw) == allocation["length"]
        runtime["heap"][handle] = pointer, len(raw)
        cpu.mem_write(base + pointer, raw)
    runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
    for name, key in (("next_global_handle", "nextGlobalHandle"), ("next_global_offset", "nextGlobalOffset"),
                      ("next_global_segment", "nextGlobalSegment")):
        if key in source:
            runtime[name][0] = source[key]
    harness["reusable_local_blocks"].clear()

cases = []
for action in range(1, 9):
    restore()
    before = len(runtime["status_calls"])
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    state = native["capture"]()
    cases.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace,
                      state=state, statusDelta=state["statusCalls"][before:]))
result = dict(sourceSha256=route["sourceSha256"], parentFixtureSha256=ROUTE_HASH,
              parentResultSha256=route["resultSha256"], source=source, previousAction=6, previousActions=[1, 1, 1, 3, 5, 5, 6, 6, 6], cases=cases,
              limitations=["Eight native tenth moves after three northward actions, east, two southward actions and three southwest moves.",
                           "The source descends from one captured level-five constructor seed and route, then two northward actions."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    resultSha256=result["resultSha256"], branches=[dict(action=c["action"], nativeReturn=c["nativeReturn"],
    position=[bytes.fromhex(c["state"]["dataSegment"])[0x4e23], bytes.fromhex(c["state"]["dataSegment"])[0x4e22]],
    status=[entry[1] for entry in c["statusDelta"]]) for c in cases]), indent=2))

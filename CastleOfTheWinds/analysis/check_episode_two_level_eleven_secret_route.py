"""Capture a native level-eleven route to the wall cluster beside the level-twelve stair path."""
import contextlib, gzip, hashlib, io, json, os, runpy, struct, tempfile
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-eleven-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-eleven-secret-route-oracle.json.gz"
source_bytes = SOURCE.read_bytes(); source = json.loads(gzip.decompress(source_bytes)); source_state = source["state"]
old_output = os.environ.get("CASTLE_L6_OUTPUT")
try:
    with tempfile.TemporaryDirectory(prefix="cotw-level11-secret-route-") as temporary:
        os.environ["CASTLE_L6_OUTPUT"] = str(Path(temporary) / "unused-level-six-fixture.json.gz")
        with contextlib.redirect_stdout(io.StringIO()):
            native = runpy.run_path(str(ROOT / "CastleOfTheWinds" / "analysis/check_episode_two_level_six_transition.py"))["native"]
finally:
    if old_output is None: os.environ.pop("CASTLE_L6_OUTPUT", None)
    else: os.environ["CASTLE_L6_OUTPUT"] = old_output
cpu, base = native["cpu"], native["base"]
runtime, calls = native["globals_"], native["native"]
data = bytes.fromhex(source_state["dataSegment"]); cpu.mem_write(base, data)
runtime["heap"].clear(); runtime["global_blocks"].clear()
for allocation in source_state["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    runtime["heap"][handle] = pointer, len(record); cpu.mem_write(base + pointer, record)
for allocation in source_state["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    runtime["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
runtime["next_handle"] = source_state["nextHandle"]; runtime["next_pointer"] = source_state["nextPointer"]
runtime["next_global_handle"][0] = source_state["nextGlobalHandle"]
runtime["next_global_offset"][0] = source_state["nextGlobalOffset"]
runtime["next_global_segment"][0] = source_state["nextGlobalSegment"]
actions = [6, 6, 6, 7, 7, 7, 7, 7]
traces = []
for action in actions:
    calls["user_calls"].clear(); calls["status_calls"].clear(); native["start_transition_trace"]()
    try: native["invoke_player_action"](action)
    finally: creature_trace = native["stop_transition_trace"]()
    traces.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
        state=native["capture"](), creatureTrace=creature_trace,
        userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy()))
calls["user_calls"].clear(); calls["status_calls"].clear(); native["start_transition_trace"]()
try: native["invoke_player_action"](42)
finally: search_trace = native["stop_transition_trace"]()
search = dict(action=42, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
    state=native["capture"](), creatureTrace=search_trace,
    userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy())
calls["user_calls"].clear(); calls["status_calls"].clear(); native["start_transition_trace"]()
try: native["invoke_player_action"](5)
finally: south_trace = native["stop_transition_trace"]()
south = dict(action=5, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
    state=native["capture"](), creatureTrace=south_trace,
    userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy())
calls["user_calls"].clear(); calls["status_calls"].clear(); native["start_transition_trace"]()
try: native["invoke_player_action"](4)
finally: southeast_trace = native["stop_transition_trace"]()
southeast = dict(action=4, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
    state=native["capture"](), creatureTrace=southeast_trace,
    userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy())
continuation = []
for action in [7, 7, 7, 5, 5]:
    calls["user_calls"].clear(); calls["status_calls"].clear(); native["start_transition_trace"]()
    try: native["invoke_player_action"](action)
    finally: creature_trace = native["stop_transition_trace"]()
    continuation.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
        state=native["capture"](), creatureTrace=creature_trace,
        userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy()))
result = dict(sourceSha256=source["sourceSha256"],
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), actions=actions, traces=traces,
    search=search, south=south, southeast=southeast, continuation=continuation,
    emulator="Original CASTLE2 actions6,6,6,7,7,7,7,7 from the captured level-eleven stair entry. The final position is adjacent to the connected hidden-wall cluster at the approach to the recorded level-twelve stair; all allocator/cache/RNG state is restored and RNG values are not forced.",
    limitations=["One captured level-eleven seed and this eight-move route only; the hidden wall search and later route are not included."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    branches=[dict(action=t["action"], moved=t["nativeReturn"],
      position=[bytes.fromhex(t["state"]["dataSegment"])[0x4e23], bytes.fromhex(t["state"]["dataSegment"])[0x4e22]],
      handlers=len(t["creatureTrace"]["handlerCalls"]), rng=len(t["creatureTrace"]["randomCalls"]),
      stateSha256=t["state"]["sha256"]) for t in traces]), indent=2))

"""Capture native level-eleven up-stair return and immediate return descent."""
import contextlib, gzip, hashlib, io, json, os, runpy, struct, tempfile
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-eleven-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-eleven-return-oracle.json.gz"
source_bytes = SOURCE.read_bytes(); source = json.loads(gzip.decompress(source_bytes)); state = source["state"]
old_output = os.environ.get("CASTLE_L6_OUTPUT")
try:
    with tempfile.TemporaryDirectory(prefix="cotw-level11-return-") as temporary:
        os.environ["CASTLE_L6_OUTPUT"] = str(Path(temporary) / "unused-level-six-fixture.json.gz")
        with contextlib.redirect_stdout(io.StringIO()):
            native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))["native"]
finally:
    if old_output is None: os.environ.pop("CASTLE_L6_OUTPUT", None)
    else: os.environ["CASTLE_L6_OUTPUT"] = old_output
cpu, base = native["cpu"], native["base"]
runtime, calls = native["globals_"], native["native"]
def restore_source():
    data = bytes.fromhex(state["dataSegment"]); cpu.mem_write(base, data)
    runtime["heap"].clear(); runtime["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        runtime["heap"][handle] = pointer, len(record); cpu.mem_write(base + pointer, record)
    for allocation in state["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        runtime["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    runtime["next_handle"] = state["nextHandle"]; runtime["next_pointer"] = state["nextPointer"]
    runtime["next_global_handle"][0] = state["nextGlobalHandle"]
    runtime["next_global_offset"][0] = state["nextGlobalOffset"]
    runtime["next_global_segment"][0] = state["nextGlobalSegment"]
def capture(action):
    calls["user_calls"].clear(); calls["status_calls"].clear(); native["start_transition_trace"]()
    try: native["invoke_player_action"](action)
    finally: creature_trace = native["stop_transition_trace"]()
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
        state=native["capture"](), creatureTrace=creature_trace,
        userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy())
restore_source()
no_down_stair = capture(10)
restore_source()
traces = []
for action in (9, 10):
    traces.append(capture(action))
result = dict(sourceSha256=source["sourceSha256"], sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    noDownStair=no_down_stair, traces=traces,
    emulator="Original CASTLE2 action10 no-stair refusal and actions9 then10, starting from the captured level-eleven stair-entry state; full allocator and cache state restored; RNG is seeded by the fixture and never forced.",
    limitations=["One captured level-eleven entry seed and immediate up/down stair round trip only."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    branches=[dict(action=t["action"], nativeReturn=t["nativeReturn"],
      level=struct.unpack_from("<H", bytes.fromhex(t["state"]["dataSegment"]), 0x96)[0],
      position=[bytes.fromhex(t["state"]["dataSegment"])[0x4e23], bytes.fromhex(t["state"]["dataSegment"])[0x4e22]],
      handlers=len(t["creatureTrace"]["handlerCalls"]), rng=len(t["creatureTrace"]["randomCalls"]),
      stateSha256=t["state"]["sha256"]) for t in traces]), indent=2))

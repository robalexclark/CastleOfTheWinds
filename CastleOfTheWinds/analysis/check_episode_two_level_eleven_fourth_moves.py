"""Capture all native fourth actions from each captured level-eleven third move."""
import contextlib, gzip, hashlib, io, json, os, runpy, struct, tempfile
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-eleven-third-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-eleven-fourth-moves-oracle.json.gz"
source_bytes = SOURCE.read_bytes(); source = json.loads(gzip.decompress(source_bytes))
old_output = os.environ.get("CASTLE_L6_OUTPUT")
try:
    with tempfile.TemporaryDirectory(prefix="cotw-level11-second-moves-") as temporary:
        os.environ["CASTLE_L6_OUTPUT"] = str(Path(temporary) / "unused-level-six-fixture.json.gz")
        with contextlib.redirect_stdout(io.StringIO()):
            native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))["native"]
finally:
    if old_output is None: os.environ.pop("CASTLE_L6_OUTPUT", None)
    else: os.environ["CASTLE_L6_OUTPUT"] = old_output
cpu, base = native["cpu"], native["base"]
runtime, calls = native["globals_"], native["native"]
def load_state(state):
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
    calls["user_calls"].clear(); calls["status_calls"].clear()
traces = []
for previous in source["traces"]:
    for action in range(1, 9):
        load_state(previous["state"]); native["start_transition_trace"]()
        try: native["invoke_player_action"](action)
        finally: creature_trace = native["stop_transition_trace"]()
        traces.append(dict(firstAction=previous["firstAction"], secondAction=previous["secondAction"], thirdAction=previous["action"], action=action,
            nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), state=native["capture"](),
            creatureTrace=creature_trace, userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy()))
result = dict(sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), traces=traces,
    instructionSlices={"playerAction": dict(segmentIndex=5, offset=0, length=0x3e0,
      sha256=hashlib.sha256(native["segments"][5]["original"][:0x3e0]).hexdigest())},
    emulator="Original CASTLE2 player actions1-8 from each captured level-eleven third-move state. Each branch restores full native data, heap, global allocations and allocator state; no RNG results are forced.",
    limitations=["All 4096 fourth actions from the captured landing and seed only; longer movement paths remain untested."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
  branches=[dict(first=t["firstAction"], second=t["secondAction"], third=t["thirdAction"], action=t["action"], moved=t["nativeReturn"],
    position=[bytes.fromhex(t["state"]["dataSegment"])[0x4e23], bytes.fromhex(t["state"]["dataSegment"])[0x4e22]],
    handlers=t["creatureTrace"]["handlerCalls"], rng=len(t["creatureTrace"]["randomCalls"])) for t in traces]), indent=2))

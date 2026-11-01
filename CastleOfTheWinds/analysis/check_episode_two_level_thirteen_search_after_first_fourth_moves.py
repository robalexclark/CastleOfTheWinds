"""Capture all fourth directions from unique moved alternate level-thirteen Search states."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-search-after-first-third-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-search-after-first-fourth-moves-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "8ba5ee041f5307f4ff01f5907a6690ae7d2c5cc312c37180e176d1fb104e2ec5":
    raise AssertionError("Alternate third-frontier fixture changed.")
fixture = json.loads(gzip.decompress(source_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]


def restore(state):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        globals_["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in state["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = state["nextHandle"], state["nextPointer"]
    globals_["next_global_handle"][0] = state["nextGlobalHandle"]
    globals_["next_global_offset"][0] = state["nextGlobalOffset"]
    globals_["next_global_segment"][0] = state["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()


def fingerprint(state):
    data = bytes.fromhex(state["dataSegment"])
    digest = hashlib.sha256()
    for allocation in sorted(state["allocations"], key=lambda item: item["handle"]):
        record = bytes.fromhex(allocation["hex"])
        digest.update(struct.pack("<HH", allocation["handle"], len(record)))
        digest.update(record)
    seen = {item["handle"] for item in state["allocations"]}
    for index in range(1, 256):
        handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
        if handle and handle not in seen:
            allocation = next(item for item in state["allocations"] if item["handle"] == handle)
            record = bytes.fromhex(allocation["hex"])
            digest.update(struct.pack("<HH", handle, len(record)))
            digest.update(record)
    return hashlib.sha256(data[:0x6000]).hexdigest() + ":" + digest.hexdigest()


parents, seen = [], set()
for parent in fixture["parents"]:
    for branch in parent["branches"]:
        if branch["nativeReturn"] == 0:
            continue
        source_input = fingerprint(branch["state"])
        if source_input in seen:
            continue
        seen.add(source_input)
        next_branches = []
        for action in range(1, 9):
            restore(branch["state"])
            native["start_transition_trace"]()
            try:
                native["invoke_player_action"](action)
            finally:
                trace = native["stop_transition_trace"]()
            state = native["capture"]()
            data = bytes.fromhex(state["dataSegment"])
            next_branches.append({
                "action": action,
                "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
                "trace": trace,
                "state": state,
                "position": [data[0x4E23], data[0x4E22]],
            })
        parents.append({
            "sourceInput": source_input,
            "parentAction": parent["parentAction"],
            "action": parent["action"],
            "sourceAction": branch["action"],
            "source": branch["state"],
            "branches": next_branches,
        })

result = {
    "sourceFixtureSha256": hashlib.sha256(source_bytes).hexdigest(),
    "nativeSourceSha256": native["native"]["SOURCE_HASH"],
    "parents": parents,
    "limits": ["All eight fourth directions from each unique moved third-frontier state.",
               "Movement after this frontier remains uncaptured."],
}
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps({
    "output": str(OUTPUT),
    "compressedSha256": hashlib.sha256(compressed).hexdigest(),
    "uniqueSources": len(parents),
    "branches": sum(len(parent["branches"]) for parent in parents),
    "moved": sum(branch["nativeReturn"] != 0 for parent in parents for branch in parent["branches"]),
}, indent=2))

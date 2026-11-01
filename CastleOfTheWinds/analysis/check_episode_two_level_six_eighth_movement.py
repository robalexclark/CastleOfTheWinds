"""Capture all native eighth actions after the exact level-six seventh-action branch."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
PARENT=EVIDENCE/"episode-2-level-six-movement-tree-oracle.json.gz"
OUTPUT=EVIDENCE/"episode-2-level-six-eighth-movement-oracle.json.gz"
pbytes=PARENT.read_bytes(); parent=json.loads(gzip.decompress(pbytes))
parent_hash=hashlib.sha256(pbytes).hexdigest()
with contextlib.redirect_stdout(io.StringIO()):
 harness=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py")); native=harness["native"]
globals_=native["globals_"]; cpu=native["cpu"]; base=native["base"]
source_case=next(c for c in parent["seventhCases"] if c["action"]==1)
source=source_case["state"]
def restore(state):
 data=bytes.fromhex(state["dataSegment"]); cpu.mem_write(base,data)
 globals_["heap"].clear(); globals_["global_blocks"].clear()
 for a in state["allocations"]:
  h=a["handle"]; raw=bytes.fromhex(a["hex"]); ptr=struct.unpack_from("<H",data,h)[0]
  globals_["heap"][h]=(ptr,len(raw)); cpu.mem_write(base+ptr,raw)
 for a in state.get("globalAllocations",[]):
  block={k:a[k] for k in ("offset","length","segment")}; globals_["global_blocks"][a["handle"]]=block
  cpu.mem_write(block["segment"]*16+block["offset"],bytes.fromhex(a["hex"]))
 globals_["next_handle"]=state["nextHandle"]; globals_["next_pointer"]=state["nextPointer"]
 globals_["next_global_handle"][0]=state.get("nextGlobalHandle",globals_["next_global_handle"][0])
 globals_["next_global_offset"][0]=state.get("nextGlobalOffset",globals_["next_global_offset"][0])
 globals_["next_global_segment"][0]=state.get("nextGlobalSegment",globals_["next_global_segment"][0])
 harness["reusable_local_blocks"].clear()
restore(source)
if native["capture"]()["sha256"] != source["sha256"]: raise RuntimeError("Restored source mismatch")
cases=[]
for action in range(1,9):
 restore(source); before=len(globals_["status_calls"]); native["start_transition_trace"]()
 try: native["invoke_player_action"](action)
 finally: trace=native["stop_transition_trace"]()
 state=native["capture"]()
 cases.append(dict(action=action,nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),trace=trace,state=state,
                   statusDelta=state["statusCalls"][before:]))
result=dict(sourceSha256=native["native"]["SOURCE_HASH"],parentFixtureSha256=parent_hash,
 parentResultSha256=parent["resultSha256"],prefix=[3,3,3,3,3,5,1],source=source,cases=cases,
 limitation="One exact level-six action-seven result; other source states and the next movement frontier remain unproven.")
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),parentFixtureSha256=parent_hash,resultSha256=result["resultSha256"],
 compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),returns=[c["nativeReturn"] for c in cases],
 randomCalls=[len(c["trace"]["randomCalls"]) for c in cases]),indent=2))

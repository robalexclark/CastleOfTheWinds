"""Capture all tenth actions from successful branches of the exact level-six ninth frontiers."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
PARENT=EVIDENCE/"episode-2-level-six-ninth-movement-oracle.json.gz";OUTPUT=EVIDENCE/"episode-2-level-six-tenth-movement-oracle.json.gz"
pbytes=PARENT.read_bytes();parent=json.loads(gzip.decompress(pbytes))
with contextlib.redirect_stdout(io.StringIO()):harness=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native=harness["native"];g=native["globals_"];cpu=native["cpu"];base=native["base"]
def restore(state):
 data=bytes.fromhex(state["dataSegment"]);cpu.mem_write(base,data);g["heap"].clear();g["global_blocks"].clear()
 for a in state["allocations"]:
  h=a["handle"];raw=bytes.fromhex(a["hex"]);ptr=struct.unpack_from("<H",data,h)[0];g["heap"][h]=(ptr,len(raw));cpu.mem_write(base+ptr,raw)
 for a in state.get("globalAllocations",[]):
  block={k:a[k] for k in ("offset","length","segment")};g["global_blocks"][a["handle"]]=block;cpu.mem_write(block["segment"]*16+block["offset"],bytes.fromhex(a["hex"]))
 g["next_handle"]=state["nextHandle"];g["next_pointer"]=state["nextPointer"]
 for name,key in (("next_global_handle","nextGlobalHandle"),("next_global_offset","nextGlobalOffset"),("next_global_segment","nextGlobalSegment")):
  if key in state:g[name][0]=state[key]
 harness["reusable_local_blocks"].clear()
frontiers=[]
for parent_frontier in parent["frontiers"]:
 for prior in parent_frontier["branches"]:
  if not prior["nativeReturn"]:continue
  source=prior["state"];branches=[]
  for action in range(1,9):
   restore(source);before=len(g["status_calls"]);native["start_transition_trace"]()
   try:native["invoke_player_action"](action)
   finally:trace=native["stop_transition_trace"]()
   state=native["capture"]();branches.append(dict(action=action,nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),trace=trace,state=state,statusDelta=state["statusCalls"][before:]))
  frontiers.append(dict(eighthAction=parent_frontier["eighthAction"],ninthAction=prior["action"],source=source,branches=branches))
result=dict(sourceSha256=native["native"]["SOURCE_HASH"],parentFixtureSha256=hashlib.sha256(pbytes).hexdigest(),parentResultSha256=parent["resultSha256"],frontiers=frontiers,limitation="Captures tenth actions only after successful ninth actions on the exact previously captured route.")
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),resultSha256=result["resultSha256"],compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),frontiers=len(frontiers),branches=sum(len(x["branches"]) for x in frontiers),successful=sum(b["nativeReturn"] for f in frontiers for b in f["branches"]),randomCalls=sum(len(b["trace"]["randomCalls"]) for f in frontiers for b in f["branches"])),indent=2))

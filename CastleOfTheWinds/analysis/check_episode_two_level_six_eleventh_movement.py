"""Capture all eleventh actions from one exact successful level-six tenth-action branch."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
PARENT=EVIDENCE/"episode-2-level-six-tenth-movement-oracle.json.gz";OUTPUT=EVIDENCE/"episode-2-level-six-eleventh-movement-oracle.json.gz"
pbytes=PARENT.read_bytes();parent=json.loads(gzip.decompress(pbytes))
frontier=next(f for f in parent["frontiers"] if f["eighthAction"]==5 and f["ninthAction"]==1)
source_case=next(b for b in frontier["branches"] if b["action"]==5 and bytes.fromhex(b["state"]["dataSegment"])[0x4e22:0x4e24]!=bytes.fromhex(frontier["source"]["dataSegment"])[0x4e22:0x4e24])
source=source_case["state"]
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
restore(source)
if native["capture"]()["sha256"]!=source["sha256"]:raise RuntimeError("Restored level-six tenth source mismatch")
branches=[]
for action in range(1,9):
 restore(source);before=len(g["status_calls"]);native["start_transition_trace"]()
 try:native["invoke_player_action"](action)
 finally:trace=native["stop_transition_trace"]()
 state=native["capture"]();branches.append(dict(action=action,nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),trace=trace,state=state,statusDelta=state["statusCalls"][before:]))
result=dict(sourceSha256=native["native"]["SOURCE_HASH"],parentFixtureSha256=hashlib.sha256(pbytes).hexdigest(),parentResultSha256=parent["resultSha256"],lineage=dict(eighthAction=5,ninthAction=1,tenthAction=5),source=source,branches=branches,limitation="One exact tenth-action result only; other eleventh-action sources are not established.")
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),resultSha256=result["resultSha256"],compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),returns=[b["nativeReturn"] for b in branches],positions=[(bytes.fromhex(b["state"]["dataSegment"])[0x4e23],bytes.fromhex(b["state"]["dataSegment"])[0x4e22]) for b in branches],randomCalls=[len(b["trace"]["randomCalls"]) for b in branches]),indent=2))

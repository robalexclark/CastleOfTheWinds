"""Capture the exact final step onto the level-six down stair."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
PARENT=EVIDENCE/"episode-2-level-six-seventeenth-movement-oracle.json.gz";OUTPUT=EVIDENCE/"episode-2-level-six-eighteenth-movement-oracle.json.gz"
pbytes=PARENT.read_bytes();parent=json.loads(gzip.decompress(pbytes));selected=[c for c in parent["cases"] if c["action"]==5]
if len(selected)!=1:raise RuntimeError(f"Expected one southward seventeenth-action result, got {len(selected)}")
source=selected[0]["state"];data=bytes.fromhex(source["dataSegment"])
if (data[0x4e23],data[0x4e22])!=(9,44):raise RuntimeError("Captured southward action17 did not reach the stair approach at (9,44)")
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
cases=[]
for action in range(1,9):
 restore(source);before=len(g["status_calls"]);native["start_transition_trace"]()
 try:native["invoke_player_action"](action)
 finally:trace=native["stop_transition_trace"]()
 state=native["capture"]();cases.append(dict(action=action,nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),trace=trace,state=state,statusDelta=state["statusCalls"][before:]))
result=dict(sourceSha256=native["native"]["SOURCE_HASH"],parentFixtureSha256=hashlib.sha256(pbytes).hexdigest(),parentResultSha256=parent["resultSha256"],lineage=dict(action13=6,action14=6,action15=6,action16=6,action17=5),source=source,cases=cases,limitation="Only one exact live route onto the level-six down stair is captured.")
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),resultSha256=result["resultSha256"],compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),branches=len(cases),moves=sum(bytes.fromhex(c["state"]["dataSegment"])[0x4e22:0x4e24]!=bytes.fromhex(source["dataSegment"])[0x4e22:0x4e24] for c in cases),positions=[(bytes.fromhex(c['state']['dataSegment'])[0x4e23],bytes.fromhex(c['state']['dataSegment'])[0x4e22]) for c in cases]),indent=2))

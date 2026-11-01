"""Capture all second actions from each moved exact level-seven southwest-entry state."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2];EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
PARENT=EVIDENCE/"episode-2-level-seven-southwest-entry-movement-oracle.json.gz"
OUTPUT=EVIDENCE/"episode-2-level-seven-southwest-followup-movement-oracle.json.gz"
pbytes=PARENT.read_bytes();parent=json.loads(gzip.decompress(pbytes));source=parent["source"]
raw=bytes.fromhex(source["dataSegment"]);data=bytearray(raw)
if struct.unpack_from("<H",data,0x0096)[0]!=7 or (data[0x4e23],data[0x4e22])!=(59,32):
 raise RuntimeError("Parent fixture is not the captured level-seven southwest entry")
with contextlib.redirect_stdout(io.StringIO()):harness=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native=harness["native"];g=native["globals_"];cpu=native["cpu"];base=native["base"]

def restore(state):
 segment=bytes.fromhex(state["dataSegment"]);cpu.mem_write(base,segment);g["heap"].clear();g["global_blocks"].clear()
 for a in state["allocations"]:
  handle=a["handle"];record=bytes.fromhex(a["hex"]);pointer=struct.unpack_from("<H",segment,handle)[0]
  g["heap"][handle]=(pointer,len(record));cpu.mem_write(base+pointer,record)
 for a in state.get("globalAllocations",[]):
  block={k:a[k] for k in ("offset","length","segment")};g["global_blocks"][a["handle"]]=block
  cpu.mem_write(block["segment"]*16+block["offset"],bytes.fromhex(a["hex"]))
 g["next_handle"]=state["nextHandle"];g["next_pointer"]=state["nextPointer"]
 for name,key in (("next_global_handle","nextGlobalHandle"),("next_global_offset","nextGlobalOffset"),("next_global_segment","nextGlobalSegment")):
  if key in state:g[name][0]=state[key]
 harness["reusable_local_blocks"].clear()
 if native["capture"]()["sha256"]!=state["sha256"]:raise RuntimeError("Restored native level-seven frontier digest differs")

frontiers=[];cases=[]
for first_action in range(1,9):
 restore(source);g["status_calls"].clear();g["user_calls"].clear();native["start_transition_trace"]()
 try:native["invoke_player_action"](first_action)
 finally:first_trace=native["stop_transition_trace"]()
 frontier=native["capture"]();frontiers.append(dict(firstAction=first_action,trace=first_trace,state=frontier))
 for action in range(1,9):
  restore(frontier);g["status_calls"].clear();g["user_calls"].clear();native["start_transition_trace"]()
  try:native["invoke_player_action"](action)
  finally:trace=native["stop_transition_trace"]()
  cases.append(dict(firstAction=first_action,action=action,sourceSha256=frontier["sha256"],trace=trace,state=native["capture"]()))
result=dict(sourceSha256=native["native"]["SOURCE_HASH"],parentFixtureSha256=hashlib.sha256(pbytes).hexdigest(),
 parentResultSha256=parent["resultSha256"],entry=source,frontiers=frontiers,cases=cases,
 limitation="All 64 second actions are captured from each independently restored first-action frontier of the exact southwest level-seven entry.")
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),compresslevel=9,mtime=0))
frontier_positions={f["state"]["sha256"]:(bytes.fromhex(f["state"]["dataSegment"])[0x4e23],bytes.fromhex(f["state"]["dataSegment"])[0x4e22]) for f in frontiers}
print(json.dumps(dict(output=str(OUTPUT),resultSha256=result["resultSha256"],compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
 frontiers=len(frontiers),cases=len(cases),moved=sum((bytes.fromhex(c["state"]["dataSegment"])[0x4e23],bytes.fromhex(c["state"]["dataSegment"])[0x4e22])!=frontier_positions[c["sourceSha256"]] for c in cases),
 handlers=sum(len(c["trace"]["handlerCalls"]) for c in cases),randomCalls=sum(len(c["trace"]["randomCalls"]) for c in cases)),indent=2))

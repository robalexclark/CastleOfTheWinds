"""Capture all native movement directions from the exact level-six southwest stair entry."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
PARENT=EVIDENCE/"episode-2-level-six-down-stair-oracle.json.gz"
OUTPUT=EVIDENCE/"episode-2-level-seven-southwest-entry-movement-oracle.json.gz"
pbytes=PARENT.read_bytes();parent=json.loads(gzip.decompress(pbytes));source=parent["state"]
raw=bytes.fromhex(source["dataSegment"]);data=bytearray(raw)
if struct.unpack_from("<H",data,0x0096)[0]!=7 or (data[0x4e23],data[0x4e22])!=(59,32):
 raise RuntimeError("Parent fixture is not the captured level-seven southwest descent state")

def restore_native():
 with contextlib.redirect_stdout(io.StringIO()):
  harness=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
 native=harness["native"];g=native["globals_"];cpu=native["cpu"];base=native["base"]
 cpu.mem_write(base,raw);g["heap"].clear();g["global_blocks"].clear()
 for a in source["allocations"]:
  h=a["handle"];record=bytes.fromhex(a["hex"]);ptr=struct.unpack_from("<H",data,h)[0];g["heap"][h]=(ptr,len(record));cpu.mem_write(base+ptr,record)
 for a in source.get("globalAllocations",[]):
  block={k:a[k] for k in ("offset","length","segment")};g["global_blocks"][a["handle"]]=block;cpu.mem_write(block["segment"]*16+block["offset"],bytes.fromhex(a["hex"]))
 g["next_handle"]=source["nextHandle"];g["next_pointer"]=source["nextPointer"]
 for name,key in (("next_global_handle","nextGlobalHandle"),("next_global_offset","nextGlobalOffset"),("next_global_segment","nextGlobalSegment")):
  if key in source:g[name][0]=source[key]
 harness["reusable_local_blocks"].clear()
 if native["capture"]()["sha256"]!=source["sha256"]:raise RuntimeError("Restored native level-seven source digest differs")
 return harness,native

cases=[]
for action in range(1,9):
 harness,native=restore_native()
 native["globals_"]["status_calls"].clear();native["globals_"]["user_calls"].clear();native["start_transition_trace"]()
 try:native["invoke_player_action"](action)
 finally:trace=native["stop_transition_trace"]()
 cases.append(dict(action=action,trace=trace,state=native["capture"]()))
result=dict(sourceSha256=native["native"]["SOURCE_HASH"],parentFixtureSha256=hashlib.sha256(pbytes).hexdigest(),parentResultSha256=parent["resultSha256"],source=source,cases=cases,limitation="Each of the eight directions is captured from a fresh restoration of the exact southwest level-seven stair entry.")
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),resultSha256=result["resultSha256"],compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),moves=sum((bytes.fromhex(c["state"]["dataSegment"])[0x4e23],bytes.fromhex(c["state"]["dataSegment"])[0x4e22])!=(data[0x4e23],data[0x4e22]) for c in cases),handlerCalls=[len(c["trace"]["handlerCalls"]) for c in cases],randomCalls=[len(c["trace"]["randomCalls"]) for c in cases]),indent=2))

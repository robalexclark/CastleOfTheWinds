"""Capture all third directions from the moved alternate level-thirteen Search states."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];E=ROOT/"CastleOfTheWinds/evidence/ghidra"
SOURCE=E/"episode-2-level-thirteen-search-after-first-second-moves-oracle.json.gz"
OUTPUT=E/"episode-2-level-thirteen-search-after-first-third-moves-oracle.json.gz"
b=SOURCE.read_bytes()
if hashlib.sha256(b).hexdigest()!="813a1496cc4b1b5ccc713a86c34271f46ab788508c2f5f403eb3aacd4bda0364":raise AssertionError("Alternate second-frontier fixture changed.")
f=json.loads(gzip.decompress(b))
with contextlib.redirect_stdout(io.StringIO()):ep=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
n=ep["native"];cpu,base,g=n["cpu"],n["base"],n["globals_"]
def restore(s):
 d=bytes.fromhex(s["dataSegment"]);cpu.mem_write(base,d);g["heap"].clear();g["global_blocks"].clear()
 for a in s["allocations"]:
  h,r=a["handle"],bytes.fromhex(a["hex"]);ptr=struct.unpack_from("<H",d,h)[0];g["heap"][h]=ptr,len(r);cpu.mem_write(base+ptr,r)
 for a in s["globalAllocations"]:
  block={k:a[k] for k in ("offset","length","segment")};g["global_blocks"][a["handle"]]=block;cpu.mem_write(block["segment"]*16+block["offset"],bytes.fromhex(a["hex"]))
 g["next_handle"],g["next_pointer"]=s["nextHandle"],s["nextPointer"]
 g["next_global_handle"][0],g["next_global_offset"][0],g["next_global_segment"][0]=s["nextGlobalHandle"],s["nextGlobalOffset"],s["nextGlobalSegment"]
 ep["reusable_local_blocks"].clear()
def fingerprint(s):
 d=bytes.fromhex(s["dataSegment"]);h=hashlib.sha256()
 for a in sorted(s["allocations"],key=lambda x:x["handle"]):
  r=bytes.fromhex(a["hex"]);h.update(struct.pack("<HH",a["handle"],len(r)));h.update(r)
 seen={a["handle"] for a in s["allocations"]}
 for i in range(1,256):
  handle=struct.unpack_from("<H",d,0x4a66+i*2)[0]
  if handle and handle not in seen:
   a=next(x for x in s["allocations"] if x["handle"]==handle);r=bytes.fromhex(a["hex"]);h.update(struct.pack("<HH",handle,len(r)));h.update(r)
 return hashlib.sha256(d[:0x6000]).hexdigest()+":"+h.hexdigest()
# Map object records are present in allocations; use data table handles to retain runtime's ordered logical heap.
def heap_hash(s):
 d=bytes.fromhex(s["dataSegment"]);records={a["handle"]:bytes.fromhex(a["hex"]) for a in s["allocations"]}
 for i in range(1,256):
  handle=struct.unpack_from("<H",d,0x4a66+i*2)[0]
  if handle: records[handle]=bytes.fromhex(next(a["hex"] for a in s["allocations"] if a["handle"]==handle))
 h=hashlib.sha256()
 for handle,r in sorted(records.items()):h.update(struct.pack("<HH",handle,len(r)));h.update(r)
 return h.hexdigest()
parents=[];seen=set()
for parent in f["parents"]:
 for first in parent["branches"]:
  if first["nativeReturn"]==0:continue
  key=fingerprint(first["state"])
  if key in seen:continue
  seen.add(key);sub=[]
  for action in range(1,9):
   restore(first["state"]);n["start_transition_trace"]()
   try:n["invoke_player_action"](action)
   finally:t=n["stop_transition_trace"]()
   s=n["capture"]();d=bytes.fromhex(s["dataSegment"])
   sub.append(dict(action=action,nativeReturn=cpu.reg_read(n["UC_X86_REG_AX"]),trace=t,state=s,position=[d[0x4e23],d[0x4e22]]))
  parents.append(dict(sourceInput=key,parentAction=parent["parentAction"],action=first["action"],source=first["state"],branches=sub))
r=dict(sourceFixtureSha256=hashlib.sha256(b).hexdigest(),nativeSourceSha256=n["native"]["SOURCE_HASH"],parents=parents,limits=["All eight third directions from each unique moved second-frontier state.","Later movement from moved outputs remains uncaptured."])
out=gzip.compress(json.dumps(r,separators=(",",":")).encode(),compresslevel=9,mtime=0);OUTPUT.write_bytes(out)
print(json.dumps(dict(output=str(OUTPUT),compressedSha256=hashlib.sha256(out).hexdigest(),uniqueSources=len(parents),branches=len(parents)*8,returns=[sum(x["nativeReturn"]!=0 for x in p["branches"]) for p in parents],positions=[p["branches"][0]["position"] for p in parents]),indent=2))

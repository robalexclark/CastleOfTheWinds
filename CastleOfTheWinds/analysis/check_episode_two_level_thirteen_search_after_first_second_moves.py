"""Capture all next directions from every moved alternate level-thirteen Search frontier."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]; E=ROOT/"CastleOfTheWinds/evidence/ghidra"
SOURCE=E/"episode-2-level-thirteen-search-after-first-north-oracle.json.gz"
OUTPUT=E/"episode-2-level-thirteen-search-after-first-second-moves-oracle.json.gz"
b=SOURCE.read_bytes()
if hashlib.sha256(b).hexdigest()!="532ad62d9b6c11051de67b45e84dcfc0a714cdeeff3e4a1602dedc91312881d7":raise AssertionError("Alternate north-frontier fixture changed.")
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
parents=[]
for first in f["branches"]:
 if first["nativeReturn"]==0:continue
 sub=[]
 for action in range(1,9):
  restore(first["state"]);n["start_transition_trace"]()
  try:n["invoke_player_action"](action)
  finally:t=n["stop_transition_trace"]()
  s=n["capture"]();d=bytes.fromhex(s["dataSegment"])
  sub.append(dict(action=action,nativeReturn=cpu.reg_read(n["UC_X86_REG_AX"]),trace=t,state=s,position=[d[0x4e23],d[0x4e22]]))
 parents.append(dict(parentAction=first["action"],source=first["state"],branches=sub))
r=dict(sourceFixtureSha256=hashlib.sha256(b).hexdigest(),nativeSourceSha256=n["native"]["SOURCE_HASH"],parents=parents,limits=["All eight second directions from each moved branch of the alternate north frontier.","Later movement from moved outputs remains uncaptured."])
out=gzip.compress(json.dumps(r,separators=(",",":")).encode(),compresslevel=9,mtime=0);OUTPUT.write_bytes(out)
print(json.dumps(dict(output=str(OUTPUT),compressedSha256=hashlib.sha256(out).hexdigest(),parentActions=[p["parentAction"] for p in parents],branches=sum(len(p["branches"]) for p in parents),returns=[[b["nativeReturn"] for b in p["branches"]] for p in parents],positions=[p["branches"][0]["position"] for p in parents]),indent=2))

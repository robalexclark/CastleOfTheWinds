"""Capture all native next directions after the alternate Search north step."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]; E=ROOT/"CastleOfTheWinds/evidence/ghidra"
SOURCE=E/"episode-2-level-thirteen-search-after-first-moves-oracle.json.gz"
OUTPUT=E/"episode-2-level-thirteen-search-after-first-north-oracle.json.gz"
b=SOURCE.read_bytes()
if hashlib.sha256(b).hexdigest()!="565949cc45cccfdc646f2f7b0e8b41719dbb7eaca2b1b0da19b537223919688e": raise AssertionError("Source movement frontier changed.")
f=json.loads(gzip.decompress(b)); s=next(x["state"] for x in f["branches"] if x["action"]==1)
with contextlib.redirect_stdout(io.StringIO()): ep=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
n=ep["native"]; cpu,base,g=n["cpu"],n["base"],n["globals_"]
def restore():
 d=bytes.fromhex(s["dataSegment"]); cpu.mem_write(base,d); g["heap"].clear(); g["global_blocks"].clear()
 for a in s["allocations"]:
  h,r=a["handle"],bytes.fromhex(a["hex"]); ptr=struct.unpack_from("<H",d,h)[0]; g["heap"][h]=ptr,len(r); cpu.mem_write(base+ptr,r)
 for a in s["globalAllocations"]:
  block={k:a[k] for k in ("offset","length","segment")}; g["global_blocks"][a["handle"]]=block; cpu.mem_write(block["segment"]*16+block["offset"],bytes.fromhex(a["hex"]))
 g["next_handle"],g["next_pointer"]=s["nextHandle"],s["nextPointer"]
 g["next_global_handle"][0],g["next_global_offset"][0],g["next_global_segment"][0]=s["nextGlobalHandle"],s["nextGlobalOffset"],s["nextGlobalSegment"]
 ep["reusable_local_blocks"].clear()
branches=[]
for action in range(1,9):
 restore(); n["start_transition_trace"]()
 try:n["invoke_player_action"](action)
 finally:t=n["stop_transition_trace"]()
 state=n["capture"](); d=bytes.fromhex(state["dataSegment"]); branches.append(dict(action=action,nativeReturn=cpu.reg_read(n["UC_X86_REG_AX"]),trace=t,state=state,position=[d[0x4e23],d[0x4e22]]))
r=dict(sourceFixtureSha256=hashlib.sha256(b).hexdigest(),nativeSourceSha256=n["native"]["SOURCE_HASH"],source=s,branches=branches,limits=["All eight directions from the captured north result after the alternate level-thirteen Search.","Does not establish later movement from moved outputs."])
out=gzip.compress(json.dumps(r,separators=(",",":")).encode(),compresslevel=9,mtime=0); OUTPUT.write_bytes(out)
print(json.dumps(dict(output=str(OUTPUT),compressedSha256=hashlib.sha256(out).hexdigest(),returns=[x["nativeReturn"] for x in branches],positions=[x["position"] for x in branches],handlers=[len(x["trace"]["handlerCalls"]) for x in branches]),indent=2))

"""Capture the native descent from the exact level-six route's down stair."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
PARENT=EVIDENCE/"episode-2-level-six-eighteenth-movement-oracle.json.gz";OUTPUT=EVIDENCE/"episode-2-level-six-down-stair-oracle.json.gz"
pbytes=PARENT.read_bytes();parent=json.loads(gzip.decompress(pbytes));selected=[c for c in parent["cases"] if c["action"]==5]
if len(selected)!=1:raise RuntimeError("Expected one southward eighteenth-action state on the down stair")
source=selected[0]["state"];raw=bytes.fromhex(source["dataSegment"])
if (raw[0x4e23],raw[0x4e22])!=(9,45) or raw[0xcf2+(45*64+9)*3]!=0x13:raise RuntimeError("Exact source is not the captured down stair at (9,45)")
with contextlib.redirect_stdout(io.StringIO()):harness=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native=harness["native"];g=native["globals_"];cpu=native["cpu"];base=native["base"]
data=raw;cpu.mem_write(base,data);g["heap"].clear();g["global_blocks"].clear()
for a in source["allocations"]:
 h=a["handle"];record=bytes.fromhex(a["hex"]);ptr=struct.unpack_from("<H",data,h)[0];g["heap"][h]=(ptr,len(record));cpu.mem_write(base+ptr,record)
for a in source.get("globalAllocations",[]):
 block={k:a[k] for k in ("offset","length","segment")};g["global_blocks"][a["handle"]]=block;cpu.mem_write(block["segment"]*16+block["offset"],bytes.fromhex(a["hex"]))
g["next_handle"]=source["nextHandle"];g["next_pointer"]=source["nextPointer"]
for name,key in (("next_global_handle","nextGlobalHandle"),("next_global_offset","nextGlobalOffset"),("next_global_segment","nextGlobalSegment")):
 if key in source:g[name][0]=source[key]
harness["reusable_local_blocks"].clear();before=len(g["status_calls"]);native["start_transition_trace"]()
for name,value in (("stage_captures",{}),("container_calls",[]),("item_property_calls",[]),
                   ("special_room_stages",[]),("special_room_dispatcher_stages",{}),
                   ("special_room_placement_calls",[]),("special_room_creature_calls",[])):
 native[name][7]=value
try:native["invoke_player_action"](10)
finally:trace=native["stop_transition_trace"]()
state=native["capture"]();result=dict(sourceSha256=native["native"]["SOURCE_HASH"],parentFixtureSha256=hashlib.sha256(pbytes).hexdigest(),parentResultSha256=parent["resultSha256"],source=source,action=10,trace=trace,state=state,statusDelta=state["statusCalls"][before:],level7=dict(stages=native["stage_captures"][7],containerCalls=native["container_calls"][7],itemPropertyCalls=native["item_property_calls"][7],specialRoomStages=native["special_room_stages"][7],specialRoomDispatcherStages=native["special_room_dispatcher_stages"][7],specialRoomPlacementCalls=native["special_room_placement_calls"][7],specialRoomCreatureCalls=native["special_room_creature_calls"][7]),limitation="Only the exact captured southwest level-six stair approach and resulting level-seven generation are captured.")
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),resultSha256=result["resultSha256"],compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),destinationLevel=int.from_bytes(bytes.fromhex(state["dataSegment"])[0x96:0x98],"little"),nextHandle=state["nextHandle"],allocations=len(state["allocations"]),cacheWrites=len(state.get("globalAllocations",[])),handlerCalls=len(trace["handlerCalls"]),randomCalls=len(trace["randomCalls"])),indent=2))

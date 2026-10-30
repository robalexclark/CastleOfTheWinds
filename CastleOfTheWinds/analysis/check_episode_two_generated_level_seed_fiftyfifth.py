"""Capture action55 directions from the live action52 south branch."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-seed-fiftyfourth-20261028-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-fiftyfifth-20261028-oracle.json.gz"
PARENT_HASH = "8545b05ade9373b0a0888caeed721a13fdba40b5c9c0391af444a4520524e728"
TRANSITION_FILES = [EVIDENCE / n for n in ("episode-2-generated-level-transition-oracle.json.gz", "episode-2-generated-teleport-scroll-oracle.json.gz")]
original = {p: p.read_bytes() for p in TRANSITION_FILES if p.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for p, raw in original.items(): p.write_bytes(raw)
assert hashlib.sha256(PARENT.read_bytes()).hexdigest() == PARENT_HASH
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
assert parent["route"]["action52"] == 5 and parent["route"]["action53"] == 1
assert tuple(parent["route"][f"action{i}"] for i in range(13, 50)) == (3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5)
source_branch = next(b for b in parent["branches"] if b["action"] == 7 and b["nativeReturn"] == 1)
assert source_branch["action"] == 7
assert bytes.fromhex(source_branch["dataSegment"])[0x4FCE] != 4
native = harness["native"]
cpu, base, runtime = native["cpu"], native["DATA_BASE"], harness["native"]["hook"].__globals__
def restore(source):
    data = bytes.fromhex(source["dataSegment"]); cpu.mem_write(base, data); runtime["heap"].clear()
    for a in source["allocations"]:
        ptr = struct.unpack_from("<H", data, a["handle"])[0]; raw = bytes.fromhex(a["hex"])
        assert ptr and len(raw) == a["length"]
        runtime["heap"][a["handle"]] = (ptr, len(raw)); cpu.mem_write(base + ptr, raw)
    runtime["global_blocks"].clear()
    for a in source["globalAllocations"]:
        block = {k:a[k] for k in ("offset", "length", "segment")}; runtime["global_blocks"][a["handle"]] = block
        cpu.mem_write(block["segment"]*16+block["offset"], bytes.fromhex(a["hex"]))
    runtime["next_handle"],runtime["next_pointer"] = source["nextHandle"],source["nextPointer"]
    runtime["next_global_handle"][0]=source["nextGlobalHandle"];runtime["next_global_offset"][0]=source["nextGlobalOffset"]
    runtime["next_global_segment"][0]=source["nextGlobalSegment"];runtime["cursor_position"][:]=source["cursorPosition"]
def action(source, direction):
    restore(source);runtime["user_calls"].clear();runtime["status_calls"].clear();harness["start_transition_trace"]()
    stack,selector=0xE000,harness["world_selector"];cpu.mem_write(base+stack,struct.pack("<HHH",0x2F00,selector,direction))
    for reg,val in ((UC_X86_REG_CS,native["segments"][5]["address"]>>4),(UC_X86_REG_DS,0xD000),(UC_X86_REG_SS,0xD000),(UC_X86_REG_BP,stack-0x200),(UC_X86_REG_SP,stack)):cpu.reg_write(reg,val)
    cpu.emu_start(native["segments"][5]["address"],0,count=30_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS),cpu.reg_read(native["UC_X86_REG_IP"]),cpu.reg_read(UC_X86_REG_SP))==(selector,0x2F00,stack+6)
    trace=harness["stop_transition_trace"]();state=harness["capture"]();state["cursorPosition"]=runtime["cursor_position"][:]
    raw=bytes.fromhex(state["dataSegment"])
    state["gameplayDataSha256"]=hashlib.sha256(raw[:0x6000]+raw[0x7000:0xD000]).hexdigest()
    return dict(action=direction,nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),trace=trace,**state)
source={k:source_branch[k] for k in ("dataSegment","allocations","globalAllocations","cursorPosition","nextHandle","nextPointer","nextGlobalHandle","nextGlobalOffset","nextGlobalSegment")}
branches=[action(source,d) for d in range(1,9)]
result=dict(sourceSha256=parent["sourceSha256"],parentFixtureSha256=PARENT_HASH,parentResultSha256=parent["resultSha256"],
            route=dict(action13=3,action14=3,action15=3,action16=5,action17=1,action18=5,action19=1,action20=5,action21=1,action22=5,action23=1,action24=5,action25=1,action26=5,action27=1,action28=5,action29=1,action30=5,action31=1,action32=5,action33=1,action34=5,action35=1,action36=5,action37=1,action38=5,action39=1,action40=5,action41=1,action42=5,action43=5,action44=5,action45=5,action46=5,action47=5,action48=5,action49=5,action50=5,action51=1,action52=5,action53=1,action54=source_branch["action"],source=source),branches=branches,
            gameplayDataRanges=[[0,0x6000],[0x7000,0xD000]],
            limits=["One exact route prefix (action13=3, action14=3, action15=3, action16=5, action17=1, action18=5, action19=1, action20=5, action21=1, action22=5, action23=1, action24=5, action25=1, action26=5, action27=1, action28=5, action29=1, action30=5, action31=1, action32=5, action33=1, action34=5, action35=1, action36=5, action37=1, action38=5, action39=1, action40=5, action41=1, action42=5, action43=5, action44=5, action45=5, action46=5, action47=5, action48=5, action49=5, action50=5) from the captured independent level-five seed.","Only action55 directions1..8 from the live action54=7 branch are captured; later actions and other sources remain unverified."])
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":" )).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":" )).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),resultSha256=result["resultSha256"],moves=sum(b["nativeReturn"]==1 for b in branches),branches=[dict(action=b["action"],returned=b["nativeReturn"],x=bytes.fromhex(b["dataSegment"])[0x4e23],y=bytes.fromhex(b["dataSegment"])[0x4e22],rng=b["trace"].get("randomCalls")) for b in branches]),indent=2))

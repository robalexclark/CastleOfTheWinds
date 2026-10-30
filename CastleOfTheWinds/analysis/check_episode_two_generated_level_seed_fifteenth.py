"""Capture the next eight directions after the first successful action14 branch."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-seed-thirteenth-20261028-oracle.json.gz"
FOURTEENTH = EVIDENCE / "episode-2-generated-level-seed-fourteenth-20261028-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-fifteenth-20261028-oracle.json.gz"
PARENT_HASH = "1cd6061f466cf0dc94ad6fb14dd6c95012b05fd20148fc84fd63db498b5998fe"
FOURTEENTH_HASH = "1c549f4705ac7f177aad73c10fa5ecfd87899db62aaef46f25afe5d89a0004cc"
TRANSITION_FILES = [EVIDENCE / n for n in ("episode-2-generated-level-transition-oracle.json.gz", "episode-2-generated-teleport-scroll-oracle.json.gz")]
original = {p: p.read_bytes() for p in TRANSITION_FILES if p.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for p, raw in original.items(): p.write_bytes(raw)
assert hashlib.sha256(PARENT.read_bytes()).hexdigest() == PARENT_HASH
assert hashlib.sha256(FOURTEENTH.read_bytes()).hexdigest() == FOURTEENTH_HASH
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
fourteenth = json.loads(gzip.decompress(FOURTEENTH.read_bytes()))
# The first frontier is action13 after route prefix 3,3; its captured action3 branch is action14.
frontier_meta = fourteenth["frontiers"][0]
source_frontier = parent["frontiers"][0]
assert (frontier_meta["parentAction"], frontier_meta["parentDirection"], frontier_meta["parentContinuation"]) == (3, 3, 3)
source_branch = next(b for b in source_frontier["branches"] if b["action"] == 3)
assert source_branch["nativeReturn"] == 1 and fourteenth["frontiers"][0]["branches"][2]["nativeReturn"] == 1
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
a14=action(source,3)
native_data=bytes.fromhex(a14["dataSegment"])
gameplay=native_data[:0x6000]+native_data[0x7000:0xD000]
assert a14["nativeReturn"]==1 and hashlib.sha256(gameplay).hexdigest()==fourteenth["frontiers"][0]["branches"][2]["gameplayDataSha256"]
assert len(a14["allocations"])==len(source["allocations"])
branches=[action(a14,d) for d in range(1,9)]
result=dict(sourceSha256=parent["sourceSha256"],parentFixtureSha256=FOURTEENTH_HASH,parentResultSha256=fourteenth["resultSha256"],
            route=dict(action13=3,action14=3,source=a14),branches=branches,
            gameplayDataRanges=[[0,0x6000],[0x7000,0xD000]],
            limits=["One exact route prefix (action13=3, action14=3) from the captured independent level-five seed.","Only action15 directions1..8 from that source are captured; later actions and other sources remain unverified."])
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":" )).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":" )).encode(),compresslevel=9,mtime=0))
print(json.dumps(dict(output=str(OUTPUT),compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),resultSha256=result["resultSha256"],
                      action14=a14["nativeReturn"],branches=[dict(action=b["action"],returned=b["nativeReturn"],
                      x=bytes.fromhex(b["dataSegment"])[0x4e23],y=bytes.fromhex(b["dataSegment"])[0x4e22],
                      status=b["statusCalls"],rng=b["trace"].get("randomCalls")) for b in branches]),indent=2))

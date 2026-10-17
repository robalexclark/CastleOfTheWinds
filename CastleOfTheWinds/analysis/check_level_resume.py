"""Native1050:0714 occupied fixed-area return-time healing and clock synchronization."""
import contextlib, io, runpy, struct, hashlib, json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):
    env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
actors=[a['handle'] for a in result['actors']]
digest=hashlib.sha256()
for i in range(2048):
    saved=12345678
    now=(saved+i*60123)&0xffffffff
    if i%4==0: saved=(now+123)&0xffffffff
    if i%31==0: saved=0
    cpu.mem_write(0xd3cfa,struct.pack('<I',now))
    for j,actor in enumerate(actors):
        pointer,n=native['heap'][actor]
        hp=((i*97+j*13)&65535)-32768
        cpu.mem_write(0xd0000+pointer+2,struct.pack('<hH',hp,100+j*10))
        cpu.mem_write(0xd0000+pointer+14,struct.pack('<I',0x87654321+j))
    call(11,0x714,[saved&65535,saved>>16,2])
    for actor in actors:
        raw=record(actor);digest.update(raw[2:4]+raw[14:18])
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=2048,resultsSha256=digest.hexdigest(),limits=['Actual0714 type3 fixed-area return; four raw creatures and no level-effect queue.','Includes future and zero saved clocks, 16-bit health wrap and unsigned elapsed division. No generated-area replenishment, story modal, active effects or Windows execution.'])
(root/'CastleOfTheWinds/evidence/ghidra/level-resume-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))

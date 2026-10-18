"""Original Detect Objects ring animation, including real busy-wait helper and midnight clocks."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
waits=[];fallback=animation_hook
def ring_hook(cpu,address,size,user):
 if address==segments[21]['address']+0x1cb4:
  sp=cpu.reg_read(UC_X86_REG_SP);waits.append(struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0])
 fallback(cpu,address,size,user)
store_hook.__globals__['hook']=ring_hook
traces=[]
for case in range(36):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 start=(0,4320000,8639950)[case%3];step=(1,10,14,25)[case//3%4];enabled=case!=32;phase=4 if case==33 else 1;get_dc=case!=34;state=0x12345678+case
 cpu.mem_write(0xd00b6,struct.pack('<H',enabled));cpu.mem_write(0xd4eb6,struct.pack('<H',phase));cpu.mem_write(0xd4eb2,struct.pack('<I',state))
 operations=[];waits=[];clock_reads=0
 animation_state=fallback.__globals__;animation_state.update(start=start,step=step,get_dc=get_dc,region=True,operations=operations,clock_reads=0)
 call(22,0x2096,[128,300,400]);clock_reads=animation_state['clock_reads']
 assert struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0]==state
 arcs=[op for op in operations if op[0]==23];assert len(arcs)==(16 if enabled and phase==1 and get_dc else 0)
 traces.append(dict(start=start,step=step,enabled=enabled,phase=phase,getDC=get_dc,state=state,clockReads=clock_reads,waits=waits,operations=operations))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual2096(128) and1cb4 busy-wait, original time arithmetic and GDI arc calls. Deterministic clock ticks1/10/14/25cs, midnight/noon, option/phase/GetDC gates; original RNG unchanged in every case.','GDI calls logged, not rasterized. Clock increments per read rather than real drawing hardware. No live browser timing/rasterization claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/detect-animation-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),arcs=sum(sum(op[0]==23 for op in t['operations']) for t in traces),waitCalls=sum(len(t['waits']) for t in traces)),indent=2))

"""Actual original buy/sale arithmetic, identification predicate, acceptance and service fees."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
base=bytes(cpu.mem_read(0xd0000,65536));seed=0x12345678;digest=hashlib.sha256()
def rand():
    global seed
    seed=(1664525*seed+1013904223)&0xffffffff;return seed
def result32():return cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
counts={6:18,7:11,8:14,9:9};known_offsets={1:0x3d6c,2:0x3d7c,3:0x4100,4:0x3d81}
for test in range(8192):
    kind=(rand()>>8)%21;subtype=(rand()>>8)%counts.get(kind,256);flags=(rand()>>8)&255;value=rand();level=rand()&65535;growth=rand()&65535;markup=rand()&65535;discount=rand()&65535;merchant=(rand()>>8)%8;known=(rand()>>8)&255
    if test%8<4:value=(0,1,24,0xffffffff)[test%8]
    cpu.mem_write(0xd0000,base);item=bytearray(22);item[0]=kind;item[1]=subtype;item[9]=flags;struct.pack_into('<I',item,2,value);cpu.mem_write(0xd9000,bytes(item))
    for offset,word in ((0x4c60,level),(0xaa,growth),(0xb0,discount),(0x5ae,merchant),(0x528+merchant*14,markup)):cpu.mem_write(0xd0000+offset,struct.pack('<H',word))
    if kind in known_offsets:cpu.mem_write(0xd0000+known_offsets[kind]+(subtype>>3),bytes((known,)))
    call(18,0x1a74,[value&65535,value>>16]);buy=result32();call(15,0x2a9c,[0x9000]);sell=result32()
    call(18,0xb2e,[subtype,kind]);weight=cpu.reg_read(UC_X86_REG_AX)&255
    fee=0
    if 1<=kind<=18:call(18,0x250,[subtype,kind]);fee=result32()
    assert bytes(cpu.mem_read(0xd9000,22))==bytes(item)
    digest.update(struct.pack('<IIBI',buy,sell,weight,fee))
for merchant in range(8):
 cpu.mem_write(0xd05ae,struct.pack('<H',merchant))
 for kind in range(22):
    call(18,0xb2e,[255,kind]);digest.update(bytes((cpu.reg_read(UC_X86_REG_AX)&255,)))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,acceptanceCases=176,resultsSha256=digest.hexdigest(),limitations=['Original buy/sale arithmetic, unsigned compiler multiplication/division helpers, subtype-knowledge predicate, merchant-three cap, acceptance lookup and supported service fees execute without pricing stubs.','Only supported item kinds0..20 and bounded equipment subtypes; all 16-bit coefficient/level ranges sampled, synthetic uint32 values and knowledge bits. This is quote computation, not purchasing or money/inventory mutation.','Identification fee is compared only for kinds1..18; unsupported native kinds have an undefined high return word.'])
out=root/'CastleOfTheWinds/evidence/ghidra/merchant-pricing-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))

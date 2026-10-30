"""Actual original buy/sale arithmetic, identification predicate, acceptance and service fees."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
native=hook.__globals__;base=bytes(cpu.mem_read(0xd0000,65536));seed=0x12345678;digest=hashlib.sha256()
base_heap=native['heap'].copy();base_next_handle=native['next_handle']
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
identification_digest=hashlib.sha256();identification_cases=[]
for kind in range(1,19):
 cpu.mem_write(0xd0000,base);item=bytearray(22);item[0]=kind;item[1]=3;item[9]=2;cpu.mem_write(0xd9000,bytes(item))
 knowledge_offset=known_offsets.get(kind,-1)
 if knowledge_offset>=0:cpu.mem_write(0xd0000+knowledge_offset,b'\xa0')
 call(14,0x1956,[3,0x9000]);returned=cpu.reg_read(UC_X86_REG_AX)&255
 after=bytes(cpu.mem_read(0xd9000,22));knowledge=cpu.mem_read(0xd0000+knowledge_offset,1)[0] if knowledge_offset>=0 else -1
 identification_cases.append(dict(kind=kind,subtype=3,before=bytes(item).hex(),after=after.hex(),returnValue=returned,knowledgeOffset=knowledge_offset,knowledgeByte=knowledge))
 identification_digest.update(struct.pack('<BBiB',kind,3,knowledge_offset,returned));identification_digest.update(after)
 if knowledge_offset>=0:identification_digest.update(bytes((knowledge,)))
transaction_cases=[]
def heap_record(handle):
 pointer,size=native['heap'][handle];return bytes(cpu.mem_read(0xd0000+pointer,size))
def heap_slot(handle,index):return struct.unpack_from('<H',heap_record(handle),43+index*5)[0]
def wallet_total(player):
 root=heap_slot(player,14);coins=[heap_slot(root,i) for i in range(4)]
 return sum((struct.unpack_from('<I',heap_record(handle),18)[0] if handle else 0)*10**i for i,handle in enumerate(coins))
for kind in (1,2,3,4):
 cpu.mem_write(0xd0000,base);native['heap']=base_heap.copy();native['next_handle']=base_next_handle
 call(12,0x18f6,[0,1500,0]);player=struct.unpack('<H',cpu.mem_read(0xd4dea,2))[0];bag=heap_slot(player,13)
 call(14,0x07c2,[64,3,kind,5]);handle=cpu.reg_read(UC_X86_REG_AX);pointer,_=native['heap'][handle]
 raw_before=heap_record(handle);assert raw_before[0]==kind and raw_before[1]==3 and raw_before[9]&1==0
 assert cpu.reg_read(UC_X86_REG_AX)!=0
 call(14,0x162,[1,0xffff,bag,handle]);assert cpu.reg_read(UC_X86_REG_AX)!=0
 fee_low=cpu.reg_read(UC_X86_REG_AX)
 call(18,0x250,[3,kind]);fee=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
 before=dict(itemHex=heap_record(handle).hex(),wallet=wallet_total(player),clock=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0],rng=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],bagHex=heap_record(bag).hex())
 call(12,0x176a,[fee&65535,fee>>16]);call(14,0x1956,[3,pointer])
 after=dict(itemHex=heap_record(handle).hex(),wallet=wallet_total(player),clock=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0],rng=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],bagHex=heap_record(bag).hex())
 transaction_cases.append(dict(kind=kind,fee=fee,feeReturn=cpu.reg_read(UC_X86_REG_AX),before=before,after=after))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,acceptanceCases=176,resultsSha256=digest.hexdigest(),identificationCases=identification_cases,identificationResultsSha256=identification_digest.hexdigest(),identificationTransactions=transaction_cases,limitations=['Original buy/sale arithmetic, unsigned compiler multiplication/division helpers, subtype-knowledge predicate, merchant-three cap, acceptance lookup and supported service fees execute without pricing stubs.','Only supported item kinds0..20 and bounded equipment subtypes; all 16-bit coefficient/level ranges sampled, synthetic uint32 values and knowledge bits. This is quote computation, not purchasing or merchant UI mutation.','Native1068:1956 mode3 flags and shared subtype-knowledge writes match for kinds1..18. Four mode64-built kinds1..4 also replay through native fee debit and identification; native confirmation, insufficient-funds dialogs and USER menu updates are outside these direct calls.','Identification fee is compared only for kinds1..18; unsupported native kinds have an undefined high return word.'])
out=root/'CastleOfTheWinds/evidence/ghidra/merchant-pricing-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))

// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0b7c; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALREALLOC, KERNEL::LOCALLOCK]
// Callers: [FUN_1070_0000, FUN_1070_1804, FUN_1070_1c3c, FUN_1070_02ac, FUN_1070_10e4, FUN_1070_068a, FUN_1070_1da2, FUN_1070_2686, FUN_1070_212e, FUN_1070_193e, FUN_1070_23ea, FUN_1070_1e1e, FUN_1070_0eda, FUN_1070_131e, FUN_1070_07ea, FUN_1070_0900]

undefined2 __stdcall16far
FUN_1068_0b7c(int param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,uint param_5,
             byte param_6,int param_7)

{
  uint *puVar1;
  int iVar2;
  uint uVar3;
  int iVar4;
  byte local_6;
  
  iVar4 = param_7;
  iVar2 = LOCALLOCK();
  uVar3 = *(uint *)(iVar2 + 10) & 0xf;
  local_6 = (byte)uVar3;
  if ((*(uint *)(iVar2 + 10) & 0xf0) >> 4 == uVar3) {
    LOCALUNLOCK(0x2cf0,param_7,iVar4);
    iVar4 = param_7;
    param_7 = LOCALREALLOC(0x2cf0,0x42,uVar3 * 10 + 0x20);
    if (param_7 == 0) {
      return 0;
    }
    iVar2 = LOCALLOCK(0x2cf0,param_7,iVar4);
    *(uint *)(iVar2 + 10) =
         *(uint *)(iVar2 + 10) ^ (byte)((local_6 + '\x02') * '\x10' ^ *(byte *)(iVar2 + 10)) & 0xf0;
  }
  iVar4 = uVar3 * 10 + iVar2;
  local_6 = local_6 + 1;
  puVar1 = (uint *)(iVar4 + 0xc);
  *puVar1 = *puVar1 ^ (param_5 ^ *(uint *)(iVar4 + 0xc)) & 0x3ff;
  *(undefined2 *)(iVar4 + 0x10) = param_4;
  *(undefined2 *)(iVar4 + 0x12) = param_2;
  *(undefined2 *)(iVar4 + 0x14) = param_3;
  *(uint *)(iVar4 + 0xe) = param_1 << 2 ^ *(byte *)(iVar4 + 0xe) & 3;
  if ((param_6 & 1) != 0) {
    *(byte *)(iVar4 + 0xd) = *(byte *)(iVar4 + 0xd) | 4;
    *(byte *)(iVar2 + 8) = *(byte *)(iVar2 + 8) | 1;
  }
  if ((param_6 & 2) != 0) {
    *(byte *)(iVar4 + 0xd) = *(byte *)(iVar4 + 0xd) | 8;
    *(byte *)(iVar2 + 8) = *(byte *)(iVar2 + 8) | 2;
  }
  if ((param_6 & 4) != 0) {
    *(byte *)(iVar4 + 0xd) = *(byte *)(iVar4 + 0xd) | 0x10;
    *(byte *)(iVar2 + 8) = *(byte *)(iVar2 + 8) | 4;
    if ((param_6 & 0x10) != 0) {
      *(byte *)(iVar4 + 0xd) = *(byte *)(iVar4 + 0xd) | 0x40;
    }
  }
  if ((param_6 & 0x20) != 0) {
    *(byte *)(iVar4 + 0xd) = *(byte *)(iVar4 + 0xd) | 0x20;
    *(byte *)(iVar2 + 8) = *(byte *)(iVar2 + 8) | 8;
  }
  if ((param_6 & 8) != 0) {
    *(byte *)(iVar4 + 0xd) = *(byte *)(iVar4 + 0xd) | 0x80;
  }
  *(uint *)(iVar2 + 10) = *(uint *)(iVar2 + 10) ^ (*(byte *)(iVar2 + 10) ^ local_6) & 0xf;
  LOCALUNLOCK(0x2cf0,param_7);
  return 1;
}



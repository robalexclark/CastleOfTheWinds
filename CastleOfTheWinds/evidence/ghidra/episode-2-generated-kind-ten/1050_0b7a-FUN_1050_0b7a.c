// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:0b7a; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALREALLOC, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1058_1972, FUN_1058_0eda, FUN_1058_12d4, FUN_1058_2100, FUN_1058_02ac, FUN_1058_07ea, FUN_1058_068a, FUN_1058_2658, FUN_1058_1838, FUN_1058_1c70, FUN_1058_0000, FUN_1058_0900, FUN_1058_1352, FUN_1058_23bc, FUN_1058_10e4, FUN_1058_1df0]

undefined2 __stdcall16far
FUN_1050_0b7a(int param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,uint param_5,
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
    LOCALUNLOCK(0x32f0,param_7,iVar4);
    iVar4 = param_7;
    param_7 = LOCALREALLOC(0x32f0,0x42,uVar3 * 10 + 0x20);
    if (param_7 == 0) {
      return 0;
    }
    iVar2 = LOCALLOCK(0x32f0,param_7,iVar4);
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
  LOCALUNLOCK(0x32f0,param_7);
  return 1;
}



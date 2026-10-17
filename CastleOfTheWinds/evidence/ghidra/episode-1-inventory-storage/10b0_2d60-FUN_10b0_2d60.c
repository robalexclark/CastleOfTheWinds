// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2d60; signature and types are provisional.
// Calls: [FUN_1010_0c82, KERNEL::GLOBALUNLOCK, KERNEL::GLOBALLOCK, KERNEL::GLOBALREALLOC]
// Callers: [FUN_10b0_2286, FUN_10b0_1c8e, FUN_10b0_2190]

undefined4 __stdcall16far
FUN_10b0_2d60(uint param_1,undefined2 param_2,undefined2 param_3,int param_4,undefined2 param_5)

{
  undefined2 uVar1;
  uint uVar2;
  int iVar3;
  undefined2 uVar4;
  undefined4 uVar5;
  undefined2 uVar6;
  
  if ((uint)(DAT_10f8_0cc8 - DAT_10f8_0cc6) < param_1) {
    uVar6 = DAT_10f8_0cca;
    GLOBALUNLOCK();
    uVar2 = param_1 - 0x400 & ~-(uint)(param_1 < 0x400);
    iVar3 = CONCAT11((char)(uVar2 >> 8) + '\x04',(char)uVar2);
    uVar4 = GLOBALREALLOC(0x2cf0,0x42,iVar3 + DAT_10f8_0cc8,0);
    uVar1 = DAT_10f8_0cca;
    DAT_10f8_0cca = uVar4;
    uVar5 = GLOBALLOCK(0x2cf0,uVar4,uVar1,uVar6);
    param_5 = (undefined2)((ulong)uVar5 >> 0x10);
    param_4 = (int)uVar5 + DAT_10f8_0cc6;
    DAT_10f8_0cc8 = DAT_10f8_0cc8 + iVar3;
  }
  FUN_1010_0c82(param_4,param_5,param_2,param_3,param_1);
  DAT_10f8_0cc6 = DAT_10f8_0cc6 + param_1;
  return CONCAT22(param_5,param_4 + param_1);
}



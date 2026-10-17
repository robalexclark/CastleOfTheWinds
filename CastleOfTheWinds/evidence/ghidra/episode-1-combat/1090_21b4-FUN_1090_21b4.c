// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:21b4; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1010_0bb8, FUN_1058_0314]
// Callers: [FUN_1090_2044, FUN_1090_1e62]

undefined2 __stdcall16far FUN_1090_21b4(int param_1,int param_2)

{
  int iVar1;
  uint uVar2;
  undefined4 uVar3;
  long lVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  uint local_8;
  
  if ((*(byte *)(param_1 + 2) & 0xf0) == 0) {
    uVar6 = 0;
    uVar5 = 1000;
    iVar1 = ((*(int *)((uint)*(byte *)(param_2 + 1) * 0x12 + 0xbd) * 10 - (int)DAT_10f8_4d28) -
            DAT_10f8_4d0e) + 0x109;
    uVar3 = FUN_1010_0b0a(iVar1,iVar1 >> 0xf,iVar1,iVar1 >> 0xf);
    lVar4 = FUN_1010_0bb8(uVar3,uVar5,uVar6);
    lVar4 = lVar4 + (ulong)(uint)((DAT_10f8_4c60 + -1) * DAT_10f8_00a4);
    local_8 = (uint)lVar4;
    if (lVar4 < 0) {
      local_8 = 1;
    }
    uVar2 = FUN_1058_0314(100);
    if (local_8 <= uVar2) {
      return 0;
    }
  }
  return 1;
}



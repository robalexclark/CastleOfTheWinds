// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:1fda; signature and types are provisional.
// Calls: [FUN_1070_2a26, FUN_1070_20d8, FUN_1058_0314, FUN_1010_0a70, FUN_1010_0b0a]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far
FUN_1070_1fda(undefined2 param_1,uint param_2,uint param_3,undefined2 param_4)

{
  int iVar1;
  int iVar2;
  int iVar3;
  undefined2 unaff_CS;
  bool bVar4;
  undefined4 uVar5;
  long lVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  uint local_8;
  int local_6;
  
  iVar2 = (param_2 - 6 & -(uint)(param_2 < 6)) + 6;
  if (param_3 == 0) {
    param_3 = FUN_1070_2a26(param_1,10,0x167,unaff_CS,iVar2);
    param_3 = param_3 & 0xff;
  }
  if (param_3 == 0) {
    param_3 = 1;
  }
  local_6 = 0;
  local_8 = 0;
  iVar1 = *(int *)(param_3 * 2 + 0x20c4);
  if (iVar1 != 0) {
    iVar2 = iVar2 - (*(byte *)(param_3 + 0x167) - 1);
    if (iVar2 < 1) {
      iVar2 = 1;
    }
    for (; iVar2 != 0; iVar2 = iVar2 + -1) {
      iVar3 = FUN_1058_0314(iVar1);
      bVar4 = CARRY2(local_8,iVar3 + 1U);
      local_8 = local_8 + iVar3 + 1U;
      local_6 = local_6 + (uint)bVar4;
    }
  }
  uVar8 = 0;
  uVar7 = 100;
  uVar5 = FUN_1010_0b0a(-(DAT_10f8_00a8 * DAT_10f8_4c60 + -100),0,local_8,local_6);
  lVar6 = FUN_1010_0a70(uVar5,uVar7,uVar8);
  if (lVar6 == 0) {
    lVar6 = 1;
  }
  FUN_1070_20d8(lVar6,param_3,param_4);
  return param_4;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:1fac; signature and types are provisional.
// Calls: [FUN_1058_20aa, FUN_1010_0a70, FUN_1010_0b0a, FUN_1058_29f8, FUN_1040_031a]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far
FUN_1058_1fac(undefined2 param_1,uint param_2,uint param_3,undefined2 param_4)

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
  
  iVar2 = (param_2 - 0x10 & -(uint)(param_2 < 0x10)) + 0x10;
  if (param_3 == 0) {
    param_3 = FUN_1058_29f8(param_1,10,0x167,unaff_CS,iVar2);
    param_3 = param_3 & 0xff;
  }
  if (param_3 == 0) {
    param_3 = 1;
  }
  local_6 = 0;
  local_8 = 0;
  iVar1 = *(int *)(param_3 * 2 + 0x2096);
  if (iVar1 != 0) {
    iVar2 = iVar2 - (*(byte *)(param_3 + 0x167) - 1);
    if (iVar2 < 1) {
      iVar2 = 1;
    }
    for (; iVar2 != 0; iVar2 = iVar2 + -1) {
      iVar3 = FUN_1040_031a(iVar1);
      bVar4 = CARRY2(local_8,iVar3 + 1U);
      local_8 = local_8 + iVar3 + 1U;
      local_6 = local_6 + (uint)bVar4;
    }
  }
  uVar8 = 0;
  uVar7 = 100;
  uVar5 = FUN_1010_0b0a(-(DAT_10d8_4d66 * DAT_10d8_00a8 + -100),0,local_8,local_6);
  lVar6 = FUN_1010_0a70(uVar5,uVar7,uVar8);
  if (lVar6 == 0) {
    lVar6 = 1;
  }
  FUN_1058_20aa(lVar6,param_3,param_4);
  return param_4;
}



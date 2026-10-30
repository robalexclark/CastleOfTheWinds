// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:1504; signature and types are provisional.
// Calls: [FUN_1088_161c]
// Callers: [FUN_1040_1626, FUN_1078_278c, FUN_1030_09e8, FUN_1078_15b0, FUN_1078_200e, FUN_1078_2518, FUN_1038_0c6c, FUN_1080_1d9a, FUN_1078_1142, FUN_1078_5488, FUN_1030_063c, FUN_1090_2ffe, FUN_1078_3abe, FUN_1090_3390, FUN_1078_3074, FUN_1078_2a66, FUN_1078_2d50, FUN_1078_13e2, FUN_1020_1000, FUN_1078_1d60, FUN_1078_34b2, FUN_1090_311a, FUN_1078_2206, FUN_1078_1b8e, FUN_1068_070a]

undefined2 __stdcall16far FUN_1088_1504(uint param_1,int param_2,uint param_3,int param_4)

{
  uint uVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  int iVar5;
  undefined2 uVar6;
  int iVar7;
  uint local_14;
  int local_12;
  
  local_12 = param_4;
  if ((param_4 == param_2) && (param_1 == param_3)) {
LAB_1088_160c:
    uVar6 = 1;
  }
  else {
    local_14 = param_3;
    if (param_1 < param_3) {
      local_12 = param_2;
      local_14 = param_1;
      param_1 = param_3;
      param_2 = param_4;
    }
    uVar1 = param_2 - local_12;
    if ((int)uVar1 < 1) {
      iVar2 = -1;
    }
    else {
      iVar2 = 1;
    }
    iVar3 = (uVar1 ^ (int)uVar1 >> 0xf) - ((int)uVar1 >> 0xf);
    uVar1 = (int)(param_1 - local_14) >> 0xf;
    iVar4 = (param_1 - local_14 ^ uVar1) - uVar1;
    if (iVar3 < iVar4) {
      iVar7 = iVar3 * 2 - iVar4;
      iVar4 = iVar7 - iVar4;
      do {
        local_14 = local_14 + 1;
        if (param_1 <= local_14) goto LAB_1088_160c;
        iVar5 = iVar3 * 2;
        if (-1 < iVar7) {
          local_12 = local_12 + iVar2;
          iVar5 = iVar4;
        }
        iVar7 = iVar7 + iVar5;
        iVar5 = FUN_1088_161c(local_14,local_12);
      } while (iVar5 != 0);
    }
    else {
      iVar7 = iVar4 * 2 - iVar3;
      iVar3 = iVar7 - iVar3;
      do {
        local_12 = local_12 + iVar2;
        if (local_12 == param_2) goto LAB_1088_160c;
        iVar5 = iVar4 * 2;
        if (-1 < iVar7) {
          local_14 = local_14 + 1;
          iVar5 = iVar3;
        }
        iVar7 = iVar7 + iVar5;
        iVar5 = FUN_1088_161c(local_14,local_12);
      } while (iVar5 != 0);
    }
    uVar6 = 0;
  }
  return uVar6;
}



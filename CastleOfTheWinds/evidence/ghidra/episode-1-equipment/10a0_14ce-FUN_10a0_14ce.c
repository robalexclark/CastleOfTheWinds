// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:14ce; signature and types are provisional.
// Calls: [FUN_10a0_15e6]
// Callers: [FUN_1090_0b14, FUN_1090_2fbe, FUN_1090_0874, FUN_1080_070a, FUN_1050_0a3a, FUN_1048_0a66, FUN_10a8_2ffe, FUN_1090_18fe, FUN_1098_133a, FUN_1090_1140, FUN_1058_1628, FUN_1090_0d76, FUN_10a8_33d2, FUN_1038_1000, FUN_1090_0f48, FUN_1048_0674, FUN_10a8_313e]

undefined2 __stdcall16far FUN_10a0_14ce(uint param_1,int param_2,uint param_3,int param_4)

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
  if ((param_4 == param_2) && (param_3 == param_1)) {
LAB_10a0_15d6:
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
        if (param_1 <= local_14) goto LAB_10a0_15d6;
        iVar5 = iVar3 * 2;
        if (-1 < iVar7) {
          local_12 = local_12 + iVar2;
          iVar5 = iVar4;
        }
        iVar7 = iVar7 + iVar5;
        iVar5 = FUN_10a0_15e6(local_14,local_12);
      } while (iVar5 != 0);
    }
    else {
      iVar7 = iVar4 * 2 - iVar3;
      iVar3 = iVar7 - iVar3;
      do {
        local_12 = local_12 + iVar2;
        if (local_12 == param_2) goto LAB_10a0_15d6;
        iVar5 = iVar4 * 2;
        if (-1 < iVar7) {
          local_14 = local_14 + 1;
          iVar5 = iVar3;
        }
        iVar7 = iVar7 + iVar5;
        iVar5 = FUN_10a0_15e6(local_14,local_12);
      } while (iVar5 != 0);
    }
    uVar6 = 0;
  }
  return uVar6;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:0f16; signature and types are provisional.
// Calls: [FUN_1058_0314, FUN_1050_1136]
// Callers: [FUN_1050_1f42, FUN_1050_0a3a]

void __stdcall16far
FUN_1050_0f16(int param_1,int param_2,int param_3,int param_4,uint param_5,uint param_6)

{
  int iVar1;
  uint uVar2;
  bool bVar3;
  int local_e;
  int local_c;
  int local_a;
  int local_8;
  
  bVar3 = param_1 != 0;
  if (param_2 == 4) {
    iVar1 = FUN_1058_0314(2);
    if (iVar1 == 0) {
      if ((DAT_10f8_0482 - param_3) - param_5 < param_5) {
        param_2 = 6;
      }
      else {
        param_2 = 2;
      }
    }
    else if ((DAT_10f8_0480 - param_4) - param_6 < param_6) {
      param_2 = 0;
    }
    else {
      param_2 = 4;
    }
  }
  do {
    if (param_2 == 0) {
      if (bVar3) {
        local_8 = (int)*(char *)(param_1 + 4) + param_6;
        local_c = (int)*(char *)(param_1 + 5) + param_5;
      }
      else {
        local_8 = param_6 - 1;
        iVar1 = FUN_1058_0314(param_3 + -1);
        local_c = iVar1 + param_5 + 1;
      }
      iVar1 = FUN_1058_0314(10);
      local_e = (-(iVar1 - local_8) - 7U & ~-(uint)(-(iVar1 - local_8) == 6)) + 1;
      local_a = local_c;
    }
    else if (param_2 == 2) {
      if (bVar3) {
        local_8 = (int)*(char *)(param_1 + 6) + param_6;
        iVar1 = (int)*(char *)(param_1 + 7);
      }
      else {
        iVar1 = FUN_1058_0314(param_4 + -1);
        local_8 = iVar1 + param_6 + 1;
        iVar1 = param_3;
      }
      local_a = iVar1 + param_5;
      local_e = local_8;
      iVar1 = FUN_1058_0314(10);
      uVar2 = iVar1 + local_a + 6;
      local_c = ((DAT_10f8_0482 - 2U) - uVar2 & -(uint)(DAT_10f8_0482 - 2U < uVar2)) + uVar2;
    }
    else if (param_2 == 4) {
      if (bVar3) {
        local_c = (int)*(char *)(param_1 + 9) + param_5;
        iVar1 = (int)*(char *)(param_1 + 8);
      }
      else {
        iVar1 = FUN_1058_0314(param_3 + -1);
        local_c = iVar1 + param_5 + 1;
        iVar1 = param_4;
      }
      local_8 = iVar1 + param_6;
      iVar1 = FUN_1058_0314(10);
      uVar2 = iVar1 + local_8 + 6;
      local_e = ((DAT_10f8_0480 - 2U) - uVar2 & -(uint)(DAT_10f8_0480 - 2U < uVar2)) + uVar2;
      local_a = local_c;
    }
    else if (param_2 == 6) {
      if (bVar3) {
        local_8 = (int)*(char *)(param_1 + 10) + param_6;
        local_a = (int)*(char *)(param_1 + 0xb) + param_5;
      }
      else {
        iVar1 = FUN_1058_0314(param_4 + -1);
        local_8 = iVar1 + param_6 + 1;
        local_a = param_5 - 1;
      }
      local_e = local_8;
      iVar1 = FUN_1058_0314(10);
      local_c = (-(iVar1 - local_a) - 7U & ~-(uint)(-(iVar1 - local_a) == 6)) + 1;
    }
  } while ((!bVar3) && (*(char *)((local_8 * 0x40 + local_a) * 3 + 0xce2) != '\0'));
  FUN_1050_1136(bVar3,param_2,param_2,local_c,local_e,local_a,local_8);
  return;
}



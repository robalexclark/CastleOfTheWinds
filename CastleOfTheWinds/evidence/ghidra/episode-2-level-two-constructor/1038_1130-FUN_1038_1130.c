// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1130; signature and types are provisional.
// Calls: [FUN_1040_031a, FUN_1038_1350]
// Callers: [FUN_1038_0c6c, FUN_1038_21c4]

void __stdcall16far
FUN_1038_1130(int param_1,int param_2,int param_3,int param_4,uint param_5,uint param_6)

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
    iVar1 = FUN_1040_031a(2);
    if (iVar1 == 0) {
      if ((DAT_10d8_038a - param_3) - param_5 < param_5) {
        param_2 = 6;
      }
      else {
        param_2 = 2;
      }
    }
    else if ((DAT_10d8_0388 - param_4) - param_6 < param_6) {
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
        iVar1 = FUN_1040_031a(param_3 + -1);
        local_c = iVar1 + param_5 + 1;
      }
      iVar1 = FUN_1040_031a(10);
      local_e = (-(iVar1 - local_8) - 7U & ~-(uint)(-(iVar1 - local_8) == 6)) + 1;
      local_a = local_c;
    }
    else if (param_2 == 2) {
      if (bVar3) {
        local_8 = (int)*(char *)(param_1 + 6) + param_6;
        iVar1 = (int)*(char *)(param_1 + 7);
      }
      else {
        iVar1 = FUN_1040_031a(param_4 + -1);
        local_8 = iVar1 + param_6 + 1;
        iVar1 = param_3;
      }
      local_a = iVar1 + param_5;
      local_e = local_8;
      iVar1 = FUN_1040_031a(10);
      uVar2 = iVar1 + local_a + 6;
      local_c = ((DAT_10d8_038a - 2U) - uVar2 & -(uint)(DAT_10d8_038a - 2U < uVar2)) + uVar2;
    }
    else if (param_2 == 4) {
      if (bVar3) {
        local_c = (int)*(char *)(param_1 + 9) + param_5;
        iVar1 = (int)*(char *)(param_1 + 8);
      }
      else {
        iVar1 = FUN_1040_031a(param_3 + -1);
        local_c = iVar1 + param_5 + 1;
        iVar1 = param_4;
      }
      local_8 = iVar1 + param_6;
      iVar1 = FUN_1040_031a(10);
      uVar2 = iVar1 + local_8 + 6;
      local_e = ((DAT_10d8_0388 - 2U) - uVar2 & -(uint)(DAT_10d8_0388 - 2U < uVar2)) + uVar2;
      local_a = local_c;
    }
    else if (param_2 == 6) {
      if (bVar3) {
        local_8 = (int)*(char *)(param_1 + 10) + param_6;
        local_a = (int)*(char *)(param_1 + 0xb) + param_5;
      }
      else {
        iVar1 = FUN_1040_031a(param_4 + -1);
        local_8 = iVar1 + param_6 + 1;
        local_a = param_5 - 1;
      }
      local_e = local_8;
      iVar1 = FUN_1040_031a(10);
      local_c = (-(iVar1 - local_a) - 7U & ~-(uint)(-(iVar1 - local_a) == 6)) + 1;
    }
  } while ((!bVar3) && (*(char *)((local_8 * 0x40 + local_a) * 3 + 0xcf2) != '\0'));
  FUN_1038_1350(bVar3,param_2,param_2,local_c,local_e,local_a,local_8);
  return;
}



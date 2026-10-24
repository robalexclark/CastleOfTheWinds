// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:18fe; signature and types are provisional.
// Calls: [FUN_1040_031a]
// Callers: [FUN_1038_10cc]

void __stdcall16far
FUN_1038_18fe(int param_1,undefined2 *param_2,int *param_3,uint *param_4,int *param_5,int *param_6,
             int *param_7,int param_8,int param_9,int param_10,int param_11)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  uint uVar6;
  int iVar7;
  bool bVar8;
  int local_14;
  int local_c;
  uint local_a;
  int local_6;
  
  iVar1 = param_11 + param_9;
  iVar2 = param_8 + param_10;
  bVar8 = param_1 == 0;
  iVar3 = FUN_1040_031a(1);
  if (iVar3 == 1) {
    iVar3 = 1;
  }
  else {
    iVar3 = -1;
  }
  iVar7 = (param_9 >> 1) + param_11;
  local_a = 0;
  iVar4 = FUN_1040_031a(1);
  if (iVar4 == 1) {
    iVar7 = iVar7 + (param_9 >> 1) * iVar3;
    local_a = (param_8 >> 1) + param_10;
  }
  local_14 = 0;
  iVar4 = local_c;
  uVar6 = local_a;
  if (0 < DAT_10d8_0388) {
    do {
      local_6 = 0;
      uVar6 = local_a;
      if (0 < (int)DAT_10d8_038a) {
        do {
          if ((*(char *)((iVar7 * 0x40 + uVar6) * 3 + 0xcf2) == '\x01') &&
             ((((iVar4 = iVar7, iVar7 < param_11 || (iVar1 < iVar7)) || ((int)uVar6 < param_10)) ||
              (iVar2 < (int)uVar6)))) goto LAB_1038_19ff;
          local_6 = local_6 + 1;
          uVar6 = (uVar6 + 1) % DAT_10d8_038a;
        } while (local_6 < (int)DAT_10d8_038a);
      }
      iVar7 = iVar7 + iVar3;
      if (iVar7 == DAT_10d8_0388) {
        iVar7 = 0;
      }
      else if (iVar7 < 0) {
        iVar7 = DAT_10d8_0388 + -1;
      }
      local_14 = local_14 + 1;
      iVar4 = local_c;
      uVar6 = local_a;
    } while (local_14 < DAT_10d8_0388);
  }
LAB_1038_19ff:
  local_a = uVar6;
  local_c = iVar4;
  *param_5 = local_c;
  *param_4 = local_a;
  if ((local_c < param_11 + -1) && ((int)local_a <= iVar2)) {
    *param_3 = 0;
    if (bVar8) {
      *param_7 = param_11 + -1;
      iVar1 = FUN_1040_031a(param_8 + -1);
      param_10 = iVar1 + param_10 + 1;
    }
    else {
      if (((int)local_a < param_10) && ((*(byte *)(param_1 + 2) & 8) != 0)) {
        *param_3 = 6;
      }
      *param_7 = *(char *)(param_1 + (*param_3 / 2) * 2 + 4) + param_11;
      param_10 = *(char *)(param_1 + (*param_3 / 2) * 2 + 5) + param_10;
    }
    *param_6 = param_10;
    if (local_c < param_11 + -2) {
      *param_2 = 0;
      return;
    }
    iVar1 = *param_6;
joined_r0x10381bf6:
    if ((int)local_a < iVar1) {
      uVar5 = 6;
    }
    else {
      uVar5 = 2;
    }
  }
  else {
    if (((int)local_a < iVar2) || (iVar1 < local_c)) {
      if ((iVar1 <= local_c) && (param_10 + -1 <= (int)local_a)) {
        *param_3 = 4;
        if (bVar8) {
          *param_7 = iVar1;
          iVar1 = FUN_1040_031a(param_8 + -1);
          param_10 = iVar1 + param_10 + 1;
        }
        else {
          if ((iVar2 < (int)local_a) && ((*(byte *)(param_1 + 2) & 2) != 0)) {
            *param_3 = 2;
          }
          *param_7 = *(char *)((*param_3 / 2) * 2 + param_1 + 4) + param_11;
          param_10 = *(char *)((*param_3 / 2) * 2 + param_1 + 5) + param_10;
        }
        *param_6 = param_10;
        if (*param_7 + 2 < local_c) {
          *param_2 = 4;
          return;
        }
        iVar1 = *param_6;
        goto joined_r0x10381bf6;
      }
      *param_3 = 6;
      if (bVar8) {
        iVar1 = FUN_1040_031a(param_9 + -1);
        *param_7 = iVar1 + param_11 + 1;
        param_10 = param_10 + -1;
      }
      else {
        if ((iVar1 < local_c) && ((*(byte *)(param_1 + 2) & 4) != 0)) {
          *param_3 = 4;
        }
        *param_7 = *(char *)((*param_3 / 2) * 2 + param_1 + 4) + param_11;
        param_10 = *(char *)((*param_3 / 2) * 2 + param_1 + 5) + param_10;
      }
      *param_6 = param_10;
      if ((int)local_a < *param_6 + -2) {
        *param_2 = 6;
        return;
      }
      iVar1 = *param_7;
    }
    else {
      *param_3 = 2;
      if (bVar8) {
        iVar1 = FUN_1040_031a(param_9 + -1);
        *param_7 = iVar1 + param_11;
      }
      else {
        if ((local_c < param_11) && ((*(byte *)(param_1 + 2) & 1) != 0)) {
          *param_3 = 0;
        }
        *param_7 = *(char *)((*param_3 / 2) * 2 + param_1 + 4) + param_11;
        iVar2 = *(char *)((*param_3 / 2) * 2 + param_1 + 5) + param_10;
      }
      *param_6 = iVar2;
      if (*param_6 + 2 < (int)local_a) {
        *param_2 = 2;
        return;
      }
      iVar1 = *param_7;
    }
    if (local_c < iVar1) {
      uVar5 = 0;
    }
    else {
      uVar5 = 4;
    }
  }
  *param_2 = uVar5;
  return;
}



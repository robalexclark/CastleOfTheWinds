// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:4204; signature and types are provisional.
// Calls: [FUN_1040_113e, FUN_1040_1626, FUN_1078_5078, FUN_1088_135c, FUN_1078_4924, FUN_1078_440c, FUN_1030_1060, FUN_1030_0298, FUN_1000_1e12, FUN_1078_4374, FUN_1020_0ad6, FUN_1030_0e48]
// Callers: [FUN_1078_4198, FUN_1078_1b8e, FUN_1078_2518, FUN_1078_2a66, FUN_1078_3074, FUN_1078_2d50, FUN_1078_278c, FUN_1078_200e]

void __stdcall16far FUN_1078_4204(int param_1,int param_2,int param_3)

{
  uint *puVar1;
  int iVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  int local_e;
  int local_c;
  uint local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_e = 0;
  local_8 = FUN_1078_4924(*(byte *)(param_2 + 1) >> 1);
  DAT_10d8_023e = 0;
  if (DAT_10d8_0098 == 1) {
    FUN_1020_0ad6();
  }
  FUN_1000_1e12(*(undefined2 *)((uint)*(byte *)(param_3 + 1) * 0x12 + 0xc5));
  local_6 = 0;
  local_c = 0;
  local_a = *(byte *)(param_2 + 3) & 0xf;
  if ((*(byte *)(param_2 + 3) & 0xf) != 0) {
    do {
      iVar2 = FUN_1078_4374(param_2,param_3);
      if (iVar2 == 0) {
        if (local_8 == 0) {
          FUN_1030_1060(param_2,param_3);
        }
      }
      else {
        if (local_8 == 0) {
          FUN_1030_0e48(1,1,param_2,param_3);
        }
        FUN_1078_440c(&local_e,param_2,param_3);
        local_c = local_c + 1;
      }
    } while ((DAT_10d8_4fce != '\x04') && (local_6 = local_6 + 1, local_6 < (int)local_a));
  }
  if (local_8 != 0) {
    if (((int)local_a < 2) && (local_c == 0)) {
      if (local_a == 1) {
        FUN_1030_1060(param_2,param_3);
      }
    }
    else {
      FUN_1030_0e48(local_c,local_a,param_2,param_3);
    }
  }
  if (local_e != 0) {
    FUN_1030_0298(0,local_e);
  }
  if (param_1 != 0) {
    uVar3 = FUN_1040_113e(param_3,0x32);
    puVar1 = (uint *)(param_3 + 0xe);
    uVar4 = *puVar1;
    *puVar1 = *puVar1 + uVar3;
    *(int *)(param_3 + 0x10) = *(int *)(param_3 + 0x10) + (uint)CARRY2(uVar4,uVar3);
    DAT_10d8_4e2e = DAT_10d8_4e2e + -10;
  }
  uVar4 = FUN_1078_5078(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(param_3 + 0x17),
                        *(undefined1 *)(param_3 + 0x16));
  if (*(byte *)(param_3 + 0x15) != uVar4) {
    *(undefined1 *)(param_3 + 0x15) = (char)uVar4;
    iVar2 = FUN_1040_1626(0,*(undefined1 *)(param_3 + 0x17),*(undefined1 *)(param_3 + 0x16),param_3)
    ;
    if (iVar2 != 0) {
      FUN_1088_135c(0,*(undefined1 *)(param_3 + 0x17),*(undefined1 *)(param_3 + 0x16));
    }
  }
  return;
}



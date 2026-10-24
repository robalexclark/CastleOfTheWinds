// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:4022; signature and types are provisional.
// Calls: [FUN_1088_135c, FUN_1040_113e, FUN_1088_1d14, FUN_1078_440c, FUN_1030_0298, FUN_1030_0e48, FUN_1078_5078, FUN_1040_1626, FUN_1078_4374, FUN_1030_00ca, FUN_1020_0ad6, FUN_1078_5578, FUN_1048_4fd4]
// Callers: [FUN_1078_1142]

void __stdcall16far FUN_1078_4022(int param_1)

{
  uint *puVar1;
  undefined2 uVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  int iVar5;
  undefined2 uVar6;
  undefined1 *puVar7;
  undefined1 local_10e [256];
  int local_e;
  int local_c;
  uint local_a;
  int local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar5 = param_1 + 0x22;
  local_e = 0;
  DAT_10d8_023e = 0;
  if (DAT_10d8_0098 == 1) {
    FUN_1020_0ad6();
  }
  uVar4 = 0;
  if (*(char *)(param_1 + 0x12) != '\0') {
    do {
      if ((*(byte *)(iVar5 + 1) & 1) != 0) break;
      iVar5 = iVar5 + 4;
      uVar4 = uVar4 + 1;
    } while (uVar4 < *(byte *)(param_1 + 0x12));
  }
  local_8 = 0;
  uVar4 = *(byte *)(iVar5 + 3) & 0xf;
  local_c = iVar5;
  if ((*(byte *)(iVar5 + 3) & 0xf) != 0) {
    local_6 = 0;
    uVar3 = 0;
    local_a = uVar4;
    do {
      if (uVar3 == 0) {
        FUN_1088_1d14(param_1);
      }
      iVar5 = FUN_1078_4374(local_c,param_1);
      if (iVar5 != 0) {
        FUN_1078_440c(&local_e,local_c,param_1);
        local_8 = local_8 + 1;
      }
      uVar4 = local_a;
    } while ((DAT_10d8_4fce != '\x04') && (uVar3 = uVar3 + 1, uVar3 < local_a));
  }
  if ((uVar4 < 2) && (local_8 == 0)) {
    if (uVar4 == 1) {
      puVar7 = local_10e;
      uVar6 = 0x1b;
      uVar2 = FUN_1078_5578(0,*(undefined1 *)(param_1 + 1));
      uVar2 = FUN_1048_4fd4(0,0,0,0,uVar2,uVar6,puVar7);
      FUN_1030_00ca(1,uVar2);
    }
  }
  else {
    FUN_1030_0e48(local_8,uVar4,local_c,param_1);
  }
  if (local_e != 0) {
    FUN_1030_0298(0,local_e);
  }
  uVar3 = FUN_1040_113e(param_1,0x32);
  puVar1 = (uint *)(param_1 + 0xe);
  uVar4 = *puVar1;
  *puVar1 = *puVar1 + uVar3;
  *(int *)(param_1 + 0x10) = *(int *)(param_1 + 0x10) + (uint)CARRY2(uVar4,uVar3);
  uVar4 = FUN_1078_5078(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(param_1 + 0x17),
                        *(undefined1 *)(param_1 + 0x16));
  if (*(byte *)(param_1 + 0x15) != uVar4) {
    *(undefined1 *)(param_1 + 0x15) = (char)uVar4;
    iVar5 = FUN_1040_1626(0,*(undefined1 *)(param_1 + 0x17),*(undefined1 *)(param_1 + 0x16),param_1)
    ;
    if (iVar5 != 0) {
      FUN_1088_135c(0,*(undefined1 *)(param_1 + 0x17),*(undefined1 *)(param_1 + 0x16));
    }
  }
  DAT_10d8_4e2e = DAT_10d8_4e2e + -10;
  return;
}



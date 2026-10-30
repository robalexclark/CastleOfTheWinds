// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3074; signature and types are provisional.
// Calls: [FUN_1078_59fa, FUN_1040_1176, FUN_1048_4fd4, FUN_1078_5488, FUN_1030_00ca, FUN_1078_5578, KERNEL::LOCALLOCK, FUN_1078_4204, FUN_1070_1bbe, FUN_1040_031a, FUN_1090_2662, KERNEL::LOCALUNLOCK, FUN_1078_1142, FUN_1040_113e, USER::UPDATEWINDOW, FUN_1078_499e, FUN_1030_0298, FUN_1080_1bf0, FUN_1088_1504]
// Callers: [FUN_1078_0ed4]

int __stdcall16far
FUN_1078_3074(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  uint *puVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  int *piVar6;
  uint uVar7;
  undefined2 uVar8;
  int unaff_BP;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined2 uVar11;
  undefined1 *puVar12;
  undefined1 local_116 [256];
  undefined2 *local_16;
  undefined2 local_14;
  uint local_12;
  uint local_10;
  uint local_e;
  uint local_c;
  int local_a;
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar9 = 0x32f0;
  piVar6 = param_5;
  iVar2 = LOCALLOCK();
  local_6 = (uint)*(byte *)(iVar2 + 1) * 0x12 + 0xbd;
  local_c = (uint)*(byte *)(iVar2 + 0x16);
  local_e = (uint)*(byte *)(iVar2 + 0x17);
  local_a = 0;
  if (param_4 != 1) {
    if (param_4 == 2) {
      uVar8 = 0x18;
    }
    else {
      if (param_4 != 3) goto LAB_1078_349b;
      FUN_1078_5488(iVar2);
      uVar8 = 0x17;
    }
    uVar9 = 0x1070;
    FUN_1070_1bbe(1,uVar8,DAT_10d8_4fc6);
LAB_1078_349b:
    LOCALUNLOCK(uVar9,param_5,piVar6);
    return 0;
  }
  local_8 = FUN_1040_1176(local_e,local_c,DAT_10d8_4e23,DAT_10d8_4e22);
  uVar9 = 0x1088;
  iVar3 = FUN_1088_1504(local_e,local_c,DAT_10d8_4e23,DAT_10d8_4e22);
  if ((*(int *)(iVar2 + 2) < *(int *)(iVar2 + 4)) &&
     (*(int *)(iVar2 + 2) = *(int *)(iVar2 + 2) + 1, *(int *)(iVar2 + 2) < *(int *)(iVar2 + 4))) {
    *(int *)(iVar2 + 2) = *(int *)(iVar2 + 2) + 1;
  }
  if ((((*(byte *)(iVar2 + 10) & 1) == 0) && (uVar9 = 0x1078, local_8 < *(byte *)(local_6 + 4))) &&
     (iVar3 != 0)) {
    uVar9 = 0x1040;
    iVar4 = FUN_1040_031a(2);
    if (iVar4 != 0) {
      *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 1;
    }
  }
  uVar5 = DAT_10d8_3d0c;
  if (((DAT_10d8_3d0c < *(uint *)(iVar2 + 0x10)) ||
      ((DAT_10d8_3d0c <= *(uint *)(iVar2 + 0x10) && (DAT_10d8_3d0a <= *(uint *)(iVar2 + 0xe))))) ||
     ((*(byte *)(iVar2 + 10) & 1) == 0)) {
    *(uint *)(iVar2 + 0xe) = DAT_10d8_3d0a;
    *(uint *)(iVar2 + 0x10) = uVar5;
    goto LAB_1078_349b;
  }
  *(undefined1 *)(*param_5 + 0x1a) = 0;
  if ((iVar3 != 0) && (*(int *)(iVar2 + 2) < 0x14)) {
    uVar9 = 0x1040;
    iVar4 = FUN_1040_031a(3);
    if (iVar4 == 0) goto LAB_1078_3182;
    uVar9 = 0x1030;
    FUN_1030_0298(1,0x32c);
    FUN_1078_499e(8,iVar2);
LAB_1078_3179:
    local_a = 1;
    goto LAB_1078_3435;
  }
LAB_1078_3182:
  if (((*(int *)(iVar2 + 0x20) == 0) && (iVar3 != 0)) && ((*(byte *)(iVar2 + 10) & 0x80) != 0)) {
    *(undefined2 *)(iVar2 + 0x20) = 1;
  }
  else {
    if ((local_8 < 5) && (iVar3 != 0)) {
      uVar9 = 0x1040;
      uVar5 = FUN_1040_031a(100);
      if (uVar5 < 0x21) {
        iVar3 = FUN_1040_031a(100);
        if (iVar3 < 0x21) {
          local_16 = (undefined2 *)0x210;
          local_14 = 0x6110;
          UPDATEWINDOW(0x1040,DAT_10d8_4fc6);
          uVar11 = 0x13;
          uVar10 = 0xf8;
          uVar8 = 0xf9;
        }
        else if (iVar3 < 0x42) {
          local_16 = (undefined2 *)0x80e;
          local_14 = 0x6110;
          UPDATEWINDOW(0x1040,DAT_10d8_4fc6);
          uVar11 = 0xfa;
          uVar10 = 0xfb;
          uVar8 = 0xfc;
        }
        else {
          local_16 = (undefined2 *)&DAT_10d8_4810;
          local_14 = 0x7110;
          UPDATEWINDOW(0x1040,DAT_10d8_4fc6);
          uVar11 = 0xf6;
          uVar10 = 0xf7;
          uVar8 = 0x151;
        }
        uVar9 = 0x32f0;
        FUN_1078_59fa(uVar8,uVar10,uVar11,DAT_10d8_4e23,DAT_10d8_4e22);
        FUN_1078_4204(1,&local_16,iVar2);
        goto LAB_1078_3179;
      }
    }
    if ((((*(byte *)(iVar2 + 10) & 0x80) == 0) || (iVar3 == 0)) || (*(int *)(iVar2 + 0x1e) == 0))
    goto LAB_1078_3435;
    uVar9 = 0x1040;
    uVar5 = FUN_1040_031a(100);
    if (0x31 < uVar5) goto LAB_1078_3435;
  }
  *(int *)(iVar2 + 0x1e) = *(int *)(iVar2 + 0x1e) + -1;
  puVar12 = local_116;
  uVar8 = 0x62;
  uVar9 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
  FUN_1048_4fd4(0,0,0,0,uVar9,uVar8,puVar12);
  FUN_1030_00ca(1,local_116);
  uVar5 = FUN_1040_031a(100);
  if (uVar5 < 0x3c) {
    local_10 = local_c;
    local_12 = local_e;
    piVar6 = (int *)FUN_1080_1bf0(&local_12,&local_10,0x76,0xe);
    *(byte *)(*piVar6 + 10) = *(byte *)(*piVar6 + 10) & 0xf7;
    *(undefined1 *)(*piVar6 + 0x18) = DAT_10d8_4e22;
    *(undefined1 *)(*piVar6 + 0x19) = DAT_10d8_4e23;
    FUN_1090_2662(0x76,local_12,local_10);
    *(undefined2 *)(*piVar6 + 0x1e) = 0;
    local_10 = local_c;
    local_12 = local_e;
    piVar6 = (int *)FUN_1080_1bf0(&local_12,&local_10,0x76,0xe);
    *(byte *)(*piVar6 + 10) = *(byte *)(*piVar6 + 10) & 0xf7;
    *(undefined1 *)(*piVar6 + 0x18) = DAT_10d8_4e22;
    *(undefined1 *)(*piVar6 + 0x19) = DAT_10d8_4e23;
    FUN_1090_2662(0x76,local_12,local_10);
    *(undefined2 *)(*piVar6 + 0x1e) = 0;
  }
  else {
    piVar6 = (int *)FUN_1080_1bf0(&local_e,&local_c,0x79,0xe);
    *(byte *)(*piVar6 + 10) = *(byte *)(*piVar6 + 10) & 0xf7;
    *(undefined1 *)(*piVar6 + 0x18) = DAT_10d8_4e22;
    *(undefined1 *)(*piVar6 + 0x19) = DAT_10d8_4e23;
    FUN_1090_2662(0x79,local_e,local_c);
  }
  local_a = 2;
  uVar9 = 0x1040;
  uVar7 = FUN_1040_113e(iVar2,0x32);
  puVar1 = (uint *)(iVar2 + 0xe);
  uVar5 = *puVar1;
  *puVar1 = *puVar1 + uVar7;
  *(int *)(iVar2 + 0x10) = *(int *)(iVar2 + 0x10) + (uint)CARRY2(uVar5,uVar7);
LAB_1078_3435:
  LOCALUNLOCK(uVar9,param_5);
  if (local_a != 0) {
    return local_a;
  }
  iVar2 = FUN_1078_1142(param_1,param_2,param_3,1,param_5);
  return iVar2;
}



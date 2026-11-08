// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:0e20; signature and types are provisional.
// Calls: [FUN_1098_0dee, FUN_1098_1390, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_1090_07a4, FUN_1090_30a4, FUN_1068_0066, FUN_1098_0000, KERNEL::LOCALUNLOCK, FUN_1068_00a8, FUN_1068_07c2, FUN_1068_0162]
// Callers: [FUN_1098_12a6, FUN_10a8_3266]

int __stdcall16far FUN_1098_0e20(uint param_1,int param_2,int param_3)

{
  byte bVar1;
  undefined2 uVar2;
  byte bVar3;
  int iVar4;
  int iVar5;
  int iVar6;
  int iVar7;
  byte *pbVar8;
  int iVar9;
  int iVar10;
  undefined2 unaff_CS;
  undefined2 uVar11;
  int local_8;
  
  if (param_3 == 0) {
    param_3 = 1;
  }
  if (param_2 == -1) {
    iVar4 = FUN_1098_0dee(param_3);
    bVar3 = FUN_1058_0314(100);
    pbVar8 = (byte *)*(undefined2 *)((iVar4 + -1) * 2 + 0x5dc);
    bVar1 = *pbVar8;
    while (bVar1 < bVar3) {
      pbVar8 = pbVar8 + 2;
      bVar1 = *pbVar8;
    }
    unaff_CS = 0x1098;
    param_1 = (uint)pbVar8[1];
    param_2 = FUN_1098_1390(param_1);
  }
  if (param_1 == 0xffff) {
    do {
      iVar4 = FUN_1058_0314(*(undefined2 *)(param_2 * 2 + 0x276));
      param_1 = *(int *)(param_2 * 2 + 0x99c) + iVar4;
      unaff_CS = 0x1090;
      iVar4 = FUN_1090_30a4(0,param_1);
    } while (iVar4 == 0);
  }
  iVar4 = FUN_1098_0000(param_1);
  if (iVar4 == 0) {
    return 0;
  }
  uVar11 = 0x2cf0;
  iVar5 = LOCALLOCK(unaff_CS,iVar4);
  *(int *)(iVar5 + 0x1c) = iVar4;
  uVar2 = DAT_10f8_3cfc;
  *(undefined2 *)(iVar5 + 0xe) = DAT_10f8_3cfa;
  *(undefined2 *)(iVar5 + 0x10) = uVar2;
  iVar10 = *(int *)(iVar5 + 2);
  for (iVar9 = *(int *)(iVar5 + 4); iVar9 != 0; iVar9 = iVar9 + -1) {
    uVar11 = 0x1058;
    iVar6 = FUN_1058_0314(6);
    iVar10 = iVar10 + iVar6;
  }
  *(int *)(iVar5 + 4) = iVar10;
  *(int *)(iVar5 + 2) = iVar10;
  if (*(int *)(iVar5 + 8) == 0) {
LAB_1098_1126:
    *(undefined2 *)(iVar5 + 8) = 0;
    goto switchD_1098_0f65_default;
  }
  uVar11 = 0x1058;
  iVar10 = FUN_1058_0314(4);
  if ((iVar10 == 0) && (param_2 != 0x10)) goto LAB_1098_1126;
  iVar10 = *(int *)(iVar5 + 8);
  iVar9 = FUN_1068_00a8();
  *(int *)(iVar5 + 8) = iVar9;
  uVar11 = 0x1068;
  if (iVar9 == 0) goto switchD_1098_0f65_default;
  switch(iVar10) {
  case 1:
  case 2:
  case 3:
  case 4:
  case 5:
    uVar11 = 0x1098;
    if (0 < iVar10) {
      iVar6 = 0;
      do {
        iVar9 = FUN_1068_07c2(0,0,0,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88));
        if ((iVar9 != 0) &&
           (iVar7 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar9), iVar7 == 0))
        goto LAB_1098_101d;
        iVar6 = iVar6 + 1;
        uVar11 = 0x1068;
      } while (iVar6 < iVar10);
    }
    goto switchD_1098_0f65_default;
  case 6:
  case 7:
  case 8:
  case 9:
    iVar10 = iVar10 + -5;
    break;
  case 10:
    iVar10 = 0;
    break;
  case 0xb:
    iVar10 = FUN_1058_0314(2);
    if (((iVar10 == 0) ||
        (iVar9 = FUN_1068_07c2(0,0,8,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88)), iVar9 == 0))
       || (iVar10 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar9), iVar10 != 0)) {
      iVar10 = FUN_1058_0314(2);
      if ((iVar10 == 0) ||
         (iVar10 = FUN_1068_07c2(0x20,7,0x10,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88)),
         iVar10 == 0)) {
        iVar10 = 0;
      }
      else {
        iVar6 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar10);
        iVar9 = iVar10;
        if (iVar6 == 0) goto LAB_1098_101d;
      }
      local_8 = 0;
      do {
        iVar9 = FUN_1068_07c2(0,0,0,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88));
        if (iVar9 != 0) {
          iVar6 = iVar10;
          if (iVar10 == 0) {
            iVar6 = *(int *)(iVar5 + 8);
          }
          iVar6 = FUN_1068_0162(0,0xffff,iVar6,iVar9);
          if (((iVar6 == 0) && (iVar10 != 0)) &&
             (iVar6 = FUN_1068_0162(1,0xffff,*(undefined2 *)(iVar5 + 8),iVar9), iVar6 == 0))
          goto LAB_1098_101d;
        }
        local_8 = local_8 + 1;
        uVar11 = 0x1068;
      } while (local_8 < 2);
      goto switchD_1098_0f65_default;
    }
    goto LAB_1098_101d;
  default:
    goto switchD_1098_0f65_default;
  }
  iVar9 = FUN_1068_07c2(0,iVar10,0x12,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88));
  uVar11 = 0x1068;
  if (iVar9 != 0) {
    iVar10 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar9);
    uVar11 = 0x1068;
    if (iVar10 == 0) {
LAB_1098_101d:
      FUN_1068_0066(iVar9);
      uVar11 = 0x1068;
    }
  }
switchD_1098_0f65_default:
  LOCALUNLOCK(uVar11,iVar4);
  FUN_1090_07a4(0,0,param_3,0,iVar4);
  return iVar4;
}



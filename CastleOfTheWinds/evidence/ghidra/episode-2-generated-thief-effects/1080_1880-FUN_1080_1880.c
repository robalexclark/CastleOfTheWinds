// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:1880; signature and types are provisional.
// Calls: [FUN_1050_0162, KERNEL::LOCALUNLOCK, FUN_1080_1df0, FUN_1050_0066, FUN_1078_0ed4, FUN_1080_184e, KERNEL::LOCALLOCK, FUN_1050_00a8, FUN_1050_07c0, FUN_1078_5578, FUN_1040_031a, FUN_1080_0000]
// Callers: [FUN_1038_2012, FUN_1080_1d06, FUN_1090_3242]

int __stdcall16far FUN_1080_1880(uint param_1,int param_2,int param_3)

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
    iVar4 = FUN_1080_184e(param_3);
    bVar3 = FUN_1040_031a(100);
    pbVar8 = (byte *)*(undefined2 *)((iVar4 + -1) * 2 + 0xaac);
    bVar1 = *pbVar8;
    while (bVar1 < bVar3) {
      pbVar8 = pbVar8 + 2;
      bVar1 = *pbVar8;
    }
    unaff_CS = 0x1080;
    param_1 = (uint)pbVar8[1];
    param_2 = FUN_1080_1df0(param_1);
  }
  if (param_1 == 0xffff) {
    do {
      iVar4 = FUN_1040_031a(*(undefined2 *)(param_2 * 2 + 0x45c));
      param_1 = *(int *)(param_2 * 2 + 0xf7a) + iVar4;
      unaff_CS = 0x1078;
      iVar4 = FUN_1078_5578(0,param_1);
    } while (iVar4 == 0);
  }
  iVar4 = FUN_1080_0000(param_1);
  if (iVar4 == 0) {
    return 0;
  }
  uVar11 = 0x32f0;
  iVar5 = LOCALLOCK(unaff_CS,iVar4);
  *(int *)(iVar5 + 0x1c) = iVar4;
  uVar2 = DAT_10d8_3d0c;
  *(undefined2 *)(iVar5 + 0xe) = DAT_10d8_3d0a;
  *(undefined2 *)(iVar5 + 0x10) = uVar2;
  iVar10 = *(int *)(iVar5 + 2);
  for (iVar9 = *(int *)(iVar5 + 4); iVar9 != 0; iVar9 = iVar9 + -1) {
    uVar11 = 0x1040;
    iVar6 = FUN_1040_031a(6);
    iVar10 = iVar10 + iVar6;
  }
  *(int *)(iVar5 + 4) = iVar10;
  *(int *)(iVar5 + 2) = iVar10;
  if (*(int *)(iVar5 + 8) == 0) {
LAB_1080_1b86:
    *(undefined2 *)(iVar5 + 8) = 0;
    goto switchD_1080_19c5_default;
  }
  uVar11 = 0x1040;
  iVar10 = FUN_1040_031a(4);
  if ((iVar10 == 0) && (param_2 != 0x10)) goto LAB_1080_1b86;
  iVar10 = *(int *)(iVar5 + 8);
  iVar9 = FUN_1050_00a8();
  *(int *)(iVar5 + 8) = iVar9;
  uVar11 = 0x1050;
  if (iVar9 == 0) goto switchD_1080_19c5_default;
  switch(iVar10) {
  case 1:
  case 2:
  case 3:
  case 4:
  case 5:
    uVar11 = 0x1080;
    if (0 < iVar10) {
      iVar6 = 0;
      do {
        iVar9 = FUN_1050_07c0(0,0,0,*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98));
        if ((iVar9 != 0) &&
           (iVar7 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar9), iVar7 == 0))
        goto LAB_1080_1a7d;
        iVar6 = iVar6 + 1;
        uVar11 = 0x1050;
      } while (iVar6 < iVar10);
    }
    goto switchD_1080_19c5_default;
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
    iVar10 = FUN_1040_031a(2);
    if (((iVar10 == 0) ||
        (iVar9 = FUN_1050_07c0(0,0,8,*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98)), iVar9 == 0))
       || (iVar10 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar9), iVar10 != 0)) {
      iVar10 = FUN_1040_031a(2);
      if ((iVar10 == 0) ||
         (iVar10 = FUN_1050_07c0(0x20,7,0x10,*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98)),
         iVar10 == 0)) {
        iVar10 = 0;
      }
      else {
        iVar6 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar10);
        iVar9 = iVar10;
        if (iVar6 == 0) goto LAB_1080_1a7d;
      }
      local_8 = 0;
      do {
        iVar9 = FUN_1050_07c0(0,0,0,*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98));
        if (iVar9 != 0) {
          iVar6 = iVar10;
          if (iVar10 == 0) {
            iVar6 = *(int *)(iVar5 + 8);
          }
          iVar6 = FUN_1050_0162(0,0xffff,iVar6,iVar9);
          if (((iVar6 == 0) && (iVar10 != 0)) &&
             (iVar6 = FUN_1050_0162(1,0xffff,*(undefined2 *)(iVar5 + 8),iVar9), iVar6 == 0))
          goto LAB_1080_1a7d;
        }
        local_8 = local_8 + 1;
        uVar11 = 0x1050;
      } while (local_8 < 2);
      goto switchD_1080_19c5_default;
    }
    goto LAB_1080_1a7d;
  default:
    goto switchD_1080_19c5_default;
  }
  iVar9 = FUN_1050_07c0(0,iVar10,0x12,*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98));
  uVar11 = 0x1050;
  if (iVar9 != 0) {
    iVar10 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar5 + 8),iVar9);
    uVar11 = 0x1050;
    if (iVar10 == 0) {
LAB_1080_1a7d:
      FUN_1050_0066(iVar9);
      uVar11 = 0x1050;
    }
  }
switchD_1080_19c5_default:
  LOCALUNLOCK(uVar11,iVar4);
  FUN_1078_0ed4(0,0,param_3,0,iVar4);
  return iVar4;
}



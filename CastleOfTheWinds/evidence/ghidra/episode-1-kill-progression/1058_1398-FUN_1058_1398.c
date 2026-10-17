// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1398; signature and types are provisional.
// Calls: [FUN_1048_00ca, KERNEL::MAKEPROCINSTANCE, FUN_1060_4d72, KERNEL::FREEPROCINSTANCE, FUN_10a8_3914, FUN_1048_057e, USER::GETACTIVEWINDOW, FUN_1058_0314, USER::DIALOGBOX]
// Callers: [FUN_1058_1320]

void __cdecl16far FUN_1058_1398(void)

{
  int iVar1;
  int iVar2;
  undefined2 uVar3;
  uint uVar4;
  int unaff_BP;
  byte *pbVar5;
  long lVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined1 local_108 [256];
  int local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar1 = FUN_1058_0314(5);
  iVar1 = iVar1 + 4;
  local_8 = FUN_1058_0314(4);
  local_8 = local_8 + 2;
  iVar2 = (int)DAT_10f8_4cee;
  if (iVar2 < 0x39) {
    if (iVar2 < 0x20) {
      uVar4 = (int)(iVar2 - 0x20U) >> 0xf;
      iVar1 = iVar1 + (((int)((iVar2 - 0x20U ^ uVar4) - uVar4) >> 2 ^ uVar4) - uVar4);
      if (iVar1 < 1) {
        iVar1 = 1;
      }
    }
  }
  else {
    uVar4 = (int)(iVar2 - 0x38U) >> 0xf;
    iVar1 = iVar1 + (((int)((iVar2 - 0x38U ^ uVar4) - uVar4) >> 2 ^ uVar4) - uVar4);
  }
  iVar2 = (int)DAT_10f8_4ced;
  if (iVar2 < 0x41) {
    if (0x1f < iVar2) goto LAB_1058_1435;
    uVar4 = (int)(iVar2 - 0x20U) >> 0xf;
    iVar2 = ((int)((iVar2 - 0x20U ^ uVar4) - uVar4) >> 2 ^ uVar4) - uVar4;
  }
  else {
    iVar2 = (iVar2 + -0x40) / 3;
  }
  local_8 = local_8 + iVar2;
LAB_1058_1435:
  DAT_10f8_4cfc = DAT_10f8_4cfc + iVar1;
  DAT_10f8_4cfe = DAT_10f8_4cfe + iVar1;
  if (local_8 < 1) {
    local_8 = 1;
  }
  DAT_10f8_4d00 = DAT_10f8_4d02 + local_8;
  DAT_10f8_4d04 = DAT_10f8_4d04 + 1;
  DAT_10f8_4d02 = DAT_10f8_4d00;
  FUN_1048_057e(0);
  FUN_1048_057e(1);
  uVar3 = FUN_1060_4d72(0,0,0,0,DAT_10f8_4d04,0x19,local_108);
  uVar10 = 0x1060;
  uVar8 = 0x148c;
  FUN_1048_00ca(1,uVar3);
  pbVar5 = (byte *)&DAT_10f8_063c;
  while (*pbVar5 <= (byte)(DAT_10f8_4d04 >> 1)) {
    if (pbVar5[2] == 0xff) {
      uVar3 = 0x1030;
      uVar8 = 0x1048;
      uVar10 = DAT_10f8_3d28;
      lVar6 = MAKEPROCINSTANCE(0x1048,DAT_10f8_3d28,0x2308);
      local_6 = (undefined2)((ulong)lVar6 >> 0x10);
      if (lVar6 != 0) {
        uVar10 = 0;
        uVar9 = 0x133;
        uVar7 = 0x2cf0;
        uVar3 = GETACTIVEWINDOW(0x2cf0,0x133,0,DAT_10f8_3d28,uVar3);
        uVar8 = local_6;
        DIALOGBOX(0x2cf0,(int)lVar6,local_6,uVar3,uVar7,uVar9);
        FREEPROCINSTANCE(0x2cf0,(int)lVar6);
      }
      break;
    }
    pbVar5 = pbVar5 + 0xc;
    if ((byte *)0x7bb < pbVar5) break;
  }
  FUN_10a8_3914(uVar8,uVar10);
  return;
}



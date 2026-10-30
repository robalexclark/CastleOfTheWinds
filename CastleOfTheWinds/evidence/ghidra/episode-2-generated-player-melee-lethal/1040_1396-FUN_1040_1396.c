// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1396; signature and types are provisional.
// Calls: [USER::DIALOGBOX, FUN_1048_4fd4, FUN_1030_00ca, KERNEL::FREEPROCINSTANCE, FUN_1030_0546, KERNEL::MAKEPROCINSTANCE, FUN_1090_38c8, USER::GETACTIVEWINDOW, FUN_1040_031a]
// Callers: [FUN_1040_131e]

void __cdecl16far FUN_1040_1396(void)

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
  uStack_4 = 0x10d8;
  iVar1 = FUN_1040_031a(5);
  iVar1 = iVar1 + 4;
  local_8 = FUN_1040_031a(4);
  local_8 = local_8 + 2;
  iVar2 = (int)DAT_10d8_4df4;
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
  iVar2 = (int)DAT_10d8_4df3;
  if (iVar2 < 0x41) {
    if (0x1f < iVar2) goto LAB_1040_1433;
    uVar4 = (int)(iVar2 - 0x20U) >> 0xf;
    iVar2 = ((int)((iVar2 - 0x20U ^ uVar4) - uVar4) >> 2 ^ uVar4) - uVar4;
  }
  else {
    iVar2 = (iVar2 + -0x40) / 3;
  }
  local_8 = local_8 + iVar2;
LAB_1040_1433:
  DAT_10d8_4e02 = DAT_10d8_4e02 + iVar1;
  DAT_10d8_4e04 = DAT_10d8_4e04 + iVar1;
  if (local_8 < 1) {
    local_8 = 1;
  }
  DAT_10d8_4e06 = DAT_10d8_4e08 + local_8;
  DAT_10d8_4e0a = DAT_10d8_4e0a + 1;
  DAT_10d8_4e08 = DAT_10d8_4e06;
  FUN_1030_0546(0);
  FUN_1030_0546(1);
  uVar3 = FUN_1048_4fd4(0,0,0,0,DAT_10d8_4e0a,0x19,local_108);
  uVar10 = 0x1048;
  uVar8 = 0x148a;
  FUN_1030_00ca(1,uVar3);
  pbVar5 = (byte *)&DAT_10d8_055a;
  while (*pbVar5 <= (byte)(DAT_10d8_4e0a >> 1)) {
    if (pbVar5[2] == 0xff) {
      uVar3 = 0x1018;
      uVar8 = 0x1030;
      uVar10 = DAT_10d8_3d38;
      lVar6 = MAKEPROCINSTANCE(0x1030,DAT_10d8_3d38,0x2332);
      local_6 = (undefined2)((ulong)lVar6 >> 0x10);
      if (lVar6 != 0) {
        uVar10 = 0;
        uVar9 = 0x133;
        uVar7 = 0x32f0;
        uVar3 = GETACTIVEWINDOW(0x32f0,0x133,0,DAT_10d8_3d38,uVar3);
        uVar8 = local_6;
        DIALOGBOX(0x32f0,(int)lVar6,local_6,uVar3,uVar7,uVar9);
        FREEPROCINSTANCE(0x32f0,(int)lVar6);
      }
      break;
    }
    pbVar5 = pbVar5 + 0xc;
    if ((byte *)0x6d9 < pbVar5) break;
  }
  FUN_1090_38c8(uVar8,uVar10);
  return;
}



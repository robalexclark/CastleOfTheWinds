// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1cc2; signature and types are provisional.
// Calls: [USER::RELEASEDC, FUN_10a0_1e02, USER::UPDATEWINDOW, USER::LOADICON, USER::GETDC]
// Callers: [FUN_1090_0d76, FUN_1090_1e62]

void __stdcall16far FUN_10a0_1cc2(int param_1)

{
  byte bVar1;
  int iVar2;
  uint uVar3;
  uint uVar4;
  int iVar5;
  uint uVar6;
  uint uVar7;
  undefined2 uVar8;
  
  if (DAT_10f8_00b6 == 0) {
    return;
  }
  uVar8 = DAT_10f8_4eae;
  UPDATEWINDOW();
  iVar2 = GETDC(0x2cf0,DAT_10f8_4eae,uVar8);
  if (iVar2 == 0) {
    return;
  }
  bVar1 = *(byte *)(param_1 + 1);
  if (bVar1 == 0x4a) {
    iVar5 = 0xdc;
    goto LAB_10a0_1db9;
  }
  if (bVar1 < 0x4b) {
    if (bVar1 == 1) {
      uVar3 = (uint)DAT_10f8_4d1d - (uint)*(byte *)(param_1 + 0x17);
      uVar6 = (int)uVar3 >> 0xf;
      uVar4 = (uint)DAT_10f8_4d1c - (uint)*(byte *)(param_1 + 0x16);
      uVar7 = (int)uVar4 >> 0xf;
      if ((int)((uVar3 ^ uVar6) - uVar6) < (int)((uVar4 ^ uVar7) - uVar7)) {
        if (*(byte *)(param_1 + 0x16) < DAT_10f8_4d1c) {
          iVar5 = 0xf5;
        }
        else {
          iVar5 = 0xf4;
        }
      }
      else if (*(byte *)(param_1 + 0x17) < DAT_10f8_4d1d) {
        iVar5 = 0xf3;
      }
      else {
        iVar5 = 0xf2;
      }
      goto LAB_10a0_1db9;
    }
    if (bVar1 == 0x37) {
      uVar3 = (uint)DAT_10f8_4d1d - (uint)*(byte *)(param_1 + 0x17);
      uVar6 = (int)uVar3 >> 0xf;
      uVar4 = (uint)DAT_10f8_4d1c - (uint)*(byte *)(param_1 + 0x16);
      uVar7 = (int)uVar4 >> 0xf;
      if ((int)((uVar3 ^ uVar6) - uVar6) < (int)((uVar4 ^ uVar7) - uVar7)) {
        if (*(byte *)(param_1 + 0x16) < DAT_10f8_4d1c) {
          iVar5 = 0xe0;
        }
        else {
          iVar5 = 0xdf;
        }
      }
      else if (*(byte *)(param_1 + 0x17) < DAT_10f8_4d1d) {
        iVar5 = 0xde;
      }
      else {
        iVar5 = 0xdd;
      }
      goto LAB_10a0_1db9;
    }
  }
  iVar5 = 0;
LAB_10a0_1db9:
  if ((iVar5 != 0) && (iVar5 = LOADICON(0x2cf0,iVar5,0), iVar5 != 0)) {
    FUN_10a0_1e02(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(param_1 + 0x17),
                  *(undefined1 *)(param_1 + 0x16),iVar5,iVar2);
  }
  RELEASEDC(0x2cf0,iVar2);
  return;
}



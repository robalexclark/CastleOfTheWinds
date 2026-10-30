// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:1d14; signature and types are provisional.
// Calls: [USER::RELEASEDC, USER::UPDATEWINDOW, USER::LOADICON, USER::GETDC, FUN_1088_1e82]
// Callers: [FUN_1078_1b8e, FUN_1078_4022]

void __stdcall16far FUN_1088_1d14(int param_1)

{
  byte bVar1;
  int iVar2;
  uint uVar3;
  uint uVar4;
  int iVar5;
  uint uVar6;
  uint uVar7;
  bool bVar8;
  undefined2 uVar9;
  
  if (DAT_10d8_00b6 == 0) {
    return;
  }
  uVar9 = DAT_10d8_4fc6;
  UPDATEWINDOW();
  iVar2 = GETDC(0x32f0,DAT_10d8_4fc6,uVar9);
  if (iVar2 == 0) {
    return;
  }
  bVar1 = *(byte *)(param_1 + 1);
  if (bVar1 < 0x19) {
    if (0x16 < bVar1) {
LAB_1088_1de0:
      iVar5 = 0xdc;
      goto LAB_1088_1e39;
    }
    if (bVar1 != 0x16) {
      if (bVar1 < 0x17) {
        if (bVar1 == 2) {
          uVar3 = (uint)DAT_10d8_4e23 - (uint)*(byte *)(param_1 + 0x17);
          uVar6 = (int)uVar3 >> 0xf;
          uVar4 = (uint)DAT_10d8_4e22 - (uint)*(byte *)(param_1 + 0x16);
          uVar7 = (int)uVar4 >> 0xf;
          if ((int)((uVar3 ^ uVar6) - uVar6) < (int)((uVar4 ^ uVar7) - uVar7)) {
            if (*(byte *)(param_1 + 0x16) < DAT_10d8_4e22) {
              iVar5 = 0xf5;
            }
            else {
              iVar5 = 0xf4;
            }
          }
          else if (*(byte *)(param_1 + 0x17) < DAT_10d8_4e23) {
            iVar5 = 0xf3;
          }
          else {
            iVar5 = 0xf2;
          }
          goto LAB_1088_1e39;
        }
        bVar8 = bVar1 == 0x15;
        goto LAB_1088_1d6e;
      }
      goto LAB_1088_1d70;
    }
LAB_1088_1de6:
    iVar5 = 0xe1;
  }
  else {
    if (bVar1 < 0x86) {
      if (0x83 < bVar1) goto LAB_1088_1de0;
      if (bVar1 == 0x61) {
        uVar3 = (uint)DAT_10d8_4e23 - (uint)*(byte *)(param_1 + 0x17);
        uVar6 = (int)uVar3 >> 0xf;
        uVar4 = (uint)DAT_10d8_4e22 - (uint)*(byte *)(param_1 + 0x16);
        uVar7 = (int)uVar4 >> 0xf;
        if ((int)((uVar3 ^ uVar6) - uVar6) < (int)((uVar4 ^ uVar7) - uVar7)) {
          if (*(byte *)(param_1 + 0x16) < DAT_10d8_4e22) {
            iVar5 = 0xe0;
          }
          else {
            iVar5 = 0xdf;
          }
        }
        else if (*(byte *)(param_1 + 0x17) < DAT_10d8_4e23) {
          iVar5 = 0xde;
        }
        else {
          iVar5 = 0xdd;
        }
        goto LAB_1088_1e39;
      }
    }
    else {
      if (bVar1 == 0x86) goto LAB_1088_1de6;
      bVar8 = bVar1 == 0x87;
LAB_1088_1d6e:
      if (bVar8) goto LAB_1088_1de0;
    }
LAB_1088_1d70:
    iVar5 = 0;
  }
LAB_1088_1e39:
  if ((iVar5 != 0) && (iVar5 = LOADICON(0x32f0,iVar5,0), iVar5 != 0)) {
    FUN_1088_1e82(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(param_1 + 0x17),
                  *(undefined1 *)(param_1 + 0x16),iVar5,iVar2);
  }
  RELEASEDC(0x32f0,iVar2);
  return;
}



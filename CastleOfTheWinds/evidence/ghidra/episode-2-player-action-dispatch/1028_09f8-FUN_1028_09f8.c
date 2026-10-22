// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:09f8; signature and types are provisional.
// Calls: [USER::RELEASECAPTURE, FUN_1088_135c, USER::SETCURSOR, FUN_1040_02d8, FUN_1030_0298, FUN_1040_10b6, USER::SHOWCURSOR, FUN_1040_0bb6]
// Callers: [FUN_1020_04a4]

void __stdcall16far FUN_1028_09f8(uint param_1,uint param_2)

{
  undefined2 uVar1;
  int iVar2;
  undefined2 uVar3;
  char *pcVar4;
  uint uVar5;
  int local_6;
  
  RELEASECAPTURE();
  local_6 = 0;
  DAT_10d8_0098 = 0;
  if ((DAT_10d8_4e22 == param_2) && (DAT_10d8_4e23 == param_1)) {
    uVar1 = 0x1d3;
  }
  else {
    iVar2 = FUN_1040_02d8(param_1,param_2);
    if (iVar2 == 0) {
      uVar1 = 0x1d1;
    }
    else {
      iVar2 = (param_2 * 0x40 + param_1) * 3;
      pcVar4 = (char *)(iVar2 + 0xcf2);
      if (*pcVar4 == '\x11') {
        uVar5 = (uint)*(byte *)(iVar2 + 0xcf4);
        if (uVar5 == 0) {
LAB_1028_0a92:
          *(uint *)pcVar4 = CONCAT11((char)((uint)*(undefined2 *)pcVar4 >> 8),0x10);
          FUN_1088_135c(1,param_1,param_2);
          local_6 = 0x32;
          goto LAB_1028_0abe;
        }
        if (*(int *)*(int *)((undefined2 *)&DAT_10d8_4a66)[uVar5] == 0) {
          if (*(int *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[uVar5] + 2) == 0) goto LAB_1028_0a92;
          uVar1 = 0x1df;
        }
        else {
          uVar1 = 0x1d4;
        }
      }
      else {
        uVar1 = 0x1d5;
      }
    }
  }
  FUN_1030_0298(0,uVar1);
LAB_1028_0abe:
  FUN_1030_0298(0,0x154);
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  uVar1 = 0x32f0;
  SETCURSOR(0x1030,DAT_10d8_3d82);
  DAT_10d8_0238 = 0;
  if (local_6 != 0) {
    uVar3 = FUN_1040_10b6(local_6,0);
    uVar1 = 0x1040;
    FUN_1040_0bb6(0,uVar3);
  }
  if (DAT_10d8_423c == 0) {
    SHOWCURSOR(uVar1,0);
  }
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0b12; signature and types are provisional.
// Calls: [USER::RELEASECAPTURE, USER::SETCURSOR, FUN_1040_10b6, FUN_1040_02d8, FUN_1088_135c, FUN_1030_0298, FUN_1040_0bb6]
// Callers: [FUN_1020_04a4]

void __stdcall16far FUN_1028_0b12(uint param_1,uint param_2)

{
  int iVar1;
  undefined1 uVar2;
  undefined2 uVar3;
  int iVar4;
  char *pcVar5;
  int local_6;
  
  RELEASECAPTURE();
  local_6 = 0;
  DAT_10d8_0098 = 0;
  iVar1 = (param_2 * 0x40 + param_1) * 3;
  pcVar5 = (char *)(iVar1 + 0xcf2);
  if ((*pcVar5 == '\x11') || (*pcVar5 == '\x10')) {
    if ((DAT_10d8_4e22 == param_2) && (DAT_10d8_4e23 == param_1)) {
      uVar3 = 0x1d3;
    }
    else {
      iVar4 = FUN_1040_02d8(param_1,param_2);
      if (iVar4 == 0) {
        uVar3 = 0x1d1;
      }
      else {
        if ((*(byte *)(iVar1 + 0xcf4) == 0) ||
           (*(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar1 + 0xcf4)] == 0)) {
          if (*pcVar5 == '\x11') {
            uVar2 = 0x10;
          }
          else {
            uVar2 = 0x11;
          }
          *(uint *)pcVar5 = CONCAT11(*(undefined1 *)(iVar1 + 0xcf3),uVar2);
          FUN_1088_135c(1,param_1,param_2);
          local_6 = 0x32;
          goto LAB_1028_0bd0;
        }
        uVar3 = 0x1d4;
      }
    }
  }
  else {
    uVar3 = 0x1d6;
  }
  FUN_1030_0298(0,uVar3);
LAB_1028_0bd0:
  FUN_1030_0298(0,0x154);
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  SETCURSOR(0x1030,DAT_10d8_3d82);
  DAT_10d8_0238 = 0;
  if (local_6 != 0) {
    uVar3 = FUN_1040_10b6(local_6,0);
    FUN_1040_0bb6(0,uVar3);
  }
  return;
}



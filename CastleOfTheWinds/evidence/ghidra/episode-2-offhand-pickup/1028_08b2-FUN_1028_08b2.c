// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:08b2; signature and types are provisional.
// Calls: [FUN_1040_02d8, FUN_1040_0bb6, FUN_1040_10b6, FUN_1088_135c, FUN_1088_2290, USER::SHOWCURSOR, USER::RELEASECAPTURE, FUN_1030_0298, USER::SETCURSOR]
// Callers: [FUN_1020_04a4]

void __stdcall16far FUN_1028_08b2(int param_1,int param_2)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  undefined2 uVar4;
  char *pcVar5;
  undefined2 local_8;
  
  RELEASECAPTURE();
  local_8 = 0;
  DAT_10d8_0098 = 0;
  iVar1 = FUN_1040_02d8(param_1,param_2);
  if (iVar1 == 0) {
    uVar2 = 0x1d1;
  }
  else {
    pcVar5 = (char *)((param_2 * 0x40 + param_1) * 3 + 0xcf2);
    if (*pcVar5 == '\x10') {
      *(uint *)pcVar5 = CONCAT11((char)((uint)*(undefined2 *)pcVar5 >> 8),0x11);
      FUN_1088_135c(1,param_1,param_2);
      local_8 = 0x32;
      goto LAB_1028_0942;
    }
    uVar3 = FUN_1088_2290(*pcVar5);
    if ((uVar3 == 6) || ((0x28 < uVar3 && (uVar3 < 0x2d)))) {
      uVar2 = 0x401;
    }
    else {
      uVar2 = 0x1d2;
    }
  }
  FUN_1030_0298(0,uVar2);
LAB_1028_0942:
  FUN_1030_0298(0,0x154);
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  uVar2 = 0x32f0;
  SETCURSOR(0x1030,DAT_10d8_3d82);
  DAT_10d8_0238 = 0;
  if (local_8 != 0) {
    uVar4 = FUN_1040_10b6(local_8,0);
    uVar2 = 0x1040;
    FUN_1040_0bb6(0,uVar4);
  }
  if (DAT_10d8_423c == 0) {
    SHOWCURSOR(uVar2,0);
  }
  return;
}



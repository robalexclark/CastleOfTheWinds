// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:088e; signature and types are provisional.
// Calls: [FUN_1058_02d2, USER::SHOWCURSOR, FUN_10a0_2210, USER::SETCURSOR, FUN_10a0_1326, FUN_1058_0bb0, USER::RELEASECAPTURE, FUN_1058_10b8, FUN_1048_0298]
// Callers: [FUN_1038_04a4]

void __stdcall16far FUN_1040_088e(int param_1,int param_2)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  undefined2 uVar4;
  char *pcVar5;
  undefined2 local_8;
  
  RELEASECAPTURE();
  local_8 = 0;
  DAT_10f8_0098 = 0;
  iVar1 = FUN_1058_02d2(param_1,param_2);
  if (iVar1 == 0) {
    uVar2 = 0x1d1;
  }
  else {
    pcVar5 = (char *)((param_2 * 0x40 + param_1) * 3 + 0xce2);
    if (*pcVar5 == '\x10') {
      *(uint *)pcVar5 = CONCAT11((char)((uint)*(undefined2 *)pcVar5 >> 8),0x11);
      FUN_10a0_1326(1,param_1,param_2);
      local_8 = 0x32;
      goto LAB_1040_091e;
    }
    uVar3 = FUN_10a0_2210(*pcVar5);
    if ((uVar3 == 6) || ((0x28 < uVar3 && (uVar3 < 0x2d)))) {
      uVar2 = 0x401;
    }
    else {
      uVar2 = 0x1d2;
    }
  }
  FUN_1048_0298(0,uVar2);
LAB_1040_091e:
  FUN_1048_0298(0,0x154);
  DAT_10f8_4eac = DAT_10f8_3d72;
  uVar2 = 0x2cf0;
  SETCURSOR(0x1048,DAT_10f8_3d72);
  DAT_10f8_032a = 0;
  if (local_8 != 0) {
    uVar4 = FUN_1058_10b8(local_8,0);
    uVar2 = 0x1058;
    FUN_1058_0bb0(0,uVar4);
  }
  if (DAT_10f8_4136 == 0) {
    SHOWCURSOR(uVar2,0);
  }
  return;
}



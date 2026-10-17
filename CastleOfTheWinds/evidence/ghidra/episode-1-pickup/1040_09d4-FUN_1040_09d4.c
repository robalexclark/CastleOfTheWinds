// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:09d4; signature and types are provisional.
// Calls: [FUN_1058_02d2, USER::SHOWCURSOR, USER::SETCURSOR, FUN_10a0_1326, FUN_1058_0bb0, USER::RELEASECAPTURE, FUN_1058_10b8, FUN_1048_0298]
// Callers: [FUN_1038_04a4]

void __stdcall16far FUN_1040_09d4(uint param_1,uint param_2)

{
  undefined2 uVar1;
  int iVar2;
  undefined2 uVar3;
  char *pcVar4;
  uint uVar5;
  int local_6;
  
  RELEASECAPTURE();
  local_6 = 0;
  DAT_10f8_0098 = 0;
  if ((DAT_10f8_4d1c == param_2) && (DAT_10f8_4d1d == param_1)) {
    uVar1 = 0x1d3;
  }
  else {
    iVar2 = FUN_1058_02d2(param_1,param_2);
    if (iVar2 == 0) {
      uVar1 = 0x1d1;
    }
    else {
      iVar2 = (param_2 * 0x40 + param_1) * 3;
      pcVar4 = (char *)(iVar2 + 0xce2);
      if (*pcVar4 == '\x11') {
        uVar5 = (uint)*(byte *)(iVar2 + 0xce4);
        if (uVar5 == 0) {
LAB_1040_0a6e:
          *(uint *)pcVar4 = CONCAT11((char)((uint)*(undefined2 *)pcVar4 >> 8),0x10);
          FUN_10a0_1326(1,param_1,param_2);
          local_6 = 0x32;
          goto LAB_1040_0a9a;
        }
        if (*(int *)*(int *)((undefined2 *)&DAT_10f8_4960)[uVar5] == 0) {
          if (*(int *)(*(int *)((undefined2 *)&DAT_10f8_4960)[uVar5] + 2) == 0) goto LAB_1040_0a6e;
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
  FUN_1048_0298(0,uVar1);
LAB_1040_0a9a:
  FUN_1048_0298(0,0x154);
  DAT_10f8_4eac = DAT_10f8_3d72;
  uVar1 = 0x2cf0;
  SETCURSOR(0x1048,DAT_10f8_3d72);
  DAT_10f8_032a = 0;
  if (local_6 != 0) {
    uVar3 = FUN_1058_10b8(local_6,0);
    uVar1 = 0x1058;
    FUN_1058_0bb0(0,uVar3);
  }
  if (DAT_10f8_4136 == 0) {
    SHOWCURSOR(uVar1,0);
  }
  return;
}



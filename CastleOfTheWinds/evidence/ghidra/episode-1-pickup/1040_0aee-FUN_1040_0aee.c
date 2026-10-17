// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:0aee; signature and types are provisional.
// Calls: [FUN_1058_02d2, USER::SETCURSOR, FUN_10a0_1326, FUN_1058_0bb0, USER::RELEASECAPTURE, FUN_1058_10b8, FUN_1048_0298]
// Callers: [FUN_1038_04a4]

void __stdcall16far FUN_1040_0aee(uint param_1,uint param_2)

{
  int iVar1;
  undefined1 uVar2;
  undefined2 uVar3;
  int iVar4;
  char *pcVar5;
  int local_6;
  
  RELEASECAPTURE();
  local_6 = 0;
  DAT_10f8_0098 = 0;
  iVar1 = (param_2 * 0x40 + param_1) * 3;
  pcVar5 = (char *)(iVar1 + 0xce2);
  if ((*pcVar5 == '\x11') || (*pcVar5 == '\x10')) {
    if ((DAT_10f8_4d1c == param_2) && (DAT_10f8_4d1d == param_1)) {
      uVar3 = 0x1d3;
    }
    else {
      iVar4 = FUN_1058_02d2(param_1,param_2);
      if (iVar4 == 0) {
        uVar3 = 0x1d1;
      }
      else {
        if ((*(byte *)(iVar1 + 0xce4) == 0) ||
           (*(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar1 + 0xce4)] == 0)) {
          if (*pcVar5 == '\x11') {
            uVar2 = 0x10;
          }
          else {
            uVar2 = 0x11;
          }
          *(uint *)pcVar5 = CONCAT11(*(undefined1 *)(iVar1 + 0xce3),uVar2);
          FUN_10a0_1326(1,param_1,param_2);
          local_6 = 0x32;
          goto LAB_1040_0bac;
        }
        uVar3 = 0x1d4;
      }
    }
  }
  else {
    uVar3 = 0x1d6;
  }
  FUN_1048_0298(0,uVar3);
LAB_1040_0bac:
  FUN_1048_0298(0,0x154);
  DAT_10f8_4eac = DAT_10f8_3d72;
  SETCURSOR(0x1048,DAT_10f8_3d72);
  DAT_10f8_032a = 0;
  if (local_6 != 0) {
    uVar3 = FUN_1058_10b8(local_6,0);
    FUN_1058_0bb0(0,uVar3);
  }
  return;
}



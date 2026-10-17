// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1038:081e; signature and types are provisional.
// Calls: [FUN_1058_02d2, FUN_1038_0ad6, FUN_1058_0066, FUN_1038_09fa, FUN_1040_1686, FUN_1048_09b2, FUN_1038_04a4, FUN_1038_0ab2, FUN_1040_113e, FUN_1048_0298, USER::SETCURSOR]
// Callers: [DUNGEONWNDPROC]

uint __stdcall16far FUN_1038_081e(undefined2 param_1,undefined2 param_2,byte param_3,int param_4)

{
  uint uVar1;
  int iVar2;
  undefined2 uVar3;
  uint in_BX;
  int unaff_BP;
  uint local_a;
  uint local_8;
  char local_5;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (DAT_10f8_032a != 0) {
    if (param_4 == 0x200) {
      uVar1 = SETCURSOR();
      return uVar1;
    }
    iVar2 = DAT_10f8_032a;
    if (param_4 != 0x202) {
      return 0x10f8;
    }
    goto LAB_1038_0855;
  }
  iVar2 = FUN_1058_0066(&local_a,&local_8);
  uVar1 = param_4 - 0x200;
  switch(uVar1) {
  case 0:
    uVar1 = SETCURSOR(0x1038,DAT_10f8_4eac);
    if (DAT_10f8_0098 != 1) {
      return uVar1;
    }
    if (iVar2 == 0) {
      return uVar1;
    }
    if ((DAT_10f8_4d1c == local_8) && (DAT_10f8_4d1d == local_a)) {
      return (uint)DAT_10f8_4d1d;
    }
    iVar2 = FUN_1038_09fa();
    if (iVar2 == 0) {
      return 0;
    }
    uVar3 = FUN_1040_113e(local_a,local_8);
    uVar1 = FUN_1038_04a4(uVar3);
    if ((param_3 & 2) == 0) {
      return uVar1;
    }
    goto LAB_1038_09e9;
  case 1:
    uVar1 = (uint)DAT_10f8_4d1c;
    if ((uVar1 == local_8) && (uVar1 = (uint)DAT_10f8_4d1d, uVar1 == local_a)) {
      uVar1 = FUN_1038_0ab2();
    }
    break;
  case 2:
    if (DAT_10f8_0098 == 1) {
      uVar1 = FUN_1038_0ad6();
      return uVar1;
    }
    if (iVar2 == 0) {
      return in_BX;
    }
    iVar2 = FUN_1058_02d2(local_a,local_8);
    if (iVar2 == 0) {
      return 0;
    }
    uVar1 = (uint)*(byte *)((local_8 * 0x40 + local_a) * 3 + 0xce4);
    if ((uVar1 == 0) || (*(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar1] == 0)) {
      if ((DAT_10f8_4d1c == local_8) && (DAT_10f8_4d1d == local_a)) {
        return (uint)DAT_10f8_4d1d;
      }
      iVar2 = 0x18;
    }
    else {
      iVar2 = FUN_1040_113e(local_a,local_8);
    }
    goto LAB_1038_0855;
  case 3:
    if (DAT_10f8_4d1c != local_8) {
      return (uint)DAT_10f8_4d1c;
    }
    uVar1 = (uint)DAT_10f8_4d1d;
    if (uVar1 != local_a) {
      return uVar1;
    }
    local_5 = *(char *)((local_8 * 0x40 + uVar1) * 3 + 0xce2);
    if (local_5 == '\x12') {
      iVar2 = 9;
    }
    else {
      if (local_5 != '\x13') {
        uVar1 = FUN_1048_0298(0,0x3a9);
        return uVar1;
      }
      iVar2 = 10;
    }
LAB_1038_0855:
    uVar1 = FUN_1038_04a4(iVar2);
    break;
  case 4:
    uVar1 = FUN_1048_09b2(local_a,local_8,param_1,param_2,DAT_10f8_4eae);
    break;
  case 5:
    if (DAT_10f8_0098 != 1) {
      return in_BX;
    }
    FUN_1038_0ad6();
LAB_1038_09e9:
    uVar1 = FUN_1040_1686();
  }
  return uVar1;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1020:081e; signature and types are provisional.
// Calls: [USER::SETCURSOR, FUN_1028_1162, FUN_1030_0934, FUN_1040_0066, FUN_1040_02d8, FUN_1028_16aa, FUN_1020_0ad6, FUN_1030_0298, FUN_1020_0ab2, FUN_1020_04a4, FUN_1020_09fa]
// Callers: [DUNGEONWNDPROC]

uint __stdcall16far FUN_1020_081e(undefined2 param_1,undefined2 param_2,byte param_3,int param_4)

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
  uStack_4 = 0x10d8;
  if (DAT_10d8_0238 != 0) {
    if (param_4 == 0x200) {
      uVar1 = SETCURSOR();
      return uVar1;
    }
    iVar2 = DAT_10d8_0238;
    if (param_4 != 0x202) {
      return 0x10d8;
    }
    goto LAB_1020_0855;
  }
  iVar2 = FUN_1040_0066(&local_a,&local_8);
  uVar1 = param_4 - 0x200;
  switch(uVar1) {
  case 0:
    uVar1 = SETCURSOR(0x1020,DAT_10d8_4fc4);
    if (DAT_10d8_0098 != 1) {
      return uVar1;
    }
    if (iVar2 == 0) {
      return uVar1;
    }
    if ((DAT_10d8_4e22 == local_8) && (DAT_10d8_4e23 == local_a)) {
      return (uint)DAT_10d8_4e23;
    }
    iVar2 = FUN_1020_09fa();
    if (iVar2 == 0) {
      return 0;
    }
    uVar3 = FUN_1028_1162(local_a,local_8);
    uVar1 = FUN_1020_04a4(uVar3);
    if ((param_3 & 2) == 0) {
      return uVar1;
    }
    goto LAB_1020_09e9;
  case 1:
    uVar1 = (uint)DAT_10d8_4e22;
    if ((uVar1 == local_8) && (uVar1 = (uint)DAT_10d8_4e23, uVar1 == local_a)) {
      uVar1 = FUN_1020_0ab2();
    }
    break;
  case 2:
    if (DAT_10d8_0098 == 1) {
      uVar1 = FUN_1020_0ad6();
      return uVar1;
    }
    if (iVar2 == 0) {
      return in_BX;
    }
    iVar2 = FUN_1040_02d8(local_a,local_8);
    if (iVar2 == 0) {
      return 0;
    }
    uVar1 = (uint)*(byte *)((local_8 * 0x40 + local_a) * 3 + 0xcf4);
    if ((uVar1 == 0) || (*(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar1] == 0)) {
      if ((DAT_10d8_4e22 == local_8) && (DAT_10d8_4e23 == local_a)) {
        return (uint)DAT_10d8_4e23;
      }
      iVar2 = 0x18;
    }
    else {
      iVar2 = FUN_1028_1162(local_a,local_8);
    }
    goto LAB_1020_0855;
  case 3:
    if (DAT_10d8_4e22 != local_8) {
      return (uint)DAT_10d8_4e22;
    }
    uVar1 = (uint)DAT_10d8_4e23;
    if (uVar1 != local_a) {
      return uVar1;
    }
    local_5 = *(char *)((local_8 * 0x40 + uVar1) * 3 + 0xcf2);
    if (local_5 == '\x12') {
      iVar2 = 9;
    }
    else {
      if (local_5 != '\x13') {
        uVar1 = FUN_1030_0298(0,0x3a9);
        return uVar1;
      }
      iVar2 = 10;
    }
LAB_1020_0855:
    uVar1 = FUN_1020_04a4(iVar2);
    break;
  case 4:
    uVar1 = FUN_1030_0934(local_a,local_8,param_1,param_2,DAT_10d8_4fc6);
    break;
  case 5:
    if (DAT_10d8_0098 != 1) {
      return in_BX;
    }
    FUN_1020_0ad6();
LAB_1020_09e9:
    uVar1 = FUN_1028_16aa();
  }
  return uVar1;
}



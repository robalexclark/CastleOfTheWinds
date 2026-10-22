// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:13e2; signature and types are provisional.
// Calls: [FUN_1070_1bbe, FUN_1088_1504]
// Callers: [FUN_1078_1142]

void __stdcall16far FUN_1078_13e2(int param_1)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  int iVar4;
  undefined2 uVar5;
  
  if ((DAT_10d8_0096 == 8) && (DAT_10d8_4e3c == '\0')) {
    if (*(char *)(param_1 + 1) == 'b') {
      piVar1 = (int *)*DAT_10d8_4fd2;
      piVar3 = piVar1 + 2;
      iVar2 = *piVar1;
      while( true ) {
        if (piVar1 + iVar2 + 2 <= piVar3) {
          return;
        }
        iVar4 = *(int *)*piVar3;
        if (((*(char *)(*(int *)*piVar3 + 1) == '\x0e') && ((*(byte *)(iVar4 + 0x1b) & 1) != 0)) &&
           (iVar4 = FUN_1088_1504(*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16),
                                  DAT_10d8_4e23,DAT_10d8_4e22), iVar4 != 0)) break;
        piVar3 = piVar3 + 1;
      }
    }
    else {
      if (*(char *)(param_1 + 1) != '\x0e') {
        return;
      }
      if ((*(byte *)(param_1 + 0x1b) & 1) == 0) {
        return;
      }
    }
    uVar5 = 8;
  }
  else if ((DAT_10d8_0096 == 10) && (DAT_10d8_4e3d == '\0')) {
    if (*(char *)(param_1 + 1) == 'd') {
      piVar1 = (int *)*DAT_10d8_4fd2;
      piVar3 = piVar1 + 2;
      iVar2 = *piVar1;
      while( true ) {
        if (piVar1 + iVar2 + 2 <= piVar3) {
          return;
        }
        iVar4 = *(int *)*piVar3;
        if (((*(char *)(*(int *)*piVar3 + 1) == '\x0f') && ((*(byte *)(iVar4 + 0x1b) & 1) != 0)) &&
           (iVar4 = FUN_1088_1504(*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16),
                                  DAT_10d8_4e23,DAT_10d8_4e22), iVar4 != 0)) break;
        piVar3 = piVar3 + 1;
      }
    }
    else {
      if (*(char *)(param_1 + 1) != '\x0f') {
        return;
      }
      if ((*(byte *)(param_1 + 0x1b) & 1) == 0) {
        return;
      }
    }
    uVar5 = 9;
  }
  else {
    if (DAT_10d8_0096 != 0xe) {
      return;
    }
    if (DAT_10d8_4e3f != '\0') {
      return;
    }
    if (*(char *)(param_1 + 1) == 'a') {
      piVar1 = (int *)*DAT_10d8_4fd2;
      piVar3 = piVar1 + 2;
      iVar2 = *piVar1;
      while( true ) {
        if (piVar1 + iVar2 + 2 <= piVar3) {
          return;
        }
        iVar4 = *(int *)*piVar3;
        if (((*(char *)(*(int *)*piVar3 + 1) == '\0') && ((*(byte *)(iVar4 + 0x1b) & 1) != 0)) &&
           (iVar4 = FUN_1088_1504(*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16),
                                  DAT_10d8_4e23,DAT_10d8_4e22), iVar4 != 0)) break;
        piVar3 = piVar3 + 1;
      }
    }
    else {
      if (*(char *)(param_1 + 1) != '\0') {
        return;
      }
      if ((*(byte *)(param_1 + 0x1b) & 1) == 0) {
        return;
      }
    }
    uVar5 = 0xb;
  }
  FUN_1070_1bbe(1,uVar5,DAT_10d8_4fc6);
  return;
}



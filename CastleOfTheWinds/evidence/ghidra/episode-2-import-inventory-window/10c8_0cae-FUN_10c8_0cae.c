// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0cae; signature and types are provisional.
// Calls: []
// Callers: [OBJLISTWNDPROC, FUN_10c8_0ed2, FUN_10c0_0f7a, INVENTORYWNDPROC]

int __stdcall16far FUN_10c8_0cae(int param_1)

{
  int iVar1;
  int *piVar2;
  
  iVar1 = 0;
  if (0 < DAT_10d8_4dc2) {
    piVar2 = (int *)&DAT_10d8_4c75;
    do {
      if (*piVar2 == param_1) {
        return iVar1;
      }
      piVar2 = (int *)((int)piVar2 + 0x11);
      iVar1 = iVar1 + 1;
    } while (iVar1 < DAT_10d8_4dc2);
  }
  return -1;
}



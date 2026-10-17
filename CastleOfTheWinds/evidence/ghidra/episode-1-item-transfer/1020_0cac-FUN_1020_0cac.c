// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0cac; signature and types are provisional.
// Calls: []
// Callers: [FUN_1020_0ed0, INVENTORYWNDPROC, OBJLISTWNDPROC, FUN_1018_0f7a]

int __stdcall16far FUN_1020_0cac(int param_1)

{
  int iVar1;
  int *piVar2;
  
  iVar1 = 0;
  if (0 < DAT_10f8_4cbc) {
    piVar2 = (int *)&DAT_10f8_4b6f;
    do {
      if (*piVar2 == param_1) {
        return iVar1;
      }
      piVar2 = (int *)((int)piVar2 + 0x11);
      iVar1 = iVar1 + 1;
    } while (iVar1 < DAT_10f8_4cbc);
  }
  return -1;
}



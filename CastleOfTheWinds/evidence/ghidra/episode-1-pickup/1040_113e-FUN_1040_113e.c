// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:113e; signature and types are provisional.
// Calls: []
// Callers: [FUN_1088_0ab6, FUN_1040_0d12, FUN_1088_059c, FUN_1088_0704, FUN_1088_02b4, FUN_1038_081e]

undefined2 __stdcall16far FUN_1040_113e(int param_1,int param_2)

{
  int iVar1;
  int iVar2;
  
  if ((int)(param_2 - (uint)DAT_10f8_4d1c) < 1) {
    if ((int)(param_2 - (uint)DAT_10f8_4d1c) < 0) {
      iVar1 = 0;
    }
    else {
      iVar1 = 1;
    }
  }
  else {
    iVar1 = 2;
  }
  if ((int)-((uint)DAT_10f8_4d1d - param_1) < 1) {
    if ((int)-((uint)DAT_10f8_4d1d - param_1) < 0) {
      iVar2 = 0;
    }
    else {
      iVar2 = 1;
    }
  }
  else {
    iVar2 = 2;
  }
  return *(undefined2 *)((iVar1 * 3 + iVar2) * 2 + 0x354);
}



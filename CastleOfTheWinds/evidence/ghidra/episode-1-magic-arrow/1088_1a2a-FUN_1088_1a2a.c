// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:1a2a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_0000, FUN_1040_0d12, FUN_1090_18fe, FUN_1020_0ed0, FUN_1038_0e2e, FUN_1088_2134, FUN_10a8_0808, FUN_1088_0b70, FUN_1058_1dba, FUN_1038_0af6]

undefined2 __stdcall16far FUN_1088_1a2a(int *param_1)

{
  undefined2 uVar1;
  
  if ((((*param_1 == 0) && ((*(byte *)((int)param_1 + 5) & 0xfc) == 0)) &&
      ((*(byte *)(param_1 + 2) & 0x7f) == 0)) &&
     ((param_1[3] == 0 && ((param_1[1] == 0 || (*(int *)(*(int *)param_1[1] + 0x24) == 0)))))) {
    uVar1 = 1;
  }
  else {
    uVar1 = 0;
  }
  return uVar1;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:1152; signature and types are provisional.
// Calls: []
// Callers: [FUN_1080_070a]

void __stdcall16far FUN_1080_1152(undefined2 param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  int iVar2;
  
  iVar1 = DAT_10f8_4d26 * 6;
  iVar2 = DAT_10f8_4d26 * 3;
  DAT_10f8_4d26 = DAT_10f8_4d26 + 1;
  ((undefined2 *)&DAT_10f8_4d70)[iVar2] = param_3;
  *(undefined2 *)((undefined1 *)&DAT_10f8_4d72 + iVar1) = param_1;
  *(undefined2 *)(iVar1 + 0x4d74) = param_2;
  return;
}



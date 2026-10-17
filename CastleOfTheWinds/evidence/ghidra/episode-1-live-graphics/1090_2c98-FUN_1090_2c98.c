// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2c98; signature and types are provisional.
// Calls: []
// Callers: [FUN_1058_1628, FUN_1038_1000]

undefined2 __stdcall16far FUN_1090_2c98(int param_1)

{
  int iVar1;
  
  iVar1 = (uint)*(byte *)(param_1 + 1) * 0x12;
  return CONCAT11((char)((uint)iVar1 >> 8),*(undefined1 *)(iVar1 + 0xc2));
}



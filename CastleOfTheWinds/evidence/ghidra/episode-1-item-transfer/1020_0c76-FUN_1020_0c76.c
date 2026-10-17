// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0c76; signature and types are provisional.
// Calls: [USER::INVALIDATERECT]
// Callers: [FUN_1020_087a, FUN_1020_0ed0, FUN_1028_143a, INVENTORYWNDPROC]

void __stdcall16far FUN_1020_0c76(int param_1)

{
  undefined2 unaff_CS;
  
  INVALIDATERECT(unaff_CS,1,param_1 * 10 + 0x1d4,0x10f8,DAT_10f8_4d88);
  return;
}



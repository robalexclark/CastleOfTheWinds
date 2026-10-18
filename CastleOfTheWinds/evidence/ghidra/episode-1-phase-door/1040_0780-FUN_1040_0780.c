// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:0780; signature and types are provisional.
// Calls: [FUN_1040_11ae, FUN_1040_0444, FUN_10a0_1776, USER::INVALIDATERECT]
// Callers: [FUN_1050_0494, FUN_10a8_1f96, FUN_10a8_11bc]

void __stdcall16far FUN_1040_0780(int param_1,int param_2)

{
  undefined2 unaff_CS;
  
  FUN_1040_0444(1,param_1,param_2);
  FUN_1040_11ae(10);
  if ((*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce3) & 8) != 0) {
    unaff_CS = 0x10a0;
    FUN_10a0_1776(param_1,param_2);
  }
  INVALIDATERECT(unaff_CS,1,0,0,DAT_10f8_4eae);
  return;
}



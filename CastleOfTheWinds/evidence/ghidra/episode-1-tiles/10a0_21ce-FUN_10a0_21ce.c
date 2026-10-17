// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:21ce; signature and types are provisional.
// Calls: []
// Callers: [FUN_1048_0a66, FUN_1040_07e0, FUN_1048_0674, FUN_1050_1574]

byte __stdcall16far FUN_10a0_21ce(int param_1)

{
  byte bVar1;
  
  bVar1 = *(byte *)(param_1 * 4 + 0x10e) & 0x3f;
  if (bVar1 == 0x30) {
    bVar1 = *(byte *)(param_1 + 0x4037);
  }
  return bVar1;
}



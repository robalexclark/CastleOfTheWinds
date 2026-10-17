// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:1158; signature and types are provisional.
// Calls: [FUN_1098_1190]
// Callers: [FUN_1080_070a]

void __stdcall16far FUN_1098_1158(undefined2 param_1,undefined2 param_2)

{
  int unaff_BP;
  uint local_8;
  uint local_6 [3];
  
  local_6[2] = unaff_BP + 1;
  local_6[1] = 0x10f8;
  local_6[0] = (uint)DAT_10f8_4d1c;
  local_8 = (uint)DAT_10f8_4d1d;
  FUN_1098_1190(&local_8,local_6,param_1,param_2);
  return;
}



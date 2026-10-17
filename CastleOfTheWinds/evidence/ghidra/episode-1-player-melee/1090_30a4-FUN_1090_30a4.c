// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:30a4; signature and types are provisional.
// Calls: []
// Callers: [FUN_1048_1120, FUN_1090_224c, FUN_1090_0cd6, FUN_1090_1e62, FUN_10a8_33d2, FUN_1090_0f48, FUN_1048_0a66, FUN_10a8_359c, FUN_1090_0874, FUN_10a8_2ffe, FUN_10a8_0808, FUN_1090_0d76, FUN_1040_149e, FUN_10a8_3266, FUN_1048_0f08, FUN_1048_0674, FUN_1098_0e20, FUN_1090_340a, FUN_10a8_313e, FUN_1090_1140, FUN_1090_3148, FUN_1080_070a]

uint __stdcall16far FUN_1090_30a4(int param_1,int param_2)

{
  uint uVar1;
  uint uVar2;
  
  uVar1 = *(uint *)(param_2 * 2 + 0x70a);
  uVar2 = uVar1 & 0x3fff;
  if ((param_1 != 0) && ((uVar1 & 0x4000) != 0)) {
    uVar2 = uVar2 + 1;
  }
  return uVar2;
}



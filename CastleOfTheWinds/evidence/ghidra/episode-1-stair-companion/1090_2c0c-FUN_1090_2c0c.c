// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2c0c; signature and types are provisional.
// Calls: []
// Callers: [FUN_10a8_313e, FUN_1090_2d46, FUN_10a8_2ffe, FUN_10a8_3266, FUN_1090_18fe, FUN_1090_1b1a, FUN_1090_1d44, FUN_10a8_359c, FUN_10a8_33d2, FUN_1058_1dba, FUN_1090_1c7a]

bool __stdcall16far FUN_1090_2c0c(uint param_1,uint param_2,int param_3)

{
  int iVar1;
  
  iVar1 = (uint)*(byte *)(param_3 + 1) * 0x12;
  return (*(uint *)(iVar1 + 0xc9) & param_2) != 0 || (*(uint *)(iVar1 + 199) & param_1) != 0;
}



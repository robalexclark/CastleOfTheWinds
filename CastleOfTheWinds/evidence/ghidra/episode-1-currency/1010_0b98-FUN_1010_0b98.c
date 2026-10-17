// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:0b98; signature and types are provisional.
// Calls: [FUN_1010_0bb8]
// Callers: [FUN_1058_19e0]

void __stdcall16far FUN_1010_0b98(undefined2 *param_1,undefined2 param_2,undefined2 param_3)

{
  undefined4 uVar1;
  
  uVar1 = FUN_1010_0bb8(*param_1,param_1[1],param_2,param_3);
  param_1[1] = (int)((ulong)uVar1 >> 0x10);
  *param_1 = (int)uVar1;
  return;
}



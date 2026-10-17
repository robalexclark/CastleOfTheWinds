// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:0b5c; signature and types are provisional.
// Calls: [FUN_1010_21a4]
// Callers: [FUN_1090_224c]

void __stdcall16far FUN_1010_0b5c(undefined2 *param_1)

{
  undefined2 uVar1;
  undefined2 uVar2;
  
  uVar2 = param_1[1];
  uVar1 = FUN_1010_21a4();
  *param_1 = uVar1;
  param_1[1] = uVar2;
  return;
}



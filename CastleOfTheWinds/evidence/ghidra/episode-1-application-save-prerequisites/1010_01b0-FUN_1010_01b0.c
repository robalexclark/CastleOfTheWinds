// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:01b0; signature and types are provisional.
// Calls: [FUN_1010_1394, FUN_1010_1b0a]
// Callers: [FUN_1010_01e0]

undefined2 __cdecl16far FUN_1010_01b0(undefined2 param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  undefined2 uVar2;
  
  iVar1 = FUN_1010_1b0a();
  if (iVar1 == 0) {
    uVar2 = 0;
  }
  else {
    uVar2 = FUN_1010_1394(param_1,param_2,param_3,iVar1);
  }
  return uVar2;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:19e0; signature and types are provisional.
// Calls: [FUN_1010_0b98, FUN_1058_18f6, FUN_1010_0c18]
// Callers: [FUN_1020_0ed0]

void __stdcall16far FUN_1058_19e0(undefined2 param_1,undefined2 param_2)

{
  long lVar1;
  undefined4 uVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  
  lVar1 = FUN_1010_0c18(param_1,param_2,10,0);
  if (lVar1 != 0) {
    FUN_1058_18f6(0,lVar1);
  }
  uVar4 = 0;
  uVar3 = 10;
  uVar2 = FUN_1010_0b98(&param_1,10,0);
  lVar1 = FUN_1010_0c18(uVar2,uVar3,uVar4);
  if (lVar1 != 0) {
    FUN_1058_18f6(1,lVar1);
  }
  lVar1 = FUN_1010_0b98(&param_1,10,0);
  if (lVar1 != 0) {
    FUN_1058_18f6(2,param_1,param_2);
  }
  return;
}



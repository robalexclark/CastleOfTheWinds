// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:10fc; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1010_0bb8]
// Callers: [FUN_1040_0000]

undefined2 __stdcall16far FUN_1058_10fc(undefined2 param_1,undefined2 param_2)

{
  undefined4 uVar1;
  long lVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  
  uVar4 = 0;
  uVar3 = 100;
  uVar1 = FUN_1010_0b0a(DAT_10f8_4d18,0,param_1,param_2);
  lVar2 = FUN_1010_0bb8(uVar1,uVar3,uVar4);
  uVar3 = (undefined2)lVar2;
  if (lVar2 == 0) {
    uVar3 = 1;
  }
  return uVar3;
}



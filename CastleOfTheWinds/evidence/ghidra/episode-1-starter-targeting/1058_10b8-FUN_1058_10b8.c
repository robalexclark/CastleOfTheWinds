// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:10b8; signature and types are provisional.
// Calls: [FUN_1010_0bb8, FUN_1010_0b0a]
// Callers: [FUN_1040_088e, FUN_1040_09d4, FUN_1040_0aee, FUN_1040_1686, FUN_1040_0d12, FUN_1040_0000, FUN_1068_1522, FUN_1020_0ed0, FUN_10a8_0332, FUN_10a8_00e4]

undefined2 __stdcall16far FUN_1058_10b8(undefined2 param_1,undefined2 param_2)

{
  undefined2 uVar1;
  undefined4 uVar2;
  long lVar3;
  undefined2 uVar4;
  
  uVar4 = 0;
  uVar1 = DAT_10f8_4d14;
  uVar2 = FUN_1010_0b0a(DAT_10f8_4d16,0,param_1,param_2);
  lVar3 = FUN_1010_0bb8(uVar2,uVar1,uVar4);
  uVar1 = (undefined2)lVar3;
  if (lVar3 == 0) {
    uVar1 = 1;
  }
  return uVar1;
}



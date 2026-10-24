// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:10b6; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1010_0bb8]
// Callers: [FUN_1028_16aa, FUN_10c8_0ed2, FUN_1028_0000, FUN_1090_0332, FUN_1028_0d36, FUN_1028_08b2, FUN_1028_09f8, FUN_1050_1538, FUN_1090_00e4, FUN_1028_0b12]

undefined2 __stdcall16far FUN_1040_10b6(undefined2 param_1,undefined2 param_2)

{
  undefined2 uVar1;
  undefined4 uVar2;
  long lVar3;
  undefined2 uVar4;
  
  uVar4 = 0;
  uVar1 = DAT_10d8_4e1a;
  uVar2 = FUN_1010_0b0a(DAT_10d8_4e1c,0,param_1,param_2);
  lVar3 = FUN_1010_0bb8(uVar2,uVar1,uVar4);
  uVar1 = (undefined2)lVar3;
  if (lVar3 == 0) {
    uVar1 = 1;
  }
  return uVar1;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1626; signature and types are provisional.
// Calls: [FUN_1040_1176, FUN_1088_1504, FUN_1040_1266, FUN_1078_5162]
// Callers: [FUN_1030_063c, FUN_1088_08fa, FUN_1088_144e, FUN_1088_113c, FUN_1078_4204, FUN_1078_15b0, FUN_1030_09e8, FUN_1078_4022]

undefined2 __stdcall16far FUN_1040_1626(int param_1,int param_2,int param_3,undefined2 param_4)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  uint uVar4;
  
  if ((param_1 == 0) && (iVar1 = FUN_1040_1266(param_2,param_3), iVar1 == 0)) {
LAB_1040_1649:
    uVar2 = 0;
  }
  else {
    if (DAT_10d8_4a48 != 0) {
      return 1;
    }
    if ((*(byte *)((param_3 * 0x40 + param_2) * 3 + 0xcf3) & 4) == 0) {
      uVar3 = FUN_1040_1176(param_2,param_3,DAT_10d8_4e23,DAT_10d8_4e22);
      uVar4 = FUN_1078_5162(param_4);
      if ((uVar4 & 0xff) < uVar3) goto LAB_1040_1649;
    }
    uVar2 = FUN_1088_1504(param_2,param_3,DAT_10d8_4e23,DAT_10d8_4e22);
  }
  return uVar2;
}



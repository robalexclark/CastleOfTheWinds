// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1628; signature and types are provisional.
// Calls: [FUN_10a0_14ce, FUN_1090_2c98, FUN_1058_1268, FUN_1058_1178]
// Callers: [FUN_10a0_1418, FUN_1048_0674, FUN_1048_0a66, FUN_1090_2044, FUN_10a0_1106, FUN_1090_1e62, FUN_10a0_08c4]

undefined2 __stdcall16far FUN_1058_1628(int param_1,int param_2,int param_3,undefined2 param_4)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  uint uVar4;
  
  if ((param_1 == 0) && (iVar1 = FUN_1058_1268(param_2,param_3), iVar1 == 0)) {
LAB_1058_164b:
    uVar2 = 0;
  }
  else {
    if (DAT_10f8_4942 != 0) {
      return 1;
    }
    if ((*(byte *)((param_3 * 0x40 + param_2) * 3 + 0xce3) & 4) == 0) {
      uVar3 = FUN_1058_1178(param_2,param_3,DAT_10f8_4d1d,DAT_10f8_4d1c);
      uVar4 = FUN_1090_2c98(param_4);
      if ((uVar4 & 0xff) < uVar3) goto LAB_1058_164b;
    }
    uVar2 = FUN_10a0_14ce(param_2,param_3,DAT_10f8_4d1d,DAT_10f8_4d1c);
  }
  return uVar2;
}



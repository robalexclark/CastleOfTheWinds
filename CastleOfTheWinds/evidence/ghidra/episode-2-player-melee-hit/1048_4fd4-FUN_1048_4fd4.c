// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1048:4fd4; signature and types are provisional.
// Calls: [FUN_1048_0000, FUN_1048_5018]
// Callers: [FUN_1090_0000, FUN_10d0_0a10, FUN_1090_3242, FUN_1030_030c, FUN_1090_1e5c, FUN_1028_14c2, FUN_1068_14a6, FUN_1078_1d60, FUN_1090_2e56, FUN_1030_0e48, FUN_1078_1b8e, FUN_10d0_049e, FUN_1060_0808, FUN_1030_1060, FUN_1090_3390, FUN_1078_561c, FUN_10c8_1b84, FUN_1070_0c64, FUN_1078_1142, FUN_1078_200e, FUN_1090_355a, FUN_10c8_1aca, FUN_1078_1aa0, FUN_1078_15b0, FUN_1078_2a66, HIGHSCOREWNDPROC, FUN_10d0_0eda, FUN_1078_2d50, FUN_1078_278c, FUN_1068_1372, ATTRIBUTESDLGPROC, FUN_1030_063c, FUN_1090_364a, FUN_1018_02de, FUN_1068_070a, FUN_1090_2ffe, FUN_1078_484a, FUN_1078_2518, FUN_1090_311a, FUN_1090_0580, FUN_1078_58de, FUN_1020_1212, FUN_1068_1094, FUN_1078_499e, FUN_1040_155a, FUN_1078_3074, FUN_1030_09e8, FUN_1040_1396, FUN_1078_4022, FUN_10c8_0ed2, FUN_1078_2206, SPELLMENUDLGPROC, FUN_1090_0808]

undefined2 __stdcall16far
FUN_1048_4fd4(undefined2 param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             undefined2 param_5,undefined2 param_6,undefined2 param_7)

{
  int unaff_BP;
  undefined1 local_104 [256];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  FUN_1048_0000(local_104,param_6);
  FUN_1048_5018(param_1,param_2,param_3,param_4,param_5,local_104,param_7);
  return param_7;
}



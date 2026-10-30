// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1060:4d72; signature and types are provisional.
// Calls: [FUN_1060_4db6, FUN_1060_0000]
// Callers: [FUN_1028_04c4, FUN_1090_0874, FUN_1090_1140, FUN_1080_070a, FUN_10a8_2e56, FUN_1030_02c8, FUN_1090_0f48, FUN_1058_1398, FUN_1080_15a0, FUN_1048_1120, FUN_1090_27de, FUN_10a8_33d2, FUN_1028_0a36, FUN_1048_030c, FUN_1090_340a, FUN_10a8_0808, FUN_1040_149e, FUN_1088_0b70, FUN_1028_0f00, FUN_1090_1e62, FUN_1078_0808, FUN_1090_0d76, FUN_10a8_2ffe, FUN_1048_0f08, SPELLMENUDLGPROC, FUN_10a8_0000, FUN_10a8_368c, FUN_1048_0674, FUN_1058_155c, FUN_1048_0a66, FUN_10a8_359c, FUN_1080_118e, FUN_1090_3148, HIGHSCOREWNDPROC, FUN_10a8_1e5c, FUN_1080_146c, FUN_1020_1acc, FUN_10a8_313e, FUN_1038_1212, FUN_1090_268a, FUN_10a8_0580, FUN_1020_1b86, FUN_10a8_3266, ATTRIBUTESDLGPROC, FUN_1090_0cd6, FUN_1020_0ed0]

undefined2 __stdcall16far
FUN_1060_4d72(undefined2 param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             undefined2 param_5,undefined2 param_6,undefined2 param_7)

{
  int unaff_BP;
  undefined1 local_104 [256];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  FUN_1060_0000(local_104,param_6);
  FUN_1060_4db6(param_1,param_2,param_3,param_4,param_5,local_104,param_7);
  return param_7;
}



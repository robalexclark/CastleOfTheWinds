// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:135c; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, USER::SETRECT]
// Callers: [FUN_1078_4022, FUN_1090_228a, FUN_1070_0c64, FUN_1050_0ab2, FUN_1080_1d06, FUN_1020_0af6, FUN_1088_113c, FUN_1028_09f8, FUN_1078_4204, FUN_1028_16aa, FUN_1088_144e, FUN_1028_0000, FUN_1078_15b0, FUN_1078_3abe, FUN_1028_0b12, FUN_1038_07d4, FUN_1090_3242, FUN_1028_1608, FUN_1028_08b2, FUN_1090_2662, FUN_1090_2470, FUN_1028_0d36, FUN_1038_2012, FUN_1020_0e2e, FUN_1090_0808]

void __stdcall16far FUN_1088_135c(undefined2 param_1,int param_2,int param_3)

{
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  SETRECT(unaff_CS,((param_3 - DAT_10d8_4cee) + 1) * 0x20,((param_2 - DAT_10d8_3d92) + 1) * 0x20,
          (param_3 - DAT_10d8_4cee) * 0x20,(param_2 - DAT_10d8_3d92) * 0x20,local_c);
  INVALIDATERECT(0x32f0,param_1,local_c,unaff_SS,DAT_10d8_4fc6);
  return;
}



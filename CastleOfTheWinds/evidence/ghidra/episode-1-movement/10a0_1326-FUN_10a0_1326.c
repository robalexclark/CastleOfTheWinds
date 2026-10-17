// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1326; signature and types are provisional.
// Calls: [USER::SETRECT, USER::INVALIDATERECT]
// Callers: [FUN_10a8_3266, FUN_1040_0d12, FUN_1090_1e62, FUN_1040_1686, FUN_10a8_2470, FUN_1088_0b70, FUN_1040_0000, FUN_1040_09d4, FUN_10a8_0808, FUN_1050_0494, FUN_10a0_1106, FUN_1090_18fe, FUN_1040_088e, FUN_10a8_228a, FUN_1040_15e4, FUN_1038_0af6, FUN_1098_12a6, FUN_1038_0e2e, FUN_10a0_1418, FUN_1090_2044, FUN_1040_0aee]

void __stdcall16far FUN_10a0_1326(undefined2 param_1,int param_2,int param_3)

{
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  SETRECT(unaff_CS,((param_3 - DAT_10f8_4be8) + 1) * 0x20,((param_2 - DAT_10f8_3d84) + 1) * 0x20,
          (param_3 - DAT_10f8_4be8) * 0x20,(param_2 - DAT_10f8_3d84) * 0x20,local_c);
  INVALIDATERECT(0x2cf0,param_1,local_c,unaff_SS,DAT_10f8_4eae);
  return;
}



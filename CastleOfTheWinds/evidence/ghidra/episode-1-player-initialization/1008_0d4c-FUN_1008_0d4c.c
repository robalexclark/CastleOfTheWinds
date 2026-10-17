// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:0d4c; signature and types are provisional.
// Calls: [USER::CREATEWINDOW, USER::MESSAGEBOX]
// Callers: [FUN_10b0_0ba6, FUN_1038_04a4, FUN_1008_3168]

bool __stdcall16far FUN_1008_0d4c(undefined2 param_1)

{
  undefined2 unaff_CS;
  bool bVar1;
  undefined2 in_stack_0000fffa;
  
  CREATEWINDOW(unaff_CS,param_1,0,DAT_10f8_3d28,4,DAT_10f8_4cc0,DAT_10f8_412a,DAT_10f8_4128,0,0,0,
               0x4680,0xe2,0x10f8,0xe2,0x10f8,in_stack_0000fffa);
  bVar1 = DAT_10f8_4d88 != 0;
  if (!bVar1) {
    MESSAGEBOX(0x2cf0,0x10,0xb8,0x10f8,0x13c,0x10f8);
  }
  return bVar1;
}



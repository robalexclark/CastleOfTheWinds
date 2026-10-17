// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:081a; signature and types are provisional.
// Calls: [USER::SETRECT, USER::FILLRECT]
// Callers: [FUN_10a0_03aa, FUN_10a0_0720]

void __stdcall16far
FUN_10a0_081a(undefined2 param_1,int param_2,int param_3,undefined2 param_4,undefined2 param_5)

{
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  SETRECT(unaff_CS,param_4,(DAT_10f8_3d84 - param_2) * -0x20,param_5,
          (param_3 - DAT_10f8_3d84) * 0x20,local_c);
  FILLRECT(0x2cf0,param_1,local_c,unaff_SS);
  return;
}



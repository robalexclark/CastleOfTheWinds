// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2d28; signature and types are provisional.
// Calls: [KERNEL::GETTEMPFILENAME, FUN_1010_09dc]
// Callers: [FUN_10b0_01fe, FUN_1050_0494, FUN_10b0_2cf2]

void __stdcall16far FUN_10b0_2d28(undefined2 param_1)

{
  undefined2 uVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_104 [256];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  uVar1 = 0x1000;
  GETTEMPFILENAME(unaff_CS,local_104,unaff_SS,param_1,0x85f,0x10f8);
  FUN_1010_09dc(0x2cf0,local_104,uVar1);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:2e28; signature and types are provisional.
// Calls: [KERNEL::GETTEMPFILENAME, FUN_1010_09dc]
// Callers: [FUN_1098_2df2, FUN_1098_01fe, FUN_1038_07d4]

void __stdcall16far FUN_1098_2e28(undefined2 param_1)

{
  undefined2 uVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_104 [256];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar1 = 0x1000;
  GETTEMPFILENAME(unaff_CS,local_104,unaff_SS,param_1,0x77d,0x10d8);
  FUN_1010_09dc(0x32f0,local_104,uVar1);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:0850; signature and types are provisional.
// Calls: [USER::FILLRECT, USER::SETRECT]
// Callers: [FUN_1088_0756, FUN_1088_03e0]

void __stdcall16far
FUN_1088_0850(undefined2 param_1,int param_2,int param_3,undefined2 param_4,undefined2 param_5)

{
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  SETRECT(unaff_CS,param_4,(DAT_10d8_3d92 - param_2) * -0x20,param_5,
          (param_3 - DAT_10d8_3d92) * 0x20,local_c);
  FILLRECT(0x32f0,param_1,local_c,unaff_SS);
  return;
}



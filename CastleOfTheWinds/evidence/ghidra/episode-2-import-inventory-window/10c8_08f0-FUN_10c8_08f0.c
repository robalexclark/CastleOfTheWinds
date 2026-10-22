// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:08f0; signature and types are provisional.
// Calls: [USER::SETRECT, USER::INVALIDATERECT]
// Callers: [OBJLISTWNDPROC, FUN_10c8_1c48, INVENTORYWNDPROC]

void __stdcall16far FUN_10c8_08f0(int param_1,int param_2,int param_3,undefined2 param_4)

{
  int iVar1;
  int iVar2;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar1 = (param_3 % param_2) * 0x50;
  iVar2 = ((param_3 - param_2 * param_1) / param_2) * 0x50;
  SETRECT(unaff_CS,iVar2 + 0x50,iVar1 + 0x50,iVar2,iVar1,local_c);
  INVALIDATERECT(0x32f0,1,local_c,unaff_SS,param_4);
  return;
}



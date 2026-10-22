// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:0ef2; signature and types are provisional.
// Calls: [GDI::STRETCHBLT, GDI::SELECTOBJECT, FUN_1040_1f06, GDI::GETOBJECT, FUN_1040_1e90]
// Callers: [FUN_1088_08fa, HIGHSCOREWNDPROC]

undefined2 __stdcall16far
FUN_1088_0ef2(int param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4)

{
  int iVar1;
  undefined2 uVar2;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_14 [2];
  int local_12;
  undefined2 local_10;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  uVar2 = 0x10d8;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_1 != 0) {
    iVar1 = FUN_1040_1e90(param_4);
    uVar2 = 0;
    if (iVar1 != 0) {
      local_6 = SELECTOBJECT(0x1040,param_1);
      if (local_6 != 0) {
        GETOBJECT(0x32f0,local_14,unaff_SS,0xe);
        STRETCHBLT(0x32f0,0x20,0xcc,local_10,-local_12,0,local_12 + -1,iVar1,local_10,local_12,
                   param_2,param_3);
        SELECTOBJECT(0x32f0,local_6);
      }
      uVar2 = FUN_1040_1f06(iVar1);
    }
  }
  return uVar2;
}



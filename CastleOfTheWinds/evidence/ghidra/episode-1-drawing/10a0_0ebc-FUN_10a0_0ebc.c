// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:0ebc; signature and types are provisional.
// Calls: [GDI::SELECTOBJECT, FUN_1058_1f08, GDI::GETOBJECT, FUN_1058_1e92, GDI::STRETCHBLT]
// Callers: [HIGHSCOREWNDPROC, FUN_10a0_08c4]

undefined2 __stdcall16far
FUN_10a0_0ebc(int param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4)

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
  
  uVar2 = 0x10f8;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (param_1 != 0) {
    iVar1 = FUN_1058_1e92(param_4);
    uVar2 = 0;
    if (iVar1 != 0) {
      local_6 = SELECTOBJECT(0x1058,param_1);
      if (local_6 != 0) {
        GETOBJECT(0x2cf0,local_14,unaff_SS,0xe);
        STRETCHBLT(0x2cf0,0x20,0xcc,local_10,-local_12,0,local_12 + -1,iVar1,local_10,local_12,
                   param_2,param_3);
        SELECTOBJECT(0x2cf0,local_6);
      }
      uVar2 = FUN_1058_1f08(iVar1);
    }
  }
  return uVar2;
}



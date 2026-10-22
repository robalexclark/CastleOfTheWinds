// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2c26; signature and types are provisional.
// Calls: [KERNEL::OPENFILE, FUN_1010_042e, FUN_1010_00bc, FUN_1010_02ea, KERNEL::GETTEMPFILENAME, FUN_1010_01fa]
// Callers: [FUN_10b0_0ba6]

undefined2 __stdcall16far FUN_10b0_2c26(uint param_1,undefined2 param_2)

{
  int iVar1;
  int unaff_BP;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_290 [256];
  undefined1 local_190 [256];
  undefined1 local_90 [136];
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_8 = GETTEMPFILENAME(unaff_CS,local_190,unaff_SS,0,0x858,0x10f8);
  iVar1 = OPENFILE(0x2cf0,0x1002,local_90,unaff_SS,local_190);
  if (iVar1 == -1) {
LAB_10b0_2c6b:
    local_8 = 0;
  }
  else {
    local_6 = FUN_1010_042e(iVar1,0x85b);
    for (; param_1 != 0; param_1 = param_1 - iVar2) {
      iVar2 = (param_1 - 0x100 & -(uint)(param_1 < 0x100)) + 0x100;
      iVar1 = FUN_1010_01fa(local_290,1,iVar2,param_2);
      if (iVar1 != iVar2) {
        FUN_1010_00bc(local_6);
        goto LAB_10b0_2c6b;
      }
      FUN_1010_02ea(local_290,1,iVar2,local_6);
    }
    FUN_1010_00bc(local_6);
  }
  return local_8;
}



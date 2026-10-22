// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:2d26; signature and types are provisional.
// Calls: [KERNEL::GETTEMPFILENAME, FUN_1010_042e, KERNEL::OPENFILE, FUN_1010_01fa, FUN_1010_02ea, FUN_1010_00bc]
// Callers: [FUN_1098_0ba6]

undefined2 __stdcall16far FUN_1098_2d26(uint param_1,undefined2 param_2)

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
  uStack_4 = 0x10d8;
  local_8 = GETTEMPFILENAME(unaff_CS,local_190,unaff_SS,0,0x776,0x10d8);
  iVar1 = OPENFILE(0x32f0,0x1002,local_90,unaff_SS,local_190);
  if (iVar1 == -1) {
LAB_1098_2d6b:
    local_8 = 0;
  }
  else {
    local_6 = FUN_1010_042e(iVar1,0x779);
    for (; param_1 != 0; param_1 = param_1 - iVar2) {
      iVar2 = (param_1 - 0x100 & -(uint)(param_1 < 0x100)) + 0x100;
      iVar1 = FUN_1010_01fa(local_290,1,iVar2,param_2);
      if (iVar1 != iVar2) {
        FUN_1010_00bc(local_6);
        goto LAB_1098_2d6b;
      }
      FUN_1010_02ea(local_290,1,iVar2,local_6);
    }
    FUN_1010_00bc(local_6);
  }
  return local_8;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:1d1e; signature and types are provisional.
// Calls: [FUN_1010_01fa, FUN_1010_0c82]
// Callers: [FUN_1098_0ba6]

undefined2 __stdcall16far
FUN_1098_1d1e(undefined2 param_1,uint param_2,int param_3,undefined2 param_4)

{
  int iVar1;
  int unaff_BP;
  int iVar2;
  undefined1 local_104 [256];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  while( true ) {
    if (param_2 == 0) {
      return 1;
    }
    iVar2 = (param_2 - 0x100 & -(uint)(param_2 < 0x100)) + 0x100;
    iVar1 = FUN_1010_01fa(local_104,1,iVar2,param_1);
    if (iVar1 != iVar2) break;
    FUN_1010_0c82(param_3,param_4,local_104);
    param_3 = param_3 + iVar2;
    param_2 = param_2 - iVar2;
  }
  return 0;
}



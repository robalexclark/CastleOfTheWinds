// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:18b2; signature and types are provisional.
// Calls: [FUN_1010_02ea, FUN_1010_0c82]
// Callers: [FUN_10b0_01fe]

int __stdcall16far FUN_10b0_18b2(undefined2 param_1,uint param_2)

{
  int iVar1;
  int unaff_BP;
  int iVar2;
  undefined1 local_104 [256];
  undefined2 uStack_4;
  int iStack_2;
  
  iVar1 = 0x10f8;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  while( true ) {
    if (param_2 == 0) {
      return iVar1;
    }
    iVar2 = (param_2 - 0x100 & -(uint)(param_2 < 0x100)) + 0x100;
    FUN_1010_0c82(local_104);
    iVar1 = FUN_1010_02ea(local_104,1,iVar2,param_1);
    if (iVar1 != iVar2) break;
    param_2 = param_2 - iVar2;
  }
  return 0;
}



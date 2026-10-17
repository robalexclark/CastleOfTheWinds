// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0c6a; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1090_0874]
// Callers: [FUN_1090_07a4]

void __stdcall16far
FUN_1090_0c6a(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,
             undefined2 param_5)

{
  int iVar1;
  undefined2 uVar2;
  
  uVar2 = param_5;
  iVar1 = LOCALLOCK();
  if ((param_4 == 1) && (*(int *)(iVar1 + 2) < *(int *)(iVar1 + 4))) {
    if (*(int *)(iVar1 + 0x1e) == 0) {
      *(int *)(iVar1 + 0x1e) = DAT_10f8_3cfa + 0x14;
    }
    else if (*(uint *)(iVar1 + 0x1e) < DAT_10f8_3cfa) {
      *(int *)(iVar1 + 2) = *(int *)(iVar1 + 2) + 1;
      *(int *)(iVar1 + 0x1e) = *(int *)(iVar1 + 0x1e) + 0x14;
    }
  }
  LOCALUNLOCK(0x2cf0,param_5,uVar2);
  FUN_1090_0874(param_1,param_2,param_3,param_4,param_5);
  return;
}



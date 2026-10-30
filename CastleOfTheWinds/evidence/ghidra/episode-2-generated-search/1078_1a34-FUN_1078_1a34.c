// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:1a34; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1078_1142, KERNEL::LOCALLOCK]
// Callers: [FUN_1078_0ed4]

void __stdcall16far
FUN_1078_1a34(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,
             undefined2 param_5)

{
  int iVar1;
  undefined2 uVar2;
  
  uVar2 = param_5;
  iVar1 = LOCALLOCK();
  if ((param_4 == 1) && (*(int *)(iVar1 + 2) < *(int *)(iVar1 + 4))) {
    if (*(int *)(iVar1 + 0x1e) == 0) {
      *(int *)(iVar1 + 0x1e) = DAT_10d8_3d0a + 0x14;
    }
    else if (*(uint *)(iVar1 + 0x1e) < DAT_10d8_3d0a) {
      *(int *)(iVar1 + 2) = *(int *)(iVar1 + 2) + 1;
      *(int *)(iVar1 + 0x1e) = *(int *)(iVar1 + 0x1e) + 0x14;
    }
  }
  LOCALUNLOCK(0x32f0,param_5,uVar2);
  FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
  return;
}



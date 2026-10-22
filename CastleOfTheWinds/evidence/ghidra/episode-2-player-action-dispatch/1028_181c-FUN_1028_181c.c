// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:181c; signature and types are provisional.
// Calls: [FUN_1050_0162, FUN_10d0_07aa, FUN_1050_0066]
// Callers: [FUN_1028_127e]

void __stdcall16far FUN_1028_181c(int param_1,int param_2,undefined2 param_3)

{
  int iVar1;
  uint uVar2;
  
  uVar2 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf4);
  if ((uVar2 == 0) ||
     (iVar1 = *(int *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[uVar2] + 2), iVar1 == 0)) {
    iVar1 = FUN_10d0_07aa(param_1,param_2);
  }
  if ((iVar1 != 0) && (iVar1 = FUN_1050_0162(0,0xffff,iVar1,param_3), iVar1 != 0)) {
    return;
  }
  FUN_1050_0066(param_3);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:00f0; signature and types are provisional.
// Calls: [FUN_1040_1faa, FUN_1050_0066, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1038_24ce, FUN_1090_3242, FUN_1070_01c6, FUN_1008_337a, FUN_1050_1b10, FUN_1050_0066, FUN_10b8_0000, FUN_1038_1da4]

void __stdcall16far FUN_1050_00f0(undefined2 param_1)

{
  int iVar1;
  int *piVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  
  uVar5 = 0x32f0;
  uVar6 = param_1;
  iVar1 = LOCALLOCK();
  piVar2 = (int *)(*(int *)(iVar1 + 0x24) * 5 + iVar1 + 0x2b);
  iVar3 = *(int *)(iVar1 + 0x24);
  while( true ) {
    piVar2 = (int *)((int)piVar2 + -5);
    iVar4 = iVar3 + -1;
    if (iVar3 == 0) break;
    iVar3 = iVar4;
    if (*piVar2 != 0) {
      FUN_1050_0066(*piVar2);
    }
  }
  if (*(int *)(iVar1 + 6) != 0) {
    uVar5 = 0x1040;
    FUN_1040_1faa(*(undefined2 *)(iVar1 + 6));
  }
  LOCALUNLOCK(uVar5,param_1,uVar6);
  FUN_1040_1faa(param_1);
  return;
}



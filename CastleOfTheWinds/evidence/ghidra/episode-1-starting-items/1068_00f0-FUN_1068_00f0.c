// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:00f0; signature and types are provisional.
// Calls: [FUN_1068_0066, KERNEL::LOCALLOCK, FUN_1058_1fac, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1068_0066, FUN_10a8_3266, FUN_10d8_0000, FUN_1050_224c, FUN_1068_1afa, FUN_1050_1b90, FUN_10f0_0000, FUN_1008_336c, FUN_1088_0196]

void __stdcall16far FUN_1068_00f0(undefined2 param_1)

{
  int iVar1;
  int *piVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  
  uVar5 = 0x2cf0;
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
      FUN_1068_0066(*piVar2);
    }
  }
  if (*(int *)(iVar1 + 6) != 0) {
    uVar5 = 0x1058;
    FUN_1058_1fac(*(undefined2 *)(iVar1 + 6));
  }
  LOCALUNLOCK(uVar5,param_1,uVar6);
  FUN_1058_1fac(param_1);
  return;
}



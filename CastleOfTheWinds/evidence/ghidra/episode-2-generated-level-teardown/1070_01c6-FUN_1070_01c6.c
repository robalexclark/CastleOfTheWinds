// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:01c6; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1078_0000, KERNEL::LOCALUNLOCK, FUN_1040_1faa, FUN_1050_00f0]
// Callers: [FUN_1020_0e2e, FUN_1090_0808, FUN_1028_0000, FUN_1078_3abe, FUN_1040_1db8, FUN_1070_21e2, FUN_10c8_0ed2, FUN_1020_0af6, FUN_1038_1d36, FUN_1070_0c64, FUN_1028_0d36, FUN_1098_2876]

void __stdcall16far FUN_1070_01c6(int param_1)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  int *piVar4;
  int iVar5;
  undefined2 uVar6;
  int iVar7;
  
  iVar2 = ((undefined2 *)&DAT_10d8_4a66)[param_1];
  ((undefined2 *)&DAT_10d8_4a66)[param_1] = 0;
  uVar6 = 0x32f0;
  iVar7 = iVar2;
  piVar4 = (int *)LOCALLOCK();
  piVar3 = (int *)*piVar4;
  if (piVar3 != (int *)0x0) {
    if (*(int *)(*piVar3 + 8) != 0) {
      FUN_1050_00f0(*(int *)(*piVar3 + 8));
    }
    FUN_1078_0000(piVar3);
    uVar6 = 0x1040;
    FUN_1040_1faa(piVar3);
  }
  if (piVar4[1] != 0) {
    uVar6 = 0x1050;
    FUN_1050_00f0(piVar4[1]);
  }
  if (DAT_10d8_4a66 == 0) {
    for (iVar5 = 8; iVar5 != 0; iVar5 = iVar5 + -1) {
      piVar1 = piVar4;
      piVar4 = (int *)((int)piVar4 + 1);
      *(undefined1 *)piVar1 = 0;
    }
    LOCALUNLOCK(uVar6,iVar2,iVar7);
    DAT_10d8_4a66 = iVar2;
  }
  else {
    LOCALUNLOCK(uVar6,iVar2,iVar7);
    FUN_1040_1faa(iVar2);
  }
  return;
}



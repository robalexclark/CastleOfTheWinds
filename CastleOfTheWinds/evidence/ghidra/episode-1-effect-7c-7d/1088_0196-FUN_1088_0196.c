// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:0196; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1068_00f0, FUN_1058_1fac, FUN_1090_0000, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1040_0d12, FUN_1050_1b22, FUN_1020_0ed0, FUN_1038_0af6, FUN_1038_0e2e, FUN_10b0_2776, FUN_1088_2134, FUN_1040_0000, FUN_1088_0b70, FUN_10a8_0808, FUN_1058_1dba, FUN_1090_18fe]

void __stdcall16far FUN_1088_0196(int param_1)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  int *piVar4;
  int iVar5;
  undefined2 uVar6;
  int iVar7;
  
  iVar2 = ((undefined2 *)&DAT_10f8_4960)[param_1];
  ((undefined2 *)&DAT_10f8_4960)[param_1] = 0;
  uVar6 = 0x2cf0;
  iVar7 = iVar2;
  piVar4 = (int *)LOCALLOCK();
  piVar3 = (int *)*piVar4;
  if (piVar3 != (int *)0x0) {
    if (*(int *)(*piVar3 + 8) != 0) {
      FUN_1068_00f0(*(int *)(*piVar3 + 8));
    }
    FUN_1090_0000(piVar3);
    uVar6 = 0x1058;
    FUN_1058_1fac(piVar3);
  }
  if (piVar4[1] != 0) {
    uVar6 = 0x1068;
    FUN_1068_00f0(piVar4[1]);
  }
  if (DAT_10f8_4960 == 0) {
    for (iVar5 = 8; iVar5 != 0; iVar5 = iVar5 + -1) {
      piVar1 = piVar4;
      piVar4 = (int *)((int)piVar4 + 1);
      *(undefined1 *)piVar1 = 0;
    }
    LOCALUNLOCK(uVar6,iVar2,iVar7);
    DAT_10f8_4960 = iVar2;
  }
  else {
    LOCALUNLOCK(uVar6,iVar2,iVar7);
    FUN_1058_1fac(iVar2);
  }
  return;
}



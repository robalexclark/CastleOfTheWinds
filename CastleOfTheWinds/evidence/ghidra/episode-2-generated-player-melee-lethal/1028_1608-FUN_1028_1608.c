// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:1608; signature and types are provisional.
// Calls: [FUN_1040_1faa, FUN_1078_4f30, FUN_1050_0572, KERNEL::LOCALLOCK, FUN_1078_0ed4, FUN_1088_135c, KERNEL::LOCALUNLOCK, FUN_1078_0000]
// Callers: [FUN_1028_14c2, FUN_1078_34b2, FUN_1070_25a6]

void __stdcall16far FUN_1028_1608(int *param_1)

{
  int iVar1;
  int *piVar2;
  
  FUN_1078_0ed4(0,0,0,2,*(undefined2 *)*param_1);
  FUN_1078_4f30(*(undefined2 *)*param_1);
  iVar1 = LOCALLOCK(0x1078,*(undefined2 *)*param_1);
  if (*(int *)(iVar1 + 8) != 0) {
    piVar2 = (int *)(*param_1 + 2);
    if (*piVar2 == 0) {
      *piVar2 = *(int *)(iVar1 + 8);
    }
    else {
      FUN_1050_0572(*piVar2,*(undefined2 *)(iVar1 + 8));
    }
    *(undefined2 *)(iVar1 + 8) = 0;
  }
  FUN_1088_135c(1,*(undefined1 *)(iVar1 + 0x17),*(undefined1 *)(iVar1 + 0x16));
  LOCALUNLOCK(0x1088,*(undefined2 *)*param_1);
  FUN_1078_0000(*(undefined2 *)*param_1);
  FUN_1040_1faa(*(undefined2 *)*param_1);
  *(undefined2 *)*param_1 = 0;
  return;
}



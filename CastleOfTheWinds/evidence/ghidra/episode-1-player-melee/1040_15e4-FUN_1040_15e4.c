// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:15e4; signature and types are provisional.
// Calls: [FUN_1090_0000, FUN_1068_0572, FUN_1058_1fac, KERNEL::LOCALLOCK, FUN_1090_2a66, FUN_1090_07a4, FUN_10a0_1326, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1040_149e]

void __stdcall16far FUN_1040_15e4(int *param_1)

{
  int iVar1;
  int *piVar2;
  
  FUN_1090_07a4(0,0,0,2,*(undefined2 *)*param_1);
  FUN_1090_2a66(*(undefined2 *)*param_1);
  iVar1 = LOCALLOCK(0x1090,*(undefined2 *)*param_1);
  if (*(int *)(iVar1 + 8) != 0) {
    piVar2 = (int *)(*param_1 + 2);
    if (*piVar2 == 0) {
      *piVar2 = *(int *)(iVar1 + 8);
    }
    else {
      FUN_1068_0572(*piVar2,*(undefined2 *)(iVar1 + 8));
    }
    *(undefined2 *)(iVar1 + 8) = 0;
  }
  FUN_10a0_1326(1,*(undefined1 *)(iVar1 + 0x17),*(undefined1 *)(iVar1 + 0x16));
  LOCALUNLOCK(0x10a0,*(undefined2 *)*param_1);
  FUN_1090_0000(*(undefined2 *)*param_1);
  FUN_1058_1fac(*(undefined2 *)*param_1);
  *(undefined2 *)*param_1 = 0;
  return;
}



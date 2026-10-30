// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:0f9e; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_0bb6]

void __cdecl16far FUN_1040_0f9e(void)

{
  int *piVar1;
  int *piVar2;
  int iVar3;
  int iVar4;
  int *piVar5;
  
  if (DAT_10d8_4fd2 != (int *)0x0) {
    piVar2 = (int *)*DAT_10d8_4fd2;
    iVar3 = *piVar2;
    for (piVar5 = piVar2 + 2; piVar5 < piVar2 + iVar3 + 2; piVar5 = piVar5 + 1) {
      iVar4 = *(int *)*piVar5;
      if (*(int *)(iVar4 + 2) < *(int *)(iVar4 + 4)) {
        piVar1 = (int *)(*(int *)*piVar5 + 2);
        *piVar1 = *piVar1 + 1;
      }
    }
  }
  return;
}



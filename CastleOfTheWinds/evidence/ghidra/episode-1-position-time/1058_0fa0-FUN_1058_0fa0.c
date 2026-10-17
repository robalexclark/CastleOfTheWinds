// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0fa0; signature and types are provisional.
// Calls: []
// Callers: [FUN_1058_0bb0]

void __cdecl16far FUN_1058_0fa0(void)

{
  int *piVar1;
  int *piVar2;
  int iVar3;
  int iVar4;
  int *piVar5;
  
  if (DAT_10f8_4eba != (int *)0x0) {
    piVar2 = (int *)*DAT_10f8_4eba;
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



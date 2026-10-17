// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0b14; signature and types are provisional.
// Calls: [FUN_10a0_14ce, FUN_1088_1aee]
// Callers: [FUN_1090_0874]

void __stdcall16far FUN_1090_0b14(void)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  int iVar4;
  
  if ((DAT_10f8_0096 == 0x14) && (DAT_10f8_4d35 == '\0')) {
    piVar1 = (int *)*DAT_10f8_4eba;
    iVar2 = *piVar1;
    for (piVar3 = piVar1 + 2; piVar3 < piVar1 + iVar2 + 2; piVar3 = piVar3 + 1) {
      iVar4 = *(int *)*piVar3;
      if ((*(char *)(iVar4 + 1) == 'J') &&
         (iVar4 = FUN_10a0_14ce(*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16),
                                DAT_10f8_4d1d,DAT_10f8_4d1c), iVar4 != 0)) {
        FUN_1088_1aee(2,7,DAT_10f8_4eae);
        return;
      }
    }
  }
  return;
}



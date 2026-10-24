// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1d36; signature and types are provisional.
// Calls: [FUN_1040_1faa, FUN_1070_01c6]
// Callers: [FUN_1008_337a, FUN_1038_07d4]

void __cdecl16far FUN_1038_1d36(void)

{
  int iVar1;
  int *piVar2;
  
  iVar1 = 1;
  piVar2 = (int *)&DAT_10d8_4a68;
  do {
    if (*piVar2 != 0) {
      FUN_1070_01c6(iVar1);
    }
    iVar1 = iVar1 + 1;
    piVar2 = piVar2 + 1;
  } while (piVar2 < (int *)&DAT_10d8_4c66);
  FUN_1040_1faa(DAT_10d8_4a66);
  DAT_10d8_4a66 = 0;
  if (DAT_10d8_4fd2 != 0) {
    FUN_1040_1faa(DAT_10d8_4fd2);
    DAT_10d8_4fd2 = 0;
  }
  if (DAT_10d8_425a != 0) {
    FUN_1040_1faa(DAT_10d8_425a);
    DAT_10d8_425a = 0;
  }
  return;
}



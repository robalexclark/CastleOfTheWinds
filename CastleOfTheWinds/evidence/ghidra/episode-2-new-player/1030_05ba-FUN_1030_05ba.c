// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:05ba; signature and types are provisional.
// Calls: [FUN_1040_1faa]
// Callers: [FUN_1098_0000, FUN_1040_1f56, FUN_1008_3168]

void __cdecl16far FUN_1030_05ba(void)

{
  int *piVar1;
  
  piVar1 = (int *)&DAT_10d8_3d3a;
  do {
    if (*piVar1 != 0) {
      FUN_1040_1faa(*piVar1);
      *piVar1 = 0;
    }
    piVar1 = piVar1 + 1;
  } while (piVar1 < (int *)&DAT_10d8_3d76);
  return;
}



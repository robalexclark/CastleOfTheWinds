// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1048:05f2; signature and types are provisional.
// Calls: [FUN_1058_1fac]
// Callers: [FUN_1008_3168, FUN_1058_1f58, FUN_10b0_0000]

void __cdecl16far FUN_1048_05f2(void)

{
  int *piVar1;
  
  piVar1 = (int *)&DAT_10f8_3d2a;
  do {
    if (*piVar1 != 0) {
      FUN_1058_1fac(*piVar1);
      *piVar1 = 0;
    }
    piVar1 = piVar1 + 1;
  } while (piVar1 < (int *)&DAT_10f8_3d66);
  return;
}



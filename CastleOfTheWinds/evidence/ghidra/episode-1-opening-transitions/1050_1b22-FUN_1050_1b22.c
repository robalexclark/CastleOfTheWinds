// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1b22; signature and types are provisional.
// Calls: [FUN_1088_0196, FUN_1058_1fac]
// Callers: [FUN_1008_336c, FUN_1050_0494]

void __cdecl16far FUN_1050_1b22(void)

{
  int iVar1;
  int *piVar2;
  
  iVar1 = 1;
  piVar2 = (int *)&DAT_10f8_4962;
  do {
    if (*piVar2 != 0) {
      FUN_1088_0196(iVar1);
    }
    iVar1 = iVar1 + 1;
    piVar2 = piVar2 + 1;
  } while (piVar2 < (int *)&DAT_10f8_4b60);
  FUN_1058_1fac(DAT_10f8_4960);
  DAT_10f8_4960 = 0;
  if (DAT_10f8_4eba != 0) {
    FUN_1058_1fac(DAT_10f8_4eba);
    DAT_10f8_4eba = 0;
  }
  if (DAT_10f8_4154 != 0) {
    FUN_1058_1fac(DAT_10f8_4154);
    DAT_10f8_4154 = 0;
  }
  return;
}



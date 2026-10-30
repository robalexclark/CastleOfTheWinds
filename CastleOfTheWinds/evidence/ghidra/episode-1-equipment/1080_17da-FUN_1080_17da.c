// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:17da; signature and types are provisional.
// Calls: []
// Callers: [FUN_1080_070a]

undefined2 __stdcall16far FUN_1080_17da(int param_1)

{
  int *piVar1;
  int *piVar2;
  
  if (DAT_10f8_4eba != (int *)0x0) {
    piVar1 = (int *)*DAT_10f8_4eba;
    for (piVar2 = piVar1 + 2; piVar2 < piVar1 + *piVar1 + 2; piVar2 = piVar2 + 1) {
      if (*piVar2 == param_1) {
        return 1;
      }
    }
  }
  return 0;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:1228; signature and types are provisional.
// Calls: [KERNEL::LOCALREALLOC, FUN_1058_1f58]
// Callers: [FUN_1098_12a6, FUN_10a8_3266, FUN_10b0_1efc, FUN_10b0_2776, FUN_1050_0494]

void __stdcall16far FUN_1098_1228(int param_1)

{
  int *piVar1;
  undefined2 unaff_CS;
  
  if (DAT_10f8_4eba == (int *)0x0) {
    unaff_CS = 0x1058;
    DAT_10f8_4eba = (int *)FUN_1058_1f58(6,0x42);
    piVar1 = (int *)*DAT_10f8_4eba;
    *(undefined2 *)(*DAT_10f8_4eba + 2) = 1;
    *piVar1 = 0;
  }
  else {
    piVar1 = (int *)*DAT_10f8_4eba;
  }
  if (piVar1[1] == *piVar1) {
    DAT_10f8_4eba = (int *)LOCALREALLOC(unaff_CS,0x42,(*piVar1 + 4) * 2);
    if (DAT_10f8_4eba == (int *)0x0) {
      return;
    }
    piVar1 = (int *)*DAT_10f8_4eba;
    *(int *)(*DAT_10f8_4eba + 2) = *(int *)(*DAT_10f8_4eba + 2) + 2;
  }
  piVar1[*piVar1 + 2] = param_1;
  *piVar1 = *piVar1 + 1;
  return;
}



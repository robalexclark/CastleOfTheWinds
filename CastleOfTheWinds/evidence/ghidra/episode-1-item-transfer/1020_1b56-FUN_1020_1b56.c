// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:1b56; signature and types are provisional.
// Calls: [FUN_1020_1acc, FUN_1020_1b86]
// Callers: [FUN_1020_0ed0, FUN_1068_1522]

void __cdecl16far FUN_1020_1b56(void)

{
  int iVar1;
  
  iVar1 = 0;
  if (0 < DAT_10f8_4cbc) {
    do {
      FUN_1020_1acc(iVar1);
      iVar1 = iVar1 + 1;
    } while (iVar1 < DAT_10f8_4cbc);
  }
  FUN_1020_1b86();
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1dbc; signature and types are provisional.
// Calls: [FUN_1058_0314, FUN_1098_133a]
// Callers: [FUN_1050_0a3a]

void __cdecl16far FUN_1050_1dbc(void)

{
  int iVar1;
  
  iVar1 = FUN_1058_0314(*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88));
  iVar1 = iVar1 + DAT_10f8_00a0 * DAT_10f8_4c60 + 3;
  while (iVar1 != 0) {
    FUN_1098_133a();
    iVar1 = iVar1 + -1;
  }
  return;
}



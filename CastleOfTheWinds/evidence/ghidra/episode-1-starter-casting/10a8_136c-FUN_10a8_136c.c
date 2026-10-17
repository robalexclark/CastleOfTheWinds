// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:136c; signature and types are provisional.
// Calls: [FUN_1030_019c]
// Callers: [FUN_10a8_01e0]

void __cdecl16far FUN_10a8_136c(void)

{
  byte *pbVar1;
  int *piVar2;
  
  piVar2 = (int *)FUN_1030_019c(0x19);
  if ((piVar2 != (int *)0x0) && ((*(byte *)(*piVar2 + 9) & 6) == 4)) {
    pbVar1 = (byte *)(*piVar2 + 9);
    *pbVar1 = *pbVar1 | 7;
  }
  return;
}



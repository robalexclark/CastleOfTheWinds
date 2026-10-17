// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2e8c; signature and types are provisional.
// Calls: []
// Callers: [FUN_10b0_1efc, FUN_10b0_2776]

void __cdecl16far FUN_10b0_2e8c(void)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  
  if (DAT_10f8_4154 != (int *)0x0) {
    piVar1 = (int *)*DAT_10f8_4154;
    iVar2 = *piVar1;
    for (piVar3 = piVar1 + 2; piVar1 + iVar2 * 5 + 2 != piVar3; piVar3 = piVar3 + 5) {
      if (piVar3[1] != 0x90) {
        *(byte *)(piVar3 + 2) = *(byte *)(piVar3 + 2) & 0xfe;
      }
    }
  }
  if ((DAT_10f8_4de0 != 0) && (DAT_10f8_4de2 != 0x90)) {
    DAT_10f8_4de4._0_1_ = (byte)DAT_10f8_4de4 & 0xfe;
  }
  return;
}



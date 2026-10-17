// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:09dc; signature and types are provisional.
// Calls: [FUN_1010_115e, KERNEL::DOS3CALL]
// Callers: [FUN_10b0_24c2, FUN_10b0_2776, FUN_10b0_2d28, FUN_10b0_01fe, FUN_1010_00bc]

void FUN_1010_09dc(void)

{
  code *pcVar1;
  int unaff_BP;
  
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    (*pcVar1)(unaff_BP + 1);
  }
  else {
    DOS3CALL(0x1010,0x10f8);
  }
  FUN_1010_115e();
  return;
}



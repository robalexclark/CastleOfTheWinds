// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:215a; signature and types are provisional.
// Calls: [KERNEL::GLOBALFREE]
// Callers: [FUN_10b0_0ba6, FUN_1008_336c, WNDPROC]

void __cdecl16far FUN_10b0_215a(void)

{
  uint uVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  
  uVar1 = 0x3d86;
  do {
    uVar2 = unaff_CS;
    if (*(int *)(uVar1 + 6) != 0) {
      uVar2 = 0x2cf0;
      GLOBALFREE(unaff_CS,*(undefined2 *)(uVar1 + 6));
      *(undefined2 *)(uVar1 + 6) = 0;
    }
    uVar1 = uVar1 + 0x24;
    unaff_CS = uVar2;
  } while (uVar1 < 0x409e);
  return;
}



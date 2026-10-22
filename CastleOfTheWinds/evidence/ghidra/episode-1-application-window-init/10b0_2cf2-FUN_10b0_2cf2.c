// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2cf2; signature and types are provisional.
// Calls: [FUN_10b0_2d28]
// Callers: [FUN_1008_336c, FUN_10b0_0ba6, WNDPROC]

void __cdecl16far FUN_10b0_2cf2(void)

{
  uint uVar1;
  
  uVar1 = 0x3d86;
  do {
    if (*(int *)(uVar1 + 8) != 0) {
      FUN_10b0_2d28(*(undefined2 *)(uVar1 + 8));
      *(undefined2 *)(uVar1 + 8) = 0;
    }
    uVar1 = uVar1 + 0x24;
  } while (uVar1 < 0x409e);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1308; signature and types are provisional.
// Calls: [FUN_1030_019c, FUN_1048_00ca, FUN_1028_04c4, FUN_1028_08fa, FUN_1068_1956, FUN_1078_0808]
// Callers: [FUN_10a8_01e0]

void __cdecl16far FUN_10a8_1308(void)

{
  undefined2 *puVar1;
  int unaff_BP;
  undefined1 local_84 [128];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  puVar1 = (undefined2 *)FUN_1030_019c(0xf);
  if (puVar1 != (undefined2 *)0x0) {
    FUN_1068_1956(3,*puVar1);
    FUN_1078_0808(0,1,local_84,puVar1);
    FUN_1048_00ca(1,local_84);
    FUN_1028_04c4();
    if (DAT_10f8_4eb6 == '\x02') {
      FUN_1028_08fa();
    }
  }
  return;
}



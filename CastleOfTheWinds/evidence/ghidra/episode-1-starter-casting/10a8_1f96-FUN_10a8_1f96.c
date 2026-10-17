// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1f96; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, FUN_1040_0780, FUN_10a8_3854, FUN_10a8_2006]
// Callers: [FUN_1088_0b70, FUN_10a8_01e0]

void __cdecl16far FUN_10a8_1f96(void)

{
  int unaff_BP;
  undefined2 uVar1;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  uVar1 = DAT_10f8_4eae;
  UPDATEWINDOW();
  FUN_10a8_3854(0);
  FUN_10a8_2006(&local_8,&local_6,DAT_10f8_4d1d,DAT_10f8_4d1c);
  FUN_1040_0780(local_8,local_6);
  if (DAT_10f8_00b6 != 0) {
    DAT_10f8_4d1a = DAT_10f8_4d1a | 1;
  }
  UPDATEWINDOW(0x1040,DAT_10f8_4eae,uVar1);
  if (DAT_10f8_00b6 != 0) {
    DAT_10f8_4d1a = DAT_10f8_4d1a & 0xfe;
  }
  FUN_10a8_3854(1);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:059c; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, KERNEL::MAKEPROCINSTANCE, USER::DIALOGBOX, FUN_1048_0298, FUN_1040_113e]
// Callers: [FUN_1088_0b70]

void __cdecl16far FUN_1088_059c(void)

{
  undefined2 unaff_CS;
  long lVar1;
  
  if (DAT_10f8_0508 == 0) {
    lVar1 = MAKEPROCINSTANCE(unaff_CS,DAT_10f8_3d28,0xa38);
    if (lVar1 != 0) {
      DIALOGBOX(0x2cf0,lVar1,DAT_10f8_4eae,0x136,0);
      FREEPROCINSTANCE(0x2cf0,(int)lVar1);
    }
  }
  else {
    FUN_1048_0298(0,0x2b5);
  }
  DAT_10f8_032c = FUN_1040_113e(DAT_10f8_4d1f,DAT_10f8_4d1e);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1e92; signature and types are provisional.
// Calls: [GDI::SELECTOBJECT, USER::RELEASEDC, GDI::CREATECOMPATIBLEDC, GDI::CREATECOMPATIBLEBITMAP]
// Callers: [FUN_10a0_0e3e, FUN_10a0_1e02, FUN_10a0_0f46, FUN_1008_1328, FUN_10a8_3854, FUN_10a8_1602, TOOLBARWNDPROC, FUN_10a0_0ebc, FUN_10a0_08c4, FUN_10a0_0fd0]

int __stdcall16far FUN_1058_1e92(void)

{
  int iVar1;
  int iVar2;
  
  if (DAT_10f8_4140 == 0) {
    DAT_10f8_4140 = 1;
    iVar1 = DAT_10f8_413c;
  }
  else if (DAT_10f8_4142 == 0) {
    DAT_10f8_4142 = 1;
    iVar1 = DAT_10f8_413e;
  }
  else {
    iVar1 = CREATECOMPATIBLEDC();
    if (iVar1 != 0) {
      iVar2 = CREATECOMPATIBLEBITMAP(0x2cf0,0x20,0x20);
      if (iVar2 != 0) {
        SELECTOBJECT(0x2cf0,iVar2);
        return iVar1;
      }
      RELEASEDC(0x2cf0,iVar1);
    }
    iVar1 = 0;
  }
  return iVar1;
}



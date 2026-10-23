// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1e90; signature and types are provisional.
// Calls: [GDI::CREATECOMPATIBLEBITMAP, GDI::SELECTOBJECT, USER::RELEASEDC, GDI::CREATECOMPATIBLEDC]
// Callers: [FUN_1088_0ef2, FUN_1088_0f7c, FUN_1090_1602, FUN_1090_3808, FUN_1078_59fa, TOOLBARWNDPROC, FUN_1088_1006, FUN_1088_1e82, FUN_1088_0e74, FUN_1008_1328, FUN_1090_2662, FUN_1088_08fa]

int __stdcall16far FUN_1040_1e90(void)

{
  int iVar1;
  int iVar2;
  
  if (DAT_10d8_4246 == 0) {
    DAT_10d8_4246 = 1;
    iVar1 = DAT_10d8_4242;
  }
  else if (DAT_10d8_4248 == 0) {
    DAT_10d8_4248 = 1;
    iVar1 = DAT_10d8_4244;
  }
  else {
    iVar1 = CREATECOMPATIBLEDC();
    if (iVar1 != 0) {
      iVar2 = CREATECOMPATIBLEBITMAP(0x32f0,0x20,0x20);
      if (iVar2 != 0) {
        SELECTOBJECT(0x32f0,iVar2);
        return iVar1;
      }
      RELEASEDC(0x32f0,iVar1);
    }
    iVar1 = 0;
  }
  return iVar1;
}



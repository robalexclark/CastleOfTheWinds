// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:05cc; signature and types are provisional.
// Calls: [KERNEL::MAKEPROCINSTANCE, USER::DIALOGBOX, KERNEL::FREEPROCINSTANCE, FUN_1030_0298, FUN_1028_1162]
// Callers: [FUN_1070_0c64]

void __cdecl16far FUN_1070_05cc(void)

{
  undefined2 unaff_CS;
  long lVar1;
  
  if (DAT_10d8_0410 == 0) {
    lVar1 = MAKEPROCINSTANCE(unaff_CS,DAT_10d8_3d38,0xa4e);
    if (lVar1 != 0) {
      DIALOGBOX(0x32f0,lVar1,DAT_10d8_4fc6,0x136,0);
      FREEPROCINSTANCE(0x32f0,(int)lVar1);
    }
  }
  else {
    FUN_1030_0298(0,0x2b5);
  }
  DAT_10d8_023a = FUN_1028_1162(DAT_10d8_4e25,DAT_10d8_4e24);
  return;
}



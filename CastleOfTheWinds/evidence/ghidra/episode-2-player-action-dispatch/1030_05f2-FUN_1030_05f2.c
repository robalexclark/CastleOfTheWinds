// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:05f2; signature and types are provisional.
// Calls: [USER::SETCURSOR, USER::SHOWCURSOR, FUN_1030_0298, FUN_1040_0256]
// Callers: [FUN_1020_04a4]

void __cdecl16far FUN_1030_05f2(void)

{
  undefined2 unaff_CS;
  
  if (DAT_10d8_423c == 0) {
    unaff_CS = 0x32f0;
    SHOWCURSOR();
  }
  FUN_1030_0298(0,0x15c);
  DAT_10d8_4fc4 = DAT_10d8_3d84;
  SETCURSOR(unaff_CS,DAT_10d8_3d84);
  DAT_10d8_0238 = 0x1a;
  FUN_1040_0256(0);
  return;
}



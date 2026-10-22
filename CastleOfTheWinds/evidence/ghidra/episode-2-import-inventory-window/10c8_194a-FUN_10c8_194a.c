// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:194a; signature and types are provisional.
// Calls: [USER::SHOWCURSOR, USER::SETCURSOR, USER::RELEASECAPTURE]
// Callers: [INVENTORYWNDPROC]

void __cdecl16far FUN_10c8_194a(void)

{
  DAT_10d8_0098 = 0;
  RELEASECAPTURE();
  DAT_10d8_4e92 = 0;
  DAT_10d8_4fd4 = 0;
  DAT_10d8_0782 = 0xffff;
  SETCURSOR(0x32f0,DAT_10d8_3d82);
  if (DAT_10d8_423c == 0) {
    SHOWCURSOR(0x32f0,0);
  }
  return;
}



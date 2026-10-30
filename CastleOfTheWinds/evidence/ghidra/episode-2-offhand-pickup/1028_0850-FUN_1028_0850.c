// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0850; signature and types are provisional.
// Calls: [USER::SETCAPTURE, FUN_1040_01c0, USER::SHOWCURSOR, FUN_1030_0298, USER::SETCURSOR]
// Callers: [FUN_1020_04a4]

void __cdecl16far FUN_1028_0850(void)

{
  FUN_1030_0298(0,0x136);
  if (DAT_10d8_423c == 0) {
    SHOWCURSOR(0x1030,1);
  }
  FUN_1040_01c0(DAT_10d8_4e23,DAT_10d8_4e22);
  DAT_10d8_4fc4 = DAT_10d8_3d84;
  SETCURSOR(0x1040,DAT_10d8_3d84);
  DAT_10d8_0238 = 0xb;
  SETCAPTURE(0x32f0,DAT_10d8_4fc6);
  DAT_10d8_0098 = 6;
  return;
}



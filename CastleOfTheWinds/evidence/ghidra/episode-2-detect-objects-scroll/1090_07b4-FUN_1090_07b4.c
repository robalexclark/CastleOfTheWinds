// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:07b4; signature and types are provisional.
// Calls: [USER::SETCURSOR, USER::SETCAPTURE, FUN_1040_0256, FUN_1030_0298]
// Callers: [FUN_1090_01e0]

void __stdcall16far FUN_1090_07b4(undefined2 param_1)

{
  FUN_1030_0298(0,0x206);
  DAT_10d8_4fc4 = DAT_10d8_3d84;
  SETCURSOR(0x1030,DAT_10d8_3d84);
  DAT_10d8_0238 = 0x29;
  DAT_10d8_074e = param_1;
  SETCAPTURE(0x32f0,DAT_10d8_4fc6);
  DAT_10d8_0098 = 6;
  FUN_1040_0256(1);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:0972; signature and types are provisional.
// Calls: [USER::SETCURSOR, USER::SHOWCURSOR, FUN_1048_0298, FUN_1058_01c2, USER::SETCAPTURE]
// Callers: [FUN_1038_04a4]

void __cdecl16far FUN_1040_0972(void)

{
  if (DAT_10f8_4136 == 0) {
    SHOWCURSOR();
  }
  FUN_1048_0298(0,0x137);
  FUN_1058_01c2(DAT_10f8_4d1d,DAT_10f8_4d1c);
  DAT_10f8_4eac = DAT_10f8_3d74;
  SETCURSOR(0x1058,DAT_10f8_3d74);
  DAT_10f8_032a = 0x16;
  SETCAPTURE(0x2cf0,DAT_10f8_4eae);
  DAT_10f8_0098 = 6;
  return;
}



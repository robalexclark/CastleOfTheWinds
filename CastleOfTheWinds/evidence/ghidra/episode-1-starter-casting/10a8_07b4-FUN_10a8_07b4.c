// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:07b4; signature and types are provisional.
// Calls: [FUN_1048_0298, USER::SETCAPTURE, USER::SETCURSOR, FUN_1058_0252]
// Callers: [FUN_10a8_01e0]

void __stdcall16far FUN_10a8_07b4(undefined2 param_1)

{
  FUN_1048_0298(0,0x206);
  DAT_10f8_4eac = DAT_10f8_3d74;
  SETCURSOR(0x1048,DAT_10f8_3d74);
  DAT_10f8_032a = 0x29;
  DAT_10f8_0830 = param_1;
  SETCAPTURE(0x2cf0,DAT_10f8_4eae);
  DAT_10f8_0098 = 6;
  FUN_1058_0252(1);
  return;
}



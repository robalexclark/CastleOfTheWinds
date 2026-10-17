// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:14f8; signature and types are provisional.
// Calls: [FUN_1000_1e96, FUN_1058_12e2, FUN_1058_155c]
// Callers: [FUN_1080_070a, FUN_1090_224c]

void __stdcall16far FUN_1058_14f8(uint param_1,int param_2)

{
  uint uVar1;
  bool bVar2;
  
  bVar2 = DAT_10f8_4d06 < param_1;
  DAT_10f8_4d06 = DAT_10f8_4d06 - param_1;
  DAT_10f8_4d08 = (DAT_10f8_4d08 - param_2) - (uint)bVar2;
  if ((DAT_10f8_4d08 < 1) && ((DAT_10f8_4d08 < 0 || (DAT_10f8_4d06 == 0)))) {
    FUN_1000_1e96(4);
  }
  else {
    while ((1 < DAT_10f8_4d04 &&
           ((uVar1 = FUN_1058_12e2(), DAT_10f8_4d08 <= param_2 &&
            ((DAT_10f8_4d08 < param_2 || (DAT_10f8_4d06 < uVar1))))))) {
      FUN_1058_155c();
    }
  }
  return;
}



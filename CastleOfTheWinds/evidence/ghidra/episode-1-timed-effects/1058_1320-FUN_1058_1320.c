// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1320; signature and types are provisional.
// Calls: [FUN_1058_1398, FUN_1058_12a4]
// Callers: [FUN_1080_070a, FUN_1040_0d12, FUN_1040_149e]

void __stdcall16far FUN_1058_1320(uint param_1,int param_2)

{
  uint uVar1;
  bool bVar2;
  
  bVar2 = CARRY2(DAT_10f8_4d06,param_1);
  DAT_10f8_4d06 = DAT_10f8_4d06 + param_1;
  DAT_10f8_4d08 = DAT_10f8_4d08 + param_2 + (uint)bVar2;
  if (DAT_10f8_4d04 < 0x1d) {
    uVar1 = FUN_1058_12a4();
    if ((param_2 <= DAT_10f8_4d08) && ((param_2 < DAT_10f8_4d08 || (uVar1 <= DAT_10f8_4d06)))) {
      do {
        do {
          FUN_1058_1398();
          uVar1 = FUN_1058_12a4();
        } while (param_2 < DAT_10f8_4d08);
      } while ((param_2 <= DAT_10f8_4d08) && (uVar1 <= DAT_10f8_4d06));
    }
  }
  if ((DAT_10f8_4d0c <= DAT_10f8_4d08) &&
     ((DAT_10f8_4d0c < DAT_10f8_4d08 || (DAT_10f8_4d0a < DAT_10f8_4d06)))) {
    DAT_10f8_4d0a = DAT_10f8_4d06;
    DAT_10f8_4d0c = DAT_10f8_4d08;
  }
  return;
}



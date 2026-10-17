// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1620; signature and types are provisional.
// Calls: [FUN_1058_1268, FUN_10a0_1688, USER::DRAWICON]
// Callers: [FUN_10a0_03aa]

void __stdcall16far FUN_10a0_1620(int param_1,undefined2 param_2)

{
  int iVar1;
  
  if ((DAT_10f8_4d1a & 1) == 0) {
    iVar1 = FUN_1058_1268(DAT_10f8_4d1d,DAT_10f8_4d1c);
    if (iVar1 != 0) {
      DRAWICON(0x1058,DAT_10f8_4d24,((uint)DAT_10f8_4d1c - DAT_10f8_4be8) * 0x20,
               ((uint)DAT_10f8_4d1d - DAT_10f8_3d84) * 0x20);
      if (param_1 != 0) {
        FUN_10a0_1688(0,param_2);
      }
    }
  }
  return;
}



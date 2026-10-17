// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0066; signature and types are provisional.
// Calls: [FUN_1058_1fac, FUN_1068_00f0]
// Callers: [FUN_1098_0e20, FUN_1088_0436, FUN_10b0_191c, FUN_1088_035c, FUN_1058_18f6, FUN_1090_1140, FUN_1068_00f0, FUN_1068_0162, FUN_1070_0a58, FUN_1088_090e, FUN_1068_1522, FUN_1070_0470, FUN_1050_1b90, FUN_1050_224c, FUN_1090_2d98, FUN_1038_0af6, FUN_1020_0ed0, FUN_1040_17f8, FUN_1058_1bae, FUN_1058_1b00, FUN_10d8_0000, FUN_10f0_0000]

void __stdcall16far FUN_1068_0066(int *param_1)

{
  int iVar1;
  
  iVar1 = *param_1;
  if ((*(byte *)(iVar1 + 9) & 0x80) == 0) {
    if (*(int *)(iVar1 + 6) != 0) {
      FUN_1058_1fac(*(undefined2 *)(iVar1 + 6));
    }
    FUN_1058_1fac(param_1);
  }
  else {
    FUN_1068_00f0(param_1);
  }
  return;
}



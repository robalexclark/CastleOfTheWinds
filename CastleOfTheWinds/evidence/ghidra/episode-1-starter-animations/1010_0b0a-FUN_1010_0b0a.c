// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:0b0a; signature and types are provisional.
// Calls: []
// Callers: [FUN_10a8_1cb4, FUN_1090_21b4, FUN_1088_1a74, FUN_1070_212e, FUN_1058_10b8, FUN_1070_258e, FUN_1058_0314, FUN_1010_201c, FUN_1068_1ce4, FUN_1070_1fda, NUMBERDLGPROC, FUN_1070_2c6a, FUN_1058_10fc, FUN_10a8_2096, FUN_1010_0b3c, FUN_1010_27b6, FUN_10a8_1602, FUN_10a8_2470, FUN_1070_1e1e, FUN_1058_1700, FUN_1070_2a9c, FUN_1090_224c, FUN_10a0_1e02, FUN_10a8_228a]

long __stdcall16far FUN_1010_0b0a(uint param_1,int param_2,uint param_3,int param_4)

{
  if (param_4 == 0 && param_2 == 0) {
    return (ulong)param_1 * (ulong)param_3;
  }
  return CONCAT22((int)((ulong)param_1 * (ulong)param_3 >> 0x10) +
                  param_2 * param_3 + param_1 * param_4,(int)((ulong)param_1 * (ulong)param_3));
}



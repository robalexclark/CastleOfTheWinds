// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:0b0a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_440c, FUN_1090_1cb4, FUN_1040_031a, FUN_1058_2a6e, FUN_1070_1b44, FUN_1058_2560, FUN_1010_27b6, FUN_1090_2662, FUN_1088_1e82, FUN_1090_2470, FUN_1090_228a, FUN_1010_201c, FUN_1010_0b3c, NUMBERDLGPROC, FUN_1078_4374, FUN_1058_2100, FUN_1058_1df0, FUN_1090_1602, FUN_1058_1fac, FUN_1040_10b6, FUN_1058_2c3c, FUN_1078_4c26, FUN_1050_1cfc, FUN_1090_2096, FUN_1040_16fe, FUN_1078_59fa, FUN_1040_10fa]

long __stdcall16far FUN_1010_0b0a(uint param_1,int param_2,uint param_3,int param_4)

{
  if (param_4 == 0 && param_2 == 0) {
    return (ulong)param_1 * (ulong)param_3;
  }
  return CONCAT22((int)((ulong)param_1 * (ulong)param_3 >> 0x10) +
                  param_2 * param_3 + param_1 * param_4,(int)((ulong)param_1 * (ulong)param_3));
}



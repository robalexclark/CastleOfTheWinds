// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:268a; signature and types are provisional.
// Calls: [FUN_1000_1e96, FUN_1048_057e, FUN_1060_4d72]
// Callers: [FUN_1090_27de, FUN_10a8_0808, FUN_1080_070a, FUN_1088_0b70, FUN_1090_224c]

bool __stdcall16far FUN_1090_268a(undefined2 param_1,int param_2)

{
  param_2 = DAT_10f8_4cfc - param_2;
  DAT_10f8_4cfc = param_2;
  if (param_2 < 1) {
    FUN_1000_1e96(4);
    FUN_1060_4d72(0,0,0,0,param_1,0x3a,(undefined2 *)&DAT_10f8_4d8e);
  }
  FUN_1048_057e(0);
  return param_2 < 1;
}



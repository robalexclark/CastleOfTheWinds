// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:484a; signature and types are provisional.
// Calls: [FUN_1030_0546, FUN_1048_4fd4, FUN_1000_1e7a]
// Callers: [FUN_1070_0c64, FUN_1078_499e, FUN_1068_070a, FUN_1090_0808, FUN_1078_440c]

bool __stdcall16far FUN_1078_484a(undefined2 param_1,int param_2)

{
  param_2 = DAT_10d8_4e02 - param_2;
  DAT_10d8_4e02 = param_2;
  if (param_2 < 1) {
    FUN_1000_1e7a(4);
    FUN_1048_4fd4(0,0,0,0,param_1,0x3a,(undefined2 *)&DAT_10d8_4e94);
  }
  FUN_1030_0546(0);
  return param_2 < 1;
}



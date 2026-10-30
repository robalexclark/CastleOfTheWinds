// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:02e4; signature and types are provisional.
// Calls: [FUN_1068_0332]
// Callers: [FUN_1040_0bb6, FUN_1038_0a22]

void __stdcall16far FUN_1068_02e4(uint param_1,undefined2 param_2,uint *param_3)

{
  uint uVar1;
  
  if (*param_3 != 0) {
    while( true ) {
      if (param_1 < *param_3) break;
      uVar1 = 0;
      if (*param_3 < param_1) {
        uVar1 = param_1 - *param_3;
      }
      param_1 = uVar1;
      *param_3 = 0;
      FUN_1068_0332(param_2,param_3);
      if (param_1 == 0) {
        return;
      }
      if (*param_3 == 0) {
        return;
      }
    }
    *param_3 = *param_3 - param_1;
  }
  return;
}



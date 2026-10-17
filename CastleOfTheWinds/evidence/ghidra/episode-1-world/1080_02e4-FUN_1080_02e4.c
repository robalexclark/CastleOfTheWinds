// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:02e4; signature and types are provisional.
// Calls: [FUN_1080_0332]
// Callers: [FUN_1050_0714, FUN_1058_0bb0]

void __stdcall16far FUN_1080_02e4(uint param_1,undefined2 param_2,uint *param_3)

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
      FUN_1080_0332(param_2,param_3);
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



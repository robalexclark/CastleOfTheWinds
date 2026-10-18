// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:07a4; signature and types are provisional.
// Calls: [FUN_1090_0874, FUN_1090_0c6a, FUN_1090_1140, FUN_1090_0f48, FUN_1090_0b9a, FUN_1090_0d76, FUN_1090_0cd6]
// Callers: [FUN_1098_0e20, FUN_1040_125a, FUN_1058_0bb0, FUN_1040_15e4, FUN_10a8_0808]

void __stdcall16far
FUN_1090_07a4(undefined2 param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             int *param_5)

{
  byte bVar1;
  
  bVar1 = *(byte *)(*param_5 + 1);
  if (bVar1 == 0x4a) {
    FUN_1090_0cd6(param_1,param_2,param_3,param_4,param_5);
    return;
  }
  if (bVar1 < 0x4b) {
    if (bVar1 == 0x24) {
      FUN_1090_0f48(param_1,param_2,param_3,param_4,param_5);
      return;
    }
    if ((char)bVar1 < '%') {
      if (bVar1 == 0) {
        FUN_1090_1140(param_1,param_2,param_3,param_4,param_5);
        return;
      }
      if (bVar1 == 0x11) {
        FUN_1090_0c6a(param_1,param_2,param_3,param_4,param_5);
        return;
      }
    }
    else {
      if (bVar1 == 0x36) {
        FUN_1090_0b9a(param_1,param_2,param_3,param_4,param_5);
        return;
      }
      if (bVar1 == 0x37) {
        FUN_1090_0d76(param_1,param_2,param_3,param_4,param_5);
        return;
      }
    }
  }
  FUN_1090_0874(param_1,param_2,param_3,param_4,param_5);
  return;
}



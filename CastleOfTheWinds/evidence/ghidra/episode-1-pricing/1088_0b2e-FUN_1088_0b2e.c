// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:0b2e; signature and types are provisional.
// Calls: []
// Callers: [FUN_1020_0ed0, FUN_1028_0f00]

undefined1 __stdcall16far FUN_1088_0b2e(undefined2 param_1,int param_2)

{
  undefined1 uVar1;
  
  if (DAT_10f8_05ae == 3) {
    if (param_2 == 0x12) {
      uVar1 = 0;
    }
    else {
      uVar1 = 1;
    }
  }
  else {
    uVar1 = *(undefined1 *)(DAT_10f8_05ae * 0x16 + param_2 + 0xa2);
  }
  return uVar1;
}



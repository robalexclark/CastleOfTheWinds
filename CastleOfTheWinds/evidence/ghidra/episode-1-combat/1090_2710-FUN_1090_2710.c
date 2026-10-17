// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2710; signature and types are provisional.
// Calls: []
// Callers: [FUN_1080_070a, FUN_10a8_0808, FUN_1090_224c, FUN_1088_0b70]

undefined2 __stdcall16far FUN_1090_2710(uint param_1)

{
  int iVar1;
  undefined2 uVar2;
  
  iVar1 = *(int *)(param_1 * 2 + 0x73);
  if ((((iVar1 == -1) || (param_1 < 5)) ||
      ((1 < param_1 - 5 && param_1 != 7 &&
       ((param_1 - 7 < 8 || (2 < param_1 - 0xf && param_1 != 0x12)))))) ||
     ((int)((undefined2 *)&DAT_10f8_4918)[iVar1] < 1)) {
    uVar2 = 0;
  }
  else {
    uVar2 = 1;
  }
  return uVar2;
}



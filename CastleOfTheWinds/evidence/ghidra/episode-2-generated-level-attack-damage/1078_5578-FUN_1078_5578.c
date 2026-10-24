// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:5578; signature and types are provisional.
// Calls: []
// Callers: [FUN_1090_355a, FUN_1078_200e, FUN_1090_2ffe, FUN_1078_278c, FUN_1078_1b8e, FUN_1078_3074, FUN_1078_4022, FUN_1090_3390, FUN_1030_09e8, FUN_1078_58de, FUN_1078_2206, FUN_1078_1d60, FUN_1078_440c, FUN_1078_1142, FUN_1030_0e48, FUN_1078_15b0, FUN_1068_070a, FUN_1078_1aa0, FUN_1078_2d50, FUN_1078_561c, FUN_1078_2518, FUN_1030_1060, FUN_1090_3242, FUN_1080_1880, FUN_1030_063c, FUN_1090_0808, FUN_1090_311a, FUN_1078_2a66, FUN_1028_14c2]

uint __stdcall16far FUN_1078_5578(int param_1,int param_2)

{
  uint uVar1;
  uint uVar2;
  
  uVar1 = *(uint *)(param_2 * 2 + 0xc32);
  uVar2 = uVar1 & 0x3fff;
  if ((param_1 != 0) && ((uVar1 & 0x4000) != 0)) {
    uVar2 = uVar2 + 1;
  }
  return uVar2;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:0868; signature and types are provisional.
// Calls: [FUN_10a0_08c4]
// Callers: [FUN_10a0_1106, FUN_10a0_0720]

void __stdcall16far FUN_10a0_0868(undefined2 param_1,undefined2 param_2,int param_3)

{
  uint uVar1;
  uint uVar2;
  
  uVar1 = (param_3 + -0xce2) / 3;
  uVar2 = (int)uVar1 >> 0xf;
  FUN_10a0_08c4(((((int)((uVar1 ^ uVar2) - uVar2) >> 6 ^ uVar2) - uVar2) - DAT_10f8_4be8) * 0x20,
                ((int)uVar1 % 0x40 - DAT_10f8_3d84) * 0x20,param_1,param_2,param_3);
  return;
}



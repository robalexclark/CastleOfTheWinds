// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:089e; signature and types are provisional.
// Calls: [FUN_1088_08fa]
// Callers: [FUN_1088_0756, FUN_1088_113c]

void __stdcall16far FUN_1088_089e(undefined2 param_1,undefined2 param_2,int param_3)

{
  uint uVar1;
  uint uVar2;
  
  uVar1 = (param_3 + -0xcf2) / 3;
  uVar2 = (int)uVar1 >> 0xf;
  FUN_1088_08fa(((((int)((uVar1 ^ uVar2) - uVar2) >> 6 ^ uVar2) - uVar2) - DAT_10d8_4cee) * 0x20,
                ((int)uVar1 % 0x40 - DAT_10d8_3d92) * 0x20,param_1,param_2,param_3);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:07a4; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, FUN_1088_17ac, FUN_1028_11d2, FUN_1028_0464]
// Callers: [FUN_1090_11bc, FUN_1090_1f96, FUN_1038_07d4]

void __stdcall16far FUN_1028_07a4(int param_1,int param_2)

{
  undefined2 unaff_CS;
  
  FUN_1028_0464(1,param_1,param_2);
  FUN_1028_11d2(10);
  if ((*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf3) & 8) != 0) {
    unaff_CS = 0x1088;
    FUN_1088_17ac(param_1,param_2);
  }
  INVALIDATERECT(unaff_CS,1,0,0,DAT_10d8_4fc6);
  return;
}



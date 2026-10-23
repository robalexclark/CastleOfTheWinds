// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0804; signature and types are provisional.
// Calls: [FUN_1088_230a, FUN_1088_224e]
// Callers: [FUN_1040_0a50, FUN_1040_072a, FUN_1028_0000, FUN_1040_0630]

undefined2 __stdcall16far FUN_1028_0804(uint *param_1)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  
  uVar3 = *param_1 & 0xff;
  iVar1 = FUN_1088_224e(uVar3);
  if ((((iVar1 == 0) || (uVar3 < 0x67)) || (0x19 < uVar3 - 0x67)) || ((char)param_1[1] == '\0')) {
    uVar2 = FUN_1088_230a(uVar3);
  }
  else {
    uVar2 = 1;
  }
  return uVar2;
}



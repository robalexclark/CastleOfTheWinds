// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:224e; signature and types are provisional.
// Calls: []
// Callers: [FUN_1038_1788, FUN_1028_0804, FUN_1030_09e8, FUN_1030_063c]

byte __stdcall16far FUN_1088_224e(int param_1)

{
  byte bVar1;
  
  bVar1 = *(byte *)(param_1 * 4 + 0xf6) & 0x3f;
  if (bVar1 == 0x30) {
    bVar1 = *(byte *)(param_1 + 0x411f);
  }
  return bVar1;
}



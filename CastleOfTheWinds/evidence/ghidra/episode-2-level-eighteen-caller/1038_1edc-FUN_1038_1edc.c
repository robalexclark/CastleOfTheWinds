// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1edc; signature and types are provisional.
// Calls: [FUN_1040_031a, FUN_1080_1d9a]
// Callers: [FUN_1038_0c6c]

void __cdecl16far FUN_1038_1edc(void)

{
  int iVar1;
  
  iVar1 = FUN_1040_031a(*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98));
  iVar1 = DAT_10d8_00a0 * DAT_10d8_4d66 + iVar1 + 3;
  while (iVar1 != 0) {
    FUN_1080_1d9a();
    iVar1 = iVar1 + -1;
  }
  return;
}



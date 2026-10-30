// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:09d0; signature and types are provisional.
// Calls: [FUN_10b8_0000, FUN_1038_0c6c, FUN_10a8_0000, FUN_10b0_0000, FUN_1038_2946]
// Callers: [FUN_1038_07d4, FUN_1098_0ba6]

void __stdcall16far FUN_1038_09d0(int param_1)

{
  int iVar1;
  
  iVar1 = *(int *)(param_1 * 0x24 + 0x3d96);
  if (iVar1 == 0) {
    FUN_10a8_0000();
    FUN_1038_2946();
  }
  else if (iVar1 == 1) {
    FUN_10b0_0000();
  }
  else if (iVar1 == 2) {
    FUN_1038_0c6c();
  }
  else if (iVar1 == 3) {
    FUN_10b8_0000();
  }
  return;
}



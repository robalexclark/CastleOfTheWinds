// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:2df2; signature and types are provisional.
// Calls: [FUN_1098_2e28]
// Callers: [WNDPROC, FUN_1008_337a, FUN_1098_0ba6]

void __cdecl16far FUN_1098_2df2(void)

{
  uint uVar1;
  
  uVar1 = 0x3d96;
  do {
    if (*(int *)(uVar1 + 8) != 0) {
      FUN_1098_2e28(*(undefined2 *)(uVar1 + 8));
      *(undefined2 *)(uVar1 + 8) = 0;
    }
    uVar1 = uVar1 + 0x24;
  } while (uVar1 < 0x4186);
  return;
}



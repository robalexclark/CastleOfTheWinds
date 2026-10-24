// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:225a; signature and types are provisional.
// Calls: [KERNEL::GLOBALFREE]
// Callers: [WNDPROC, FUN_1008_337a, FUN_1098_0ba6]

void __cdecl16far FUN_1098_225a(void)

{
  uint uVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  
  uVar1 = 0x3d96;
  do {
    uVar2 = unaff_CS;
    if (*(int *)(uVar1 + 6) != 0) {
      uVar2 = 0x32f0;
      GLOBALFREE(unaff_CS,*(undefined2 *)(uVar1 + 6));
      *(undefined2 *)(uVar1 + 6) = 0;
    }
    uVar1 = uVar1 + 0x24;
    unaff_CS = uVar2;
  } while (uVar1 < 0x4186);
  return;
}



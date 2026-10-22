// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:09dc; signature and types are provisional.
// Calls: [KERNEL::DOS3CALL, FUN_1010_115e]
// Callers: [FUN_1098_25c2, FUN_1098_2876, FUN_1098_01fe, FUN_1010_00bc, FUN_1098_2e28]

void FUN_1010_09dc(void)

{
  code *pcVar1;
  int unaff_BP;
  
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    (*pcVar1)(unaff_BP + 1);
  }
  else {
    DOS3CALL(0x1010,0x10d8);
  }
  FUN_1010_115e();
  return;
}



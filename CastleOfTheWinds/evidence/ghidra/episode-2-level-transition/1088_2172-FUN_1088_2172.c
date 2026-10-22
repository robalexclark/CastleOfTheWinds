// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:2172; signature and types are provisional.
// Calls: [GDI::DELETEOBJECT]
// Callers: [FUN_1008_337a, WNDPROC, FUN_1038_07d4]

void __cdecl16far FUN_1088_2172(void)

{
  int *piVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  
  piVar1 = (int *)&DAT_10d8_4ef4;
  do {
    uVar2 = unaff_CS;
    if (*piVar1 != 0) {
      uVar2 = 0x32f0;
      DELETEOBJECT(unaff_CS,*piVar1);
      *piVar1 = 0;
    }
    piVar1 = piVar1 + 1;
    unaff_CS = uVar2;
  } while (piVar1 < (int *)&DAT_10d8_4f1e);
  return;
}



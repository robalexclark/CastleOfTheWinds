// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:20f2; signature and types are provisional.
// Calls: [GDI::DELETEOBJECT]
// Callers: [FUN_1008_336c, FUN_1050_0494, WNDPROC]

void __cdecl16far FUN_10a0_20f2(void)

{
  int *piVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  
  piVar1 = (int *)&DAT_10f8_4dee;
  do {
    uVar2 = unaff_CS;
    if (*piVar1 != 0) {
      uVar2 = 0x2cf0;
      DELETEOBJECT(unaff_CS,*piVar1);
      *piVar1 = 0;
    }
    piVar1 = piVar1 + 1;
    unaff_CS = uVar2;
  } while (piVar1 < (int *)&DAT_10f8_4e1e);
  return;
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1f08; signature and types are provisional.
// Calls: [GDI::SELECTOBJECT, GDI::DELETEOBJECT, GDI::DELETEDC]
// Callers: [FUN_10a0_0e3e, FUN_10a0_1e02, FUN_10a0_0f46, FUN_1008_1328, FUN_10a8_3854, FUN_10a8_1602, TOOLBARWNDPROC, FUN_10a0_0ebc, FUN_10a0_08c4, FUN_10a0_0fd0]

void __stdcall16far FUN_1058_1f08(int param_1)

{
  undefined2 uVar1;
  undefined2 unaff_CS;
  int iVar2;
  
  if (DAT_10f8_413c == param_1) {
    DAT_10f8_4140 = 0;
  }
  else if (DAT_10f8_413e == param_1) {
    DAT_10f8_4142 = 0;
  }
  else {
    iVar2 = param_1;
    uVar1 = SELECTOBJECT(unaff_CS,DAT_10f8_4148);
    DELETEOBJECT(0x2cf0,uVar1,iVar2);
    DELETEDC(0x2cf0,param_1);
  }
  return;
}



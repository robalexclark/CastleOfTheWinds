// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1f06; signature and types are provisional.
// Calls: [GDI::DELETEOBJECT, GDI::SELECTOBJECT, GDI::DELETEDC]
// Callers: [FUN_1088_08fa, FUN_1088_0ef2, FUN_1088_1006, TOOLBARWNDPROC, FUN_1090_1602, FUN_1088_1e82, FUN_1088_0f7c, FUN_1090_3808, FUN_1078_59fa, FUN_1008_1328, FUN_1088_0e74, FUN_1090_2662]

void __stdcall16far FUN_1040_1f06(int param_1)

{
  undefined2 uVar1;
  undefined2 unaff_CS;
  int iVar2;
  
  if (DAT_10d8_4242 == param_1) {
    DAT_10d8_4246 = 0;
  }
  else if (DAT_10d8_4244 == param_1) {
    DAT_10d8_4248 = 0;
  }
  else {
    iVar2 = param_1;
    uVar1 = SELECTOBJECT(unaff_CS,DAT_10d8_424e);
    DELETEOBJECT(0x32f0,uVar1,iVar2);
    DELETEDC(0x32f0,param_1);
  }
  return;
}



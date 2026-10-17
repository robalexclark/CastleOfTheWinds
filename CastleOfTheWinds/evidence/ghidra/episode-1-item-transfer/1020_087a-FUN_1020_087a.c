// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:087a; signature and types are provisional.
// Calls: [FUN_1020_1c4a, USER::GETTOPWINDOW, USER::BRINGWINDOWTOTOP, FUN_1020_0c76]
// Callers: [FUN_1020_0ed0, INVENTORYWNDPROC, OBJLISTWNDPROC]

void __stdcall16far FUN_1020_087a(int param_1)

{
  int iVar1;
  int iVar2;
  undefined2 uVar3;
  
  if (DAT_10f8_4914 == -1) {
    FUN_1020_0c76(DAT_10f8_4156);
  }
  else {
    FUN_1020_1c4a(*(undefined2 *)((undefined1 *)&DAT_10f8_4b60 + DAT_10f8_4914 * 0x11));
  }
  DAT_10f8_4914 = param_1;
  if (param_1 == -1) {
    FUN_1020_0c76(DAT_10f8_4156);
  }
  else {
    iVar1 = *(int *)((undefined1 *)&DAT_10f8_4b60 + param_1 * 0x11);
    FUN_1020_1c4a(iVar1);
    uVar3 = DAT_10f8_4d88;
    iVar2 = GETTOPWINDOW();
    if (iVar2 != iVar1) {
      BRINGWINDOWTOTOP(0x2cf0,iVar1,uVar3);
    }
  }
  return;
}



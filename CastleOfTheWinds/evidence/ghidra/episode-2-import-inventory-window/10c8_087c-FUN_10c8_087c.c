// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:087c; signature and types are provisional.
// Calls: [USER::GETTOPWINDOW, FUN_10c8_1c48, FUN_10c8_0c78, USER::BRINGWINDOWTOTOP]
// Callers: [OBJLISTWNDPROC, FUN_10c8_0ed2, INVENTORYWNDPROC]

void __stdcall16far FUN_10c8_087c(int param_1)

{
  int iVar1;
  int iVar2;
  undefined2 uVar3;
  
  if (DAT_10d8_4a1a == -1) {
    FUN_10c8_0c78(DAT_10d8_425c);
  }
  else {
    FUN_10c8_1c48(*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c66 + DAT_10d8_4a1a * 0x11));
  }
  DAT_10d8_4a1a = param_1;
  if (param_1 == -1) {
    FUN_10c8_0c78(DAT_10d8_425c);
  }
  else {
    iVar1 = *(int *)((int)(undefined2 *)&DAT_10d8_4c66 + param_1 * 0x11);
    FUN_10c8_1c48(iVar1);
    uVar3 = DAT_10d8_4e8e;
    iVar2 = GETTOPWINDOW();
    if (iVar2 != iVar1) {
      BRINGWINDOWTOTOP(0x32f0,iVar1,uVar3);
    }
  }
  return;
}



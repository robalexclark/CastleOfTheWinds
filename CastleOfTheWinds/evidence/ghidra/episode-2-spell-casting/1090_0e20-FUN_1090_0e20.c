// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:0e20; signature and types are provisional.
// Calls: [USER::SETCURSOR, FUN_1090_2f12, FUN_1030_0298]
// Callers: [FUN_1090_0332]

void __stdcall16far FUN_1090_0e20(int param_1,int param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  
  iVar1 = param_2 + -5;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  iVar2 = param_1 + -5;
  if (iVar2 < 0) {
    iVar2 = 0;
  }
  iVar3 = param_2 + 5;
  if (DAT_10d8_0388 < param_2 + 5) {
    iVar3 = DAT_10d8_0388;
  }
  iVar4 = param_1 + 5;
  if (DAT_10d8_038a < param_1 + 5) {
    iVar4 = DAT_10d8_038a;
  }
  FUN_1090_2f12(7,iVar4,iVar3,iVar2,iVar1);
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  SETCURSOR();
  FUN_1030_0298(0,0x39c);
  return;
}



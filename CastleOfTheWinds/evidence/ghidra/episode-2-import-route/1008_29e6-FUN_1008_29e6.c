// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:29e6; signature and types are provisional.
// Calls: [USER::ENABLEWINDOW, USER::CREATEWINDOW]
// Callers: [FUN_1008_35c6, WNDPROC]

void __cdecl16far FUN_1008_29e6(void)

{
  uint uVar1;
  int iVar2;
  int iVar3;
  undefined2 unaff_CS;
  undefined2 in_stack_0000fffa;
  
  uVar1 = DAT_10d8_4238 * 4 + 0x1c2;
  iVar2 = (uVar1 - DAT_10d8_422a & -(uint)(uVar1 < DAT_10d8_422a)) + DAT_10d8_422a;
  uVar1 = DAT_10d8_423a * 3 + 0x17c;
  iVar3 = (uVar1 - DAT_10d8_422c & -(uint)(uVar1 < DAT_10d8_422c)) + DAT_10d8_422c;
  iVar2 = CREATEWINDOW(unaff_CS,0,0,DAT_10d8_3d38,0,DAT_10d8_4fc6,iVar3,iVar2,
                       -(iVar3 - DAT_10d8_422c) >> 1,-(iVar2 - DAT_10d8_422a) >> 1,0,0x9240,0,0,
                       0x11c,0x10d8,in_stack_0000fffa);
  if (iVar2 != 0) {
    ENABLEWINDOW(0x32f0,0);
  }
  return;
}



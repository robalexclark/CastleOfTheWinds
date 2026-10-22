// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:29e6; signature and types are provisional.
// Calls: [USER::CREATEWINDOW, USER::ENABLEWINDOW]
// Callers: [FUN_1008_35b8, WNDPROC]

void __cdecl16far FUN_1008_29e6(void)

{
  uint uVar1;
  int iVar2;
  int iVar3;
  undefined2 unaff_CS;
  undefined2 in_stack_0000fffa;
  
  uVar1 = DAT_10f8_4132 * 4 + 0x1c2;
  iVar2 = (uVar1 - DAT_10f8_4124 & -(uint)(uVar1 < DAT_10f8_4124)) + DAT_10f8_4124;
  uVar1 = DAT_10f8_4134 * 3 + 0x17c;
  iVar3 = (uVar1 - DAT_10f8_4126 & -(uint)(uVar1 < DAT_10f8_4126)) + DAT_10f8_4126;
  iVar2 = CREATEWINDOW(unaff_CS,0,0,DAT_10f8_3d28,0,DAT_10f8_4eae,iVar3,iVar2,
                       -(iVar3 - DAT_10f8_4126) >> 1,-(iVar2 - DAT_10f8_4124) >> 1,0,0x9240,0,0,
                       0x11c,0x10f8,in_stack_0000fffa);
  if (iVar2 != 0) {
    ENABLEWINDOW(0x2cf0,0);
  }
  return;
}



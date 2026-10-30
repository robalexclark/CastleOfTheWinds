// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:0326; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, USER::SETFOCUS, USER::SHOWWINDOW, USER::CREATEWINDOW]
// Callers: [FUN_1000_0000]

undefined2 __cdecl16far FUN_1008_0326(void)

{
  int iVar1;
  undefined2 uVar2;
  int unaff_BP;
  int iVar3;
  undefined2 unaff_CS;
  undefined2 in_stack_0000fffa;
  undefined2 uVar4;
  
  iVar3 = unaff_BP + 1;
  uVar4 = 0x10f8;
  iVar1 = CREATEWINDOW(unaff_CS,0,0,DAT_10f8_3d28,2,DAT_10f8_4cc0,DAT_10f8_4134 * 5 + 2,
                       DAT_10f8_4128 >> 2,-2 - (DAT_10f8_4134 * 5 - DAT_10f8_412a),
                       DAT_10f8_4128 * 3 >> 2,0,0x4420,0xc0,0x10f8,0xc0,0x10f8,in_stack_0000fffa);
  uVar2 = 0;
  DAT_10f8_4bea = iVar1;
  if (iVar1 != 0) {
    SHOWWINDOW(0x2cf0,4);
    UPDATEWINDOW(0x2cf0,DAT_10f8_4bea,iVar1,uVar4,iVar3);
    if (DAT_10f8_4eae != 0) {
      SETFOCUS(0x2cf0,DAT_10f8_4eae);
    }
    uVar2 = 1;
  }
  return uVar2;
}



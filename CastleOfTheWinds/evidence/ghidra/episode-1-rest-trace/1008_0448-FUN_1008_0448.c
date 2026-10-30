// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:0448; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, USER::SHOWWINDOW, USER::CREATEWINDOW]
// Callers: [FUN_1000_0000]

undefined2 __cdecl16far FUN_1008_0448(void)

{
  uint uVar1;
  int iVar2;
  undefined2 uVar3;
  int unaff_BP;
  int iVar4;
  undefined2 unaff_CS;
  undefined2 in_stack_0000fffa;
  undefined2 uVar5;
  
  iVar4 = unaff_BP + 1;
  uVar5 = 0x10f8;
  uVar1 = (uint)(DAT_10f8_4134 * 3) >> 1;
  iVar2 = CREATEWINDOW(unaff_CS,0,0,DAT_10f8_3d28,4,DAT_10f8_4cc0,
                       (uVar1 - 0x1a & ~-(uint)(uVar1 < 0x1a)) + 0x20,DAT_10f8_4128 + 1,0xffff,
                       0xffff,0,0x4600,0xf4,0x10f8,0xf4,0x10f8,in_stack_0000fffa);
  uVar3 = 0;
  DAT_10f8_4ea8 = iVar2;
  if (iVar2 != 0) {
    if (DAT_10f8_009e != 0) {
      SHOWWINDOW(0x2cf0,1);
      UPDATEWINDOW(0x2cf0,DAT_10f8_4ea8,iVar2,uVar5,iVar4);
    }
    uVar3 = 1;
  }
  return uVar3;
}


